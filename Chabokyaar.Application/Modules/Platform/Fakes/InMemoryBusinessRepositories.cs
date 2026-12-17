using System.Collections.Concurrent;
using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;
using Core.Platform.Entities;

namespace Chabokyaar.Application.Modules.Platform.Fakes;

public sealed class InMemoryBusinessProfileRepository(InMemoryPlatformOptions options) : IBusinessProfileRepository
{
    private volatile BusinessProfile? _profile = options.RegisteredBusiness
        ? BusinessProfile.Create("عطرسرای بهار", "تهران، خیابان ولیعصر", "۰۲۱۱۲۳۴۵۶۷۸") : null;

    public Task<BusinessProfile?> GetAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_profile);
    }

    public Task<AppError?> SaveAsync(Guid operationId, BusinessProfile profile, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _profile = profile;
        return Task.FromResult<AppError?>(null);
    }
}

public sealed class InMemoryBusinessLogoStore : IBusinessLogoStore
{
    private readonly ConcurrentDictionary<LogoReference, BusinessLogoDto> _logos = new();

    public Task<LogoSaveOutcome> SaveAsync(
        Guid operationId, string fileName, ImmutableArray<byte> content, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var reference = new LogoReference(AppConfiguration.LogoDirectory, fileName);
        _logos[reference] = new BusinessLogoDto(fileName, content);
        return Task.FromResult(new LogoSaveOutcome(reference, null));
    }

    public Task<BusinessLogoDto?> GetAsync(LogoReference reference, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_logos.GetValueOrDefault(reference));
    }
}
