using Core.AiFragrance.Engine.Vectorization;

namespace Core.AiFragrance.Domain;

public sealed record BlendComponent(
    PerfumeProfile Perfume,
    int SharePercent,
    decimal Grams);

public sealed record BlendResult(
    IReadOnlyList<BlendComponent> Components,
    FragranceVector Profile,
    double Score,
    decimal TotalEssenceGrams,
    decimal? FixativeGrams);
