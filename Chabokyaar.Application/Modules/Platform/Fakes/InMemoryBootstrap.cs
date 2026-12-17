using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;

namespace Chabokyaar.Application.Modules.Platform.Fakes;

public sealed class InMemoryAppConfigurationStore(InMemoryPlatformOptions options) : IAppConfigurationStore
{
    private volatile AppConfiguration? _configuration = options.RegisteredBusiness ? AppConfiguration.Defaults : null;

    public Task<AppConfiguration?> LoadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_configuration);
    }

    public Task<AppError?> SaveAsync(AppConfiguration configuration, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _configuration = configuration;
        return Task.FromResult<AppError?>(null);
    }
}

public sealed class InMemoryBootstrapState : IBootstrapState
{
    public string? PendingFragranceDatabasePath { get; set; }
    public OnboardingProgress Progress { get; set; } = new(Guid.NewGuid());
}

public sealed class InMemoryPerfumeDatabaseHealthService(InMemoryPlatformOptions options) : IPerfumeDatabaseHealthService
{
    public Task<DependencyHealth> CheckAsync(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(options.FragranceDatabases.GetValueOrDefault(path, DependencyHealth.Missing));
    }
}

public sealed class InMemoryPocketBaseHealthService(InMemoryPlatformOptions options) : IPocketBaseHealthService
{
    public bool IsRunning { get; private set; }

    public Task<DependencyHealth> EnsureRunningAsync(string directory, Uri address, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IsRunning = options.PocketBaseHealth == DependencyHealth.Available;
        return Task.FromResult(options.PocketBaseHealth);
    }
}
