using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;
using Chabokyaar.Application.Modules.Platform.Services;
using Core.Platform.Entities;
using Core.Platform.Exceptions;
using Core.Platform.ValueObjects;

namespace Chabokyaar.Application.Modules.Platform.Commands;

public sealed class SignInWithPinCommandHandler(
    StartupService startup, IUserRepository users, IPinHasher pinHasher, ICurrentUserSession session,
    TimeProvider timeProvider, PlatformWorkflowGate gate) : ICommandHandler<SignInWithPinCommand, SignInResult>
{
    public Task<SignInResult> HandleAsync(SignInWithPinCommand command, CancellationToken cancellationToken = default) =>
        gate.RunAsync(async () =>
        {
            var status = await startup.ReadAsync(cancellationToken);
            if (status.Destination == StartupDestination.SelectFragranceDatabase)
                return new SignInResult(null, null, StartupService.DatabaseError(status.FragranceDatabaseHealth));
            if (!status.IsRegistered)
                return new SignInResult(null, null, new("PLT.ONBOARDING_REQUIRED", "ابتدا ثبت‌نام اولیه را تکمیل کنید."));
            if (await startup.EnsureLocalServiceAsync(cancellationToken) != DependencyHealth.Available)
                return new SignInResult(null, null, StartupService.PocketBaseError());

            try
            {
                var username = new Username(command.Username);
                var pin = new PinCode(command.Pin);
                var attempt = await users.UpdateAuthenticationAsync(username,
                    user => user.AuthenticateWithPin(pin, timeProvider.GetUtcNow(), pinHasher.Verify), cancellationToken);

                var result = attempt?.Authentication ?? PinAuthenticationResult.InvalidPin;
                if (!result.IsAuthenticated)
                {
                    var locked = result == PinAuthenticationResult.Locked ? attempt?.User.LockedUntil : null;
                    return new SignInResult(null, locked, new AppError(result.ErrorCode!, result.Message!));
                }

                var current = ToSession(attempt!.User);
                session.Start(current);
                return new SignInResult(current, null, null);
            }
            catch (PlatformDomainException exception)
            {
                return new SignInResult(null, null, new(exception.Code, exception.Message));
            }
        }, cancellationToken);

    internal static CurrentSessionDto ToSession(User user) =>
        new(user.Id.Value, user.FullName, user.Username.Value, user.Role.ToString());
}

public sealed class SignOutCommandHandler(ICurrentUserSession session, PlatformWorkflowGate gate)
    : ICommandHandler<SignOutCommand, SignOutResult>
{
    public Task<SignOutResult> HandleAsync(SignOutCommand command, CancellationToken cancellationToken = default) =>
        gate.RunAsync(() =>
        {
            session.Clear();
            return Task.FromResult(new SignOutResult(true));
        }, cancellationToken);
}
