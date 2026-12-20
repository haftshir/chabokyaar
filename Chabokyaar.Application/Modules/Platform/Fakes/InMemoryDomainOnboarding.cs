using System.Collections.Concurrent;
using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.Fakes;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Inventory.Services;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;
using Chabokyaar.Application.Modules.Treasury.Commands;
using Chabokyaar.Application.Modules.Treasury.Services;
namespace Chabokyaar.Application.Modules.Platform.Fakes;
public sealed class InMemoryTreasuryOnboarding(FinancialOnboardingWorkflows workflows) : ITreasuryOnboardingPort
{
    public async Task<AppError?> CreateAsync(Guid operationId, InitialTreasuryResources resources, CancellationToken token)
    {
        var result = await workflows.CompleteAsync(new CompleteFinancialOnboardingCommand(operationId, resources.Input), token);
        return result.Error;
    }
}
public sealed class InMemoryInventoryOnboarding(InMemoryPlatformOptions options, IInventoryRepository? repository = null) : IInventoryOnboardingPort
{
    private readonly IInventoryRepository _repository = repository ?? new InMemoryInventoryRepository(new InMemoryInventoryOptions(options.RegisteredBusiness, options.CatalogAvailable));
    public ImmutableArray<string> Warehouses => [.. _repository.ReadAsync(default).GetAwaiter().GetResult().Warehouses.Values.Select(item => item.Name)];
    public async Task<AppError?> SetupWarehousesAsync(Guid operationId, WarehouseSetupInputDto input, CancellationToken token)
    {
        if (!input.Skip && input.Warehouses.IsDefaultOrEmpty && string.IsNullOrWhiteSpace(input.Name)) return new("PLT.WAREHOUSE_NAME_REQUIRED", "نام انبار الزامی است.");
        var command = new SetupWarehousesCommand(operationId, input.Warehouses.IsDefaultOrEmpty ? [new(input.Name ?? "")] : input.Warehouses, input.GeneralIndex, input.PurchaseIndex, input.Skip);
        return (await new WarehouseWorkflows(_repository).SetupAsync(command, token)).Error;
    }
}
public sealed class InMemoryAccountingOnboarding(InMemoryPlatformOptions options) : IAccountingOnboardingPort
{
    private static readonly ImmutableArray<string> SampleNames = ["دارایی‌ها", "بدهی‌ها", "سرمایه", "درآمد فروش", "هزینه‌های فروشگاه"];
    private readonly ConcurrentDictionary<Guid, byte> _samples = new();
    public ImmutableArray<string> SampleAccounts => options.RegisteredBusiness || !_samples.IsEmpty ? SampleNames : [];
    public Task<AccountingSetupOutcome> PrepareSampleAsync(Guid operationId, CancellationToken token) { token.ThrowIfCancellationRequested(); _samples.TryAdd(operationId, 0); return Task.FromResult(new AccountingSetupOutcome(AccountingSetupStatus.SampleOnly, null)); }
}
public sealed class InMemoryCatalogProductCountReader(InMemoryPlatformOptions options) : ICatalogProductCountReader
{
    private readonly ImmutableArray<string> _products = options.RegisteredBusiness ? ["عطر چوب صندل", "عطر بهارنارنج", "عطر گل محمدی", "عطر وانیل", "عطر کهربا"] : [];
    public Task<int?> CountAsync(CancellationToken token) { token.ThrowIfCancellationRequested(); return Task.FromResult<int?>(options.CatalogAvailable ? _products.Length : null); }
}
