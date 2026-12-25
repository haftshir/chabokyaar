using Core.Commerce.Exceptions;
using Core.Commerce.Fragrance;
using Core.Commerce.ValueObjects;
using Core.SharedKernel;

namespace Core.UnitTests.Commerce;

public sealed class FragranceSaleTests
{
    [Theory]
    [InlineData(FragranceConcentration.EauDeToilette, 1, 10, true)]
    [InlineData(FragranceConcentration.Parfum, 1, 20, true)]
    [InlineData(FragranceConcentration.EauDeToilette, 2, 20, true)]
    [InlineData(FragranceConcentration.Parfum, 2, 40, false)]
    [InlineData(FragranceConcentration.EauDeToilette, 3, 30, false)]
    public void ConcentrationAvailabilityChangesWithBottleCount(
        FragranceConcentration concentration, int count, int requiredMl, bool canSell)
    {
        var essence = NewItem();
        var bottle = NewItem();
        var fixative = NewItem();
        var batch = new FragranceBatch(50m, concentration, count);
        var stock = new Dictionary<CatalogItemId, decimal> { [essence] = 20m, [bottle] = 10m, [fixative] = 200m };

        var result = SaleAvailability.EvaluateCustomBatch(
            batch, [new EssenceRequirement(essence, batch.EssenceVolumeMl)], bottle, fixative, stock);

        Assert.Equal((decimal)requiredMl, batch.EssenceVolumeMl);
        Assert.Equal(canSell, result.CanSell);
        if (!canSell)
        {
            var shortage = Assert.Single(result.Shortages);
            Assert.Equal(StockComponent.Essence, shortage.Component);
            Assert.Equal(requiredMl - 20m, shortage.Missing);
        }
    }

    [Fact]
    public void CustomBlendReportsAllShortagesAndCombinesRepeatedEssenceDemand()
    {
        var essence = NewItem();
        var bottle = NewItem();
        var fixative = NewItem();
        var batch = new FragranceBatch(30m, FragranceConcentration.EauDeParfum, 2);
        EssenceRequirement[] requirements = [new(essence, 18m), new(essence, 18m)];
        var stock = new Dictionary<CatalogItemId, decimal> { [essence] = 30m, [bottle] = 1m, [fixative] = 21m };

        var result = SaleAvailability.EvaluateCustomBatch(batch, requirements, bottle, fixative, stock);

        Assert.False(result.CanSell);
        Assert.Equal("ادیو پرفیوم", batch.ConcentrationTitle);
        Assert.Collection(result.Shortages,
            shortage => Assert.Equal(new StockShortage(StockComponent.Essence, essence, 36m, 30m), shortage),
            shortage => Assert.Equal(new StockShortage(StockComponent.Bottle, bottle, 2m, 1m), shortage),
            shortage => Assert.Equal(new StockShortage(StockComponent.Fixative, fixative, 24m, 21m), shortage));
    }

    [Fact]
    public void PureEssenceNeedsNoFixativeAndRequiresCompleteFormulaAllocation()
    {
        var essence = NewItem();
        var bottle = NewItem();
        var batch = new FragranceBatch(10m, FragranceConcentration.PureEssence, 1);
        var stock = new Dictionary<CatalogItemId, decimal> { [essence] = 10m, [bottle] = 1m };

        Assert.True(SaleAvailability.EvaluateCustomBatch(batch, [new(essence, 10m)], bottle, null, stock).CanSell);
        Assert.Throws<CommerceDomainException>(
            () => SaleAvailability.EvaluateCustomBatch(batch, [new(essence, 9m)], bottle, null, stock));
    }

    [Fact]
    public void BestInStockQualityIsDefaultAndOtherOptionsStayVisible()
    {
        var profile = new PerfumeProfileId(Guid.NewGuid());
        EssenceCandidate[] candidates =
        [
            new(NewItem(), profile, "C", 30m),
            new(NewItem(), profile, "A", 20m),
            new(NewItem(), profile, "A++", 9m),
            new(NewItem(), profile, "B", 12m),
            new(NewItem(), profile, "A+", 10m),
            new(NewItem(), new PerfumeProfileId(Guid.NewGuid()), "A++", 100m)
        ];

        var result = EssenceSelection.Evaluate(profile, 10m, candidates);

        Assert.Equal(new[] { "A++", "A+", "A", "B", "C" }, result.Options.Select(option => option.Candidate.Quality));
        Assert.False(result.Options[0].CanSelect);
        Assert.Equal("A+", result.Default?.Candidate.Quality);
        Assert.True(result.Options[2].CanSelect);
        Assert.Null(EssenceSelection.Evaluate(profile, 31m, candidates).Default);
    }

    [Fact]
    public void PreparedBlendAvailabilityUsesOnlyItsOwnCount()
    {
        var readyBlend = NewItem();
        Assert.True(SaleAvailability.EvaluateReadyItem(readyBlend, 2, 2m).CanSell);
        var shortage = Assert.Single(SaleAvailability.EvaluateReadyItem(readyBlend, 3, 2m).Shortages);
        Assert.Equal(new StockShortage(StockComponent.ReadyItem, readyBlend, 3m, 2m), shortage);
    }

    [Fact]
    public void SuggestedPriceUsesReplacementPriceAndAppliesMarkupOnlyToEssenceWhenBlended()
    {
        var price = SalePriceSuggestion.ForBlendBottle(
            new Money(1_000_000m),
            [new EssencePriceInput(18m, new Money(1_200_000m), 15m)]);

        Assert.Equal(new Money(25_840_000m), price);
        Assert.Equal(new Money(115m), SalePriceSuggestion.ForCatalogItem(new Money(100m), 15m));
    }

    private static CatalogItemId NewItem() => new(Guid.NewGuid());
}
