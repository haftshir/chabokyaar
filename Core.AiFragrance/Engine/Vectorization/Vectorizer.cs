using Core.AiFragrance.Domain;
using Core.AiFragrance.Mapping;

namespace Core.AiFragrance.Engine.Vectorization;

public static class Vectorizer
{
    private const double Prior = 0.5;

    public static FragranceVector FromPerfume(PerfumeProfile p, IAccordMoodMapper moodMapper)
    {
        var v = new FragranceVector();

        // 1) Notes
        double totalWeight = 0;
        foreach (var n in p.Notes)
        {
            double tierFactor = n.Tier switch
            {
                NoteTier.Top => 0.70,
                NoteTier.Middle => 0.90,
                NoteTier.Base => 1.00,
                _ => 0.85
            };
            double rawW = n.Weight > 0 ? n.Weight / 100.0 : 1.0;
            double w = rawW * tierFactor;

            v.Notes[n.NoteId] = v.Notes.GetValueOrDefault(n.NoteId) + w;
            if (!string.IsNullOrWhiteSpace(n.NoteSlug))
                v.NoteSlugs.Add(n.NoteSlug);
            if (!string.IsNullOrWhiteSpace(n.NoteName))
                v.NoteSlugs.Add(n.NoteName);
            totalWeight += w;
        }
        if (totalWeight > 0)
        {
            foreach (var key in v.Notes.Keys.ToList())
                v.Notes[key] /= totalWeight;
        }

        // 2) Accords (fallback to NoteToAccordBootstrap when explicit accords are missing)
        var accords = p.Accords.Count > 0
            ? p.Accords
            : NoteToAccordBootstrap.InferAccordsFromNotes(p.Notes);

        double totalAccord = accords.Sum(a => a.Strength > 0 ? a.Strength : 1.0);
        if (totalAccord > 0)
        {
            foreach (var a in accords)
            {
                double s = a.Strength > 0 ? a.Strength : 1.0;
                v.Accords[a.AccordId] = v.Accords.GetValueOrDefault(a.AccordId) + (s / totalAccord);
                if (!string.IsNullOrWhiteSpace(a.AccordSlug))
                    v.AccordSlugs.Add(a.AccordSlug);
                if (!string.IsNullOrWhiteSpace(a.AccordName))
                    v.AccordSlugs.Add(a.AccordName);
            }
        }

        // 3) Qualitative scores
        v.LongevityScore = ResolveLongevity(p);
        v.SillageScore = ResolveSillage(p);

        v.WinterScore = p.Votes?.SeasonScore(Season.Winter) ?? 0.25;
        v.SpringScore = p.Votes?.SeasonScore(Season.Spring) ?? 0.25;
        v.SummerScore = p.Votes?.SeasonScore(Season.Summer) ?? 0.25;
        v.AutumnScore = p.Votes?.SeasonScore(Season.Autumn) ?? 0.25;
        v.DayScore = p.Votes?.DaypartScore(Daypart.Day) ?? 0.5;
        v.NightScore = p.Votes?.DaypartScore(Daypart.Night) ?? 0.5;
        v.MasculinityScore = p.Votes?.CommunityMasculinity ?? (p.Gender switch
        {
            Gender.Male => 0.85,
            Gender.Female => 0.15,
            _ => 0.5
        });

        // 4) Mood, Families & Occasions
        var mood = moodMapper.ComputeMood(accords);
        v.WarmthScore = mood.Warmth;
        v.SweetnessScore = mood.Sweetness;
        v.FreshnessScore = mood.Freshness;

        foreach (var fam in moodMapper.InferFamilies(accords))
            v.Families.Add(fam);

        var affinities = moodMapper.ComputeOccasionAffinities(
            accords, mood, v.LongevityScore, v.SillageScore, v.DayScore, v.NightScore);
        foreach (var (occ, score) in affinities)
            v.OccasionAffinities[occ] = score;

        return v;
    }

    private static double ResolveLongevity(PerfumeProfile p)
    {
        if (p.Votes is not null)
        {
            int total = p.Votes.Longevity1 + p.Votes.Longevity2 + p.Votes.Longevity3 + p.Votes.Longevity4 + p.Votes.Longevity5;
            if (total > 0)
            {
                double num = p.Votes.Longevity1 * 1 + p.Votes.Longevity2 * 2 + p.Votes.Longevity3 * 3 + p.Votes.Longevity4 * 4 + p.Votes.Longevity5 * 5;
                return Math.Clamp(num / (5.0 * total), 0, 1);
            }
        }
        return p.LongevityScore.HasValue ? Math.Clamp(p.LongevityScore.Value, 0, 1) : Prior;
    }

    private static double ResolveSillage(PerfumeProfile p)
    {
        if (p.Votes is not null)
        {
            int total = p.Votes.Sillage1 + p.Votes.Sillage2 + p.Votes.Sillage3 + p.Votes.Sillage4;
            if (total > 0)
            {
                double num = p.Votes.Sillage1 * 1 + p.Votes.Sillage2 * 2 + p.Votes.Sillage3 * 3 + p.Votes.Sillage4 * 4;
                return Math.Clamp(num / (4.0 * total), 0, 1);
            }
        }
        return p.SillageScore.HasValue ? Math.Clamp(p.SillageScore.Value, 0, 1) : Prior;
    }
}
