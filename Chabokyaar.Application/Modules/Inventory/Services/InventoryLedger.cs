using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Core.Inventory.Entities;
using Core.Inventory.Enums;
using Core.Inventory.Exceptions;

namespace Chabokyaar.Application.Modules.Inventory.Services;

internal sealed class InventoryLedger
{
    private readonly Dictionary<Guid, Warehouse> _warehouses;
    private readonly Dictionary<Guid, Guid> _warehouseIds;
    private readonly Dictionary<Guid, ProductStockLedger> _ledgers = new();
    private readonly Dictionary<Guid, StockMovement> _movements = new();
    private bool _replaying = true;

    public InventoryLedger(InventoryState state)
    {
        _warehouses = state.Warehouses.ToDictionary(pair => pair.Key,
            pair => Warehouse.Create(pair.Value.Name, pair.Value.Code, pair.Value.Description, pair.Value.IsDefault));
        _warehouseIds = _warehouses.ToDictionary(pair => pair.Value.Id, pair => pair.Key);
        foreach (var posting in state.Postings)
            Apply(posting);
        foreach (var pair in state.Warehouses)
            if (!pair.Value.IsActive)
                _warehouses[pair.Key].Deactivate();
        _replaying = false;
    }

    public bool HasPositiveBalance(Guid warehouseId) =>
        _ledgers.Values.Any(ledger => Quantity(ledger, warehouseId) > 0);

    public ProductStockLedger GetLedger(Guid productId, StockUnit unit)
    {
        if (!_ledgers.TryGetValue(productId, out var ledger))
            _ledgers.Add(productId, ledger = new(productId, unit));
        if (ledger.Unit != unit)
            throw new InventoryDomainException("واحد شمارش کالا با سابقهٔ انبار سازگار نیست.", "INV.UNIT_CHANGED");
        return ledger;
    }

    public decimal Quantity(ProductStockLedger ledger, Guid? warehouseId) =>
        warehouseId is { } id ? ledger.GetBalance(WarehouseAt(id).Id).Quantity : ledger.TotalQuantity;

    public bool Apply(InventoryPosting posting)
    {
        var line = posting.Line;
        if (!_replaying)
        {
            if (posting.Operation == StockOperation.Reverse)
            {
                var original = Original(line);
                foreach (var id in new[] { original.Source.WarehouseId, original.Destination.WarehouseId })
                    if (id is { } key)
                        RequireActive(_warehouses[_warehouseIds[key]]);
            }
            else
            {
                RequireActive(WarehouseAt(line.WarehouseId));
                if (posting.Operation == StockOperation.Transfer)
                    RequireActive(WarehouseAt(line.DestinationId));
            }
        }
        var ledger = GetLedger(line.ProductId, posting.Unit);
        var at = posting.PostedAt;
        var movement = posting.IsCount
            ? ledger.RecordCount(WarehouseAt(line.WarehouseId), line.Quantity, at, line.UnitCostTomans)
            : posting.Operation switch
            {
                StockOperation.Opening => ledger.PostOpening(WarehouseAt(line.WarehouseId), line.Quantity, RequiredCost(line), at),
                StockOperation.Purchase => ledger.PostPurchase(WarehouseAt(line.WarehouseId), line.Quantity, RequiredCost(line), at),
                StockOperation.Sale => ledger.PostSale(WarehouseAt(line.WarehouseId), line.Quantity, at),
                StockOperation.Transfer => ledger.Transfer(WarehouseAt(line.WarehouseId), WarehouseAt(line.DestinationId), line.Quantity, at),
                StockOperation.Loss => ledger.PostLoss(WarehouseAt(line.WarehouseId), line.Quantity,
                    line.LossReason ?? throw new InventoryDomainException("علت کاهش را مشخص کنید.", "INV.REASON_REQUIRED"), at, line.Description),
                StockOperation.Reverse => ledger.Reverse(Original(line).Id, line.Quantity, at),
                _ => throw new InventoryDomainException("نوع عملیات معتبر نیست.", "INV.INVALID_OPERATION")
            };
        if (movement is null)
            return false;
        _movements.Add(posting.Id, movement);
        return true;
    }

    public MovementDto Describe(InventoryPosting posting)
    {
        var movement = _movements[posting.Id];
        return new(posting.Id, movement.ProductId, movement.Kind, ExternalId(movement.Source.WarehouseId),
            ExternalId(movement.Destination.WarehouseId), movement.Quantity, movement.UnitCostTomans, movement.PostedAt,
            posting.Line.OriginalMovementId, _ledgers[movement.ProductId].GetReversalStatus(movement.Id),
            movement.LossReason, movement.Description);
    }

    private Guid? ExternalId(Guid? id) => id is { } key ? _warehouseIds[key] : null;

    private static void RequireActive(Warehouse warehouse)
    {
        if (!warehouse.IsActive)
            throw new InventoryDomainException("انبار غیرفعال است.", "INV.WAREHOUSE_INACTIVE");
    }

    private Warehouse WarehouseAt(Guid? id) =>
        id is { } key && _warehouses.TryGetValue(key, out var warehouse) ? warehouse
            : throw new InventoryDomainException("انبار پیدا نشد.", "INV.WAREHOUSE_NOT_FOUND");

    private StockMovement Original(StockLineInputDto line) =>
        line.OriginalMovementId is { } key && _movements.TryGetValue(key, out var movement) &&
        movement.ProductId == line.ProductId ? movement
            : throw new InventoryDomainException("حرکت اصلی این کالا پیدا نشد.", "INV.MOVEMENT_NOT_FOUND");

    private static decimal RequiredCost(StockLineInputDto line) => line.UnitCostTomans ??
        throw new InventoryDomainException("بهای واحد را وارد کنید.", "INV.COST_REQUIRED");
}
