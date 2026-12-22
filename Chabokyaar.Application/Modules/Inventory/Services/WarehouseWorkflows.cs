using System.Collections.Immutable;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Core.Inventory.Entities;
using Core.Inventory.Exceptions;

namespace Chabokyaar.Application.Modules.Inventory.Services;

public sealed class WarehouseWorkflows(IInventoryRepository repository)
{
    public Task<InventoryResult<WarehouseDefaultsDto>> SetupAsync(SetupWarehousesCommand command, CancellationToken token) =>
        repository.WriteAsync(state => Write(state, () =>
        {
            if (state.SetupOperations.TryGetValue(command.OperationId, out var saved))
                return (state, saved);
            if (command.OperationId == Guid.Empty)
                throw new InventoryDomainException("شناسهٔ راه‌اندازی الزامی است.", "INV.SETUP_ID_REQUIRED");
            var codes = new HashSet<string>(state.Warehouses.Values
                .Where(item => !string.IsNullOrWhiteSpace(item.Code))
                .Select(item => item.Code!), StringComparer.OrdinalIgnoreCase);
            var inputs = command.Skip ? [new WarehouseInputDto("انبار اصلی", Code: NextGeneratedCode(codes))] : command.Warehouses;
            var general = command.Skip ? 0 : command.GeneralIndex;
            var purchase = command.Skip ? 0 : command.PurchaseIndex;
            if (inputs.IsDefaultOrEmpty || general < 0 || general >= inputs.Length || purchase < 0 || purchase >= inputs.Length)
                throw new InventoryDomainException("انبارها و هر دو پیش‌فرض را مشخص کنید.", "INV.INVALID_DEFAULTS");

            var added = new List<Guid>();
            foreach (var input in inputs)
            {
                var warehouse = NewWarehouse(state, input, codes);
                state = state with { Warehouses = state.Warehouses.Add(warehouse.Id, warehouse) };
                added.Add(warehouse.Id);
                codes.Add(warehouse.Code!);
            }
            var defaults = new WarehouseDefaultsDto(added[general], added[purchase]);
            state = Configure(state, defaults);
            return (state with { SetupOperations = state.SetupOperations.Add(command.OperationId, defaults) }, defaults);
        }), token);

    public Task<InventoryResult<WarehouseDto>> SaveAsync(SaveWarehouseCommand command, CancellationToken token) =>
        repository.WriteAsync(state => Write(state, () =>
        {
            var warehouse = command.Id is { } id
                ? UpdateWarehouse(state, id, command.Warehouse)
                : NewWarehouse(state, command.Warehouse, new(state.Warehouses.Values
                    .Where(item => !string.IsNullOrWhiteSpace(item.Code))
                    .Select(item => item.Code!), StringComparer.OrdinalIgnoreCase), generateCode: true);
            if (command.IsActive is { } active && warehouse.IsActive != active)
            {
                if (!active)
                {
                    if (state.Defaults.GeneralId == warehouse.Id || state.Defaults.PurchaseId == warehouse.Id)
                        throw new InventoryDomainException("انبار پیش‌فرض قابل غیرفعال‌سازی نیست.", "INV.WAREHOUSE_DEFAULT");
                    if (state.Counts.Values.Any(count => count.WarehouseId == warehouse.Id && count.PostedAt is null))
                        throw new InventoryDomainException("انبار دارای شمارش باز است.", "INV.WAREHOUSE_OPEN_COUNT");
                    if (state.Warehouses.ContainsKey(warehouse.Id) && new InventoryLedger(state).HasPositiveBalance(warehouse.Id))
                        throw new InventoryDomainException("انبار دارای موجودی است.", "INV.WAREHOUSE_HAS_STOCK");
                }
                var core = Warehouse.Create(warehouse.Name, warehouse.Code, warehouse.Description);
                if (active) core.Activate(); else core.Deactivate();
                warehouse = warehouse with { IsActive = core.IsActive };
            }
            return (state with { Warehouses = state.Warehouses.SetItem(warehouse.Id, warehouse) }, warehouse);
        }), token);

    public Task<InventoryResult<WarehouseDefaultsDto>> SetDefaultsAsync(SetWarehouseDefaultsCommand command, CancellationToken token) =>
        repository.WriteAsync(state => Write(state, () =>
        {
            var defaults = new WarehouseDefaultsDto(command.GeneralId, command.PurchaseId);
            return (Configure(state, defaults), defaults);
        }), token);

    private static WarehouseDto NewWarehouse(InventoryState state, WarehouseInputDto input, HashSet<string> existingCodes, bool generateCode = false)
    {
        var code = string.IsNullOrWhiteSpace(input.Code)
            ? generateCode ? NextGeneratedCode(existingCodes) : throw new InventoryDomainException("کد انبار الزامی است.", "INV.WAREHOUSE_CODE_REQUIRED")
            : input.Code.Trim();
        if (!existingCodes.Add(code))
            throw new InventoryDomainException("کد انبار باید یکتا باشد.", "INV.WAREHOUSE_CODE_DUPLICATE");
        var warehouse = Warehouse.Create(input.Name, code, input.Description);
        return new(warehouse.Id, warehouse.Code!, warehouse.Name, warehouse.Description, false);
    }

    private static string NextGeneratedCode(HashSet<string> existingCodes)
    {
        var index = existingCodes.Count + 1;
        string code;
        do code = $"WH-{index++:0000}";
        while (existingCodes.Contains(code));
        return code;
    }

    private static WarehouseDto UpdateWarehouse(InventoryState state, Guid id, WarehouseInputDto input)
    {
        var current = RequireWarehouse(state, id);
        var code = current.Code;
        if (string.IsNullOrWhiteSpace(code))
            throw new InventoryDomainException("کد انبار الزامی است.", "INV.WAREHOUSE_CODE_REQUIRED");
        if (state.Warehouses.Values.Any(item => item.Id != id &&
            string.Equals(item.Code, code, StringComparison.OrdinalIgnoreCase)))
            throw new InventoryDomainException("کد انبار باید یکتا باشد.", "INV.WAREHOUSE_CODE_DUPLICATE");
        var updated = Warehouse.Create(input.Name, code, input.Description);
        return current with { Name = updated.Name, Description = updated.Description };
    }

    internal static WarehouseDto RequireWarehouse(InventoryState state, Guid id) => state.Warehouses.TryGetValue(id, out var item)
        ? item : throw new InventoryDomainException("انبار پیدا نشد.", "INV.WAREHOUSE_NOT_FOUND");

    internal static WarehouseDto RequireActiveWarehouse(InventoryState state, Guid id)
    {
        var warehouse = RequireWarehouse(state, id);
        return warehouse.IsActive ? warehouse : throw new InventoryDomainException("انبار غیرفعال است.", "INV.WAREHOUSE_INACTIVE");
    }

    private static InventoryState Configure(InventoryState state, WarehouseDefaultsDto defaults)
    {
        RequireActiveWarehouse(state, defaults.GeneralId!.Value);
        RequireActiveWarehouse(state, defaults.PurchaseId!.Value);
        return state with
        {
            Defaults = defaults,
            Warehouses = state.Warehouses.ToImmutableDictionary(pair => pair.Key,
                pair => pair.Value with { IsDefault = pair.Key == defaults.GeneralId })
        };
    }

    internal static (InventoryState State, InventoryResult<T> Result) Write<T>(
        InventoryState state, Func<(InventoryState State, T Result)> operation)
    {
        try
        {
            var result = operation();
            return (result.State, new(result.Result));
        }
        catch (InventoryDomainException exception)
        {
            return (state, new(default, new(exception.Code, exception.Message)));
        }
    }
}
