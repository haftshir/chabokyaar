namespace Core.Commerce.ValueObjects;

public readonly record struct InvoiceId(Guid Value)
{
    public static InvoiceId New() => new(Guid.NewGuid());
}

public readonly record struct CatalogItemId(Guid Value);

public readonly record struct PerfumeProfileId(Guid Value);

public readonly record struct InvoiceAdjustmentId(Guid Value);
