using Core.SharedKernel;

namespace Core.AiFragrance.Domain;

public sealed record PerfumeNote(
    int NoteId,
    string NoteName,
    string NoteSlug,
    NoteTier Tier,
    double Weight);

public sealed record PerfumeAccord(
    int AccordId,
    string AccordName,
    string AccordSlug,
    double Strength);

public sealed record SimilarPerfume(
    int PerfumeId,
    int SimilarId,
    double Score,
    int Rank,
    SimilarKind Kind);

public sealed record PerfumeVotes
{
    public int Longevity1 { get; init; }
    public int Longevity2 { get; init; }
    public int Longevity3 { get; init; }
    public int Longevity4 { get; init; }
    public int Longevity5 { get; init; }

    public int Sillage1 { get; init; }
    public int Sillage2 { get; init; }
    public int Sillage3 { get; init; }
    public int Sillage4 { get; init; }

    public int GenderFemale { get; init; }
    public int GenderFemaleLean { get; init; }
    public int GenderUnisex { get; init; }
    public int GenderMaleLean { get; init; }
    public int GenderMale { get; init; }

    public int SeasonWinter { get; init; }
    public int SeasonSpring { get; init; }
    public int SeasonSummer { get; init; }
    public int SeasonAutumn { get; init; }

    public int DaypartDay { get; init; }
    public int DaypartNight { get; init; }

    public double SeasonScore(Season season)
    {
        int total = SeasonWinter + SeasonSpring + SeasonSummer + SeasonAutumn;
        if (total <= 0) return 0.25;

        int value = season switch
        {
            Season.Winter => SeasonWinter,
            Season.Spring => SeasonSpring,
            Season.Summer => SeasonSummer,
            Season.Autumn => SeasonAutumn,
            _ => 0
        };
        return value / (double)total;
    }

    public double DaypartScore(Daypart daypart)
    {
        int total = DaypartDay + DaypartNight;
        if (total <= 0) return 0.5;
        int value = daypart == Daypart.Day ? DaypartDay : DaypartNight;
        return value / (double)total;
    }

    public double CommunityMasculinity
    {
        get
        {
            int total = GenderFemale + GenderFemaleLean + GenderUnisex + GenderMaleLean + GenderMale;
            if (total <= 0) return 0.5;
            double weighted = GenderFemale * 0.0
                            + GenderFemaleLean * 0.25
                            + GenderUnisex * 0.5
                            + GenderMaleLean * 0.75
                            + GenderMale * 1.0;
            return weighted / total;
        }
    }
}

/// <summary>
/// موجودیت دامنهٔ پروفایل مرجع عطر (مستقل از طرحوارهٔ ذخیره‌سازی).
/// </summary>
public sealed class PerfumeProfile : Entity<int>
{
    public string Name { get; }
    public string Slug { get; }
    public int BrandId { get; }
    public string? BrandName { get; }
    public int? Year { get; }
    public Gender Gender { get; }
    public string? Concentration { get; }
    public string? Collection { get; }
    public double? RatingValue { get; }
    public int RatingCount { get; }
    public double? LongevityScore { get; }
    public double? SillageScore { get; }
    public PerfumeVotes? Votes { get; }
    public IReadOnlyList<PerfumeNote> Notes { get; }
    public IReadOnlyList<PerfumeAccord> Accords { get; }

    public PerfumeProfile(
        int id,
        string name,
        string slug,
        int brandId = 0,
        string? brandName = null,
        int? year = null,
        Gender gender = Gender.Unknown,
        string? concentration = null,
        string? collection = null,
        double? ratingValue = null,
        int ratingCount = 0,
        double? longevityScore = null,
        double? sillageScore = null,
        PerfumeVotes? votes = null,
        IReadOnlyList<PerfumeNote>? notes = null,
        IReadOnlyList<PerfumeAccord>? accords = null)
        : base(id)
    {
        if (id <= 0)
            throw new AiFragranceDomainException("AIF-INVALID-PERFUME-ID", "شناسه پروفایل عطر باید مثبت باشد.");
        if (string.IsNullOrWhiteSpace(name))
            throw new AiFragranceDomainException("AIF-EMPTY-PERFUME-NAME", "نام عطر نمی‌تواند خالی باشد.");
        if (string.IsNullOrWhiteSpace(slug))
            throw new AiFragranceDomainException("AIF-EMPTY-PERFUME-SLUG", "اسلاگ عطر نمی‌تواند خالی باشد.");

        Name = name.Trim();
        Slug = slug.Trim();
        BrandId = brandId;
        BrandName = brandName;
        Year = year;
        Gender = gender;
        Concentration = concentration;
        Collection = collection;
        RatingValue = ratingValue;
        RatingCount = ratingCount;
        LongevityScore = longevityScore;
        SillageScore = sillageScore;
        Votes = votes;
        Notes = notes ?? [];
        Accords = accords ?? [];
    }
}
