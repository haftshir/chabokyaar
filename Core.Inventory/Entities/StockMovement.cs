using Core.Inventory.Enums;
using Core.Inventory.ValueObjects;
using Core.SharedKernel;

namespace Core.Inventory.Entities;

public sealed class StockMovement
{
    public Guid Id { get; } = Guid.NewGuid();
    public Guid ProductId { get; }
    public StockMovementKind Kind { get; }
    public StockLocation Source { get; }
    public StockLocation Destination { get; }
    public decimal Quantity { get; }
    public Money? UnitCost { get; }
    public decimal? UnitCostTomans => UnitCost?.Rials / 10m;
    public DateTimeOffset PostedAt { get; }
    public Guid? ReversesMovementId { get; }
    public StockLossReason? LossReason { get; }
    public string? Description { get; }
    internal Money? AddedUnitCost { get; }

    internal StockMovement(Guid productId, StockMovementKind kind, StockLocation source, StockLocation destination,
        decimal quantity, Money? unitCost, DateTimeOffset postedAt, Money? addedUnitCost = null,
        Guid? reversesMovementId = null, StockLossReason? lossReason = null, string? description = null)
    {
        ProductId = productId;
        Kind = kind;
        Source = source;
        Destination = destination;
        Quantity = quantity;
        UnitCost = unitCost;
        PostedAt = postedAt.ToUniversalTime();
        AddedUnitCost = addedUnitCost;
        ReversesMovementId = reversesMovementId;
        LossReason = lossReason;
        Description = description;
    }
}
