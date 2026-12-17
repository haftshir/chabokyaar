using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;
using Chabokyaar.Application.Modules.Platform.Services;

namespace Chabokyaar.Application.Modules.Platform.Commands;

public sealed class InitializePlatformCommandHandler(StartupService startup, PlatformWorkflowGate gate)
    : ICommandHandler<InitializePlatformCommand, InitializationResult>
{
    public Task<InitializationResult> HandleAsync(
        InitializePlatformCommand command, CancellationToken cancellationToken = default) =>
        gate.RunAsync(async () =>
        {
            var status = await startup.ReadAsync(cancellationToken);
            if (status.Destination == StartupDestination.SelectFragranceDatabase)
                return new InitializationResult(status, DependencyHealth.NotChecked,
                    StartupService.DatabaseError(status.FragranceDatabaseHealth));

            var health = await startup.EnsureLocalServiceAsync(cancellationToken);
            var error = health == DependencyHealth.Available ? null : StartupService.PocketBaseError();
            return new InitializationResult(status, health, error);
        }, cancellationToken);
}

public sealed class SelectFragranceDatabaseCommandHandler(
    StartupService startup, IAppConfigurationStore configuration, IBootstrapState state,
    IPerfumeDatabaseHealthService database, PlatformWorkflowGate gate)
    : ICommandHandler<SelectFragranceDatabaseCommand, FragranceDatabaseSelectionResult>
{
    public Task<FragranceDatabaseSelectionResult> HandleAsync(
        SelectFragranceDatabaseCommand command, CancellationToken cancellationToken = default) =>
        gate.RunAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(command.Path))
                return new FragranceDatabaseSelectionResult(await startup.ReadAsync(cancellationToken),
                    new("PLT.FRAGRANCE_PATH_REQUIRED", "مسیر فایل پایگاه مرجع عطر الزامی است."));

            var path = command.Path.Trim();
            var health = await database.CheckAsync(path, cancellationToken);
            if (health != DependencyHealth.Available)
                return new FragranceDatabaseSelectionResult(await startup.ReadAsync(cancellationToken),
                    StartupService.DatabaseError(health));

            var current = await configuration.LoadAsync(cancellationToken);
            if (current is null)
            {
                state.PendingFragranceDatabasePath = path;
            }
            else if (await configuration.SaveAsync(current with { FragranceDatabasePath = path }, cancellationToken) is { } error)
            {
                return new FragranceDatabaseSelectionResult(await startup.ReadAsync(cancellationToken), error);
            }

            return new FragranceDatabaseSelectionResult(startup.Describe(current is not null, path, health), null);
        }, cancellationToken);
}
