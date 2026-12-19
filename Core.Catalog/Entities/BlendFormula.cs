using Core.Catalog.Exceptions;
using Core.Catalog.ValueObjects;
using Core.SharedKernel;

namespace Core.Catalog.Entities;

public sealed record BlendIngredient
{
    public BlendIngredient(Guid catalogItemId, CatalogQuantity quantity)
    {
        if (catalogItemId == Guid.Empty)
            throw new CatalogDomainException("شناسهٔ قلم مصرفی لازم است.", "CATALOG_BLEND_ITEM_REQUIRED");
        ArgumentNullException.ThrowIfNull(quantity);
        if (quantity.Amount <= 0)
            throw new CatalogDomainException("مقدار جزء فرمول باید بیشتر از صفر باشد.", "CATALOG_BLEND_QUANTITY_REQUIRED");
        CatalogItemId = catalogItemId;
        Quantity = quantity;
    }

    public Guid CatalogItemId { get; }
    public CatalogQuantity Quantity { get; }

    public static BlendIngredient FromItem(CatalogItem item, decimal amount) =>
        new(item.Id, new(amount, item.Unit));
}

public sealed class BlendFormula : AggregateRoot<Guid>
{
    private BlendFormula(string name, IEnumerable<BlendIngredient> ingredients) : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new CatalogDomainException("نام فرمول ترکیب لازم است.", "CATALOG_BLEND_NAME_REQUIRED");
        var components = ingredients.ToArray();
        if (components.Length == 0)
            throw new CatalogDomainException("فرمول ترکیب باید دست‌کم یک جزء داشته باشد.", "CATALOG_BLEND_EMPTY");

        Name = name.Trim();
        Ingredients = Array.AsReadOnly(components);
    }

    public string Name { get; }
    public IReadOnlyList<BlendIngredient> Ingredients { get; }

    public static BlendFormula Create(string name, IEnumerable<BlendIngredient> ingredients) =>
        new(name, ingredients);
}
