using Core.Commerce.Exceptions;
using Core.Commerce.ValueObjects;

namespace Core.Commerce.Fragrance;

public sealed record EssenceCandidate
{
    public EssenceCandidate(CatalogItemId itemId, PerfumeProfileId profileId, string quality, decimal availableMl)
    {
        if (itemId.Value == Guid.Empty || profileId.Value == Guid.Empty || availableMl < 0m)
            throw new CommerceDomainException("شناسهٔ قلم و پروفایل و موجودی معتبر اسانس لازم است.");

        Quality = quality?.Trim().ToUpperInvariant() ?? string.Empty;
        Rank = Quality switch
        {
            "A++" => 1,
            "A+" => 2,
            "A" => 3,
            "B" => 4,
            "C" => 5,
            _ => throw new CommerceDomainException("کیفیت اسانس باید یکی از A++، A+، A، B یا C باشد.")
        };

        ItemId = itemId;
        ProfileId = profileId;
        AvailableMl = availableMl;
    }

    public CatalogItemId ItemId { get; }
    public PerfumeProfileId ProfileId { get; }
    public string Quality { get; }
    public decimal AvailableMl { get; }
    internal int Rank { get; }
}

public sealed record EssenceOption(EssenceCandidate Candidate, decimal RequiredMl)
{
    public bool CanSelect => Candidate.AvailableMl >= RequiredMl;
}

public sealed class EssenceSelection
{
    private EssenceSelection(EssenceOption[] options)
    {
        Options = Array.AsReadOnly(options);
    }

    public IReadOnlyList<EssenceOption> Options { get; }
    public EssenceOption? Default => Options.FirstOrDefault(option => option.CanSelect);

    public static EssenceSelection Evaluate(
        PerfumeProfileId profileId, decimal requiredMl, IEnumerable<EssenceCandidate> candidates)
    {
        if (profileId.Value == Guid.Empty || requiredMl <= 0m)
            throw new CommerceDomainException("شناسهٔ پروفایل و مقدار مثبت اسانس لازم است.");

        ArgumentNullException.ThrowIfNull(candidates);
        var options = candidates
            .Where(candidate => candidate.ProfileId == profileId)
            .OrderBy(candidate => candidate.Rank)
            .Select(candidate => new EssenceOption(candidate, requiredMl))
            .ToArray();

        return new EssenceSelection(options);
    }
}
