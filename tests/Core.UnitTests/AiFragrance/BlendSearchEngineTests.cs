using Core.AiFragrance.Domain;
using Core.AiFragrance.Engine.Search;
using Core.AiFragrance.Engine.Vectorization;
using Core.AiFragrance.Mapping;

namespace Core.UnitTests.AiFragrance;

public sealed class BlendSearchEngineTests
{
    private readonly DefaultAccordMoodMapper _mapper = new();

    private static PerfumeProfile MakePerfume(
        int id,
        string name,
        Gender gender,
        (string Slug, double Strength)[] accords,
        (int NoteId, string Slug, NoteTier Tier)[] notes,
        PerfumeVotes? votes = null)
    {
        return new PerfumeProfile(
            id: id,
            name: name,
            slug: name.ToLowerInvariant().Replace(' ', '-'),
            gender: gender,
            longevityScore: 0.8,
            sillageScore: 0.65,
            votes: votes,
            notes: notes.Select(n => new PerfumeNote(n.NoteId, n.Slug, n.Slug, n.Tier, 100)).ToList(),
            accords: accords.Select((a, idx) => new PerfumeAccord(idx + 1, a.Slug, a.Slug, a.Strength)).ToList());
    }

    [Fact]
    public void PerfumeProfile_WithInvalidId_ThrowsAiFragranceDomainException()
    {
        var ex = Assert.Throws<AiFragranceDomainException>(() =>
            new PerfumeProfile(0, "Test", "test"));

        Assert.Equal("AIF-INVALID-PERFUME-ID", ex.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void BlendConstraint_WithNonPositiveTotalGrams_ThrowsAiFragranceDomainException(decimal totalGrams)
    {
        var constraint = new BlendConstraint { TotalGrams = totalGrams };
        var ex = Assert.Throws<AiFragranceDomainException>(() => constraint.Validate());
        Assert.Equal("AIF-INVALID-GRAMS", ex.Code);
    }

    [Fact]
    public void BlendConstraint_WithInvalidConcentration_ThrowsAiFragranceDomainException()
    {
        var constraint = new BlendConstraint { EssenceConcentrationPercent = 120m };
        var ex = Assert.Throws<AiFragranceDomainException>(() => constraint.Validate());
        Assert.Equal("AIF-INVALID-CONCENTRATION", ex.Code);
    }

    [Fact]
    public void Vectorizer_InfersFamiliesMoodAndOccasions()
    {
        var sauvage = MakePerfume(
            1,
            "Sauvage",
            Gender.Male,
            [("fresh spicy", 90), ("citrus", 80), ("amber", 50)],
            [(1, "bergamot", NoteTier.Top), (2, "ambroxan", NoteTier.Base)]);

        var vec = Vectorizer.FromPerfume(sauvage, _mapper);

        Assert.Contains(FragranceFamily.Spicy, vec.Families);
        Assert.Contains(FragranceFamily.Citrus, vec.Families);
        Assert.True(vec.FreshnessScore > 0.5);
        Assert.True(vec.OccasionAffinities.ContainsKey(Occasion.SalesMeeting));
    }

    [Fact]
    public async Task SearchBlendsAsync_CalculatesExactDecimalGramsAndFixative()
    {
        var inventory = new List<PerfumeProfile>
        {
            MakePerfume(1, "Aventus", Gender.Male, [("fruity", 85), ("smoky", 70), ("leather", 55)], [(1, "pineapple", NoteTier.Top), (2, "birch", NoteTier.Base)],
                new PerfumeVotes { SeasonWinter = 40, SeasonAutumn = 40, DaypartNight = 60, DaypartDay = 40 }),
            MakePerfume(2, "Sauvage", Gender.Male, [("fresh spicy", 90), ("citrus", 75)], [(3, "bergamot", NoteTier.Top), (4, "ambroxan", NoteTier.Base)],
                new PerfumeVotes { SeasonWinter = 30, SeasonSpring = 30, DaypartDay = 60, DaypartNight = 40 }),
            MakePerfume(3, "Tuscan Leather", Gender.Unisex, [("leather", 95), ("smoky", 60)], [(5, "leather", NoteTier.Base), (6, "raspberry", NoteTier.Top)],
                new PerfumeVotes { SeasonWinter = 80, DaypartNight = 80 }),
            MakePerfume(4, "Vanilla Bomb", Gender.Female, [("vanilla", 95), ("sweet", 90)], [(7, "vanilla", NoteTier.Base)],
                new PerfumeVotes { SeasonWinter = 70, DaypartNight = 80 })
        };

        var engine = new BlendSearchEngine(_mapper);
        var constraint = new BlendConstraint
        {
            Season = Season.Winter,
            PreferredAccordSlugs = ["leather"],
            ExcludedAccordSlugs = ["vanilla"],
            TargetOccasions = [Occasion.RomanticDate],
            TargetMoods = [Mood.Cool],
            TotalGrams = 20m,
            EssenceConcentrationPercent = 25m, // 25% essence => 20g essence + 60g fixative
            MinComponents = 2,
            MaxComponents = 3
        };

        var options = new BlendSearchOptions
        {
            TopK = 3,
            Strategy = SearchStrategy.GeneticBeam,
            Generations = 15,
            PopulationSize = 24
        };

        var results = new List<BlendResult>();
        await foreach (var item in engine.SearchBlendsAsync(inventory, constraint, options))
            results.Add(item);

        Assert.NotEmpty(results);
        var top = results[0];
        Assert.Equal(20m, top.TotalEssenceGrams);
        Assert.Equal(20m, top.Components.Sum(c => c.Grams));
        Assert.Equal(60m, top.FixativeGrams);
        Assert.DoesNotContain(top.Components, c => c.Perfume.Id == 4);
    }

    [Fact]
    public void Vectorizer_WithPersianNotesOnly_BootstrapsAccordsAndMapsMoods()
    {
        var persianPerfume = new PerfumeProfile(
            id: 10,
            name: "عطر چرم خنک",
            slug: "cool-leather",
            gender: Gender.Male,
            notes:
            [
                new PerfumeNote(1, "ترنج", "ترنج", NoteTier.Top, 90),
                new PerfumeNote(2, "فلفل صورتی", "فلفل-صورتی", NoteTier.Middle, 80),
                new PerfumeNote(3, "چرم", "چرم", NoteTier.Base, 100)
            ]);

        var vec = Vectorizer.FromPerfume(persianPerfume, _mapper);

        Assert.Contains(FragranceFamily.Citrus, vec.Families);
        Assert.Contains(FragranceFamily.Spicy, vec.Families);
        Assert.Contains(FragranceFamily.Leather, vec.Families);
        Assert.Contains("چرمی", vec.AccordSlugs);
        Assert.Contains("ترنج", vec.NoteSlugs);
    }
}
