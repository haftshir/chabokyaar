namespace Core.Catalog.ValueObjects;

public enum NoteTier { Unspecified, Top, Middle, Base }

public sealed record FragranceNote(
    string Name, NoteTier Tier, decimal? Weight = null, long? ExternalId = null, string? Slug = null);

public sealed record FragranceAccord(
    string Name, decimal? Strength = null, long? ExternalId = null, string? Slug = null);

public sealed record SimilarFragrance(long ExternalProductId, decimal Score, long Rank, string? Kind);

public sealed record FragranceSource(long ExternalProductId, string BrandName)
{
    public string? ProductSlug { get; init; }
    public long? BrandExternalId { get; init; }
    public string? BrandSlug { get; init; }
}

public sealed record FragranceDetails
{
    public string? Collection { get; init; }
    public long? Year { get; init; }
    public string? Gender { get; init; }
    public string? Concentration { get; init; }
    public string? Description { get; init; }
    public decimal? RatingValue { get; init; }
    public long? RatingCount { get; init; }
    public decimal? LongevityScore { get; init; }
    public decimal? SillageScore { get; init; }
    public decimal? PriceValue { get; init; }
    public FragranceVotes? Votes { get; init; }
}

public sealed record FragranceVotes
{
    public long? Longevity1 { get; init; }
    public long? Longevity2 { get; init; }
    public long? Longevity3 { get; init; }
    public long? Longevity4 { get; init; }
    public long? Longevity5 { get; init; }
    public long? Sillage1 { get; init; }
    public long? Sillage2 { get; init; }
    public long? Sillage3 { get; init; }
    public long? Sillage4 { get; init; }
    public long? PriceValue1 { get; init; }
    public long? PriceValue2 { get; init; }
    public long? PriceValue3 { get; init; }
    public long? PriceValue4 { get; init; }
    public long? PriceValue5 { get; init; }
    public long? Female { get; init; }
    public long? FemaleLean { get; init; }
    public long? Unisex { get; init; }
    public long? MaleLean { get; init; }
    public long? Male { get; init; }
    public long? Winter { get; init; }
    public long? Spring { get; init; }
    public long? Summer { get; init; }
    public long? Autumn { get; init; }
    public long? Day { get; init; }
    public long? Night { get; init; }
}
