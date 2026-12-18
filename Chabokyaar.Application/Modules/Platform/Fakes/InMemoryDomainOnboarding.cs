using System.Collections.Concurrent;
using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.Fakes;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Inventory.Services;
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

public sealed class InMemoryInventoryOnboarding(InMemoryPlatformOptions options, IInventoryRepository? repository = null) : IInventoryOnboardingPort
{
    private readonly IInventoryRepository _repository = repository ?? new InMemoryInventoryRepository(options);

    public ImmutableArray<string> Warehouses =>
        [.. _repository.ReadAsync(default).GetAwaiter().GetResult().Warehouses.Values.Select(warehouse => warehouse.Name)];

    public Task<AppError?> CreateWarehouseAsync(Guid operationId, string name, CancellationToken cancellationToken) =>
        SetupWarehousesAsync(operationId, new(false, name), cancellationToken);

    public async Task<AppError?> SetupWarehousesAsync(Guid operationId, WarehouseSetupInputDto input, CancellationToken cancellationToken)
    {
        if (!input.Skip && input.Warehouses.IsDefaultOrEmpty && string.IsNullOrWhiteSpace(input.Name))
            return new("PLT.WAREHOUSE_NAME_REQUIRED", "نام انبار الزامی است.");
        var command = new SetupWarehousesCommand(operationId,
            input.Warehouses.IsDefaultOrEmpty ? [new(input.Name ?? "")] : input.Warehouses,
            input.GeneralIndex, input.PurchaseIndex, input.Skip);
        return (await new WarehouseWorkflows(_repository).SetupAsync(command, cancellationToken)).Error;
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
