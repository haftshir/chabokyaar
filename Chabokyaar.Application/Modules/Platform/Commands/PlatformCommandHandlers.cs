using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;
using Chabokyaar.Application.Modules.Platform.Services;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Core.Platform.Entities;
using Core.Platform.Exceptions;
using Core.Platform.ValueObjects;

namespace Chabokyaar.Application.Modules.Platform.Commands;

public sealed class InitializePlatformCommandHandler(StartupService startup, PlatformWorkflowGate gate) : ICommandHandler<InitializePlatformCommand, InitializationResult>
{
    public Task<InitializationResult> HandleAsync(InitializePlatformCommand command, CancellationToken token = default) => gate.RunAsync(async () => { var status = await startup.ReadAsync(token); if (status.Destination == StartupDestination.SelectFragranceDatabase) return new InitializationResult(status, DependencyHealth.NotChecked, StartupService.DatabaseError(status.FragranceDatabaseHealth)); var health = await startup.EnsureLocalServiceAsync(token); return new InitializationResult(status, health, health == DependencyHealth.Available ? null : StartupService.PocketBaseError()); }, token);
}
public sealed class SelectFragranceDatabaseCommandHandler(StartupService startup, IAppConfigurationStore configuration, IBootstrapState state, IPerfumeDatabaseHealthService database, PlatformWorkflowGate gate) : ICommandHandler<SelectFragranceDatabaseCommand, FragranceDatabaseSelectionResult>
{
    public Task<FragranceDatabaseSelectionResult> HandleAsync(SelectFragranceDatabaseCommand command, CancellationToken token = default) => gate.RunAsync<FragranceDatabaseSelectionResult>(async () => { if (string.IsNullOrWhiteSpace(command.Path)) return new(await startup.ReadAsync(token), new("PLT.FRAGRANCE_PATH_REQUIRED", "مسیر فایل پایگاه مرجع عطر الزامی است.")); var path = command.Path.Trim(); var health = await database.CheckAsync(path, token); if (health != DependencyHealth.Available) return new(await startup.ReadAsync(token), StartupService.DatabaseError(health)); var current = await configuration.LoadAsync(token); if (current is null) state.PendingFragranceDatabasePath = path; else if (await configuration.SaveAsync(current with { FragranceDatabasePath = path }, token) is { } error) return new(await startup.ReadAsync(token), error); return new(await startup.ReadAsync(token), null); }, token);
}
public sealed class SignInWithPinCommandHandler(StartupService startup, IUserRepository users, IPinHasher pins, ICurrentUserSession session, TimeProvider clock, PlatformWorkflowGate gate) : ICommandHandler<SignInWithPinCommand, SignInResult>
{
    public Task<SignInResult> HandleAsync(SignInWithPinCommand command, CancellationToken token = default) => gate.RunAsync<SignInResult>(async () => { var status = await startup.ReadAsync(token); if (status.Destination == StartupDestination.SelectFragranceDatabase) return new(null, null, StartupService.DatabaseError(status.FragranceDatabaseHealth)); if (!status.IsRegistered) return new(null, null, new("PLT.ONBOARDING_REQUIRED", "ابتدا ثبت‌نام اولیه را تکمیل کنید.")); try { var username = new Username(command.Username); var pin = new PinCode(command.Pin); var attempt = await users.UpdateAuthenticationAsync(username, user => user.AuthenticateWithPin(pin, clock.GetUtcNow(), pins.Verify), token); var result = attempt?.Authentication ?? PinAuthenticationResult.InvalidPin; if (!result.IsAuthenticated) return new(null, result == PinAuthenticationResult.Locked ? attempt?.User.LockedUntil : null, new(result.ErrorCode!, result.Message!)); var current = ToSession(attempt!.User); session.Start(current); return new(current, null, null); } catch (PlatformDomainException ex) { return new(null, null, new(ex.Code, ex.Message)); } }, token);
    internal static CurrentSessionDto ToSession(User user) => new(user.Id.Value, user.FullName, user.Username.Value, user.Role.ToString());
}
public sealed class SignOutCommandHandler(ICurrentUserSession session, PlatformWorkflowGate gate) : ICommandHandler<SignOutCommand, SignOutResult>
{ public Task<SignOutResult> HandleAsync(SignOutCommand command, CancellationToken token = default) => gate.RunAsync(() => { session.Clear(); return Task.FromResult(new SignOutResult(true)); }, token); }

public sealed class CompleteOnboardingCommandHandler(StartupService startup, IBootstrapState state, IAppConfigurationStore configurations, IBusinessProfileRepository profiles, IBusinessLogoStore logos, IInventoryOnboardingPort inventory, ITreasuryOnboardingPort treasury, IAccountingOnboardingPort accounting, IUserRepository users, IPinHasher pins, ICurrentUserSession session, PlatformWorkflowGate gate) : ICommandHandler<CompleteOnboardingCommand, OnboardingResult>
{
    public Task<OnboardingResult> HandleAsync(CompleteOnboardingCommand command, CancellationToken token = default) => gate.RunAsync(() => CompleteAsync(command, token), token);
    private async Task<OnboardingResult> CompleteAsync(CompleteOnboardingCommand command, CancellationToken token)
    {
        var progress = state.Progress; var status = await startup.ReadAsync(token);
        if (status.IsRegistered) return new(OnboardingStep.Complete, null, progress.Accounting, new("PLT.ALREADY_REGISTERED", "ثبت‌نام اولیه قبلاً انجام شده است."));
        if (status.Destination == StartupDestination.SelectFragranceDatabase) return Failure(progress, StartupService.DatabaseError(status.FragranceDatabaseHealth));
        if (await startup.EnsureLocalServiceAsync(token) != DependencyHealth.Available) return Failure(progress, StartupService.PocketBaseError());
        try
        {
            switch (progress.NextStep)
            {
                case OnboardingStep.BusinessProfile:
                    var profile = BusinessProfile.Create(command.Business.Name, command.Business.Address, command.Business.PhoneNumber); LogoReference? logoReference = null;
                    if (command.Logo is { } logo) { var name = logo.FileName.Trim(); if (name.Length == 0 || name is "." or ".." || name.IndexOfAny(['/', '\\', ':']) >= 0 || logo.Content.IsDefaultOrEmpty) return Failure(progress, new("PLT.INVALID_LOGO", "نام یا محتوای فایل لوگو معتبر نیست.")); var saved = await logos.SaveAsync(progress.OperationId, name, logo.Content, token); if (saved.Error is { } error) return Failure(progress, error); logoReference = saved.Reference; }
                    if (await profiles.SaveAsync(progress.OperationId, profile, token) is { } profileError) return Failure(progress, profileError);
                    state.Progress = progress = progress with { NextStep = OnboardingStep.Warehouse, Logo = logoReference }; return new(OnboardingStep.Warehouse, null, progress.Accounting, null);
                case OnboardingStep.Warehouse:
                    if (await inventory.SetupWarehousesAsync(progress.OperationId, command.Warehouse, token) is { } warehouseError) return Failure(progress, warehouseError);
                    state.Progress = progress = progress with { NextStep = OnboardingStep.Treasury }; return new(OnboardingStep.Treasury, null, progress.Accounting, null);
                case OnboardingStep.Treasury:
                    var financialInput = ToFinancialInput(command.Treasury);
                    if (await treasury.CreateAsync(progress.OperationId, new(financialInput), token) is { } treasuryError) return Failure(progress, treasuryError);
                    var accountingResult = await accounting.PrepareSampleAsync(progress.OperationId, token); if (accountingResult.Error is { } accountingError) return Failure(progress, accountingError);
                    state.Progress = progress = progress with { NextStep = OnboardingStep.Administrator, Accounting = accountingResult.Status }; return new(OnboardingStep.Administrator, null, accountingResult.Status, null);
                case OnboardingStep.Administrator:
                    var username = new Username(command.Administrator.Username); var pin = new PinCode(command.Administrator.Pin); var admin = User.CreateAdmin(command.Administrator.FullName, username, new PinCredential(pins.Hash(pin))); var registration = await users.AddAsync(progress.OperationId, admin, token); if (registration.Error is { } registrationError) return Failure(progress, registrationError); var administrator = SignInWithPinCommandHandler.ToSession(registration.User!); state.Progress = progress = progress with { NextStep = OnboardingStep.Finalize, Administrator = administrator }; return new(OnboardingStep.Finalize, null, progress.Accounting, null);
                case OnboardingStep.Finalize:
                    var final = AppConfiguration.Defaults with { FragranceDatabasePath = status.FragranceDatabasePath, Logo = progress.Logo }; if (await configurations.SaveAsync(final, token) is { } configError) return Failure(progress, configError); session.Start(progress.Administrator!); state.Progress = progress with { NextStep = OnboardingStep.Complete }; state.PendingFragranceDatabasePath = null; return new(OnboardingStep.Complete, progress.Administrator, progress.Accounting, null);
                default: return Failure(progress, new("PLT.ONBOARDING_STATE_INVALID", "وضعیت ثبت‌نام قابل ادامه نیست."));
            }
        }
        catch (PlatformDomainException ex) { return Failure(progress, new(ex.Code, ex.Message)); }
    }
    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static FinancialOnboardingInputDto ToFinancialInput(TreasurySetupInputDto input)
    {
        if (input.Skip)
            return new([new CashBoxInputDto("صندوق اصلی")], [], [], [], DateOnly.FromDateTime(DateTime.Today));

        var banks = input.BankAccounts.IsDefaultOrEmpty && input.BankAccount is { } legacy
            ? [new Chabokyaar.Application.Modules.Treasury.DTOs.BankAccountInputDto(
                legacy.Name.Trim(), legacy.Name.Trim(), legacy.CardNumber.Trim(), null, Optional(legacy.Iban), 0m)]
            : input.BankAccounts;
        return new(input.CashBoxes, banks, input.PosTerminals, input.PaymentGateways,
            input.OpeningDate ?? DateOnly.FromDateTime(DateTime.Today));
    }
    private static OnboardingResult Failure(OnboardingProgress progress, AppError error) => new(progress.NextStep, null, progress.Accounting, error);
}
