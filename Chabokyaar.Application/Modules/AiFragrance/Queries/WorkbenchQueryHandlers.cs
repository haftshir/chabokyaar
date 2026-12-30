using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Chabokyaar.Application.Modules.AiFragrance.Ports;
using Chabokyaar.Application.Modules.AiFragrance.Services;
using Core.AiFragrance.Domain;
using Core.AiFragrance.Engine.Vectorization;
using Core.AiFragrance.Ports;

namespace Chabokyaar.Application.Modules.AiFragrance.Queries;

public sealed class GetWorkbenchBootstrapQueryHandler(
    IWorkshopSettingsRepository settingsRepository,
    IAiFragranceReferenceRepository referenceRepository,
    IAiFragranceInventoryPort inventoryPort)
    : IQueryHandler<GetWorkbenchBootstrapQuery, WorkbenchBootstrapDto>
{
    public async Task<WorkbenchBootstrapDto> HandleAsync(
        GetWorkbenchBootstrapQuery query,
        CancellationToken cancellationToken = default)
    {
        var settingsState = await settingsRepository.ReadAsync(cancellationToken);
        var references = await referenceRepository.GetAllAsync(cancellationToken);
        var essences = await inventoryPort.GetBulkEssencesAsync(cancellationToken);

        var options = essences
            .Where(e => e.IsActive)
            .OrderByDescending(e => e.AvailableGrams >= AiFragrancePresentationMapper.MinimumReadyEssenceGrams)
            .ThenBy(e => e.EssenceTitleFa, StringComparer.Ordinal)
            .Select(e => new ShopEssenceOptionDto(
                EssencePerfumeId: e.EssencePerfumeId,
                CatalogItemId: e.CatalogItemId,
                TitleFa: e.EssenceTitleFa,
                BrandName: e.BrandName,
                DominantAccordFa: e.Profile.Accords.FirstOrDefault()?.AccordName ?? "متوازن",
                AvailableGrams: e.AvailableGrams,
                PricePerGramRials: e.PricePerGramRials,
                IsInStock: e.AvailableGrams > 0m))
            .ToList();

        return new WorkbenchBootstrapDto(
            Settings: AiFragrancePresentationMapper.ToSettingsDto(settingsState, references),
            AvailableEssences: options);
    }
}

public sealed class AnalyzeManualBlendQueryHandler(
    IAiFragranceInventoryPort inventoryPort,
    IAiFragranceReferenceRepository referenceRepository,
    IBlendingEngine blendingEngine)
    : IQueryHandler<AnalyzeManualBlendQuery, AiFragranceResult<ManualBlendAnalysisDto>>
{
    public async Task<AiFragranceResult<ManualBlendAnalysisDto>> HandleAsync(
        AnalyzeManualBlendQuery query,
        CancellationToken cancellationToken = default)
    {
        var req = query.Request;
        if (req is null)
            return AiFragranceResult<ManualBlendAnalysisDto>.Failure(
                "AiFragrance.NullWorkbenchRequest",
                "اطلاعات ترکیب دستی ارسال نشده است.");

        if (req.BottleGrams <= 0m || req.BottleGrams > 5_000m)
            return AiFragranceResult<ManualBlendAnalysisDto>.Failure(
                "AiFragrance.InvalidBottleGrams",
                "حجم شیشه باید بزرگ‌تر از صفر باشد.");

        if (req.ConcentrationPercent is <= 0m or > 100m)
            return AiFragranceResult<ManualBlendAnalysisDto>.Failure(
                "AiFragrance.InvalidConcentration",
                "درصد غلظت اسانس باید بین ۱ تا ۱۰۰ باشد.");

        var parts = req.Parts ?? [];
        if (parts.Count > 5)
            return AiFragranceResult<ManualBlendAnalysisDto>.Failure(
                "AiFragrance.TooManyComponents",
                "حداکثر ۵ اسانس را می‌توان هم‌زمان روی میز ترازو ترکیب کرد.");

        if (parts.Any(p => p.SharePercent < 0 || p.SharePercent > 100))
            return AiFragranceResult<ManualBlendAnalysisDto>.Failure(
                "AiFragrance.InvalidSharePercent",
                "درصد سهم هر اسانس باید بین ۰ تا ۱۰۰ باشد.");

        var essences = await inventoryPort.GetBulkEssencesAsync(cancellationToken);
        var references = await referenceRepository.GetAllAsync(cancellationToken);
        var essenceLookup = essences.ToDictionary(e => e.EssencePerfumeId);
        var referenceLookup = references.ToDictionary(r => r.Profile.Id);

        decimal totalEssenceGrams = AiFragrancePresentationMapper.CalculateEssenceGrams(req.BottleGrams, req.ConcentrationPercent);
        decimal fixativeGrams = AiFragrancePresentationMapper.CalculateFixativeGrams(req.BottleGrams, totalEssenceGrams);

        int totalPercent = parts.Sum(p => p.SharePercent);
        bool isBalanced = parts.Count >= 2 && totalPercent == 100 && parts.All(p => p.SharePercent > 0);

        string? warning = null;
        if (parts.Count < 2)
        {
            warning = "برای ساخت و ثبت فرمول ترکیبی، حداقل ۲ اسانس انتخاب کنید.";
        }
        else if (totalPercent != 100)
        {
            warning = $"جمع درصدها {totalPercent}٪ است؛ برای ثبت فرمول باید روی ۱۰۰٪ تراز شود.";
        }
        else if (parts.Any(p => p.SharePercent == 0))
        {
            warning = "اسانس با سهم ۰٪ در ترکیب مجاز نیست؛ آن را حذف یا درصدش را افزایش دهید.";
        }

        var shares = parts.Select(p => p.SharePercent).ToList();
        var allocatedGrams = AiFragrancePresentationMapper.AllocateComponentGrams(
            totalEssenceGrams,
            shares,
            isBalanced100: parts.Count > 0 && totalPercent == 100);

        var lines = new List<WorkbenchLineCalculatedDto>(parts.Count);
        var blendInputs = new List<(PerfumeProfile Perfume, decimal Grams)>(parts.Count);
        decimal estimatedPriceRials = 0m;

        for (int i = 0; i < parts.Count; i++)
        {
            var part = parts[i];
            decimal grams = allocatedGrams[i];

            essenceLookup.TryGetValue(part.EssencePerfumeId, out var shopEssence);
            referenceLookup.TryGetValue(part.EssencePerfumeId, out var refPerfume);

            var profile = shopEssence?.Profile ?? refPerfume?.Profile;
            if (profile is null)
            {
                return AiFragranceResult<ManualBlendAnalysisDto>.Failure(
                    "AiFragrance.EssenceNotFound",
                    $"اسانس با شناسه {part.EssencePerfumeId} در کارگاه یافت نشد.");
            }

            string title = shopEssence?.EssenceTitleFa ?? $"اسانس {refPerfume!.NameFa}";
            string brand = shopEssence?.BrandName ?? refPerfume?.BrandName ?? "کارگاه";
            decimal available = (shopEssence is not null && shopEssence.IsActive) ? shopEssence.AvailableGrams : 0m;
            decimal pricePerGram = shopEssence?.PricePerGramRials ?? 180_000m;
            decimal linePrice = Math.Round(grams * pricePerGram, 0, MidpointRounding.AwayFromZero);
            estimatedPriceRials += linePrice;

            lines.Add(new WorkbenchLineCalculatedDto(
                EssencePerfumeId: part.EssencePerfumeId,
                CatalogItemId: shopEssence?.CatalogItemId,
                EssenceTitleFa: title,
                BrandName: brand,
                SharePercent: part.SharePercent,
                Grams: grams,
                AvailableGrams: available,
                PricePerGramRials: pricePerGram,
                LinePriceRials: linePrice,
                HasSufficientStock: available >= grams && grams > 0m));

            if (grams > 0m)
                blendInputs.Add((profile, grams));
        }

        FragranceVector vector = blendInputs.Count > 0
            ? blendingEngine.Blend(blendInputs)
            : new FragranceVector();

        var character = AiFragrancePresentationMapper.BuildSensoryCharacter(vector);
        var notes = AiFragrancePresentationMapper.BuildNotePyramid(blendInputs, vector.Families);
        var bestOccasions = AiFragrancePresentationMapper.BuildTopOccasions(vector, count: 4);

        int harmonyPercent = ComputeInternalHarmonyPercent(vector, blendInputs.Count);

        var dto = new ManualBlendAnalysisDto(
            IsBalanced: isBalanced,
            TotalPercent: totalPercent,
            BalanceWarningFa: warning,
            BottleGrams: req.BottleGrams,
            ConcentrationPercent: req.ConcentrationPercent,
            TotalEssenceGrams: totalEssenceGrams,
            FixativeGrams: fixativeGrams,
            EstimatedPriceRials: estimatedPriceRials,
            HarmonyPercent: harmonyPercent,
            Lines: lines,
            Character: character,
            Notes: notes,
            BestOccasions: bestOccasions);

        return AiFragranceResult<ManualBlendAnalysisDto>.Success(dto);
    }

    private static int ComputeInternalHarmonyPercent(FragranceVector vector, int activeCount)
    {
        if (activeCount == 0)
            return 0;

        double maxOccasion = vector.OccasionAffinities.Count > 0
            ? vector.OccasionAffinities.Values.Max()
            : 0.65;

        double familyPenalty = vector.Families.Count > 4 ? 0.08 * (vector.Families.Count - 4) : 0.0;
        double balanceScore = Math.Clamp((0.55 * maxOccasion) + (0.25 * vector.LongevityScore) + 0.22 - familyPenalty, 0.35, 0.97);
        return (int)Math.Round(balanceScore * 100.0, MidpointRounding.AwayFromZero);
    }
}

public sealed class NormalizeWorkbenchSharesQueryHandler(
    IWorkshopSettingsRepository settingsRepository)
    : IQueryHandler<NormalizeWorkbenchSharesQuery, IReadOnlyList<int>>
{
    public async Task<IReadOnlyList<int>> HandleAsync(
        NormalizeWorkbenchSharesQuery query,
        CancellationToken cancellationToken = default)
    {
        var shares = query.Shares ?? [];
        int step = query.StepPercent ?? (await settingsRepository.ReadAsync(cancellationToken)).ShareStepPercent;
        return AiFragrancePresentationMapper.NormalizeSharesToHundred(shares, step);
    }
}
