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
            var inputs = command.Skip ? [new WarehouseInputDto("انبار اصلی")] : command.Warehouses;
            var general = command.Skip ? 0 : command.GeneralIndex;
            var purchase = command.Skip ? 0 : command.PurchaseIndex;
            if (inputs.IsDefaultOrEmpty || general < 0 || general >= inputs.Length || purchase < 0 || purchase >= inputs.Length)
                throw new InventoryDomainException("انبارها و هر دو پیش‌فرض را مشخص کنید.", "INV.INVALID_DEFAULTS");

            var added = new List<Guid>();
            foreach (var input in inputs)
            {
                var warehouse = NewWarehouse(state, input);
                state = state with { Warehouses = state.Warehouses.Add(warehouse.Id, warehouse) };
                added.Add(warehouse.Id);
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
                : NewWarehouse(state, command.Warehouse);
            return (state with { Warehouses = state.Warehouses.SetItem(warehouse.Id, warehouse) }, warehouse);
        }), token);

    public Task<InventoryResult<WarehouseDefaultsDto>> SetDefaultsAsync(SetWarehouseDefaultsCommand command, CancellationToken token) =>
        repository.WriteAsync(state => Write(state, () =>
        {
            var defaults = new WarehouseDefaultsDto(command.GeneralId, command.PurchaseId);
            return (Configure(state, defaults), defaults);
        }), token);

    private static WarehouseDto NewWarehouse(InventoryState state, WarehouseInputDto input)
    {
        var warehouse = Warehouse.Create(input.Name, $"WH-{state.Warehouses.Count + 1:0000}", input.Description);
        return new(warehouse.Id, warehouse.Code!, warehouse.Name, warehouse.Description, false);
    }

    private static WarehouseDto UpdateWarehouse(InventoryState state, Guid id, WarehouseInputDto input)
    {
        var current = RequireWarehouse(state, id);
        var updated = Warehouse.Create(input.Name, current.Code, input.Description);
        return current with { Name = updated.Name, Description = updated.Description };
    }

    internal static WarehouseDto RequireWarehouse(InventoryState state, Guid id) => state.Warehouses.TryGetValue(id, out var item)
        ? item : throw new InventoryDomainException("انبار پیدا نشد.", "INV.WAREHOUSE_NOT_FOUND");

    private static InventoryState Configure(InventoryState state, WarehouseDefaultsDto defaults)
    {
        RequireWarehouse(state, defaults.GeneralId!.Value);
        RequireWarehouse(state, defaults.PurchaseId!.Value);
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
