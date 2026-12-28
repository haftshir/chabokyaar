using Core.AiFragrance.Domain;

namespace Core.AiFragrance.Mapping;

public sealed class DefaultAccordMoodMapper : IAccordMoodMapper
{
    private static readonly Dictionary<string, (double Warm, double Sweet, double Fresh, FragranceFamily Family)> AccordMap =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["citrus"]       = (0.10, 0.25, 0.95, FragranceFamily.Citrus),
            ["fresh"]        = (0.10, 0.15, 0.95, FragranceFamily.FreshAquatic),
            ["aquatic"]      = (0.05, 0.10, 0.95, FragranceFamily.FreshAquatic),
            ["marine"]       = (0.05, 0.10, 0.92, FragranceFamily.FreshAquatic),
            ["ozonic"]       = (0.05, 0.10, 0.90, FragranceFamily.FreshAquatic),
            ["green"]        = (0.15, 0.10, 0.85, FragranceFamily.GreenAromatic),
            ["aromatic"]     = (0.30, 0.15, 0.80, FragranceFamily.GreenAromatic),
            ["herbal"]       = (0.25, 0.10, 0.78, FragranceFamily.GreenAromatic),
            ["lavender"]     = (0.30, 0.20, 0.75, FragranceFamily.GreenAromatic),
            ["floral"]       = (0.35, 0.55, 0.60, FragranceFamily.Floral),
            ["white floral"] = (0.40, 0.60, 0.55, FragranceFamily.Floral),
            ["rose"]         = (0.45, 0.55, 0.50, FragranceFamily.Floral),
            ["fruity"]       = (0.30, 0.75, 0.70, FragranceFamily.Fruity),
            ["sweet"]        = (0.70, 0.95, 0.15, FragranceFamily.GourmandSweet),
            ["vanilla"]      = (0.85, 0.95, 0.10, FragranceFamily.GourmandSweet),
            ["gourmand"]     = (0.85, 0.95, 0.05, FragranceFamily.GourmandSweet),
            ["caramel"]      = (0.80, 0.95, 0.05, FragranceFamily.GourmandSweet),
            ["coffee"]       = (0.80, 0.45, 0.10, FragranceFamily.GourmandSweet),
            ["chocolate"]    = (0.85, 0.85, 0.05, FragranceFamily.GourmandSweet),
            ["amber"]        = (0.90, 0.70, 0.15, FragranceFamily.AmberOriental),
            ["balsamic"]     = (0.85, 0.60, 0.15, FragranceFamily.AmberOriental),
            ["resin"]        = (0.88, 0.55, 0.10, FragranceFamily.AmberOriental),
            ["woody"]        = (0.65, 0.20, 0.35, FragranceFamily.Woody),
            ["earthy"]       = (0.55, 0.10, 0.30, FragranceFamily.Woody),
            ["mossy"]        = (0.45, 0.10, 0.45, FragranceFamily.Woody),
            ["leather"]      = (0.75, 0.15, 0.20, FragranceFamily.Leather),
            ["suede"]        = (0.65, 0.25, 0.30, FragranceFamily.Leather),
            ["warm spicy"]   = (0.90, 0.35, 0.20, FragranceFamily.Spicy),
            ["fresh spicy"]  = (0.45, 0.15, 0.75, FragranceFamily.Spicy),
            ["spicy"]        = (0.75, 0.25, 0.35, FragranceFamily.Spicy),
            ["oud"]          = (0.92, 0.30, 0.08, FragranceFamily.OudSmoky),
            ["smoky"]        = (0.80, 0.15, 0.15, FragranceFamily.OudSmoky),
            ["tobacco"]      = (0.88, 0.45, 0.10, FragranceFamily.OudSmoky),
            ["musky"]        = (0.50, 0.35, 0.55, FragranceFamily.MuskPowdery),
            ["powdery"]      = (0.50, 0.55, 0.45, FragranceFamily.MuskPowdery),
            ["iris"]         = (0.45, 0.40, 0.50, FragranceFamily.MuskPowdery)
        };

    public MoodProfile ComputeMood(IReadOnlyList<PerfumeAccord> accords)
    {
        if (accords.Count == 0)
            return new MoodProfile(0.5, 0.5, 0.5);

        double total = 0, w = 0, s = 0, f = 0;
        foreach (var a in accords)
        {
            double weight = a.Strength > 0 ? a.Strength : 1.0;
            if (TryMatch(a.AccordName, a.AccordSlug, out var entry))
            {
                w += entry.Warm * weight;
                s += entry.Sweet * weight;
                f += entry.Fresh * weight;
                total += weight;
            }
        }

        if (total <= 0)
            return new MoodProfile(0.5, 0.5, 0.5);

        return new MoodProfile(
            Math.Clamp(w / total, 0, 1),
            Math.Clamp(s / total, 0, 1),
            Math.Clamp(f / total, 0, 1));
    }

    public IReadOnlySet<FragranceFamily> InferFamilies(IReadOnlyList<PerfumeAccord> accords)
    {
        var result = new HashSet<FragranceFamily>();
        foreach (var a in accords)
        {
            if (TryMatch(a.AccordName, a.AccordSlug, out var entry))
                result.Add(entry.Family);
        }
        return result;
    }

    public IReadOnlyDictionary<Occasion, double> ComputeOccasionAffinities(
        IReadOnlyList<PerfumeAccord> accords,
        MoodProfile mood,
        double longevity,
        double sillage,
        double dayScore,
        double nightScore)
    {
        var families = InferFamilies(accords);
        double HasAny(params FragranceFamily[] targets) =>
            targets.Any(families.Contains) ? 1.0 : 0.0;

        return new Dictionary<Occasion, double>
        {
            [Occasion.DailyCasual] = Clamp01(
                0.35 * mood.Freshness + 0.25 * (1.0 - Math.Abs(sillage - 0.45)) + 0.25 * dayScore + 0.15 * HasAny(FragranceFamily.Citrus, FragranceFamily.MuskPowdery, FragranceFamily.Fruity)),

            [Occasion.OfficeWork] = Clamp01(
                0.30 * mood.Freshness + 0.25 * (1.0 - Math.Max(0, sillage - 0.55)) + 0.25 * dayScore + 0.20 * HasAny(FragranceFamily.GreenAromatic, FragranceFamily.Woody, FragranceFamily.MuskPowdery, FragranceFamily.Citrus)),

            [Occasion.SalesMeeting] = Clamp01(
                0.25 * HasAny(FragranceFamily.Woody, FragranceFamily.Leather, FragranceFamily.GreenAromatic, FragranceFamily.Spicy) +
                0.25 * longevity +
                0.25 * (1.0 - Math.Abs(sillage - 0.55)) +
                0.25 * (0.6 * dayScore + 0.4 * mood.Freshness)),

            [Occasion.ExecutiveFormal] = Clamp01(
                0.30 * HasAny(FragranceFamily.Leather, FragranceFamily.Woody, FragranceFamily.OudSmoky, FragranceFamily.AmberOriental) +
                0.25 * longevity +
                0.25 * (1.0 - Math.Abs(mood.Sweetness - 0.30)) +
                0.20 * (0.5 * mood.Warmth + 0.5 * sillage)),

            [Occasion.RomanticDate] = Clamp01(
                0.30 * mood.Warmth +
                0.25 * mood.Sweetness +
                0.25 * nightScore +
                0.20 * HasAny(FragranceFamily.AmberOriental, FragranceFamily.GourmandSweet, FragranceFamily.Floral, FragranceFamily.Leather, FragranceFamily.Spicy)),

            [Occasion.EveningOut] = Clamp01(
                0.30 * nightScore +
                0.25 * sillage +
                0.25 * mood.Warmth +
                0.20 * HasAny(FragranceFamily.Spicy, FragranceFamily.OudSmoky, FragranceFamily.AmberOriental, FragranceFamily.GourmandSweet)),

            [Occasion.FamilyGathering] = Clamp01(
                0.30 * (1.0 - Math.Max(0, sillage - 0.6)) +
                0.25 * (0.5 * mood.Warmth + 0.5 * mood.Freshness) +
                0.25 * HasAny(FragranceFamily.Floral, FragranceFamily.MuskPowdery, FragranceFamily.Woody, FragranceFamily.GourmandSweet) +
                0.20 * longevity),

            [Occasion.WeddingSpecial] = Clamp01(
                0.30 * longevity +
                0.25 * sillage +
                0.25 * nightScore +
                0.20 * HasAny(FragranceFamily.OudSmoky, FragranceFamily.AmberOriental, FragranceFamily.Floral, FragranceFamily.Leather, FragranceFamily.Spicy)),

            [Occasion.SportGym] = Clamp01(
                0.45 * mood.Freshness +
                0.25 * (1.0 - mood.Warmth) +
                0.20 * (1.0 - Math.Max(0, sillage - 0.5)) +
                0.10 * HasAny(FragranceFamily.FreshAquatic, FragranceFamily.Citrus, FragranceFamily.GreenAromatic)),

            [Occasion.TravelSummer] = Clamp01(
                0.45 * mood.Freshness +
                0.25 * dayScore +
                0.15 * (1.0 - mood.Sweetness) +
                0.15 * HasAny(FragranceFamily.FreshAquatic, FragranceFamily.Citrus, FragranceFamily.Fruity)),

            [Occasion.WinterCozy] = Clamp01(
                0.40 * mood.Warmth +
                0.30 * mood.Sweetness +
                0.15 * longevity +
                0.15 * HasAny(FragranceFamily.GourmandSweet, FragranceFamily.AmberOriental, FragranceFamily.OudSmoky, FragranceFamily.Spicy)),

            [Occasion.MeditationSignature] = Clamp01(
                0.35 * HasAny(FragranceFamily.MuskPowdery, FragranceFamily.Woody, FragranceFamily.GreenAromatic) +
                0.25 * (1.0 - Math.Abs(sillage - 0.35)) +
                0.20 * (1.0 - mood.Sweetness) +
                0.20 * (0.5 * mood.Freshness + 0.5 * mood.Warmth))
        };
    }

    private static bool TryMatch(
        string name,
        string slug,
        out (double Warm, double Sweet, double Fresh, FragranceFamily Family) entry)
    {
        if (AccordMap.TryGetValue(name, out entry) || AccordMap.TryGetValue(slug, out entry))
            return true;

        foreach (var (key, val) in AccordMap)
        {
            if (name.Contains(key, StringComparison.OrdinalIgnoreCase) ||
                slug.Contains(key, StringComparison.OrdinalIgnoreCase))
            {
                entry = val;
                return true;
            }
        }

        entry = default;
        return false;
    }

    private static double Clamp01(double v) => Math.Clamp(v, 0, 1);
}
