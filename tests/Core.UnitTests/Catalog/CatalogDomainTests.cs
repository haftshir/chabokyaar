using Core.Catalog.Entities;
using Core.Catalog.Exceptions;
using Core.Catalog.Services;
using Core.Catalog.ValueObjects;
using Core.SharedKernel;

namespace Core.UnitTests.Catalog;

public sealed class CatalogDomainTests
{
    private readonly CatalogCategoryTree _categories = CatalogCategoryTree.CreateDefault();
    private readonly List<CatalogItem> _items = [];

    [Fact]
    public void ManualProfileCanBeSavedBeforeItQualifiesForAi()
    {
        var profile = FragranceProfile.CreateManual("Sauvage", "Dior");
        Assert.False(profile.AiUsability);
        Assert.Null(profile.Source);
        Assert.Equal("CATALOG_FRAGRANCE_BRAND_REQUIRED",
            Assert.Throws<CatalogDomainException>(() => FragranceProfile.CreateManual("Sauvage", " ")).Code);

        FragranceNote top = new("Bergamot", NoteTier.Top, 80m);
        FragranceNote middle = new("Lavender", NoteTier.Middle);
        FragranceNote baseNote = new("Cedar", NoteTier.Base);
        FragranceNote unspecified = new("Pepper", NoteTier.Unspecified);
        FragranceAccord accord = new("Woody");

        profile.SetScent([top, middle, unspecified], [accord]);
        Assert.True(profile.AiUsability);
        profile.SetScent([unspecified], []);
        Assert.False(profile.AiUsability);
        profile.SetScent([top, middle, baseNote], []);
        Assert.False(profile.AiUsability);
        profile.SetScent([top, middle, baseNote], [accord]);
        Assert.True(profile.AiUsability);
        profile.SetScent([top, baseNote], [accord]);
        Assert.False(profile.AiUsability);
    }

    [Fact]
    public void ImportedProfilePreservesReferenceDataAndOwnsItsCollections()
    {
        var source = new FragranceSource(31861, "Dior")
        {
            ProductSlug = "sauvage",
            BrandExternalId = 42,
            BrandSlug = "dior"
        };
        var details = new FragranceDetails
        {
            Year = 2015, Collection = "Sauvage", Description = "Reference description",
            PriceValue = 3.6m, Votes = new() { Day = 7, Night = 4 }
        };
        List<FragranceNote> notes = [new("Bergamot", NoteTier.Top, 80m, 17, "bergamot"),
            new("Lavender", NoteTier.Middle), new("Cedar", NoteTier.Base)];
        var accord = new FragranceAccord("Woody", 60m, 31, "woody");
        var similar = new SimilarFragrance(55, 0.95m, 1, "reminds_me_of");

        var profile = FragranceProfile.Import("Sauvage", "Dior", source, details, notes, [accord], [similar]);
        notes.Clear();

        Assert.Equal(source, profile.Source);
        Assert.Equal(details, profile.Details);
        Assert.Equal(similar, Assert.Single(profile.Similar));
        Assert.Equal(accord, Assert.Single(profile.Accords));
        Assert.Equal(80m, profile.Notes[0].Weight);
        Assert.True(profile.AiUsability);
    }

    [Fact]
    public void SkusShareAProfileButKeepIndependentSpecificationsAndPrices()
    {
        var profile = FragranceProfile.CreateManual("Sauvage", "Dior");
        var original = Add("Sauvage 30", CatalogItemSpecification.Perfume(profile.Id, PerfumeEdition.Original, 30),
            category: "ادکلن", price: 100);
        var company = Add("Sauvage 20", CatalogItemSpecification.Perfume(profile.Id, PerfumeEdition.Company, 20),
            category: "ادکلن", price: 80);
        var essence = Add("Sauvage A", CatalogItemSpecification.Essence(profile.Id, "A"), category: "عطر گرمی", price: 15);

        Assert.Equal(3, _items.Select(item => item.Id).Distinct().Count());
        Assert.All(_items, item => Assert.Equal(profile.Id, item.Specification.FragranceProfileId));
        Assert.Equal(PerfumeEdition.Company, company.Specification.Edition);
        Assert.Equal(30, original.Specification.BottleVolumeMl);
        Assert.Equal(CatalogUnit.Counted, original.Unit);
        Assert.Equal(CatalogUnit.Milliliter, essence.Unit);
        Assert.Equal("A", essence.Specification.EssenceQuality);
        Assert.Equal(15m, essence.ReplacementPrice.Rials);
        Assert.Equal("CATALOG_ESSENCE_QUALITY_REQUIRED", Assert.Throws<CatalogDomainException>(
            () => CatalogItemSpecification.Essence(profile.Id, " ")).Code);
    }

    [Fact]
    public void CreationAndRecategorizationRequireAnExistingLeaf()
    {
        var cosmetics = Category("آرایشی‌بهداشتی");
        var spray = Add("Spray");
        var originalCategory = spray.CategoryId;
        Assert.NotEqual(cosmetics, originalCategory);
        Assert.Equal("CATALOG_CATEGORY_NOT_LEAF", Assert.Throws<CatalogDomainException>(() =>
            Add("Other spray", category: "آرایشی‌بهداشتی")).Code);
        Assert.Equal("CATALOG_CATEGORY_NOT_LEAF", Assert.Throws<CatalogDomainException>(() =>
            spray.MoveTo(cosmetics, _categories)).Code);
        Assert.Equal("CATALOG_CATEGORY_NOT_FOUND", Assert.Throws<CatalogDomainException>(() =>
            spray.MoveTo(Guid.NewGuid(), _categories)).Code);
        Assert.Equal(originalCategory, spray.CategoryId);
        spray.MoveTo(Category("بادی اسپلش"), _categories);
        Assert.Equal(CatalogItemKind.Other, spray.Specification.Kind);
    }

    [Fact]
    public void CategoryTreeRejectsCyclesAndMissingParents()
    {
        var parent = Guid.NewGuid();
        var child = Guid.NewGuid();
        Assert.Equal("CATALOG_CATEGORY_CYCLE", Assert.Throws<CatalogDomainException>(() =>
            new CatalogCategoryTree([new(parent, "Parent", child), new(child, "Child", parent)])).Code);
        Assert.Equal("CATALOG_CATEGORY_PARENT_NOT_FOUND", Assert.Throws<CatalogDomainException>(() =>
            new CatalogCategoryTree([new(child, "Child", parent)])).Code);
    }

    [Fact]
    public void CodesGrowWithoutReassigningExistingItemsAndSearchIsExact()
    {
        var zero = Add("Zero");
        for (var index = 1; index <= 101; index++)
            Add($"Item {index}");

        Assert.Equal("0", zero.Code);
        Assert.Equal("9", _items[9].Code);
        Assert.Equal("10", _items[10].Code);
        Assert.Equal("100", _items[100].Code);
        Assert.Equal(_items[1].Id, Assert.Single(CatalogItemPolicy.FindByCode("1", _items)).Id);
        Assert.Empty(CatalogItemPolicy.FindByCode("01", _items));
    }

    [Fact]
    public void ArchivedCodeAndBarcodeCanBeReusedWithoutReusingIdentity()
    {
        var archived = Add("First", barcode: " 01234 ");
        Assert.Equal("CATALOG_BARCODE_IN_USE",
            Assert.Throws<CatalogDomainException>(() => Add("Duplicate", barcode: "01234")).Code);
        archived.Archive();
        var other = Add("Second", barcode: "01234");

        Assert.Equal(archived.Code, other.Code);
        Assert.NotEqual(archived.Id, other.Id);
        Assert.Equal(new[] { other, archived }, CatalogItemPolicy.FindByCode("0", _items));
        Assert.Equal(new[] { other, archived }, CatalogItemPolicy.FindByBarcode("01234", _items));
        Assert.Equal("CATALOG_ITEM_ARCHIVED", Assert.Throws<CatalogDomainException>(archived.EnsureCanSell).Code);
        other.EnsureCanSell();
        Assert.Equal("CATALOG_ITEM_IN_USE",
            Assert.Throws<CatalogDomainException>(() => archived.EnsureCanDelete(hasOperationalHistory: true)).Code);
        archived.EnsureCanDelete(hasOperationalHistory: false);
        Assert.Equal("CATALOG_BARCODE_IN_USE", Assert.Throws<CatalogDomainException>(() =>
            CatalogItemPolicy.Activate(archived, _items, assignNewCodeIfTaken: true)).Code);
        CatalogItemPolicy.ChangeBarcode(archived, null, _items);
        Assert.Equal("CATALOG_CODE_IN_USE",
            Assert.Throws<CatalogDomainException>(() => CatalogItemPolicy.Activate(archived, _items)).Code);
        Assert.False(archived.IsActive);
        CatalogItemPolicy.Activate(archived, _items, assignNewCodeIfTaken: true);
        Assert.True(archived.IsActive);
        Assert.Equal("1", archived.Code);
        Assert.Equal("0", other.Code);
    }

    [Fact]
    public void PriceChangesKeepAnIndependentHistoryAndRejectNegativeAmounts()
    {
        var item = Add(" Spray ", price: 0m);
        var at = new DateTimeOffset(2026, 12, 19, 18, 0, 0, TimeSpan.FromHours(3.5));
        item.ChangeReplacementPrice(Money.FromRials(120000m), at);
        item.ChangeReplacementPrice(Money.FromRials(135000m), at.AddHours(1));

        Assert.Equal("Spray", item.Title);
        Assert.Equal("CATALOG_INVALID_ITEM_TITLE", Assert.Throws<CatalogDomainException>(() => item.Rename("  A  ")).Code);
        Assert.Equal("CATALOG_NEGATIVE_REPLACEMENT_PRICE", Assert.Throws<CatalogDomainException>(() =>
            item.ChangeReplacementPrice(Money.FromRials(-1m), at.AddHours(2))).Code);
        Assert.Equal(135000m, item.ReplacementPrice.Rials);
        Assert.Equal(new ReplacementPriceChange(Money.Zero, Money.FromRials(120000), at.ToUniversalTime()), item.ReplacementPriceHistory[0]);
        Assert.Equal(TimeSpan.Zero, item.ReplacementPriceHistory[0].ChangedAt.Offset);
        Assert.Equal(new ReplacementPriceChange(Money.FromRials(120000), Money.FromRials(135000), at.AddHours(1).ToUniversalTime()),
            item.ReplacementPriceHistory[1]);
        Assert.Equal(2, item.ReplacementPriceHistory.Count);
    }

    [Fact]
    public void QuantityRoundsLiquidsButRejectsFractionalCountsAndProtectsUsedUnits()
    {
        Assert.Equal(1.235m, new CatalogQuantity(1.2346m, CatalogUnit.Milliliter).Amount);
        Assert.Equal(30m, new CatalogQuantity(30m, CatalogUnit.Counted).Amount);
        Assert.Equal("CATALOG_FRACTIONAL_COUNT", Assert.Throws<CatalogDomainException>(() =>
            new CatalogQuantity(1.5m, CatalogUnit.Counted)).Code);
        var item = Add("Liquid");
        item.ChangeUnit(CatalogUnit.Milliliter, hasStockMovements: false);
        Assert.Equal("CATALOG_UNIT_LOCKED", Assert.Throws<CatalogDomainException>(() =>
            item.ChangeUnit(CatalogUnit.Counted, hasStockMovements: true)).Code);
        Assert.Equal(CatalogUnit.Milliliter, item.Unit);
    }

    [Fact]
    public void FormulaSupportsCustomOrdersAndAnIndependentlyIdentifiedPremadeItem()
    {
        var profile = FragranceProfile.CreateManual("Sauvage", "Dior");
        var essence = Add("Essence A", CatalogItemSpecification.Essence(profile.Id, "A"), category: "عطر گرمی");
        var fixative = Add("Fixative", CatalogItemSpecification.Fixative("Fixative", "Brand", "Standard"), category: "فیکساتور");
        var bottle = Add("Bottle 30", CatalogItemSpecification.Bottle(30m), category: "شیشه");
        List<BlendIngredient> recipe = [BlendIngredient.FromItem(essence, 18), BlendIngredient.FromItem(fixative, 12),
            BlendIngredient.FromItem(bottle, 1)];
        var formula = BlendFormula.Create("Sauvage Blend", recipe);
        recipe.Clear();
        var premade = Add("Sauvage Blend 30", CatalogItemSpecification.PremadeBlend(formula.Id, CatalogUnit.Counted),
            category: "عطر گرمی", price: 2584000m);

        Assert.NotEqual(formula.Id, premade.Id);
        Assert.Equal(formula.Id, premade.Specification.BlendFormulaId);
        Assert.Equal(new[] { essence.Id, fixative.Id, bottle.Id }, formula.Ingredients.Select(line => line.CatalogItemId));
        Assert.Equal(18m, formula.Ingredients[0].Quantity.Amount);
        Assert.Equal(CatalogUnit.Milliliter, formula.Ingredients[0].Quantity.Unit);
        Assert.Equal(CatalogUnit.Counted, formula.Ingredients[2].Quantity.Unit);
        Assert.Equal("CATALOG_BLEND_EMPTY", Assert.Throws<CatalogDomainException>(() => BlendFormula.Create("Empty", [])).Code);
        Assert.Equal("CATALOG_BLEND_QUANTITY_REQUIRED", Assert.Throws<CatalogDomainException>(() =>
            BlendIngredient.FromItem(essence, 0)).Code);
    }

    [Fact]
    public void ProductVariantsHaveIndependentIdentityAndPricesAndRejectDuplicates()
    {
        var profile = ProductProfile.Create("Spray", "Brand", "Model");
        Assert.True(profile.Matches(" spray ", "BRAND", "model"));
        Assert.False(profile.Matches("Spray", "Brand", "Other"));
        var small = Add("Spray 150", CatalogItemSpecification.ProductVariant(profile.Id, 150, "Rose", "Can"), price: 100);
        var large = Add("Spray 200", CatalogItemSpecification.ProductVariant(profile.Id, 200, "Rose", "Can"), price: 200);
        var differentScent = Add("Spray 150 other", CatalogItemSpecification.ProductVariant(profile.Id, 150, "Lemon", "Can"));
        var differentPack = Add("Spray 150 bottle", CatalogItemSpecification.ProductVariant(profile.Id, 150, "Rose", "Bottle"));
        Assert.Equal(4, _items.Select(item => item.Id).Distinct().Count());
        Assert.All(_items, item => Assert.Equal(profile.Id, item.Specification.ProductProfileId));
        Assert.Equal(CatalogUnit.Counted, small.Unit);
        small.ChangeReplacementPrice(Money.FromRials(120), DateTimeOffset.UtcNow);
        Assert.Equal(200m, large.ReplacementPrice.Rials);
        var equivalent = CatalogItemSpecification.ProductVariant(profile.Id, 150, " rose ", "CAN");
        Assert.Equal(small.Id, CatalogItemPolicy.FindEquivalent(equivalent, _items)!.Id);
        Assert.Equal("CATALOG_DUPLICATE_ITEM", Assert.Throws<CatalogDomainException>(() => Add("Different title", equivalent)).Code);
        Assert.Throws<CatalogDomainException>(() => small.ChangeUnit(CatalogUnit.Milliliter, false));
        Assert.Throws<CatalogDomainException>(() => CatalogItemSpecification.ProductVariant(profile.Id, 0));
    }

    [Fact]
    public void FixativesAreDistinguishedByNameBrandAndType()
    {
        var first = Add("Fixative", CatalogItemSpecification.Fixative("Fix", "Brand", "A"), category: "فیکساتور");
        var second = Add("Fixative", CatalogItemSpecification.Fixative("Fix", "Brand", "B"), category: "فیکساتور");
        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(CatalogUnit.Milliliter, first.Unit);
        Assert.Equal(first.Id, CatalogItemPolicy.FindEquivalent(CatalogItemSpecification.Fixative("fix", "brand", "a"), _items)!.Id);
        Assert.Throws<CatalogDomainException>(() => CatalogItemSpecification.Fixative("Fix", "", "A"));
    }

    private Guid Category(string title) => _categories.Categories.Single(category => category.Title == title).Id;

    private CatalogItem Add(string title, CatalogItemSpecification? specification = null, string category = "اسپری",
        decimal price = 20m, string? barcode = null)
    {
        var item = CatalogItemPolicy.Create(title, Category(category), _categories,
            specification ?? CatalogItemSpecification.Other(CatalogUnit.Counted), Money.FromRials(price), _items, barcode);
        _items.Add(item);
        return item;
    }
}
