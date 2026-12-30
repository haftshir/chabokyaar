using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Core.Inventory.Enums;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Catalog.Services;
using Core.Catalog.Entities;
using Core.Catalog.Services;
using Core.Catalog.ValueObjects;
using Core.SharedKernel;

namespace Chabokyaar.Application.Modules.Inventory.Fakes;

public sealed record InMemoryInventoryOptions(bool RegisteredBusiness = false, bool CatalogAvailable = true, bool RichDemoData = false);

public sealed class InMemoryInventoryRepository : IInventoryRepository
{
    private readonly object _gate = new();
    private InventoryState _state;

    public InMemoryInventoryRepository(InMemoryInventoryOptions options)
    {
        _state = InventoryState.Empty;
        if (!options.RegisteredBusiness)
            return;

        string[] names = ["انبار اصلی", "ویترین", "انبار شیشه‌ها", "انبار بسته‌بندی", "انبار شعبه"];
        var warehouses = names.Select((name, index) =>
            new WarehouseDto(Guid.NewGuid(), $"WH-{index + 1:0000}", name, null, index == 0)).ToArray();
        var main = warehouses[0];
        var categories = CatalogWorkflows.Categories;
        CatalogState catalog;
        InventoryPosting[] postings;

        if (!options.RichDemoData)
        {
            var fragrance = FragranceProfile.CreateManual("بهارنارنج", "عطرسرا");
            var perfume = FragranceProfile.CreateManual("چوب صندل", "عطرسرا");
            var product = ProductProfile.Create("بادی اسپلش", "عطرسرا", "وانیل");
            catalog = CatalogState.Empty with { Fragrances = [fragrance, perfume], Products = [product] };
            (string Title, string Category, CatalogItemSpecification Specification, decimal Price)[] baseSamples =
            [
                ("اسانس بهارنارنج", "عطر گرمی", CatalogItemSpecification.Essence(fragrance.Id, "ممتاز"), 140000),
                ("ادکلن چوب صندل", "ادکلن", CatalogItemSpecification.Perfume(perfume.Id, PerfumeEdition.Original, 50), 2700000),
                ("شیشه ۳۰ میلی‌لیتری", "شیشه", CatalogItemSpecification.Bottle(30), 320000),
                ("بادی اسپلش وانیل", "بادی اسپلش", CatalogItemSpecification.ProductVariant(product.Id, 200, "وانیل"), 1500000),
                ("فیکساتور", "فیکساتور", CatalogItemSpecification.Fixative("فیکساتور", "عطرسرا", "معمولی"), 100000)
            ];
            foreach (var sample in baseSamples)
            {
                var category = categories.Categories.Single(item => item.Title == sample.Category);
                var item = CatalogItemPolicy.Create(sample.Title, category.Id, categories, sample.Specification, Money.FromRials(sample.Price), catalog.Items);
                catalog = catalog with { Items = catalog.Items.Add(item) };
            }
            postings = catalog.Items.Select((item, index) =>
                new InventoryPosting(Guid.NewGuid(), item.Unit == CatalogUnit.Counted ? StockUnit.Counted : StockUnit.Weighed, StockOperation.Opening,
                    new(item.Id, (index + 1) * 10, main.Id, UnitCostTomans: 10000 + index * 1000),
                    new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))).ToArray();
        }
        else
        {
            var fAventus = FragranceProfile.CreateManual("کرید اونتوس", "Creed");
        var fSauvage = FragranceProfile.CreateManual("دیور ساواج", "Dior");
        var fBleu = FragranceProfile.CreateManual("بلو د شنل", "Chanel");
        var fOudWood = FragranceProfile.CreateManual("تام فورد عود وود", "Tom Ford");
        var fBaccarat = FragranceProfile.CreateManual("باکارات رژ ۵۴۰", "Maison Francis Kurkdjian");
        var fYara = FragranceProfile.CreateManual("یارا لطافه", "Lattafa");

        var pBodySplash = ProductProfile.Create("بادی اسپلش", "ویکتوریا سکرت", "وانیل");
        var pMamNivea = ProductProfile.Create("مام رول", "Nivea", "Black & White");
        var pSprayRexona = ProductProfile.Create("اسپری بدن", "Rexona", "MotionSense");
        var pMamDove = ProductProfile.Create("مام رول", "Dove", "Original");
        var pSprayAxe = ProductProfile.Create("اسپری بدن", "Axe", "Black");
        var pGiftBox = ProductProfile.Create("ملزومات", "چابک", "جعبه کادویی");

        catalog = CatalogState.Empty with
        {
            Fragrances = [fAventus, fSauvage, fBleu, fOudWood, fBaccarat, fYara],
            Products = [pBodySplash, pMamNivea, pSprayRexona, pMamDove, pSprayAxe, pGiftBox]
        };

        (string Title, string Category, CatalogItemSpecification Specification, decimal Price, decimal Qty)[] samples =
        [
            // اسانس‌های عطر گرمی (چند کیفیته با موجودی واقعی)
            ("اسانس کرید اونتوس", "عطر گرمی", CatalogItemSpecification.Essence(fAventus.Id, "A++"), 240000, 850),
            ("اسانس کرید اونتوس", "عطر گرمی", CatalogItemSpecification.Essence(fAventus.Id, "A+"), 175000, 1200),
            ("اسانس دیور ساواج", "عطر گرمی", CatalogItemSpecification.Essence(fSauvage.Id, "A++"), 210000, 920),
            ("اسانس دیور ساواج", "عطر گرمی", CatalogItemSpecification.Essence(fSauvage.Id, "A+"), 155000, 640),
            ("اسانس بلو د شنل", "عطر گرمی", CatalogItemSpecification.Essence(fBleu.Id, "A++"), 220000, 740),
            ("اسانس بلو د شنل", "عطر گرمی", CatalogItemSpecification.Essence(fBleu.Id, "A"), 130000, 1100),
            ("اسانس تام فورد عود وود", "عطر گرمی", CatalogItemSpecification.Essence(fOudWood.Id, "A++"), 280000, 480),
            ("اسانس باکارات رژ ۵۴۰", "عطر گرمی", CatalogItemSpecification.Essence(fBaccarat.Id, "A++"), 260000, 690),
            ("اسانس باکارات رژ ۵۴۰", "عطر گرمی", CatalogItemSpecification.Essence(fBaccarat.Id, "A+"), 185000, 950),
            ("اسانس یارا لطافه", "عطر گرمی", CatalogItemSpecification.Essence(fYara.Id, "A+"), 145000, 1300),

            // ادکلن و پرفیوم پلمپ
            ("ادکلن کرید اونتوس ۱۰۰ میل", "ادکلن", CatalogItemSpecification.Perfume(fAventus.Id, PerfumeEdition.Original, 100), 14500000, 8),
            ("ادکلن دیور ساواج ۱۰۰ میل", "ادکلن", CatalogItemSpecification.Perfume(fSauvage.Id, PerfumeEdition.Original, 100), 7800000, 14),
            ("ادکلن بلو د شنل ۱۰۰ میل", "ادکلن", CatalogItemSpecification.Perfume(fBleu.Id, PerfumeEdition.Original, 100), 8900000, 11),
            ("ادکلن تام فورد عود وود ۱۰۰ میل", "ادکلن", CatalogItemSpecification.Perfume(fOudWood.Id, PerfumeEdition.Company, 100), 3400000, 18),
            ("ادکلن یارا لطافه ۱۰۰ میل", "ادکلن", CatalogItemSpecification.Perfume(fYara.Id, PerfumeEdition.Original, 100), 2150000, 26),

            // شیشه‌های ۵ سایز استاندارد
            ("شیشه جیبی ۱۰ میل", "شیشه", CatalogItemSpecification.Bottle(10), 180000, 180),
            ("شیشه اسپری ۲۰ میل", "شیشه", CatalogItemSpecification.Bottle(20), 250000, 150),
            ("شیشه کلاسیک ۳۰ میل", "شیشه", CatalogItemSpecification.Bottle(30), 320000, 140),
            ("شیشه کریستال ۵۰ میل", "شیشه", CatalogItemSpecification.Bottle(50), 450000, 120),
            ("شیشه لوکس ۱۰۰ میل", "شیشه", CatalogItemSpecification.Bottle(100), 680000, 85),

            // دئودورانت، مام و بادی اسپلش
            ("بادی اسپلش وانیل ویکتوریا", "بادی اسپلش", CatalogItemSpecification.ProductVariant(pBodySplash.Id, 250, "وانیل"), 1550000, 32),
            ("مام رول نیوآ Black & White", "دئودورانت رول", CatalogItemSpecification.ProductVariant(pMamNivea.Id, 50, "مردانه"), 1350000, 48),
            ("اسپری بدن رکسونا MotionSense", "اسپری", CatalogItemSpecification.ProductVariant(pSprayRexona.Id, 150, "خنک"), 1480000, 36),
            ("مام رول داو Original", "دئودورانت رول", CatalogItemSpecification.ProductVariant(pMamDove.Id, 50, "ملایم"), 1290000, 42),
            ("اسپری بدن اکس Black", "اسپری", CatalogItemSpecification.ProductVariant(pSprayAxe.Id, 150, "چوبی"), 1620000, 28),
            ("جعبه کادویی مخملی مشکی", "اسپری", CatalogItemSpecification.ProductVariant(pGiftBox.Id, 1, "کادویی"), 950000, 65),

            // فیکساتور
            ("فیکساتور پایه فرانسوی", "فیکساتور", CatalogItemSpecification.Fixative("فیکساتور فرانسوی", "عطرسرا", "ممتاز"), 90000, 5000)
        ];
            foreach (var sample in samples)
            {
                var category = categories.Categories.Single(item => item.Title == sample.Category);
                var item = CatalogItemPolicy.Create(sample.Title, category.Id, categories, sample.Specification, Money.FromRials(sample.Price), catalog.Items);
                catalog = catalog with { Items = catalog.Items.Add(item) };
            }
            postings = catalog.Items.Select((item, index) =>
                new InventoryPosting(Guid.NewGuid(), item.Unit == CatalogUnit.Counted ? StockUnit.Counted : StockUnit.Weighed, StockOperation.Opening,
                    new(item.Id, samples[index].Qty, main.Id, UnitCostTomans: Math.Round(samples[index].Price / 10m, 0)),
                    new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero))).ToArray();
        }
        var documents = postings.Select(posting => new StockDocumentDto(Guid.NewGuid(), posting.Operation,
            [posting.Line], [posting.Id], posting.PostedAt));
        _state = _state with
        {
            Catalog = catalog,
            Warehouses = _state.Warehouses.AddRange(warehouses.Select(item => KeyValuePair.Create(item.Id, item))),
            Defaults = new(main.Id, main.Id),
            Postings = _state.Postings.AddRange(postings),
            Documents = _state.Documents.AddRange(documents.Select(item => KeyValuePair.Create(item.Id, item)))
        };
    }

    public Task<InventoryState> ReadAsync(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_state);
        }
    }

    public Task<TResult> WriteAsync<TResult>(Func<InventoryState, (InventoryState State, TResult Result)> transaction,
        CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (next, result) = transaction(_state);
            cancellationToken.ThrowIfCancellationRequested();
            _state = next;
            return Task.FromResult(result);
        }
    }
}

public sealed class InMemoryInventoryCatalogReader(InMemoryInventoryOptions options) : IInventoryCatalogReader
{
    internal static readonly System.Collections.Immutable.ImmutableArray<InventoryItemDto> Samples =
    [
        new(new("8919b8c4-6914-486d-aefa-6f806ce76e01"), "اسانس بهارنارنج", StockUnit.Weighed, 14000, IsFragranceEssence: true),
        new(new("8919b8c4-6914-486d-aefa-6f806ce76e02"), "ادکلن چوب صندل", StockUnit.Counted, 270000),
        new(new("8919b8c4-6914-486d-aefa-6f806ce76e03"), "شیشه ۳۰ میلی‌لیتری", StockUnit.Counted, 32000),
        new(new("8919b8c4-6914-486d-aefa-6f806ce76e04"), "بادی اسپلش وانیل", StockUnit.Counted, 150000),
        new(new("8919b8c4-6914-486d-aefa-6f806ce76e05"), "فیکساتور", StockUnit.Weighed, null)
    ];

    public Task<InventoryItemsResult> ReadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new InventoryItemsResult(options.CatalogAvailable, options.CatalogAvailable ? Samples : []));
    }
}
