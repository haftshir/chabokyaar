using Core.Catalog.Exceptions;
using Core.SharedKernel;

namespace Core.Catalog.Entities;

public sealed class ProductProfile : AggregateRoot<Guid>
{
    private ProductProfile(string name, string brand, string model) : base(Guid.NewGuid())
    {
        Name = RequireText(name);
        Brand = RequireText(brand);
        Model = RequireText(model);
    }

    public string Name { get; }
    public string Brand { get; }
    public string Model { get; }

    public static ProductProfile Create(string name, string brand, string model) => new(name, brand, model);

    public bool Matches(string name, string brand, string model) =>
        Equal(Name, name) && Equal(Brand, brand) && Equal(Model, model);

    private static bool Equal(string left, string right) =>
        string.Equals(left, right?.Trim(), StringComparison.OrdinalIgnoreCase);

    private static string RequireText(string value) => !string.IsNullOrWhiteSpace(value)
        ? value.Trim()
        : throw new CatalogDomainException("نام، برند و مدل محصول لازم است.", "CATALOG_PRODUCT_PROFILE_REQUIRED");
}
