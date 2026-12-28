using Core.AiFragrance.Domain;
using Core.AiFragrance.Engine.Search;
using Core.AiFragrance.Engine.Vectorization;

namespace Core.AiFragrance.Ports;

public interface IBlendingEngine
{
    FragranceVector Blend(IEnumerable<(PerfumeProfile Perfume, decimal Grams)> components);

    double Score(FragranceVector profile, BlendConstraint constraint);

    IAsyncEnumerable<BlendResult> SearchBlendsAsync(
        IReadOnlyList<PerfumeProfile> inventory,
        BlendConstraint constraint,
        BlendSearchOptions options,
        CancellationToken ct = default);
}
