using System.Globalization;
using Core.Catalog.Exceptions;
using Core.Catalog.ValueObjects;
using Core.SharedKernel;

namespace Core.Catalog.Entities;

public sealed record ReplacementPriceChange(Money PreviousPrice, Money NewPrice, DateTimeOffset ChangedAt);

public sealed class CatalogItem : AggregateRoot<Guid>
{
    private List<ReplacementPriceChange> _priceHistory = [];

    internal CatalogItem(string title, CatalogCategory category, CatalogItemSpecification specification,
        string code, string? barcode, Money replacementPrice) : base(Guid.NewGuid())
    {
        Title = NormalizeTitle(title);
        ValidatePrice(replacementPrice);
        CategoryId = category.Id;
        Specification = specification ?? throw new ArgumentNullException(nameof(specification));
        ReplacementPrice = replacementPrice;
        Code = code;
        Barcode = barcode;
        IsActive = true;
    }

    public string Title { get; private set; }
    public Guid CategoryId { get; private set; }
    public CatalogItemSpecification Specification { get; private set; }
    public CatalogUnit Unit => Specification.Unit;
    public string Code { get; private set; }
    public string? Barcode { get; private set; }
    public bool IsActive { get; private set; }
    public Money ReplacementPrice { get; private set; }
    public IReadOnlyList<ReplacementPriceChange> ReplacementPriceHistory => _priceHistory.AsReadOnly();

    public void Rename(string title) => Title = NormalizeTitle(title);

    public void MoveTo(Guid categoryId, CatalogCategoryTree categories) =>
        CategoryId = categories.RequireLeaf(categoryId).Id;

    public void ChangeUnit(CatalogUnit unit, bool hasStockMovements)
    {
        if (unit == Unit)
            return;
        if (hasStockMovements)
            throw new CatalogDomainException("نوع واحد پس از اولین گردش انبار تغییر نمی‌کند.", "CATALOG_UNIT_LOCKED");
        Specification = Specification.WithUnit(unit);
    }

    public void ChangeReplacementPrice(Money newPrice, DateTimeOffset changedAt)
    {
        ValidatePrice(newPrice);
        if (newPrice == ReplacementPrice)
            return;
        _priceHistory.Add(new(ReplacementPrice, newPrice, changedAt.ToUniversalTime()));
        ReplacementPrice = newPrice;
    }

    public CatalogItem WithReplacementPrice(Money newPrice, DateTimeOffset changedAt)
    {
        var copy = (CatalogItem)MemberwiseClone();
        copy._priceHistory = new List<ReplacementPriceChange>(_priceHistory);
        copy.ChangeReplacementPrice(newPrice, changedAt);
        return copy;
    }

    public void Archive() => IsActive = false;

    public void EnsureCanSell()
    {
        if (!IsActive)
            throw new CatalogDomainException("قلم بایگانی‌شده قابل فروش نیست.", "CATALOG_ITEM_ARCHIVED");
    }

    public void EnsureCanDelete(bool hasOperationalHistory)
    {
        if (hasOperationalHistory)
            throw new CatalogDomainException("قلم دارای سابقهٔ عملیاتی را نمی‌توان حذف کرد.", "CATALOG_ITEM_IN_USE");
    }

    internal void ActivateWithCode(string code)
    {
        Code = code;
        IsActive = true;
    }

    internal void SetBarcode(string? barcode) => Barcode = barcode;

    private static string NormalizeTitle(string title)
    {
        var normalized = title?.Trim();
        if (string.IsNullOrEmpty(normalized) || new StringInfo(normalized).LengthInTextElements < 2)
            throw new CatalogDomainException("عنوان قلم باید حداقل دو نویسه داشته باشد.", "CATALOG_INVALID_ITEM_TITLE");
        return normalized;
    }

    private static void ValidatePrice(Money price)
    {
        if (price.Rials < 0)
            throw new CatalogDomainException("قیمت جایگزینی نمی‌تواند منفی باشد.", "CATALOG_NEGATIVE_REPLACEMENT_PRICE");
    }
}
