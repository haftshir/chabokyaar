using Core.Commerce.Exceptions;
using Core.Commerce.ValueObjects;
using Core.SharedKernel;

namespace Core.Commerce.Entities;

public sealed record InvoiceLine
{
    private InvoiceLine(
        Guid id,
        CatalogItemId catalogItemId,
        string itemTitle,
        string unitTitle,
        decimal quantity,
        Money unitPrice,
        Money total,
        Money? optionalReplacementPrice = null)
    {
        Id = id;
        CatalogItemId = catalogItemId;
        ItemTitleSnapshot = itemTitle;
        UnitTitleSnapshot = unitTitle;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Total = total;
        OptionalReplacementPrice = optionalReplacementPrice;
    }

    public Guid Id { get; }
    public CatalogItemId CatalogItemId { get; }
    public string ItemTitleSnapshot { get; }
    public string UnitTitleSnapshot { get; }
    public decimal Quantity { get; }
    public Money UnitPrice { get; }
    public Money Total { get; }
    public Money? OptionalReplacementPrice { get; }

    internal static InvoiceLine Create(
        CatalogItemId catalogItemId,
        string itemTitle,
        string unitTitle,
        decimal quantity,
        Money unitPrice,
        Money? optionalReplacementPrice = null)
    {
        if (catalogItemId.Value == Guid.Empty ||
            string.IsNullOrWhiteSpace(itemTitle) || string.IsNullOrWhiteSpace(unitTitle))
        {
            throw new CommerceDomainException("شناسه، عنوان کالا و واحد سنجش ردیف الزامی است.");
        }

        if (quantity <= 0m)
            throw new CommerceDomainException("مقدار ردیف فاکتور باید بیشتر از صفر باشد.");

        ValidatePrice(unitPrice);
        if (optionalReplacementPrice is { } replacement)
            ValidatePrice(replacement);

        return new InvoiceLine(
            Guid.NewGuid(),
            catalogItemId,
            itemTitle.Trim(),
            unitTitle.Trim(),
            quantity,
            unitPrice,
            unitPrice * quantity,
            optionalReplacementPrice);
    }

    internal InvoiceLine WithUnitPrice(Money unitPrice)
    {
        ValidatePrice(unitPrice);
        return WithAmounts(unitPrice, unitPrice * Quantity);
    }

    internal InvoiceLine WithTotal(Money total)
    {
        ValidatePrice(total);
        return WithAmounts(total / Quantity, total);
    }

    private InvoiceLine WithAmounts(Money unitPrice, Money total) =>
        new(Id, CatalogItemId, ItemTitleSnapshot, UnitTitleSnapshot, Quantity, unitPrice, total, OptionalReplacementPrice);

    private static void ValidatePrice(Money price)
    {
        if (price.Rials < 0m)
            throw new CommerceDomainException("قیمت ردیف فاکتور نمی‌تواند منفی باشد.");
    }
}
