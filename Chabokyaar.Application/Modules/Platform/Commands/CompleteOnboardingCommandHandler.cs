using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;
using Chabokyaar.Application.Modules.Platform.Services;
using Core.Platform.Entities;
using Core.Platform.Exceptions;
using Core.Platform.ValueObjects;

namespace Chabokyaar.Application.Modules.Platform.Commands;

public sealed class CompleteOnboardingCommandHandler(
    StartupService startup, IBootstrapState state, IAppConfigurationStore configurations,
    IBusinessProfileRepository profiles, IBusinessLogoStore logos,
    ITreasuryOnboardingPort treasury, IInventoryOnboardingPort inventory, IAccountingOnboardingPort accounting,
    IUserRepository users, IPinHasher pins, ICurrentUserSession session, PlatformWorkflowGate gate)
    : ICommandHandler<CompleteOnboardingCommand, OnboardingResult>
{
    public Task<OnboardingResult> HandleAsync(
        CompleteOnboardingCommand command, CancellationToken cancellationToken = default) =>
        gate.RunAsync(() => CompleteAsync(command, cancellationToken), cancellationToken);

    private async Task<OnboardingResult> CompleteAsync(CompleteOnboardingCommand command, CancellationToken token)
    {
        var progress = state.Progress;
        var status = await startup.ReadAsync(token);

        if (status.IsRegistered)
            return new(OnboardingStep.Complete, null, progress.Accounting,
                new("PLT.ALREADY_REGISTERED", "ثبت‌نام اولیه قبلاً انجام شده است."));

        if (status.Destination == StartupDestination.SelectFragranceDatabase)
            return Failure(progress, StartupService.DatabaseError(status.FragranceDatabaseHealth));

        var settings = AppConfiguration.Defaults;
        var health = await startup.EnsureLocalServiceAsync(token);
        if (health != DependencyHealth.Available)
            return Failure(progress, StartupService.PocketBaseError());

        while (true)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                switch (progress.NextStep)
                {
                    case OnboardingStep.BusinessProfile:
                    {
                        var profile = BusinessProfile.Create(command.Business.Name, command.Business.Address, command.Business.PhoneNumber);
                        LogoReference? reference = null;
                        if (command.Logo is { } logo)
                        {
                            var fileName = logo.FileName.Trim();
                            if (fileName.Length == 0 || fileName is "." or ".." ||
                                fileName.IndexOfAny(['/', '\\', ':']) >= 0 || logo.Content.IsDefaultOrEmpty)
                                return Failure(progress, new("PLT.INVALID_LOGO", "نام یا محتوای فایل لوگو معتبر نیست."));

                            var written = await logos.SaveAsync(progress.OperationId, fileName, logo.Content, token);
                            if (written.Error is { } logoError)
                                return Failure(progress, logoError);
                            reference = written.Reference;
                        }

                        if (await profiles.SaveAsync(progress.OperationId, profile, token) is { } error)
                            return Failure(progress, error);

                        progress = progress with { NextStep = OnboardingStep.Treasury, Logo = reference };
                        break;
                    }
                    case OnboardingStep.Treasury:
                    {
                        var bank = command.Treasury.BankAccount;
                        InitialTreasuryAccount account;
                        if (command.Treasury.Skip)
                        {
                            account = new("صندوق اصلی", null);
                        }
                        else
                        {
                            if (bank is null || string.IsNullOrWhiteSpace(bank.Name))
                                return Failure(progress, new("PLT.BANK_NAME_REQUIRED", "نام حساب بانکی الزامی است."));
                            if (string.IsNullOrWhiteSpace(bank.CardNumber))
                                return Failure(progress, new("PLT.BANK_CARD_REQUIRED", "شمارهٔ کارت بانکی الزامی است."));

                            var normalized = new BankAccountInputDto(
                                bank.Name.Trim(), bank.CardNumber.Trim(), Optional(bank.Iban), Optional(bank.AccountNumber));
                            account = new(normalized.Name, normalized);
                        }

                        if (await treasury.CreateAsync(progress.OperationId, account, token) is { } error)
                            return Failure(progress, error);

                        progress = progress with { NextStep = OnboardingStep.Warehouse };
                        break;
                    }
                    case OnboardingStep.Warehouse:
                    {
                        var name = command.Warehouse.Skip ? "انبار اصلی" : Optional(command.Warehouse.Name);
                        if (name is null)
                            return Failure(progress, new("PLT.WAREHOUSE_NAME_REQUIRED", "نام انبار الزامی است."));
                        if (await inventory.CreateWarehouseAsync(progress.OperationId, name, token) is { } error)
                            return Failure(progress, error);

                        progress = progress with { NextStep = OnboardingStep.AccountingPreview };
                        break;
                    }
                    case OnboardingStep.AccountingPreview:
                    {
                        var outcome = await accounting.PrepareSampleAsync(progress.OperationId, token);
                        if (outcome.Error is { } error)
                            return Failure(progress, error);

                        progress = progress with { NextStep = OnboardingStep.Administrator, Accounting = outcome.Status };
                        break;
                    }
                    case OnboardingStep.Administrator:
                    {
                        var input = command.Administrator;
                        var username = new Username(input.Username);
                        var pin = new PinCode(input.Pin);
                        var administrator = User.CreateAdmin(input.FullName, username, new PinCredential(pins.Hash(pin)));
                        var registration = await users.AddAsync(progress.OperationId, administrator, token);
                        if (registration.Error is { } error)
                            return Failure(progress, error);

                        progress = progress with
                        {
                            NextStep = OnboardingStep.Finalize,
                            Administrator = SignInWithPinCommandHandler.ToSession(registration.User!)
                        };
                        break;
                    }
                    case OnboardingStep.Finalize:
                    {
                        var finalConfiguration = settings with
                        {
                            FragranceDatabasePath = status.FragranceDatabasePath,
                            Logo = progress.Logo
                        };

                        if (await configurations.SaveAsync(finalConfiguration, token) is { } error)
                            return Failure(progress, error);

                        var administrator = progress.Administrator!;
                        session.Start(administrator);
                        state.Progress = progress with { NextStep = OnboardingStep.Complete };
                        state.PendingFragranceDatabasePath = null;
                        return new(OnboardingStep.Complete, administrator, progress.Accounting, null);
                    }
                    default:
                        return Failure(progress, new("PLT.ONBOARDING_STATE_INVALID", "وضعیت ثبت‌نام قابل ادامه نیست."));
                }
            }
            catch (PlatformDomainException exception)
            {
                return Failure(progress, new(exception.Code, exception.Message));
            }

            state.Progress = progress;
        }
    }

    private static string? Optional(string? input) => string.IsNullOrWhiteSpace(input) ? null : input.Trim();

    private static OnboardingResult Failure(OnboardingProgress progress, AppError error) =>
        new(progress.NextStep, null, progress.Accounting, error);
}
