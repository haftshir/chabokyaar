using Core.Inventory.Enums;
using Core.Inventory.Exceptions;
using Core.Inventory.ValueObjects;
using Core.SharedKernel;

namespace Core.Inventory.Entities;

public sealed class ProductStockLedger
{
    private readonly List<StockMovement> _movements = [];
    private readonly Dictionary<Guid, StockMovement> _movementsById = [];
    private readonly Dictionary<Guid, decimal> _reversedQuantities = [];
    private StockState _state = new();

    public Guid ProductId { get; }
    public StockUnit Unit { get; }
    public IReadOnlyList<StockMovement> Movements { get; }
    public decimal TotalQuantity => _state.TotalQuantity;
    public Money? AverageUnitCost => _state.AverageUnitCost;
    public decimal? AverageUnitCostTomans => AverageUnitCost?.Rials / 10m;

    public ProductStockLedger(Guid productId, StockUnit unit)
    {
        if (productId == Guid.Empty)
            throw new InventoryDomainException("شناسهٔ کالا را وارد کنید.", "INVENTORY_PRODUCT_REQUIRED");
        if (!Enum.IsDefined(unit))
            throw new InventoryDomainException("نوع واحد کالا معتبر نیست.", "INVENTORY_INVALID_UNIT");

        ProductId = productId;
        Unit = unit;
        Movements = _movements.AsReadOnly();
    }

    public StockBalance GetBalance(Guid warehouseId) =>
        new(warehouseId, ProductId, Unit, _state.QuantityAt(warehouseId), AverageUnitCost);

    public StockMovement PostOpening(Warehouse warehouse, decimal quantity, decimal unitCostTomans, DateTimeOffset postedAt) =>
        PostOpening(warehouse, quantity, Money.FromRials(unitCostTomans * 10m), postedAt);

    public StockMovement PostOpening(Warehouse warehouse, decimal quantity, Money unitCost, DateTimeOffset postedAt) =>
        Post(StockMovementKind.Opening, new(StockLocationKind.Opening), InWarehouse(warehouse), quantity, postedAt, unitCost);

    public StockMovement PostPurchase(Warehouse warehouse, decimal quantity, decimal unitCostTomans, DateTimeOffset postedAt) =>
        PostPurchase(warehouse, quantity, Money.FromRials(unitCostTomans * 10m), postedAt);

    public StockMovement PostPurchase(Warehouse warehouse, decimal quantity, Money unitCost, DateTimeOffset postedAt) =>
        Post(StockMovementKind.Purchase, new(StockLocationKind.Supplier), InWarehouse(warehouse), quantity, postedAt, unitCost);

    public StockMovement PostSale(Warehouse warehouse, decimal quantity, DateTimeOffset postedAt) =>
        Post(StockMovementKind.Sale, InWarehouse(warehouse), new(StockLocationKind.Customer), quantity, postedAt);

    public StockMovement Transfer(Warehouse source, Warehouse destination, decimal quantity, DateTimeOffset postedAt)
    {
        if (source.Id == destination.Id)
            throw new InventoryDomainException("انبار مبدأ و مقصد انتقال باید متفاوت باشند.", "INVENTORY_SAME_WAREHOUSE");

        return Post(StockMovementKind.Transfer, InWarehouse(source), InWarehouse(destination), quantity, postedAt);
    }

    public StockMovement PostLoss(Warehouse warehouse, decimal quantity, StockLossReason reason, DateTimeOffset postedAt,
        string? description = null)
    {
        if (!Enum.IsDefined(reason))
            throw new InventoryDomainException("علت کاهش موجودی معتبر نیست.", "INVENTORY_INVALID_LOSS_REASON");
        if (reason == StockLossReason.Other && string.IsNullOrWhiteSpace(description))
            throw new InventoryDomainException("برای علت «سایر»، توضیح وارد کنید.", "INVENTORY_LOSS_DESCRIPTION_REQUIRED");

        return Post(StockMovementKind.Loss, InWarehouse(warehouse), new(StockLocationKind.Loss), quantity, postedAt,
            lossReason: reason, description: string.IsNullOrWhiteSpace(description) ? null : description.Trim());
    }

    public StockMovement? RecordCount(Warehouse warehouse, decimal countedQuantity, DateTimeOffset postedAt,
        decimal? surplusUnitCostTomans = null) =>
        RecordCountCore(warehouse, countedQuantity, postedAt,
            surplusUnitCostTomans is { } cost ? Money.FromRials(cost * 10m) : null);

    public StockMovement? RecordCount(Warehouse warehouse, decimal countedQuantity, DateTimeOffset postedAt,
        Money surplusUnitCost) =>
        RecordCountCore(warehouse, countedQuantity, postedAt, surplusUnitCost);

    private StockMovement? RecordCountCore(Warehouse warehouse, decimal countedQuantity, DateTimeOffset postedAt,
        Money? surplusUnitCost)
    {
        ValidateQuantity(countedQuantity, allowZero: true);
        var location = InWarehouse(warehouse);
        var difference = countedQuantity - _state.QuantityAt(warehouse.Id);

        if (difference > 0)
        {
            if (surplusUnitCost is null && AverageUnitCost is null)
                throw new InventoryDomainException("بهای واحد مقدار اضافه را وارد کنید.", "INVENTORY_SURPLUS_COST_REQUIRED");

            return Post(StockMovementKind.CountSurplus, new(StockLocationKind.StockCount), location,
                difference, postedAt, surplusUnitCost);
        }

        return difference < 0
            ? Post(StockMovementKind.CountShortage, location, new(StockLocationKind.StockCount), -difference, postedAt)
            : null;
    }

    public StockReversalStatus GetReversalStatus(Guid movementId)
    {
        var movement = FindMovement(movementId);
        var reversedQuantity = _reversedQuantities.GetValueOrDefault(movementId);
        return reversedQuantity == 0 ? StockReversalStatus.None
            : reversedQuantity == movement.Quantity ? StockReversalStatus.Full
            : StockReversalStatus.Partial;
    }

    public StockMovement Reverse(Guid movementId, decimal quantity, DateTimeOffset postedAt)
    {
        var original = FindMovement(movementId);
        ValidateQuantity(quantity);

        if (original.ReversesMovementId.HasValue)
            throw new InventoryDomainException("برای ثبت برگشت به حرکت اصلی ارجاع دهید.", "INVENTORY_ORIGINAL_MOVEMENT_REQUIRED");

        var alreadyReversed = _reversedQuantities.GetValueOrDefault(movementId);
        if (quantity > original.Quantity - alreadyReversed)
            throw new InventoryDomainException("مقدار برگشت از مقدار باقی‌ماندهٔ حرکت اصلی بیشتر است.", "INVENTORY_EXCESS_REVERSAL");

        var kind = original.Kind switch
        {
            StockMovementKind.Purchase => StockMovementKind.SupplierReturn,
            StockMovementKind.Sale => StockMovementKind.CustomerReturn,
            _ => StockMovementKind.Correction
        };
        var reversal = new StockMovement(ProductId, kind, original.Destination, original.Source,
            quantity, original.UnitCost, postedAt, reversesMovementId: original.Id);

        var next = _state.Copy();
        next.Apply(reversal, quantity);
        if (RemovesReceipt(original))
            next = ReplayRemovingReceipt(original.Id, alreadyReversed + quantity);

        _reversedQuantities[movementId] = alreadyReversed + quantity;
        return Append(reversal, next);
    }

    private StockMovement Post(StockMovementKind kind, StockLocation source, StockLocation destination,
        decimal quantity, DateTimeOffset postedAt, Money? addedUnitCost = null,
        StockLossReason? lossReason = null, string? description = null)
    {
        ValidateQuantity(quantity);
        if (addedUnitCost is { Rials: < 0 })
            throw new InventoryDomainException("بهای واحد نمی‌تواند منفی باشد.", "INVENTORY_NEGATIVE_UNIT_COST");

        var movement = new StockMovement(ProductId, kind, source, destination, quantity,
            addedUnitCost ?? AverageUnitCost, postedAt, addedUnitCost,
            lossReason: lossReason, description: description);

        var next = _state.Copy();
        next.Apply(movement, quantity);
        return Append(movement, next);
    }

    private StockMovement Append(StockMovement movement, StockState state)
    {
        _movementsById.Add(movement.Id, movement);
        _movements.Add(movement);
        _state = state;
        return movement;
    }

    private StockState ReplayRemovingReceipt(Guid receiptId, decimal reversedQuantity)
    {
        var replay = new StockState();
        foreach (var movement in _movements)
        {
            if (movement.ReversesMovementId is { } originalId && RemovesReceipt(_movementsById[originalId]))
                continue;

            var quantity = movement.Quantity;
            if (RemovesReceipt(movement))
                quantity -= movement.Id == receiptId ? reversedQuantity : _reversedQuantities.GetValueOrDefault(movement.Id);

            if (quantity == 0)
                continue;

            try
            {
                replay.Apply(movement, quantity);
            }
            catch (InventoryDomainException exception) when (exception.Code == "INVENTORY_INSUFFICIENT_STOCK")
            {
                throw new InventoryDomainException(
                    $"این برگشت را نمی‌توان ثبت کرد؛ بازپخش حرکت {movement.Id} نامعتبر می‌شود. {exception.Message}",
                    "INVENTORY_INVALID_REVERSAL_HISTORY");
            }
        }

        return replay;
    }

    private static bool RemovesReceipt(StockMovement movement) => movement.Kind is StockMovementKind.Opening
        or StockMovementKind.Purchase or StockMovementKind.CountSurplus;

    private StockMovement FindMovement(Guid movementId) =>
        _movementsById.GetValueOrDefault(movementId)
        ?? throw new InventoryDomainException("حرکت اصلی در کاردکس این کالا پیدا نشد.", "INVENTORY_MOVEMENT_NOT_FOUND");

    private void ValidateQuantity(decimal quantity, bool allowZero = false)
    {
        if (quantity < 0 || (!allowZero && quantity == 0))
            throw new InventoryDomainException(allowZero ? "مقدار شمارش نمی‌تواند منفی باشد." : "مقدار حرکت باید مثبت باشد.",
                "INVENTORY_INVALID_QUANTITY");

        if (decimal.Round(quantity, Unit == StockUnit.Counted ? 0 : 3) != quantity)
            throw new InventoryDomainException(Unit == StockUnit.Counted
                ? "مقدار کالای تعدادی باید صحیح باشد."
                : "مقدار کالای وزنی حداکثر می‌تواند سه رقم اعشار داشته باشد.", "INVENTORY_QUANTITY_PRECISION");
    }

    private static StockLocation InWarehouse(Warehouse warehouse)
    {
        if (!warehouse.IsActive)
            throw new InventoryDomainException("انبار غیرفعال است.", "INVENTORY_INACTIVE_WAREHOUSE");

        return new(StockLocationKind.Warehouse, warehouse.Id);
    }

    private sealed class StockState
    {
        private readonly Dictionary<Guid, decimal> _quantities;
        public decimal TotalQuantity { get; private set; }
        public Money? AverageUnitCost { get; private set; }

        public StockState() => _quantities = [];

        private StockState(StockState source)
        {
            _quantities = new(source._quantities);
            TotalQuantity = source.TotalQuantity;
            AverageUnitCost = source.AverageUnitCost;
        }

        public StockState Copy() => new(this);

        public decimal QuantityAt(Guid warehouseId) => _quantities.GetValueOrDefault(warehouseId);

        public void Apply(StockMovement movement, decimal quantity)
        {
            var source = movement.Source.WarehouseId;
            var destination = movement.Destination.WarehouseId;

            if (source is { } warehouseId && QuantityAt(warehouseId) < quantity)
                throw new InventoryDomainException("موجودی انبار مبدأ برای ثبت این حرکت کافی نیست.", "INVENTORY_INSUFFICIENT_STOCK");

            if (movement.AddedUnitCost is { } addedCost)
                AverageUnitCost = TotalQuantity == 0 ? addedCost
                    : (TotalQuantity * AverageUnitCost!.Value + quantity * addedCost) / (TotalQuantity + quantity);
            else if (movement.Kind == StockMovementKind.CountSurplus)
                AverageUnitCost ??= movement.UnitCost;

            if (source.HasValue)
                _quantities[source.Value] = QuantityAt(source.Value) - quantity;
            if (destination.HasValue)
                _quantities[destination.Value] = QuantityAt(destination.Value) + quantity;

            if (source.HasValue != destination.HasValue)
                TotalQuantity += destination.HasValue ? quantity : -quantity;
        }
    }
}
