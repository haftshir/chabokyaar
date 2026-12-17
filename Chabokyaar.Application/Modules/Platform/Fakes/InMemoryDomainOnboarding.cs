using System.Collections.Concurrent;
using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;

namespace Chabokyaar.Application.Modules.Platform.Fakes;

public sealed class InMemoryTreasuryOnboarding(InMemoryPlatformOptions options) : ITreasuryOnboardingPort
{
    private readonly ConcurrentDictionary<Guid, InitialTreasuryAccount> _accounts = options.RegisteredBusiness
        ? new(new[] { "صندوق اصلی", "صندوق فروش", "صندوق نمایشگاه", "صندوق بسته‌بندی", "صندوق شعبهٔ بهار" }
            .Select(name => KeyValuePair.Create(Guid.NewGuid(), new InitialTreasuryAccount(name, null))))
        : new();

    public ImmutableArray<InitialTreasuryAccount> Accounts => [.. _accounts.Values];

    public Task<AppError?> CreateAsync(Guid operationId, InitialTreasuryAccount account, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _accounts.TryAdd(operationId, account);
        return Task.FromResult<AppError?>(null);
    }
}

public sealed class InMemoryInventoryOnboarding(InMemoryPlatformOptions options) : IInventoryOnboardingPort
{
    private readonly ConcurrentDictionary<Guid, string> _warehouses = options.RegisteredBusiness
        ? new(new[] { "انبار اصلی", "انبار بسته‌بندی", "انبار نمونه‌ها", "انبار شیشه‌ها", "انبار شعبهٔ بهار" }
            .Select(name => KeyValuePair.Create(Guid.NewGuid(), name)))
        : new();

    public ImmutableArray<string> Warehouses => [.. _warehouses.Values];

    public Task<AppError?> CreateWarehouseAsync(Guid operationId, string name, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _warehouses.TryAdd(operationId, name);
        return Task.FromResult<AppError?>(null);
    }
}

public sealed class InMemoryAccountingOnboarding(InMemoryPlatformOptions options) : IAccountingOnboardingPort
{
    private static readonly ImmutableArray<string> SampleNames =
        ["دارایی‌ها", "بدهی‌ها", "سرمایه", "درآمد فروش", "هزینه‌های فروشگاه"];
    private readonly ConcurrentDictionary<Guid, ImmutableArray<string>> _samples = new();
    public ImmutableArray<string> SampleAccounts => options.RegisteredBusiness || !_samples.IsEmpty ? SampleNames : [];

    public Task<AccountingSetupOutcome> PrepareSampleAsync(Guid operationId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _samples.TryAdd(operationId, SampleNames);
        return Task.FromResult(new AccountingSetupOutcome(AccountingSetupStatus.SampleOnly, null));
    }
}

public sealed class InMemoryCatalogProductCountReader(InMemoryPlatformOptions options) : ICatalogProductCountReader
{
    private readonly ImmutableArray<string> _products = options.RegisteredBusiness
        ? ["عطر چوب صندل", "عطر بهارنارنج", "عطر گل محمدی", "عطر وانیل", "عطر کهربا"]
        : [];

    public Task<int?> CountAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<int?>(options.CatalogAvailable ? _products.Length : null);
    }
}
