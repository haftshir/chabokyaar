using Core.Inventory.Enums;
using Core.Inventory.ValueObjects;

namespace Core.Inventory.Entities;

public sealed class StockMovement
{
    public Guid Id { get; } = Guid.NewGuid();
    public Guid ProductId { get; }
    public StockMovementKind Kind { get; }
    public StockLocation Source { get; }
    public StockLocation Destination { get; }
    public decimal Quantity { get; }
    public decimal? UnitCostTomans { get; }
    public DateTimeOffset PostedAt { get; }
    public Guid? ReversesMovementId { get; }
    public StockLossReason? LossReason { get; }
    public string? Description { get; }
    internal decimal? AddedUnitCostTomans { get; }

    internal StockMovement(Guid productId, StockMovementKind kind, StockLocation source, StockLocation destination,
        decimal quantity, decimal? unitCostTomans, DateTimeOffset postedAt, decimal? addedUnitCostTomans = null,
        Guid? reversesMovementId = null, StockLossReason? lossReason = null, string? description = null)
    {
        ProductId = productId;
        Kind = kind;
        Source = source;
        Destination = destination;
        Quantity = quantity;
        UnitCostTomans = unitCostTomans;
        PostedAt = postedAt.ToUniversalTime();
        AddedUnitCostTomans = addedUnitCostTomans;
        ReversesMovementId = reversesMovementId;
        LossReason = lossReason;
        Description = description;
    }
}
