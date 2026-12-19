using Core.Catalog.Exceptions;

namespace Core.Catalog.Entities;

public sealed record CatalogCategory
{
    public CatalogCategory(Guid id, string title, Guid? parentId = null)
    {
        if (id == Guid.Empty)
            throw new CatalogDomainException("شناسهٔ دسته لازم است.", "CATALOG_CATEGORY_ID_REQUIRED");
        if (string.IsNullOrWhiteSpace(title))
            throw new CatalogDomainException("عنوان دسته لازم است.", "CATALOG_CATEGORY_TITLE_REQUIRED");
        Id = id;
        Title = title.Trim();
        ParentId = parentId;
    }

    public Guid Id { get; }
    public string Title { get; }
    public Guid? ParentId { get; }
}

public sealed class CatalogCategoryTree
{
    private readonly Dictionary<Guid, CatalogCategory> _categories = [];
    private readonly HashSet<Guid> _parents = [];

    public CatalogCategoryTree(IEnumerable<CatalogCategory> categories)
    {
        foreach (var category in categories)
        {
            if (!_categories.TryAdd(category.Id, category))
                throw new CatalogDomainException("شناسهٔ دسته تکراری است.", "CATALOG_DUPLICATE_CATEGORY");
        }

        var checkedIds = new HashSet<Guid>();
        foreach (var category in _categories.Values)
        {
            if (category.ParentId is Guid parentId)
                _parents.Add(parentId);

            var current = category;
            var path = new HashSet<Guid>();
            while (!checkedIds.Contains(current.Id))
            {
                if (!path.Add(current.Id))
                    throw new CatalogDomainException("درخت دسته‌ها نباید چرخه داشته باشد.", "CATALOG_CATEGORY_CYCLE");
                if (current.ParentId is not Guid next)
                    break;
                if (!_categories.TryGetValue(next, out current))
                    throw new CatalogDomainException("دستهٔ والد وجود ندارد.", "CATALOG_CATEGORY_PARENT_NOT_FOUND");
            }
            checkedIds.UnionWith(path);
        }
    }

    public IReadOnlyCollection<CatalogCategory> Categories => _categories.Values;

    public CatalogCategory RequireLeaf(Guid id)
    {
        if (!_categories.TryGetValue(id, out var category))
            throw new CatalogDomainException("دستهٔ قلم یافت نشد.", "CATALOG_CATEGORY_NOT_FOUND");
        if (_parents.Contains(id))
            throw new CatalogDomainException("آخرین دستهٔ شاخه را انتخاب کنید.", "CATALOG_CATEGORY_NOT_LEAF");
        return category;
    }

    public static CatalogCategoryTree CreateDefault() => new(
    [
        Category(1, "ادکلن"),
        Category(2, "عطر گرمی"),
        Category(3, "فیکساتور"),
        Category(4, "شیشه"),
        Category(5, "آرایشی‌بهداشتی"),
        Category(6, "اسپری", 5),
        Category(7, "بادی اسپلش", 5),
        Category(8, "مام", 5),
        Category(9, "دئودورانت", 5),
        Category(10, "دئودورانت رول", 9),
        Category(11, "دئودورانت صابونی", 9)
    ]);

    private static CatalogCategory Category(int id, string title, int? parentId = null) =>
        new(DefaultId(id), title, parentId is int parent ? DefaultId(parent) : null);

    private static Guid DefaultId(int id) => new(id, 0, 0, 0xCA, 0x7A, 0x10, 0xC0, 0, 0, 0, 1);
}
