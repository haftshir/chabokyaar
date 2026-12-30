using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Chabokyaar.Application.Modules.AiFragrance.Ports;
using Core.AiFragrance.Domain;
using Core.AiFragrance.Engine.Search;
using Core.AiFragrance.Engine.Vectorization;

namespace Chabokyaar.Application.Modules.AiFragrance.Services;

public static class AiFragrancePresentationMapper
{
    public const decimal MinimumReadyEssenceGrams = 10m;

    public static string NormalizePersian(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        return input
            .Trim()
            .Replace('ي', 'ی')
            .Replace('ك', 'ک')
            .Replace('\u200C', ' ');
    }

    public static decimal CalculateEssenceGrams(decimal bottleGrams, decimal concentrationPercent) =>
        Math.Round(bottleGrams * concentrationPercent / 100m, 2, MidpointRounding.AwayFromZero);

    public static decimal CalculateFixativeGrams(decimal bottleGrams, decimal totalEssenceGrams) =>
        Math.Max(0m, Math.Round(bottleGrams - totalEssenceGrams, 2, MidpointRounding.AwayFromZero));

    public static IReadOnlyList<decimal> AllocateComponentGrams(
        decimal totalEssenceGrams,
        IReadOnlyList<int> shares,
        bool isBalanced100)
    {
        if (shares.Count == 0)
            return [];

        var result = new decimal[shares.Count];
        decimal assigned = 0m;

        for (int i = 0; i < shares.Count; i++)
        {
            if (isBalanced100 && i == shares.Count - 1)
            {
                result[i] = Math.Max(0m, Math.Round(totalEssenceGrams - assigned, 2, MidpointRounding.AwayFromZero));
            }
            else
            {
                decimal grams = Math.Round(totalEssenceGrams * shares[i] / 100m, 2, MidpointRounding.AwayFromZero);
                result[i] = grams;
                assigned += grams;
            }
        }

        return result;
    }

    public static IReadOnlyList<int> NormalizeSharesToHundred(IReadOnlyList<int> shares, int stepPercent)
    {
        if (shares.Count == 0)
            return [];

        if (shares.Count == 1)
            return [100];

        int step = (stepPercent is >= 1 and <= 50 && 100 % stepPercent == 0) ? stepPercent : 5;
        if (shares.Count * step > 100)
            step = 1;

        int totalUnits = 100 / step;
        var positive = shares.Select(s => Math.Max(0, s)).ToArray();
        long sum = positive.Sum(s => (long)s);

        if (sum <= 0)
        {
            int baseUnits = totalUnits / shares.Count;
            int remainder = totalUnits - (baseUnits * shares.Count);
            return Enumerable.Range(0, shares.Count)
                .Select(idx => (baseUnits + (idx < remainder ? 1 : 0)) * step)
                .ToArray();
        }

        int distributable = totalUnits - shares.Count;
        var units = new int[shares.Count];
        var remainders = new (int Index, double Fraction)[shares.Count];
        int allocatedExtra = 0;

        for (int i = 0; i < shares.Count; i++)
        {
            double exactExtra = (positive[i] / (double)sum) * distributable;
            int extraFloor = (int)Math.Floor(exactExtra);
            units[i] = 1 + extraFloor;
            allocatedExtra += extraFloor;
            remainders[i] = (i, exactExtra - extraFloor);
        }

        int leftToAssign = distributable - allocatedExtra;
        foreach (var item in remainders.OrderByDescending(r => r.Fraction).ThenBy(r => r.Index).Take(Math.Max(0, leftToAssign)))
        {
            units[item.Index]++;
        }

        return units.Select(u => u * step).ToArray();
    }

    public static BlendSearchOptions MapToSearchOptions(
        WorkshopSettingsState settings,
        int topK)
    {
        double diversity = settings.ProposalVariety switch
        {
            ProposalVarietyMode.Close => 0.04,
            ProposalVarietyMode.Distinct => 0.35,
            _ => 0.16
        };

        int effectiveTopK = Math.Max(3, topK);

        return settings.SearchSpeed switch
        {
            SearchSpeedMode.Fast => new BlendSearchOptions
            {
                TopK = effectiveTopK,
                Strategy = SearchStrategy.Greedy,
                CandidatePoolSize = 35,
                PopulationSize = 60,
                Generations = 20,
                MaxMilliseconds = 900,
                DiversityPenalty = diversity
            },
            SearchSpeedMode.Deep => new BlendSearchOptions
            {
                TopK = effectiveTopK,
                Strategy = SearchStrategy.GeneticBeam,
                CandidatePoolSize = 90,
                PopulationSize = 240,
                Generations = 70,
                MaxMilliseconds = 3_500,
                DiversityPenalty = diversity
            },
            _ => new BlendSearchOptions
            {
                TopK = effectiveTopK,
                Strategy = SearchStrategy.GeneticBeam,
                CandidatePoolSize = 60,
                PopulationSize = 140,
                Generations = 40,
                MaxMilliseconds = 2_000,
                DiversityPenalty = diversity
            }
        };
    }

    public static WorkshopSettingsDto ToSettingsDto(
        WorkshopSettingsState state,
        IReadOnlyList<ReferencePerfumeEntry> referencePerfumes) =>
        new(
            DefaultBottleGrams: state.DefaultBottleGrams,
            DefaultConcentrationPercent: state.DefaultConcentrationPercent,
            ShareStepPercent: state.ShareStepPercent,
            MaxEssencesInBlend: state.MaxEssencesInBlend,
            SearchSpeed: state.SearchSpeed,
            ProposalVariety: state.ProposalVariety,
            IsOfflineDatabaseReady: referencePerfumes.Count > 0,
            ReferencePerfumeCount: referencePerfumes.Count,
            ReferencePerfumesWithImageCount: referencePerfumes.Count(p => p.HasImage));

    public static SensoryCharacterDto BuildSensoryCharacter(FragranceVector vector)
    {
        int warmth = ToPercent(vector.WarmthScore);
        int freshness = ToPercent(vector.FreshnessScore);
        int sweetness = ToPercent(vector.SweetnessScore);
        int longevity10 = Math.Clamp((int)Math.Round(vector.LongevityScore * 10, MidpointRounding.AwayFromZero), 1, 10);
        int sillage10 = Math.Clamp((int)Math.Round(vector.SillageScore * 10, MidpointRounding.AwayFromZero), 1, 10);

        return new SensoryCharacterDto(
            WarmthPercent: warmth,
            FreshnessPercent: freshness,
            SweetnessPercent: sweetness,
            LongevityLabelFa: FormatStrengthLabel(vector.LongevityScore),
            SillageLabelFa: FormatStrengthLabel(vector.SillageScore),
            LongevityOutOfTen: longevity10,
            SillageOutOfTen: sillage10,
            TemperamentTitleFa: BuildTemperamentTitle(vector));
    }

    public static NotePyramidSummaryDto BuildNotePyramid(
        IEnumerable<(PerfumeProfile Perfume, decimal Weight)> weightedPerfumes,
        IReadOnlyCollection<FragranceFamily> families)
    {
        var topScores = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var heartScores = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var baseScores = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

        foreach (var (perfume, weight) in weightedPerfumes)
        {
            double factor = Math.Max(0.1, (double)weight);
            foreach (var note in perfume.Notes)
            {
                if (string.IsNullOrWhiteSpace(note.NoteName))
                    continue;

                double noteScore = factor * (note.Weight > 0 ? note.Weight : 50.0);
                var target = note.Tier switch
                {
                    NoteTier.Top => topScores,
                    NoteTier.Middle => heartScores,
                    NoteTier.Base => baseScores,
                    _ => heartScores
                };

                target[note.NoteName] = target.GetValueOrDefault(note.NoteName) + noteScore;
            }
        }

        var topList = topScores.OrderByDescending(kv => kv.Value).Take(4).Select(kv => kv.Key).ToList();
        var heartList = heartScores.OrderByDescending(kv => kv.Value).Take(4).Select(kv => kv.Key).ToList();
        var baseList = baseScores.OrderByDescending(kv => kv.Value).Take(4).Select(kv => kv.Key).ToList();

        string familyTitle = families.Count == 0
            ? "متوازن چهارفصل"
            : string.Join(" · ", families.Take(2).Select(FormatFamilyFa));

        return new NotePyramidSummaryDto(topList, heartList, baseList, familyTitle);
    }

    public static IReadOnlyList<OccasionChipDto> BuildTopOccasions(FragranceVector vector, int count = 5) =>
        vector.OccasionAffinities
            .OrderByDescending(kv => kv.Value)
            .Take(count)
            .Select(kv => new OccasionChipDto(
                Occasion: kv.Key,
                TitleFa: FormatOccasionFa(kv.Key),
                AffinityPercent: ToPercent(kv.Value),
                ExplanationFa: DescribeOccasionFit(kv.Key, vector)))
            .ToList();

    public static string? BuildUnsuitableOccasionWarning(FragranceVector vector)
    {
        if (vector.OccasionAffinities.Count == 0)
            return null;

        var lowest = vector.OccasionAffinities
            .Where(kv => kv.Value < 0.48)
            .OrderBy(kv => kv.Value)
            .Take(2)
            .Select(kv => FormatOccasionFa(kv.Key))
            .ToList();

        if (lowest.Count == 0)
            return null;

        return $"نامناسب برای {string.Join(" و ", lowest)}";
    }

    public static BlendProposalCardDto BuildProposalCard(
        int rank,
        BlendResult blendResult,
        decimal bottleGrams,
        decimal concentrationPercent,
        IReadOnlyDictionary<int, ShopBulkEssenceEntry> essenceLookup,
        FragranceVector? heroVector,
        string? customTitleOverride = null,
        string? customBadgeOverride = null)
    {
        var character = BuildSensoryCharacter(blendResult.Profile);
        decimal fixativeGrams = blendResult.FixativeGrams ?? CalculateFixativeGrams(bottleGrams, blendResult.TotalEssenceGrams);

        var ingredients = new List<BlendProposalIngredientDto>(blendResult.Components.Count);
        decimal totalPriceRials = 0m;

        foreach (var comp in blendResult.Components)
        {
            essenceLookup.TryGetValue(comp.Perfume.Id, out var shopEssence);
            decimal pricePerGram = shopEssence?.PricePerGramRials ?? 180_000m;
            decimal availableGrams = shopEssence?.AvailableGrams ?? 0m;
            decimal linePrice = Math.Round(comp.Grams * pricePerGram, 0, MidpointRounding.AwayFromZero);
            totalPriceRials += linePrice;

            ingredients.Add(new BlendProposalIngredientDto(
                EssencePerfumeId: comp.Perfume.Id,
                CatalogItemId: shopEssence?.CatalogItemId,
                EssenceTitleFa: shopEssence?.EssenceTitleFa ?? comp.Perfume.Name,
                BrandName: shopEssence?.BrandName ?? comp.Perfume.BrandName ?? "کارگاه",
                SharePercent: comp.SharePercent,
                Grams: comp.Grams,
                AvailableGrams: availableGrams,
                PricePerGramRials: pricePerGram,
                LinePriceRials: linePrice));
        }

        string title = customTitleOverride ?? BuildBlendProposalTitle(character.TemperamentTitleFa, ingredients);
        string badge = customBadgeOverride ?? BuildDistinctionBadge(rank, blendResult.Profile, heroVector);

        return new BlendProposalCardDto(
            Rank: rank,
            IsHero: rank == 1,
            TitleFa: title,
            DistinctionBadgeFa: badge,
            HarmonyPercent: Math.Clamp(ToPercent(blendResult.Score), 15, 99),
            TemperamentSummaryFa: character.TemperamentTitleFa,
            LongevityLabelFa: character.LongevityLabelFa,
            SillageLabelFa: character.SillageLabelFa,
            BottleGrams: bottleGrams,
            ConcentrationPercent: concentrationPercent,
            TotalEssenceGrams: blendResult.TotalEssenceGrams,
            FixativeGrams: fixativeGrams,
            EstimatedPriceRials: totalPriceRials,
            Character: character,
            Ingredients: ingredients);
    }

    public static CustomerFormulaRowDto BuildCustomerFormulaRow(
        CustomerFormulaEntry entry,
        IReadOnlyDictionary<int, ShopBulkEssenceEntry> essenceLookup)
    {
        decimal totalEssenceGrams = CalculateEssenceGrams(entry.DefaultBottleGrams, entry.DefaultConcentrationPercent);
        decimal fixativeGrams = CalculateFixativeGrams(entry.DefaultBottleGrams, totalEssenceGrams);
        var shares = entry.Parts.Select(p => p.SharePercent).ToList();
        bool isBalanced = shares.Sum() == 100;
        var gramsList = AllocateComponentGrams(totalEssenceGrams, shares, isBalanced);

        var partDtos = new List<CustomerFormulaPartDto>(entry.Parts.Count);
        var shortageItems = new List<string>();
        decimal estimatedPriceRials = 0m;

        for (int i = 0; i < entry.Parts.Count; i++)
        {
            var part = entry.Parts[i];
            decimal requiredGrams = gramsList[i];
            essenceLookup.TryGetValue(part.EssencePerfumeId, out var essence);

            string title = essence?.EssenceTitleFa ?? $"اسانس #{part.EssencePerfumeId}";
            decimal available = (essence is not null && essence.IsActive) ? essence.AvailableGrams : 0m;
            decimal pricePerGram = essence?.PricePerGramRials ?? 180_000m;
            bool sufficient = essence is not null && essence.IsActive && available >= requiredGrams;

            if (!sufficient)
                shortageItems.Add(title);

            estimatedPriceRials += Math.Round(requiredGrams * pricePerGram, 0, MidpointRounding.AwayFromZero);

            partDtos.Add(new CustomerFormulaPartDto(
                EssencePerfumeId: part.EssencePerfumeId,
                CatalogItemId: essence?.CatalogItemId,
                EssenceTitleFa: title,
                SharePercent: part.SharePercent,
                DefaultGrams: requiredGrams,
                AvailableGrams: available,
                HasSufficientStock: sufficient));
        }

        bool isPublic = entry.CustomerPartyId is null && string.IsNullOrWhiteSpace(entry.CustomerName);
        string customerDisplay = isPublic
            ? "عمومی ویترین فروشگاه"
            : entry.CustomerName!.Trim();

        string partsSummary = string.Join(" · ", partDtos.Select(p => $"{ShortEssenceName(p.EssenceTitleFa)} {p.SharePercent}٪"));
        bool allInStock = shortageItems.Count == 0;

        return new CustomerFormulaRowDto(
            FormulaId: entry.FormulaId,
            Title: entry.Title,
            CustomerPartyId: entry.CustomerPartyId,
            CustomerDisplayName: customerDisplay,
            CustomerPhone: entry.CustomerPhone,
            IsPublicShowcase: isPublic,
            DefaultBottleGrams: entry.DefaultBottleGrams,
            DefaultConcentrationPercent: entry.DefaultConcentrationPercent,
            DefaultEssenceGrams: totalEssenceGrams,
            DefaultFixativeGrams: fixativeGrams,
            EstimatedPriceRials: estimatedPriceRials,
            Parts: partDtos,
            PartsSummaryFa: partsSummary,
            AllInStock: allInStock,
            StockStatusBadgeFa: allInStock ? "آماده ساخت" : "کسری اسانس",
            ShortageItems: shortageItems,
            RefillCount: entry.RefillCount,
            LastRefilledOn: entry.LastRefilledOn,
            UpdatedAt: entry.UpdatedAt,
            SellerNote: entry.SellerNote);
    }

    public static string FormatGenderFa(Gender gender) => gender switch
    {
        Gender.Male => "مردانه",
        Gender.Female => "زنانه",
        Gender.Unisex => "اسپرت (مشترک)",
        _ => "مشترک"
    };

    public static string FormatSeasonFa(Season season) => season switch
    {
        Season.Spring => "بهار",
        Season.Summer => "تابستان",
        Season.Autumn => "پاییز",
        Season.Winter => "زمستان",
        _ => "چهارفصل"
    };

    public static Season InferBestSeason(FragranceVector vector)
    {
        var scores = new[]
        {
            (Season: Season.Winter, Score: vector.WinterScore),
            (Season: Season.Spring, Score: vector.SpringScore),
            (Season: Season.Summer, Score: vector.SummerScore),
            (Season: Season.Autumn, Score: vector.AutumnScore)
        };
        return scores.OrderByDescending(x => x.Score).First().Season;
    }

    public static Daypart InferBestDaypart(FragranceVector vector) =>
        vector.NightScore > vector.DayScore ? Daypart.Night : Daypart.Day;

    public static string FormatFamilyFa(FragranceFamily family) => family switch
    {
        FragranceFamily.Citrus => "مرکباتی",
        FragranceFamily.FreshAquatic => "خنک و دریایی",
        FragranceFamily.GreenAromatic => "سبز و آروماتیک",
        FragranceFamily.Floral => "گلی",
        FragranceFamily.Fruity => "میوه‌ای",
        FragranceFamily.Woody => "چوبی",
        FragranceFamily.Leather => "چرمی",
        FragranceFamily.Spicy => "ادویه‌ای",
        FragranceFamily.AmberOriental => "گرم و کهربایی",
        FragranceFamily.GourmandSweet => "شیرین و وانیلی",
        FragranceFamily.OudSmoky => "عود و دودی",
        FragranceFamily.MuskPowdery => "مشکی و پودری",
        _ => "متوازن"
    };

    public static string FormatOccasionFa(Occasion occasion) => occasion switch
    {
        Occasion.DailyCasual => "روزمره و کژوال",
        Occasion.OfficeWork => "محیط کار و اداری",
        Occasion.SalesMeeting => "جلسه کاری و مذاکره",
        Occasion.ExecutiveFormal => "رسمی و مدیریتی",
        Occasion.RomanticDate => "قرار عاشقانه",
        Occasion.EveningOut => "شب‌گردی و دورهمی",
        Occasion.FamilyGathering => "جمع خانوادگی",
        Occasion.WeddingSpecial => "مراسم ویژه و مجلسی",
        Occasion.SportGym => "ورزش و فعالیت بدنی",
        Occasion.TravelSummer => "سفر و هوای گرم",
        Occasion.WinterCozy => "محیط صمیمی و هوای سرد",
        Occasion.MeditationSignature => "آرامش و عطر امضا",
        _ => "استفاده عمومی"
    };

    public static IReadOnlyList<OccasionOptionDto> GetAllOccasionOptions() =>
    [
        new(Occasion.ExecutiveFormal, "رسمی و مدیریتی", "وقار بالا برای جلسات کلیدی"),
        new(Occasion.SalesMeeting, "جلسه کاری و مذاکره", "اعتمادبه‌نفس با پخش بوی کنترل‌شده"),
        new(Occasion.OfficeWork, "محیط کار و اداری", "تمیز و غیرمزاحم در فضای بسته"),
        new(Occasion.DailyCasual, "روزمره و کژوال", "سبک، شاداب و خوش‌بو"),
        new(Occasion.RomanticDate, "قرار عاشقانه", "گرم، جذاب و به‌یادماندنی"),
        new(Occasion.EveningOut, "شب‌گردی و دورهمی", "پخش بوی محسوس برای عصر و شب"),
        new(Occasion.WeddingSpecial, "مراسم ویژه و مجلسی", "لوکس و ماندگار برای مهمانی"),
        new(Occasion.FamilyGathering, "جمع خانوادگی", "صمیمی، متعادل و دلنشین"),
        new(Occasion.SportGym, "ورزش و فعالیت بدنی", "خنک، مرکباتی و پرانرژی"),
        new(Occasion.TravelSummer, "سفر و هوای گرم", "با طراوت بالا برای روزهای آفتابی"),
        new(Occasion.WinterCozy, "محیط صمیمی و هوای سرد", "گرم و آرامش‌بخش برای پاییز و زمستان"),
        new(Occasion.MeditationSignature, "آرامش و عطر امضا", "شخصی، عمیق و متمایز")
    ];

    public static IReadOnlyList<MoodFamilyOptionDto> GetAllMoodFamilyOptions() =>
    [
        new("amber-warm", "گرم و کهربایی", FragranceFamily.AmberOriental, Mood.Warm),
        new("citrus-fresh", "خنک و مرکباتی", FragranceFamily.Citrus, Mood.Fresh),
        new("aquatic-cool", "دریایی و خنک", FragranceFamily.FreshAquatic, Mood.Cool),
        new("woody-dry", "چوبی و اصیل", FragranceFamily.Woody, Mood.Dry),
        new("floral-clean", "گلی و لطیف", FragranceFamily.Floral, Mood.Clean),
        new("fruity-energetic", "میوه‌ای و شاداب", FragranceFamily.Fruity, Mood.Energetic),
        new("gourmand-sweet", "شیرین و وانیلی", FragranceFamily.GourmandSweet, Mood.Sweet),
        new("oud-dark", "عود و دودی", FragranceFamily.OudSmoky, Mood.Dark),
        new("leather-bold", "چرمی و خاص", FragranceFamily.Leather, Mood.Dark),
        new("spicy-warm", "ادویه‌ای", FragranceFamily.Spicy, Mood.Warm),
        new("musk-calm", "مشکی و پودری", FragranceFamily.MuskPowdery, Mood.Calm),
        new("green-clean", "سبز و گیاهی", FragranceFamily.GreenAromatic, Mood.Clean)
    ];

    private static int ToPercent(double score) =>
        Math.Clamp((int)Math.Round(score * 100.0, MidpointRounding.AwayFromZero), 0, 100);

    private static string FormatStrengthLabel(double score) => score switch
    {
        >= 0.78 => "بسیار بالا",
        >= 0.62 => "بالا",
        >= 0.45 => "متوسط رو به بالا",
        >= 0.30 => "متوسط",
        _ => "ملایم"
    };

    private static string BuildTemperamentTitle(FragranceVector vector)
    {
        string temp = vector.WarmthScore >= 0.60
            ? "گرم"
            : vector.FreshnessScore >= 0.60
                ? "خنک"
                : "معتدل";

        string taste = vector.SweetnessScore >= 0.58
            ? "شیرین"
            : vector.SweetnessScore <= 0.25
                ? "تلخ و خشک"
                : vector.Families.Count > 0
                    ? FormatFamilyFa(vector.Families.First())
                    : "متوازن";

        return $"{temp} و {taste}";
    }

    private static string BuildBlendProposalTitle(
        string temperament,
        IReadOnlyList<BlendProposalIngredientDto> ingredients)
    {
        var topNames = ingredients
            .OrderByDescending(i => i.SharePercent)
            .Take(2)
            .Select(i => ShortEssenceName(i.EssenceTitleFa))
            .ToList();

        return topNames.Count > 0
            ? $"ترکیب {temperament} ({string.Join(" و ", topNames)})"
            : $"ترکیب {temperament}";
    }

    private static string BuildDistinctionBadge(
        int rank,
        FragranceVector current,
        FragranceVector? hero)
    {
        if (rank == 1 || hero is null)
            return "بهترین هماهنگی با سلیقه";

        double freshDiff = current.FreshnessScore - hero.FreshnessScore;
        double warmDiff = current.WarmthScore - hero.WarmthScore;
        double sweetDiff = current.SweetnessScore - hero.SweetnessScore;

        if (freshDiff >= 0.10)
            return "خنک‌تر و باطراوت‌تر";
        if (warmDiff >= 0.10)
            return "گرم‌تر و عمیق‌تر";
        if (sweetDiff >= 0.10)
            return "شیرین‌تر و ملایم‌تر";
        if (sweetDiff <= -0.10)
            return "تلخ‌تر و جدی‌تر";

        return rank == 2 ? "نسخهٔ آرام‌تر و روزمره‌تر" : "ترکیب متمایز جایگزین";
    }

    private static string DescribeOccasionFit(Occasion occasion, FragranceVector vector) => occasion switch
    {
        Occasion.ExecutiveFormal => "وقار چوبی/کهربایی با ماندگاری مناسب جلسات رسمی",
        Occasion.SalesMeeting => "پخش بوی متعادل و حرفه‌ای برای مذاکره حضوری",
        Occasion.OfficeWork => "رایحهٔ تمیز و کنترل‌شده بدون ایجاد خستگی در محیط کار",
        Occasion.DailyCasual => "طراوت دلپذیر برای استفادهٔ راحت در طول روز",
        Occasion.RomanticDate => "گرما و جذابیت حسی بالا برای فضاهای دو نفره",
        Occasion.EveningOut => "حضور محسوس و شبانه برای دورهمی‌ها",
        Occasion.WeddingSpecial => "پخش بو و ماندگاری مجلسی برای مراسم خاص",
        Occasion.FamilyGathering => "تعادل ملایم و صمیمی مناسب جمع‌های خانوادگی",
        Occasion.SportGym => "خنکی و سبکی مناسب تحرک و فعالیت ورزشی",
        Occasion.TravelSummer => "طراوت مرکباتی/دریایی مناسب روزهای گرم",
        Occasion.WinterCozy => "گرمای دلنشین برای هوای سرد پاییز و زمستان",
        Occasion.MeditationSignature => "رایحهٔ شخصی و آرامش‌بخش برای امضای فردی",
        _ => $"هماهنگی {ToPercent(vector.LongevityScore)}٪ با این موقعیت"
    };

    private static string ShortEssenceName(string fullTitle)
    {
        const string prefix = "اسانس ";
        return fullTitle.StartsWith(prefix, StringComparison.Ordinal)
            ? fullTitle[prefix.Length..].Trim()
            : fullTitle.Trim();
    }
}
