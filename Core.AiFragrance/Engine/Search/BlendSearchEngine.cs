using System.Runtime.CompilerServices;
using Core.AiFragrance.Domain;
using Core.AiFragrance.Engine.Vectorization;
using Core.AiFragrance.Mapping;
using Core.AiFragrance.Ports;

namespace Core.AiFragrance.Engine.Search;

public sealed class BlendSearchEngine : IBlendingEngine
{
    private readonly IAccordMoodMapper _moodMapper;

    public BlendSearchEngine(IAccordMoodMapper moodMapper)
    {
        _moodMapper = moodMapper;
    }

    public FragranceVector Blend(IEnumerable<(PerfumeProfile Perfume, decimal Grams)> components)
    {
        var parts = components
            .Where(c => c.Perfume is not null && c.Grams > 0m)
            .Select(c => (Vector: Vectorizer.FromPerfume(c.Perfume, _moodMapper), Grams: (double)c.Grams))
            .ToList();

        return BlendFromVectors(parts);
    }

    internal static FragranceVector BlendFromVectors(
        IReadOnlyList<(FragranceVector Vector, double Grams)> parts)
    {
        var result = new FragranceVector();
        if (parts.Count == 0) return result;

        double total = parts.Sum(p => p.Grams);
        if (total <= 0) return result;

        var occTotals = new Dictionary<Occasion, double>();

        foreach (var (v, g) in parts)
        {
            double f = g / total;

            foreach (var (k, w) in v.Notes)
                result.Notes[k] = result.Notes.GetValueOrDefault(k) + w * f;

            foreach (var (k, s) in v.Accords)
                result.Accords[k] = result.Accords.GetValueOrDefault(k) + s * f;

            foreach (var slug in v.AccordSlugs) result.AccordSlugs.Add(slug);
            foreach (var slug in v.NoteSlugs) result.NoteSlugs.Add(slug);
            foreach (var fam in v.Families) result.Families.Add(fam);

            foreach (var (occ, val) in v.OccasionAffinities)
                occTotals[occ] = occTotals.GetValueOrDefault(occ) + val * f;

            result.LongevityScore   += v.LongevityScore   * f;
            result.SillageScore     += v.SillageScore     * f;
            result.WarmthScore      += v.WarmthScore      * f;
            result.SweetnessScore   += v.SweetnessScore   * f;
            result.FreshnessScore   += v.FreshnessScore   * f;
            result.WinterScore      += v.WinterScore      * f;
            result.SpringScore      += v.SpringScore      * f;
            result.SummerScore      += v.SummerScore      * f;
            result.AutumnScore      += v.AutumnScore      * f;
            result.DayScore         += v.DayScore         * f;
            result.NightScore       += v.NightScore       * f;
            result.MasculinityScore += v.MasculinityScore * f;
        }

        foreach (var (occ, val) in occTotals)
            result.OccasionAffinities[occ] = val;

        return result;
    }

    public double Score(FragranceVector profile, BlendConstraint constraint)
    {
        double score = 1.0;
        double penalty = 0.0;

        if (constraint.Season.HasValue)
        {
            double s = constraint.Season.Value switch
            {
                Season.Winter => profile.WinterScore,
                Season.Spring => profile.SpringScore,
                Season.Summer => profile.SummerScore,
                Season.Autumn => profile.AutumnScore,
                _ => 0.25
            };
            score *= 0.45 + 0.55 * s;
        }

        if (constraint.Daypart.HasValue)
        {
            double d = constraint.Daypart.Value == Daypart.Day ? profile.DayScore : profile.NightScore;
            score *= 0.50 + 0.50 * d;
        }

        if (constraint.Gender.HasValue && constraint.Gender.Value != Gender.Unknown)
        {
            double target = constraint.Gender.Value switch
            {
                Gender.Male => 1.0,
                Gender.Female => 0.0,
                _ => 0.5
            };
            score *= 1.0 - 0.5 * Math.Abs(profile.MasculinityScore - target);
        }

        if (constraint.TargetMoods.Count > 0)
        {
            double moodScore = ComputeMoodScore(profile, constraint.TargetMoods);
            score *= 0.40 + 0.60 * moodScore;
        }

        if (constraint.TargetOccasions.Count > 0)
        {
            double occScore = constraint.TargetOccasions
                .Average(o => profile.OccasionAffinities.GetValueOrDefault(o, 0.3));
            score *= 0.45 + 0.55 * occScore;
        }

        if (constraint.PreferredFamilies.Count > 0)
        {
            int hits = constraint.PreferredFamilies.Count(profile.Families.Contains);
            double ratio = hits / (double)constraint.PreferredFamilies.Count;
            score *= 0.55 + 0.45 * ratio;
        }

        if (constraint.PreferredAccordSlugs.Count > 0)
        {
            int hits = constraint.PreferredAccordSlugs.Count(profile.AccordSlugs.Contains);
            double ratio = hits / (double)constraint.PreferredAccordSlugs.Count;
            score *= 0.50 + 0.50 * ratio;
        }

        if (constraint.PreferredNoteSlugs.Count > 0)
        {
            int hits = constraint.PreferredNoteSlugs.Count(profile.NoteSlugs.Contains);
            double ratio = hits / (double)constraint.PreferredNoteSlugs.Count;
            score *= 0.65 + 0.35 * ratio;
        }

        if (constraint.ExcludedAccordSlugs.Any(profile.AccordSlugs.Contains))
            penalty += 0.45;

        if (constraint.ExcludedNoteSlugs.Any(profile.NoteSlugs.Contains))
            penalty += 0.35;

        if (constraint.MinLongevity.HasValue && profile.LongevityScore < constraint.MinLongevity.Value)
            penalty += (constraint.MinLongevity.Value - profile.LongevityScore) * 1.4;

        if (constraint.MinSillage.HasValue && profile.SillageScore < constraint.MinSillage.Value)
            penalty += (constraint.MinSillage.Value - profile.SillageScore) * 1.1;

        if (constraint.MaxSillage.HasValue && profile.SillageScore > constraint.MaxSillage.Value)
            penalty += (profile.SillageScore - constraint.MaxSillage.Value) * 1.1;

        return Math.Max(0, score * (1.0 - Math.Min(1.0, penalty)));
    }

    public async IAsyncEnumerable<BlendResult> SearchBlendsAsync(
        IReadOnlyList<PerfumeProfile> inventory,
        BlendConstraint constraint,
        BlendSearchOptions options,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        constraint.Validate();
        if (inventory.Count < constraint.MinComponents) yield break;

        // 1) Vectorize once
        var allVectors = inventory
            .Select(p => (Perfume: p, Vector: Vectorizer.FromPerfume(p, _moodMapper)))
            .ToArray();

        // 2) Smart Candidate Pre-filtering (reduces 400+ perfumes to top focused pool)
        var pool = allVectors
            .Where(x => !constraint.ExcludedAccordSlugs.Any(x.Vector.AccordSlugs.Contains))
            .Select(x => (Item: x, BaseScore: Score(x.Vector, constraint)))
            .OrderByDescending(x => x.BaseScore)
            .Take(Math.Max(constraint.MaxComponents * 4, options.CandidatePoolSize))
            .Select(x => x.Item)
            .ToArray();

        if (pool.Length < constraint.MinComponents)
            pool = allVectors;

        var candidates = options.Strategy switch
        {
            SearchStrategy.GeneticBeam => RunGenetic(pool, constraint, options, ct),
            SearchStrategy.Greedy => RunGreedy(pool, constraint, options, ct),
            _ => RunRandom(pool, constraint, options, ct)
        };

        var diversified = SelectDiverseTopK(candidates, options.TopK, options.DiversityPenalty);

        foreach (var r in diversified)
        {
            ct.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return r;
        }
    }

    private List<BlendResult> RunGenetic(
        (PerfumeProfile Perfume, FragranceVector Vector)[] pool,
        BlendConstraint constraint,
        BlendSearchOptions options,
        CancellationToken ct)
    {
        var rng = new Random(42);
        int n = pool.Length;
        int maxC = Math.Min(n, constraint.MaxComponents);
        int minC = Math.Min(constraint.MinComponents, maxC);
        int popSize = Math.Clamp(options.PopulationSize, 8, Math.Max(8, n * 6));
        var deadline = DateTime.UtcNow.AddMilliseconds(options.MaxMilliseconds);

        var population = Enumerable.Range(0, popSize)
            .Select(_ => RandomChromosome(n, minC, maxC, constraint, rng))
            .ToList();

        var allEvaluated = new Dictionary<string, BlendResult>(StringComparer.Ordinal);

        for (int gen = 0; gen < options.Generations; gen++)
        {
            ct.ThrowIfCancellationRequested();
            if (DateTime.UtcNow > deadline) break;

            var scored = new List<(Dictionary<int, int> Chrom, BlendResult Result)>(population.Count);
            foreach (var c in population)
            {
                var res = Evaluate(c, pool, constraint);
                scored.Add((c, res));
                string key = ChromosomeKey(c);
                if (!allEvaluated.ContainsKey(key))
                    allEvaluated[key] = res;
            }

            scored.Sort((a, b) => b.Result.Score.CompareTo(a.Result.Score));
            int eliteCount = Math.Clamp(popSize / 4, 2, scored.Count);
            var elites = scored.Take(eliteCount).Select(x => x.Chrom).ToList();

            var next = new List<Dictionary<int, int>>(popSize);
            next.AddRange(elites);

            while (next.Count < popSize)
            {
                var p1 = elites[rng.Next(elites.Count)];
                var p2 = elites[rng.Next(elites.Count)];
                var child = Crossover(p1, p2, minC, maxC, constraint, rng);
                if (rng.NextDouble() < 0.2)
                    Mutate(child, n, constraint, rng);
                next.Add(child);
            }

            population = next;
        }

        return allEvaluated.Values.OrderByDescending(r => r.Score).ToList();
    }

    private List<BlendResult> RunRandom(
        (PerfumeProfile Perfume, FragranceVector Vector)[] pool,
        BlendConstraint constraint,
        BlendSearchOptions options,
        CancellationToken ct)
    {
        var rng = new Random(42);
        int maxC = Math.Min(pool.Length, constraint.MaxComponents);
        int minC = Math.Min(constraint.MinComponents, maxC);
        var seen = new Dictionary<string, BlendResult>(StringComparer.Ordinal);
        var deadline = DateTime.UtcNow.AddMilliseconds(options.MaxMilliseconds);

        for (int i = 0; i < options.SampleCount; i++)
        {
            ct.ThrowIfCancellationRequested();
            if (DateTime.UtcNow > deadline) break;

            var c = RandomChromosome(pool.Length, minC, maxC, constraint, rng);
            string key = ChromosomeKey(c);
            if (!seen.ContainsKey(key))
                seen[key] = Evaluate(c, pool, constraint);
        }

        return seen.Values.OrderByDescending(r => r.Score).ToList();
    }

    private List<BlendResult> RunGreedy(
        (PerfumeProfile Perfume, FragranceVector Vector)[] pool,
        BlendConstraint constraint,
        BlendSearchOptions options,
        CancellationToken ct)
    {
        var results = new List<BlendResult>();
        int seedCount = Math.Min(pool.Length, Math.Max(5, options.TopK));

        for (int i = 0; i < seedCount; i++)
        {
            ct.ThrowIfCancellationRequested();
            var selected = new List<int> { i };

            while (selected.Count < Math.Min(pool.Length, constraint.MaxComponents))
            {
                int bestIdx = -1;
                double bestScore = -1;
                for (int j = 0; j < pool.Length; j++)
                {
                    if (selected.Contains(j)) continue;
                    var trial = new Dictionary<int, int>();
                    int share = 100 / (selected.Count + 1);
                    foreach (var s in selected) trial[s] = share;
                    trial[j] = 100 - share * selected.Count;
                    double sc = Evaluate(trial, pool, constraint).Score;
                    if (sc > bestScore) { bestScore = sc; bestIdx = j; }
                }
                if (bestIdx < 0) break;
                selected.Add(bestIdx);
            }

            var finalChrom = QuantizeEqual(selected, constraint.ShareStepPercent);
            results.Add(Evaluate(finalChrom, pool, constraint));
        }

        return results.OrderByDescending(r => r.Score).ToList();
    }

    private BlendResult Evaluate(
        Dictionary<int, int> chromosome,
        (PerfumeProfile Perfume, FragranceVector Vector)[] pool,
        BlendConstraint constraint)
    {
        var ordered = chromosome.OrderByDescending(kv => kv.Value).ToList();
        var parts = new List<(FragranceVector, double)>(ordered.Count);
        var components = new List<BlendComponent>(ordered.Count);

        decimal assignedGrams = 0m;
        for (int i = 0; i < ordered.Count; i++)
        {
            var (idx, share) = ordered[i];
            decimal grams = i == ordered.Count - 1
                ? constraint.TotalGrams - assignedGrams
                : Math.Round(constraint.TotalGrams * share / 100m, 2, MidpointRounding.AwayFromZero);

            assignedGrams += grams;
            parts.Add((pool[idx].Vector, (double)grams));
            components.Add(new BlendComponent(pool[idx].Perfume, share, grams));
        }

        var profile = BlendFromVectors(parts);
        double score = Score(profile, constraint);

        decimal? fixative = constraint.EssenceConcentrationPercent.HasValue
            ? Math.Round(
                constraint.TotalGrams * (100m - constraint.EssenceConcentrationPercent.Value) / constraint.EssenceConcentrationPercent.Value,
                2,
                MidpointRounding.AwayFromZero)
            : null;

        return new BlendResult(components, profile, score, constraint.TotalGrams, fixative);
    }

    private static List<BlendResult> SelectDiverseTopK(
        List<BlendResult> candidates,
        int topK,
        double diversityPenalty)
    {
        var chosen = new List<BlendResult>();
        var remaining = new List<BlendResult>(candidates);

        while (chosen.Count < topK && remaining.Count > 0)
        {
            int bestIdx = 0;
            double bestAdj = double.MinValue;

            for (int i = 0; i < remaining.Count; i++)
            {
                var ids = remaining[i].Components.Select(c => c.Perfume.Id).ToHashSet();
                double maxOverlap = chosen.Count == 0
                    ? 0
                    : chosen.Max(ch =>
                    {
                        var chIds = ch.Components.Select(c => c.Perfume.Id).ToHashSet();
                        int inter = ids.Intersect(chIds).Count();
                        int union = ids.Union(chIds).Count();
                        return union == 0 ? 0 : inter / (double)union;
                    });

                double adj = remaining[i].Score * (1.0 - diversityPenalty * maxOverlap);
                if (adj > bestAdj) { bestAdj = adj; bestIdx = i; }
            }

            chosen.Add(remaining[bestIdx]);
            remaining.RemoveAt(bestIdx);
        }

        return chosen;
    }

    private static Dictionary<int, int> RandomChromosome(
        int poolSize, int minC, int maxC, BlendConstraint constraint, Random rng)
    {
        int count = rng.Next(minC, maxC + 1);
        var indices = Enumerable.Range(0, poolSize).OrderBy(_ => rng.Next()).Take(count).ToList();
        return AssignQuantizedShares(indices, constraint.ShareStepPercent, rng);
    }

    private static Dictionary<int, int> Crossover(
        Dictionary<int, int> a,
        Dictionary<int, int> b,
        int minC,
        int maxC,
        BlendConstraint constraint,
        Random rng)
    {
        var keys = a.Keys.Union(b.Keys).OrderBy(_ => rng.Next()).Take(rng.Next(minC, maxC + 1)).ToList();
        return AssignQuantizedShares(keys, constraint.ShareStepPercent, rng);
    }

    private static void Mutate(Dictionary<int, int> chrom, int poolSize, BlendConstraint constraint, Random rng)
    {
        var keys = chrom.Keys.ToList();
        if (keys.Count == 0) return;

        int replaceIdx = keys[rng.Next(keys.Count)];
        int newIdx = rng.Next(poolSize);
        if (!chrom.ContainsKey(newIdx))
        {
            int oldShare = chrom[replaceIdx];
            chrom.Remove(replaceIdx);
            chrom[newIdx] = oldShare;
        }
        else if (keys.Count >= 2)
        {
            int otherIdx = keys.First(k => k != replaceIdx);
            int step = constraint.ShareStepPercent;
            if (chrom[replaceIdx] - step >= constraint.MinSharePercent)
            {
                chrom[replaceIdx] -= step;
                chrom[otherIdx] += step;
            }
        }
    }

    private static Dictionary<int, int> AssignQuantizedShares(List<int> indices, int step, Random rng)
    {
        int totalUnits = 100 / step;
        var weights = indices.Select(_ => rng.Next(1, 5)).ToArray();
        int sumW = weights.Sum();

        var result = new Dictionary<int, int>(indices.Count);
        int assigned = 0;
        for (int i = 0; i < indices.Count - 1; i++)
        {
            int units = Math.Max(1, (int)Math.Round(weights[i] / (double)sumW * totalUnits));
            if (assigned + units > totalUnits - (indices.Count - 1 - i))
                units = Math.Max(1, totalUnits - (indices.Count - 1 - i) - assigned);
            result[indices[i]] = units * step;
            assigned += units;
        }
        result[indices[^1]] = Math.Max(step, (totalUnits - assigned) * step);
        return result;
    }

    private static Dictionary<int, int> QuantizeEqual(List<int> indices, int step)
    {
        int totalUnits = 100 / step;
        int baseUnits = Math.Max(1, totalUnits / indices.Count);
        var result = new Dictionary<int, int>(indices.Count);
        int assigned = 0;
        for (int i = 0; i < indices.Count - 1; i++)
        {
            result[indices[i]] = baseUnits * step;
            assigned += baseUnits;
        }
        result[indices[^1]] = Math.Max(step, (totalUnits - assigned) * step);
        return result;
    }

    private static string ChromosomeKey(Dictionary<int, int> c) =>
        string.Join("|", c.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}:{kv.Value}"));

    private static double ComputeMoodScore(FragranceVector p, IReadOnlyList<Mood> moods)
    {
        double sum = 0;
        foreach (var m in moods)
        {
            sum += m switch
            {
                Mood.Warm => p.WarmthScore,
                Mood.Cool => 1.0 - p.WarmthScore,
                Mood.Fresh => p.FreshnessScore,
                Mood.Sweet => p.SweetnessScore,
                Mood.Dry => 1.0 - p.SweetnessScore,
                Mood.Clean => 0.6 * p.FreshnessScore + 0.4 * (1.0 - p.SweetnessScore),
                Mood.Dark => 0.6 * p.WarmthScore + 0.4 * (1.0 - p.FreshnessScore),
                Mood.Energetic => 0.5 * p.FreshnessScore + 0.5 * p.SillageScore,
                Mood.Calm => 0.5 * (1.0 - p.SillageScore) + 0.5 * (1.0 - p.WarmthScore),
                _ => 0.5
            };
        }
        return sum / moods.Count;
    }
}
