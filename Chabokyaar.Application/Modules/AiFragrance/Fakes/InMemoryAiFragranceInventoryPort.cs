using Chabokyaar.Application.Modules.AiFragrance.Ports;
using Chabokyaar.Application.Modules.AiFragrance.Services;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Core.Catalog.ValueObjects;

namespace Chabokyaar.Application.Modules.AiFragrance.Fakes;

public sealed class InMemoryAiFragranceInventoryPort(
    IAiFragranceReferenceRepository referenceRepository,
    ICatalogRepository? catalogRepository = null) : IAiFragranceInventoryPort
{
    private static readonly (int PerfumeId, string TitleFa, decimal Grams, decimal PricePerGramRials, Guid FallbackCatalogId)[] SeedStock =
    [
        (101, "اسانس کرید اونتوس", 340m, 240_000m, Guid.Parse("88000000-0000-0000-0000-000000000101")),
        (102, "اسانس دیور ساواج", 420m, 210_000m, Guid.Parse("88000000-0000-0000-0000-000000000102")),
        (103, "اسانس بلو د شنل", 290m, 220_000m, Guid.Parse("88000000-0000-0000-0000-000000000103")),
        (104, "اسانس تام فورد عود وود", 185m, 280_000m, Guid.Parse("88000000-0000-0000-0000-000000000104")),
        (105, "اسانس باکارات رژ ۵۴۰", 260m, 260_000m, Guid.Parse("88000000-0000-0000-0000-000000000105")),
        (106, "اسانس یارا لطافه", 390m, 145_000m, Guid.Parse("88000000-0000-0000-0000-000000000106")),
        (107, "اسانس ایو سن لورن لیبر", 215m, 195_000m, Guid.Parse("88000000-0000-0000-0000-000000000107")),
        (108, "اسانس شنل کوکو مادمازل", 150m, 205_000m, Guid.Parse("88000000-0000-0000-0000-000000000108")),
        (109, "اسانس تام فورد توسکان لدر", 4.50m, 290_000m, Guid.Parse("88000000-0000-0000-0000-000000000109")),
        (110, "اسانس آرمانی آکوا دی جیو", 310m, 185_000m, Guid.Parse("88000000-0000-0000-0000-000000000110"))
    ];

    public async Task<IReadOnlyList<ShopBulkEssenceEntry>> GetBulkEssencesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var references = await referenceRepository.GetAllAsync(cancellationToken);
        var refById = references.ToDictionary(r => r.Profile.Id);

        IReadOnlyList<(Guid Id, string Title, decimal PriceRials)> catalogEssences = [];
        if (catalogRepository is not null)
        {
            var catalog = await catalogRepository.ReadAsync(cancellationToken);
            catalogEssences = catalog.Items
                .Where(i => i.IsActive && i.Specification.Kind == CatalogItemKind.Essence)
                .Select(i => (i.Id, AiFragrancePresentationMapper.NormalizePersian(i.Title), i.ReplacementPrice.Rials))
                .ToList();
        }

        var list = new List<ShopBulkEssenceEntry>(SeedStock.Length);
        foreach (var item in SeedStock)
        {
            if (!refById.TryGetValue(item.PerfumeId, out var reference))
                continue;

            string normalizedTitle = AiFragrancePresentationMapper.NormalizePersian(item.TitleFa);
            var matchedCatalog = catalogEssences.FirstOrDefault(c =>
                c.Title.Equals(normalizedTitle, StringComparison.OrdinalIgnoreCase));

            Guid catalogId = matchedCatalog.Id != Guid.Empty
                ? matchedCatalog.Id
                : (catalogEssences.Count > 0 ? catalogEssences[0].Id : item.FallbackCatalogId);

            decimal pricePerGram = matchedCatalog.Id != Guid.Empty && matchedCatalog.PriceRials > 0m
                ? matchedCatalog.PriceRials
                : item.PricePerGramRials;

            list.Add(new ShopBulkEssenceEntry(
                EssencePerfumeId: item.PerfumeId,
                CatalogItemId: catalogId,
                EssenceTitleFa: item.TitleFa,
                BrandName: reference.BrandName,
                Profile: reference.Profile,
                AvailableGrams: item.Grams,
                PricePerGramRials: pricePerGram,
                IsActive: true));
        }

        return list;
    }
}
