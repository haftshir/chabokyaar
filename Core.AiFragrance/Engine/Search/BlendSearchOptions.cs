namespace Core.AiFragrance.Engine.Search;

public sealed class BlendSearchOptions
{
    public int TopK { get; init; } = 15;
    public int CandidatePoolSize { get; init; } = 60;
    public SearchStrategy Strategy { get; init; } = SearchStrategy.GeneticBeam;
    public int PopulationSize { get; init; } = 160;
    public int Generations { get; init; } = 45;
    public int SampleCount { get; init; } = 8_000;
    public int MaxMilliseconds { get; init; } = 3_000;
    public double DiversityPenalty { get; init; } = 0.12;
}

public enum SearchStrategy
{
    GeneticBeam,
    RandomSample,
    Greedy
}
