using System.Collections.Concurrent;
using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;
using Core.Platform.Entities;
namespace Chabokyaar.Application.Modules.Platform.Fakes;
public sealed class InMemoryAppConfigurationStore(InMemoryPlatformOptions options) : IAppConfigurationStore
{
    private AppConfiguration? _configuration = options.RegisteredBusiness ? AppConfiguration.Defaults : null;
    public Task<AppConfiguration?> LoadAsync(CancellationToken token) { token.ThrowIfCancellationRequested(); return Task.FromResult(_configuration); }
    public Task<AppError?> SaveAsync(AppConfiguration configuration, CancellationToken token) { token.ThrowIfCancellationRequested(); _configuration = configuration; return Task.FromResult<AppError?>(null); }
}
public sealed class InMemoryBootstrapState : IBootstrapState
{
    public string? PendingFragranceDatabasePath { get; set; }
    public OnboardingProgress Progress { get; set; } = new(Guid.NewGuid());
}
public sealed class InMemoryPerfumeDatabaseHealthService(InMemoryPlatformOptions options) : IPerfumeDatabaseHealthService
{
    public Task<DependencyHealth> CheckAsync(string path, CancellationToken token) { token.ThrowIfCancellationRequested(); return Task.FromResult(options.FragranceDatabases.GetValueOrDefault(path, DependencyHealth.Missing)); }
}
public sealed class InMemoryPocketBaseHealthService(InMemoryPlatformOptions options) : IPocketBaseHealthService
{
    public Task<DependencyHealth> EnsureRunningAsync(string directory, Uri address, CancellationToken token) { token.ThrowIfCancellationRequested(); return Task.FromResult(options.PocketBaseHealth); }
}
public sealed class InMemoryBusinessProfileRepository(InMemoryPlatformOptions options) : IBusinessProfileRepository
{
    private BusinessProfile? _profile = options.RegisteredBusiness ? BusinessProfile.Create("عطرسرای بهار", "تهران، خیابان ولیعصر", "۰۲۱۱۲۳۴۵۶۷۸") : null;
    public Task<BusinessProfile?> GetAsync(CancellationToken token) { token.ThrowIfCancellationRequested(); return Task.FromResult(_profile); }
    public Task<AppError?> SaveAsync(Guid operationId, BusinessProfile profile, CancellationToken token) { token.ThrowIfCancellationRequested(); _profile ??= profile; return Task.FromResult<AppError?>(null); }
}
public sealed class InMemoryBusinessLogoStore : IBusinessLogoStore
{
    private readonly ConcurrentDictionary<LogoReference, BusinessLogoDto> _logos = new();
    public Task<LogoSaveOutcome> SaveAsync(Guid operationId, string fileName, ImmutableArray<byte> content, CancellationToken token) { token.ThrowIfCancellationRequested(); var reference = new LogoReference(AppConfiguration.LogoDirectory, fileName); _logos[reference] = new(fileName, content); return Task.FromResult(new LogoSaveOutcome(reference, null)); }
    public Task<BusinessLogoDto?> GetAsync(LogoReference reference, CancellationToken token) { token.ThrowIfCancellationRequested(); return Task.FromResult(_logos.GetValueOrDefault(reference)); }
}
