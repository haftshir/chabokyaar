using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Chabokyaar.Application.Modules.AiFragrance.Ports;
using Chabokyaar.Application.Modules.AiFragrance.Services;
using Core.AiFragrance.Domain;
using Core.AiFragrance.Engine.Search;
using Core.AiFragrance.Engine.Vectorization;
using Core.AiFragrance.Mapping;
using Core.AiFragrance.Ports;

namespace Chabokyaar.Application.Modules.AiFragrance.Queries;

public sealed class GetPerfumeShowcaseFilterOptionsQueryHandler(
    IAiFragranceReferenceRepository referenceRepository)
    : IQueryHandler<GetPerfumeShowcaseFilterOptionsQuery, PerfumeShowcaseFilterOptionsDto>
{
    public async Task<PerfumeShowcaseFilterOptionsDto> HandleAsync(
        GetPerfumeShowcaseFilterOptionsQuery query,
        CancellationToken cancellationToken = default)
    {
        var references = await referenceRepository.GetAllAsync(cancellationToken);

        var brands = references
            .Select(r => r.BrandName)
            .Where(b => !string.IsNullOrWhiteSpace(b))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(b => b, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var notes = references
            .SelectMany(r => r.Profile.Notes)
            .Where(n => !string.IsNullOrWhiteSpace(n.NoteSlug) && !string.IsNullOrWhiteSpace(n.NoteName))
            .GroupBy(n => n.NoteSlug.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => new TagFilterOptionDto(g.Key.ToLowerInvariant(), g.First().NoteName.Trim()))
            .OrderBy(n => n.TitleFa, StringComparer.Ordinal)
            .ToList();

        var accords = references
            .SelectMany(r => r.Profile.Accords)
            .Where(a => !string.IsNullOrWhiteSpace(a.AccordSlug) && !string.IsNullOrWhiteSpace(a.AccordName))
            .GroupBy(a => a.AccordSlug.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => new TagFilterOptionDto(g.Key.ToLowerInvariant(), g.First().AccordName.Trim()))
            .OrderBy(a => a.TitleFa, StringComparer.Ordinal)
            .ToList();

        return new PerfumeShowcaseFilterOptionsDto(brands, notes, accords);
    }
}

public sealed class GetPerfumeShowcaseQueryHandler(
    IAiFragranceReferenceRepository referenceRepository,
    IAiFragranceInventoryPort inventoryPort,
    IAccordMoodMapper moodMapper)
    : IQueryHandler<GetPerfumeShowcaseQuery, PagedResult<PerfumeShowcaseCardDto>>
{
    public async Task<PagedResult<PerfumeShowcaseCardDto>> HandleAsync(
        GetPerfumeShowcaseQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page ?? new PageRequest(1, 25);
        var references = await referenceRepository.GetAllAsync(cancellationToken);
        var essences = await inventoryPort.GetBulkEssencesAsync(cancellationToken);
        var essenceById = essences.ToDictionary(e => e.EssencePerfumeId);

        string searchTerm = AiFragrancePresentationMapper.NormalizePersian(page.SearchTerm);
        var brandFilters = (query.Brands ?? [])
            .Where(b => !string.IsNullOrWhiteSpace(b))
            .Select(AiFragrancePresentationMapper.NormalizePersian)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var noteFilters = (query.NoteSlugs ?? [])
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(AiFragrancePresentationMapper.NormalizePersian)
            .ToList();

        var accordFilters = (query.AccordSlugs ?? [])
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .Select(AiFragrancePresentationMapper.NormalizePersian)
            .ToList();

        var filtered = references.Where(entry =>
        {
            if (query.PopularWithImageOnly && !entry.HasImage)
                return false;

            if (query.GenderFilter.HasValue && query.GenderFilter.Value != Gender.Unknown && entry.Profile.Gender != query.GenderFilter.Value)
                return false;

            essenceById.TryGetValue(entry.Profile.Id, out var essence);
            bool inStock = essence is not null
                && essence.IsActive
                && essence.AvailableGrams >= AiFragrancePresentationMapper.MinimumReadyEssenceGrams;

            if (query.InStockOnly && !inStock)
                return false;

            if (brandFilters.Count > 0 && !brandFilters.Contains(AiFragrancePresentationMapper.NormalizePersian(entry.BrandName)))
                return false;

            if (!string.IsNullOrEmpty(searchTerm))
            {
                bool matchesNameFa = AiFragrancePresentationMapper.NormalizePersian(entry.NameFa)
                    .Contains(searchTerm, StringComparison.OrdinalIgnoreCase);
                bool matchesLatin = AiFragrancePresentationMapper.NormalizePersian(entry.LatinName)
                    .Contains(searchTerm, StringComparison.OrdinalIgnoreCase);
                bool matchesBrand = AiFragrancePresentationMapper.NormalizePersian(entry.BrandName)
                    .Contains(searchTerm, StringComparison.OrdinalIgnoreCase);

                if (!matchesNameFa && !matchesLatin && !matchesBrand)
                    return false;
            }

            if (noteFilters.Count > 0)
            {
                bool hasAllNotes = noteFilters.All(filter =>
                    entry.Profile.Notes.Any(n =>
                        AiFragrancePresentationMapper.NormalizePersian(n.NoteSlug).Equals(filter, StringComparison.OrdinalIgnoreCase)
                        || AiFragrancePresentationMapper.NormalizePersian(n.NoteName).Contains(filter, StringComparison.OrdinalIgnoreCase)));

                if (!hasAllNotes)
                    return false;
            }

            if (accordFilters.Count > 0)
            {
                bool hasAllAccords = accordFilters.All(filter =>
                    entry.Profile.Accords.Any(a =>
                        AiFragrancePresentationMapper.NormalizePersian(a.AccordSlug).Equals(filter, StringComparison.OrdinalIgnoreCase)
                        || AiFragrancePresentationMapper.NormalizePersian(a.AccordName).Contains(filter, StringComparison.OrdinalIgnoreCase)));

                if (!hasAllAccords)
                    return false;
            }

            return true;
        }).ToList();

        int totalCount = filtered.Count;
        var pageSlice = filtered
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(entry =>
            {
                essenceById.TryGetValue(entry.Profile.Id, out var essence);
                decimal availableGrams = (essence is not null && essence.IsActive) ? essence.AvailableGrams : 0m;
                bool isReadyInStock = availableGrams >= AiFragrancePresentationMapper.MinimumReadyEssenceGrams;

                var vector = Vectorizer.FromPerfume(entry.Profile, moodMapper);
                var character = AiFragrancePresentationMapper.BuildSensoryCharacter(vector);
                string keyNote = entry.Profile.Notes.OrderByDescending(n => n.Weight).FirstOrDefault()?.NoteName ?? "متوازن";

                return new PerfumeShowcaseCardDto(
                    PerfumeId: entry.Profile.Id,
                    NameFa: entry.NameFa,
                    LatinName: entry.LatinName,
                    BrandName: entry.BrandName,
                    Gender: entry.Profile.Gender,
                    GenderTitleFa: AiFragrancePresentationMapper.FormatGenderFa(entry.Profile.Gender),
                    Year: entry.Profile.Year,
                    TemperamentAndKeyNoteFa: $"{character.TemperamentTitleFa} · نت شاخص: {keyNote}",
                    HasImage: entry.HasImage,
                    ImageKey: entry.ImageKey,
                    IsEssenceInStock: isReadyInStock,
                    AvailableEssenceGrams: availableGrams,
                    StockBadgeFa: isReadyInStock ? "اسانس موجود است" : "ناموجود · ساخت مشابه",
                    TopAccordTitlesFa: entry.Profile.Accords.Take(3).Select(a => a.AccordName).ToList());
            })
            .ToList();

        return new PagedResult<PerfumeShowcaseCardDto>(
            Items: pageSlice,
            TotalCount: totalCount,
            PageNumber: page.PageNumber,
            PageSize: page.PageSize);
    }
}

public sealed class GetPerfumeProfileDetailQueryHandler(
    IAiFragranceReferenceRepository referenceRepository,
    IAiFragranceInventoryPort inventoryPort,
    IWorkshopSettingsRepository settingsRepository,
    IBlendingEngine blendingEngine,
    IAccordMoodMapper moodMapper)
    : IQueryHandler<GetPerfumeProfileDetailQuery, AiFragranceResult<PerfumeProfileDetailDto>>
{
    public async Task<AiFragranceResult<PerfumeProfileDetailDto>> HandleAsync(
        GetPerfumeProfileDetailQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.PerfumeId <= 0)
            return AiFragranceResult<PerfumeProfileDetailDto>.Failure(
                "AiFragrance.InvalidPerfumeId",
                "شناسهٔ عطر مرجع نامعتبر است.");

        var entry = await referenceRepository.FindByIdAsync(query.PerfumeId, cancellationToken);
        if (entry is null)
            return AiFragranceResult<PerfumeProfileDetailDto>.Failure(
                "AiFragrance.PerfumeNotFound",
                "شناسنامهٔ عطر موردنظر در بانک مرجع یافت نشد.");

        var settings = await settingsRepository.ReadAsync(cancellationToken);
        decimal bottleGrams = query.DefaultBottleGrams is > 0m
            ? query.DefaultBottleGrams.Value
            : settings.DefaultBottleGrams;

        decimal concentrationPercent = query.DefaultConcentrationPercent is > 0m and <= 100m
            ? query.DefaultConcentrationPercent.Value
            : settings.DefaultConcentrationPercent;

        var essences = await inventoryPort.GetBulkEssencesAsync(cancellationToken);
        var essenceLookup = essences.ToDictionary(e => e.EssencePerfumeId);
        essenceLookup.TryGetValue(entry.Profile.Id, out var directEssence);

        decimal availableGrams = (directEssence is not null && directEssence.IsActive)
            ? directEssence.AvailableGrams
            : 0m;

        bool isInStock = availableGrams >= AiFragrancePresentationMapper.MinimumReadyEssenceGrams;
        string stockBadge = isInStock
            ? $"{availableGrams:0.##} گرم اسانس موجود"
            : (availableGrams > 0m
                ? $"موجودی محدود ({availableGrams:0.##} گرم) · ساخت مشابه"
                : "اسانس اصلی ناموجود · ساخت مشابه با موجودی کارگاه");

        var vector = Vectorizer.FromPerfume(entry.Profile, moodMapper);
        var character = AiFragrancePresentationMapper.BuildSensoryCharacter(vector);
        var notes = AiFragrancePresentationMapper.BuildNotePyramid([(entry.Profile, 1m)], vector.Families);
        var topOccasions = AiFragrancePresentationMapper.BuildTopOccasions(vector, count: 5);
        string? unsuitableWarning = AiFragrancePresentationMapper.BuildUnsuitableOccasionWarning(vector);
        var bestSeason = AiFragrancePresentationMapper.InferBestSeason(vector);

        var similarFormulas = await BuildSimilarReadyFormulasAsync(
            target: entry,
            targetVector: vector,
            bottleGrams: bottleGrams,
            concentrationPercent: concentrationPercent,
            settings: settings,
            essences: essences,
            essenceLookup: essenceLookup,
            directEssenceInStock: isInStock,
            cancellationToken: cancellationToken);

        var detail = new PerfumeProfileDetailDto(
            PerfumeId: entry.Profile.Id,
            NameFa: entry.NameFa,
            LatinName: entry.LatinName,
            BrandName: entry.BrandName,
            Gender: entry.Profile.Gender,
            GenderTitleFa: AiFragrancePresentationMapper.FormatGenderFa(entry.Profile.Gender),
            Year: entry.Profile.Year,
            ShortNarrativeFa: entry.ShortNarrativeFa,
            HasImage: entry.HasImage,
            ImageKey: entry.ImageKey,
            IsEssenceInStock: isInStock,
            DirectShopEssencePerfumeId: isInStock ? entry.Profile.Id : null,
            AvailableEssenceGrams: availableGrams,
            StockStatusBadgeFa: stockBadge,
            TemperamentTitleFa: character.TemperamentTitleFa,
            BestSeasonTitleFa: AiFragrancePresentationMapper.FormatSeasonFa(bestSeason),
            LongevityOutOfTen: character.LongevityOutOfTen,
            SillageOutOfTen: character.SillageOutOfTen,
            Character: character,
            Notes: notes,
            TopOccasions: topOccasions,
            UnsuitableOccasionWarningFa: unsuitableWarning,
            PreviewBottleGrams: bottleGrams,
            PreviewConcentrationPercent: concentrationPercent,
            SimilarReadyFormulas: similarFormulas);

        return AiFragranceResult<PerfumeProfileDetailDto>.Success(detail);
    }

    private async Task<IReadOnlyList<BlendProposalCardDto>> BuildSimilarReadyFormulasAsync(
        ReferencePerfumeEntry target,
        FragranceVector targetVector,
        decimal bottleGrams,
        decimal concentrationPercent,
        WorkshopSettingsState settings,
        IReadOnlyList<ShopBulkEssenceEntry> essences,
        IReadOnlyDictionary<int, ShopBulkEssenceEntry> essenceLookup,
        bool directEssenceInStock,
        CancellationToken cancellationToken)
    {
        decimal totalEssenceGrams = AiFragrancePresentationMapper.CalculateEssenceGrams(bottleGrams, concentrationPercent);
        decimal fixativeGrams = AiFragrancePresentationMapper.CalculateFixativeGrams(bottleGrams, totalEssenceGrams);

        var alternativePool = essences
            .Where(e => e.IsActive
                     && e.EssencePerfumeId != target.Profile.Id
                     && e.AvailableGrams >= AiFragrancePresentationMapper.MinimumReadyEssenceGrams)
            .Select(e => e.Profile)
            .ToList();

        if (alternativePool.Count < 2)
            return [];

        var topOccasions = targetVector.OccasionAffinities
            .OrderByDescending(kv => kv.Value)
            .Take(2)
            .Select(kv => kv.Key)
            .ToList();

        var constraint = new BlendConstraint
        {
            Gender = target.Profile.Gender,
            Season = AiFragrancePresentationMapper.InferBestSeason(targetVector),
            Daypart = AiFragrancePresentationMapper.InferBestDaypart(targetVector),
            PreferredFamilies = targetVector.Families.Take(3).ToList(),
            PreferredAccordSlugs = target.Profile.Accords.Take(3).Select(a => a.AccordSlug).ToList(),
            TargetOccasions = topOccasions,
            MinComponents = 2,
            MaxComponents = Math.Clamp(settings.MaxEssencesInBlend, 2, Math.Min(4, alternativePool.Count)),
            TotalGrams = totalEssenceGrams,
            ShareStepPercent = settings.ShareStepPercent is 5 or 10 ? settings.ShareStepPercent : 5,
            EssenceConcentrationPercent = concentrationPercent
        };

        var searchOptions = new BlendSearchOptions
        {
            TopK = 4,
            Strategy = SearchStrategy.GeneticBeam,
            PopulationSize = 100,
            Generations = 30,
            DiversityPenalty = 0.28
        };

        var found = new List<BlendResult>();
        await foreach (var candidate in blendingEngine.SearchBlendsAsync(alternativePool, constraint, searchOptions, cancellationToken))
        {
            if (candidate.Components.All(c => essenceLookup.TryGetValue(c.Perfume.Id, out var se) && se.AvailableGrams >= c.Grams))
                found.Add(candidate);
            if (found.Count >= 2)
                break;
        }

        var cards = new List<BlendProposalCardDto>(2);
        if (found.Count > 0)
        {
            cards.Add(AiFragrancePresentationMapper.BuildProposalCard(
                rank: 1,
                blendResult: found[0],
                bottleGrams: bottleGrams,
                concentrationPercent: concentrationPercent,
                essenceLookup: essenceLookup,
                heroVector: targetVector,
                customTitleOverride: $"جایگزین نزدیک {target.NameFa} (بدون اسانس اصلی)",
                customBadgeOverride: "جایگزین نزدیک از موجودی کارگاه"));
        }

        if (directEssenceInStock && essenceLookup.TryGetValue(target.Profile.Id, out var directShopEssence))
        {
            decimal mainGrams = Math.Round(totalEssenceGrams * 0.60m, 2, MidpointRounding.AwayFromZero);
            decimal compGrams = totalEssenceGrams - mainGrams;

            var bestPartner = alternativePool
                .Where(p => essenceLookup.TryGetValue(p.Id, out var se) && se.AvailableGrams >= compGrams)
                .Select(partner =>
                {
                    var blended = blendingEngine.Blend([(directShopEssence.Profile, mainGrams), (partner, compGrams)]);
                    double sc = blendingEngine.Score(blended, constraint);
                    return (Partner: partner, Vector: blended, Score: sc);
                })
                .OrderByDescending(x => x.Score)
                .FirstOrDefault();

            if (bestPartner.Partner is not null && directShopEssence.AvailableGrams >= mainGrams)
            {
                var signatureResult = new BlendResult(
                    Components:
                    [
                        new BlendComponent(directShopEssence.Profile, 60, mainGrams),
                        new BlendComponent(bestPartner.Partner, 40, compGrams)
                    ],
                    Profile: bestPartner.Vector,
                    Score: bestPartner.Score,
                    TotalEssenceGrams: totalEssenceGrams,
                    FixativeGrams: fixativeGrams);

                cards.Add(AiFragrancePresentationMapper.BuildProposalCard(
                    rank: cards.Count + 1,
                    blendResult: signatureResult,
                    bottleGrams: bottleGrams,
                    concentrationPercent: concentrationPercent,
                    essenceLookup: essenceLookup,
                    heroVector: targetVector,
                    customTitleOverride: $"نسخهٔ امضای ترکیبی بر پایه {target.NameFa}",
                    customBadgeOverride: "امضای اختصاصی فروشگاه"));
            }
        }
        else if (found.Count > 1)
        {
            cards.Add(AiFragrancePresentationMapper.BuildProposalCard(
                rank: cards.Count + 1,
                blendResult: found[1],
                bottleGrams: bottleGrams,
                concentrationPercent: concentrationPercent,
                essenceLookup: essenceLookup,
                heroVector: targetVector,
                customTitleOverride: $"نسخهٔ امضای ترکیبی هم‌خانواده با {target.NameFa}",
                customBadgeOverride: "برداشت ترکیبی متمایز"));
        }

        return cards;
    }
}
