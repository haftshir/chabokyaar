using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Chabokyaar.Application.Modules.AiFragrance.Ports;
using Chabokyaar.Application.Modules.AiFragrance.Services;
using Core.AiFragrance.Domain;
using Core.AiFragrance.Engine.Vectorization;
using Core.AiFragrance.Mapping;
using Core.AiFragrance.Ports;

namespace Chabokyaar.Application.Modules.AiFragrance.Queries;

public sealed class GetAtelierDashboardQueryHandler(
    IAiFragranceInventoryPort inventoryPort,
    IAiFragranceReferenceRepository referenceRepository,
    ICustomerFormulaRepository formulaRepository)
    : IQueryHandler<GetAtelierDashboardQuery, AtelierDashboardDto>
{
    public async Task<AtelierDashboardDto> HandleAsync(
        GetAtelierDashboardQuery query,
        CancellationToken cancellationToken = default)
    {
        var essences = await inventoryPort.GetBulkEssencesAsync(cancellationToken);
        var references = await referenceRepository.GetAllAsync(cancellationToken);
        var formulaState = await formulaRepository.ReadAsync(cancellationToken);

        int readyEssences = essences.Count(e =>
            e.IsActive && e.AvailableGrams >= AiFragrancePresentationMapper.MinimumReadyEssenceGrams);

        int perfumesWithImage = references.Count(r => r.HasImage);
        var essenceLookup = essences.ToDictionary(e => e.EssencePerfumeId);

        int shortageCount = formulaState.Formulas.Count(f =>
            !AiFragrancePresentationMapper.BuildCustomerFormulaRow(f, essenceLookup).AllInStock);

        return new AtelierDashboardDto(
            ReadyEssenceCount: readyEssences,
            PerfumesWithImageCount: perfumesWithImage,
            SavedFormulasCount: formulaState.Formulas.Count,
            TotalReferencePerfumesCount: references.Count,
            FormulasWithShortageCount: shortageCount);
    }
}

public sealed class GetSmartProposalBootstrapQueryHandler(
    IWorkshopSettingsRepository settingsRepository,
    IAiFragranceReferenceRepository referenceRepository,
    IAccordMoodMapper moodMapper)
    : IQueryHandler<GetSmartProposalBootstrapQuery, SmartProposalBootstrapDto>
{
    public async Task<SmartProposalBootstrapDto> HandleAsync(
        GetSmartProposalBootstrapQuery query,
        CancellationToken cancellationToken = default)
    {
        var settingsState = await settingsRepository.ReadAsync(cancellationToken);
        var references = await referenceRepository.GetAllAsync(cancellationToken);
        var settingsDto = AiFragrancePresentationMapper.ToSettingsDto(settingsState, references);

        var accordOptions = references
            .SelectMany(r => r.Profile.Accords)
            .Where(a => !string.IsNullOrWhiteSpace(a.AccordSlug) && !string.IsNullOrWhiteSpace(a.AccordName))
            .GroupBy(a => a.AccordSlug.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => new AccordOptionDto(g.Key.ToLowerInvariant(), g.First().AccordName.Trim()))
            .OrderBy(a => a.TitleFa, StringComparer.Ordinal)
            .ToList();

        BasePerfumeBannerDto? baseBanner = null;
        if (query.BasePerfumeId.HasValue)
        {
            var baseRef = references.FirstOrDefault(r => r.Profile.Id == query.BasePerfumeId.Value);
            if (baseRef is not null)
            {
                var vector = Vectorizer.FromPerfume(baseRef.Profile, moodMapper);
                var topOccasions = vector.OccasionAffinities
                    .OrderByDescending(kv => kv.Value)
                    .Take(2)
                    .Select(kv => kv.Key)
                    .ToList();

                var suggestedMoods = new List<Mood>();
                if (vector.WarmthScore >= 0.60) suggestedMoods.Add(Mood.Warm);
                else if (vector.FreshnessScore >= 0.60) suggestedMoods.Add(Mood.Fresh);

                if (vector.SweetnessScore >= 0.58) suggestedMoods.Add(Mood.Sweet);
                else if (vector.SweetnessScore <= 0.25) suggestedMoods.Add(Mood.Dry);

                baseBanner = new BasePerfumeBannerDto(
                    PerfumeId: baseRef.Profile.Id,
                    NameFa: baseRef.NameFa,
                    BrandName: baseRef.BrandName,
                    Gender: baseRef.Profile.Gender,
                    RecommendedSeason: AiFragrancePresentationMapper.InferBestSeason(vector),
                    RecommendedDaypart: AiFragrancePresentationMapper.InferBestDaypart(vector),
                    SuggestedOccasions: topOccasions,
                    SuggestedFamilies: vector.Families.Take(3).ToList(),
                    SuggestedMoods: suggestedMoods);
            }
        }

        return new SmartProposalBootstrapDto(
            Settings: settingsDto,
            AvailableAccords: accordOptions,
            BasePerfume: baseBanner,
            AvailableOccasions: AiFragrancePresentationMapper.GetAllOccasionOptions(),
            AvailableMoodFamilies: AiFragrancePresentationMapper.GetAllMoodFamilyOptions());
    }
}

public sealed class SearchSmartBlendsQueryHandler(
    IAiFragranceInventoryPort inventoryPort,
    IAiFragranceReferenceRepository referenceRepository,
    IWorkshopSettingsRepository settingsRepository,
    IBlendingEngine blendingEngine,
    IAccordMoodMapper moodMapper)
    : IQueryHandler<SearchSmartBlendsQuery, AiFragranceResult<SmartBlendSearchResultDto>>
{
    public async Task<AiFragranceResult<SmartBlendSearchResultDto>> HandleAsync(
        SearchSmartBlendsQuery query,
        CancellationToken cancellationToken = default)
    {
        var req = query.Request;
        if (req is null)
            return AiFragranceResult<SmartBlendSearchResultDto>.Failure(
                "AiFragrance.NullRequest",
                "اطلاعات درخواست پیشنهاد هوشمند ارسال نشده است.");

        if (req.BottleGrams <= 0m || req.BottleGrams > 5_000m)
            return AiFragranceResult<SmartBlendSearchResultDto>.Failure(
                "AiFragrance.InvalidBottleGrams",
                "حجم شیشه باید بزرگ‌تر از صفر باشد.");

        if (req.ConcentrationPercent is <= 0m or > 100m)
            return AiFragranceResult<SmartBlendSearchResultDto>.Failure(
                "AiFragrance.InvalidConcentration",
                "درصد غلظت اسانس باید بین ۱ تا ۱۰۰ باشد.");

        var settings = await settingsRepository.ReadAsync(cancellationToken);
        var allEssences = await inventoryPort.GetBulkEssencesAsync(cancellationToken);
        decimal totalEssenceGrams = AiFragrancePresentationMapper.CalculateEssenceGrams(req.BottleGrams, req.ConcentrationPercent);

        var excludedTokens = (req.ExcludedAccordSlugs ?? [])
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(AiFragrancePresentationMapper.NormalizePersian)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        decimal minComponentGrams = Math.Round(totalEssenceGrams * 0.15m, 2, MidpointRounding.AwayFromZero);
        decimal readyThresholdGrams = Math.Max(AiFragrancePresentationMapper.MinimumReadyEssenceGrams, minComponentGrams);

        var eligibleEssences = allEssences
            .Where(e => e.IsActive && e.AvailableGrams >= readyThresholdGrams)
            .Where(e => !HasExcludedAccord(e.Profile, excludedTokens))
            .ToList();

        if (eligibleEssences.Count < 2)
        {
            return AiFragranceResult<SmartBlendSearchResultDto>.Success(new SmartBlendSearchResultDto(
                Proposals: [],
                EmptyReason: "با خط‌قرمزهای انتخاب‌شده یا موجودی فعلی کارگاه، حداقل ۲ اسانس مجاز برای ساخت ترکیب یافت نشد. لطفاً یکی از خط‌قرمزهای بویایی را حذف کنید."));
        }

        var preferredFamilies = (req.PreferredFamilies ?? []).ToList();
        var preferredAccords = new List<string>();
        var targetOccasions = (req.TargetOccasions ?? []).ToList();
        var targetMoods = (req.TargetMoods ?? []).ToList();
        Gender? effectiveGender = req.Gender;

        if (req.BasePerfumeId.HasValue)
        {
            var baseRef = await referenceRepository.FindByIdAsync(req.BasePerfumeId.Value, cancellationToken);
            if (baseRef is not null)
            {
                var baseVector = Vectorizer.FromPerfume(baseRef.Profile, moodMapper);
                if (preferredFamilies.Count == 0)
                    preferredFamilies.AddRange(baseVector.Families.Take(3));

                preferredAccords.AddRange(
                    baseRef.Profile.Accords
                        .Where(a => !excludedTokens.Contains(AiFragrancePresentationMapper.NormalizePersian(a.AccordSlug))
                                 && !excludedTokens.Contains(AiFragrancePresentationMapper.NormalizePersian(a.AccordName)))
                        .Take(3)
                        .Select(a => a.AccordSlug));

                if (!effectiveGender.HasValue || effectiveGender == Gender.Unknown)
                    effectiveGender = baseRef.Profile.Gender;
            }
        }

        int maxComponents = Math.Clamp(settings.MaxEssencesInBlend, 2, Math.Min(5, eligibleEssences.Count));
        int stepPercent = settings.ShareStepPercent is 5 or 10 ? settings.ShareStepPercent : 5;

        var constraint = new BlendConstraint
        {
            Gender = effectiveGender,
            Season = req.Season,
            Daypart = req.Daypart,
            TargetOccasions = targetOccasions,
            PreferredFamilies = preferredFamilies,
            TargetMoods = targetMoods,
            PreferredAccordSlugs = preferredAccords,
            ExcludedAccordSlugs = excludedTokens.ToList(),
            MinComponents = 2,
            MaxComponents = maxComponents,
            TotalGrams = totalEssenceGrams,
            ShareStepPercent = stepPercent,
            MinSharePercent = Math.Max(15, stepPercent),
            MaxSharePercent = 80,
            EssenceConcentrationPercent = req.ConcentrationPercent
        };

        try
        {
            constraint.Validate();
        }
        catch (AiFragranceDomainException ex)
        {
            return AiFragranceResult<SmartBlendSearchResultDto>.Failure(ex.Code, ex.Message);
        }

        int desiredCount = Math.Clamp(req.ProposalCount, 1, 6);
        var options = AiFragrancePresentationMapper.MapToSearchOptions(settings, topK: desiredCount * 3);
        var profiles = eligibleEssences.Select(e => e.Profile).ToList();
        var essenceLookup = allEssences.ToDictionary(e => e.EssencePerfumeId);

        var rawResults = await CollectStockValidBlendsAsync(profiles, constraint, options, essenceLookup, desiredCount, cancellationToken);

        if (rawResults.Count == 0)
        {
            decimal safeMaxComponentGrams = Math.Round(totalEssenceGrams * (constraint.MaxSharePercent / 100m), 2, MidpointRounding.AwayFromZero);
            var highStockProfiles = eligibleEssences
                .Where(e => e.AvailableGrams >= safeMaxComponentGrams)
                .Select(e => e.Profile)
                .ToList();

            if (highStockProfiles.Count >= 2 && highStockProfiles.Count < profiles.Count)
            {
                var safeConstraint = constraint with
                {
                    MaxComponents = Math.Clamp(settings.MaxEssencesInBlend, 2, Math.Min(5, highStockProfiles.Count))
                };
                rawResults = await CollectStockValidBlendsAsync(highStockProfiles, safeConstraint, options, essenceLookup, desiredCount, cancellationToken);
            }
        }

        if (rawResults.Count == 0)
        {
            return AiFragranceResult<SmartBlendSearchResultDto>.Success(new SmartBlendSearchResultDto(
                Proposals: [],
                EmptyReason: "موجودی گرمی اسانس‌های هم‌خانواده برای این حجم شیشه کافی نیست. حجم شیشه را کاهش دهید یا محدودیت‌ها را بازتر کنید."));
        }

        var heroVector = rawResults[0].Profile;
        var cards = rawResults
            .Select((blend, idx) => AiFragrancePresentationMapper.BuildProposalCard(
                rank: idx + 1,
                blendResult: blend,
                bottleGrams: req.BottleGrams,
                concentrationPercent: req.ConcentrationPercent,
                essenceLookup: essenceLookup,
                heroVector: heroVector))
            .ToList();

        return AiFragranceResult<SmartBlendSearchResultDto>.Success(
            new SmartBlendSearchResultDto(cards, EmptyReason: null));
    }

    private async Task<List<BlendResult>> CollectStockValidBlendsAsync(
        IReadOnlyList<PerfumeProfile> profiles,
        BlendConstraint constraint,
        Core.AiFragrance.Engine.Search.BlendSearchOptions options,
        IReadOnlyDictionary<int, ShopBulkEssenceEntry> essenceLookup,
        int desiredCount,
        CancellationToken cancellationToken)
    {
        var results = new List<BlendResult>(desiredCount);
        await foreach (var candidate in blendingEngine.SearchBlendsAsync(profiles, constraint, options, cancellationToken))
        {
            bool stockOk = candidate.Components.All(c =>
                essenceLookup.TryGetValue(c.Perfume.Id, out var entry) && entry.AvailableGrams >= c.Grams);

            if (stockOk)
                results.Add(candidate);

            if (results.Count >= desiredCount)
                break;
        }

        return results;
    }

    private static bool HasExcludedAccord(PerfumeProfile profile, HashSet<string> excludedTokens)
    {
        if (excludedTokens.Count == 0)
            return false;

        foreach (var accord in profile.Accords)
        {
            string slug = AiFragrancePresentationMapper.NormalizePersian(accord.AccordSlug);
            string name = AiFragrancePresentationMapper.NormalizePersian(accord.AccordName);
            if (excludedTokens.Contains(slug) || excludedTokens.Contains(name))
                return true;
        }

        return false;
    }
}
