using Core.AiFragrance.Domain;

namespace Core.AiFragrance.Mapping;

public sealed record MoodProfile(double Warmth, double Sweetness, double Freshness);

public interface IAccordMoodMapper
{
    MoodProfile ComputeMood(IReadOnlyList<PerfumeAccord> accords);
    IReadOnlySet<FragranceFamily> InferFamilies(IReadOnlyList<PerfumeAccord> accords);
    IReadOnlyDictionary<Occasion, double> ComputeOccasionAffinities(
        IReadOnlyList<PerfumeAccord> accords,
        MoodProfile mood,
        double longevity,
        double sillage,
        double dayScore,
        double nightScore);
}
