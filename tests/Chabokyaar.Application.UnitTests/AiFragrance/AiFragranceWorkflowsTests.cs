using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.AiFragrance.Commands;
using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Chabokyaar.Application.Modules.AiFragrance.Ports;
using Chabokyaar.Application.Modules.AiFragrance.Queries;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.Application.Modules.Inventory.Fakes;
using Core.AiFragrance.Domain;
using Core.Catalog.ValueObjects;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.Application.UnitTests.AiFragrance;

public sealed class AiFragranceWorkflowsTests
{
    private static ServiceProvider CreateProvider(IAiFragranceFormulaSyncPort? syncPortOverride = null)
    {
        var services = new ServiceCollection();
        services.AddChabokyaarApplication();
        if (syncPortOverride is not null)
        {
            services.AddSingleton(syncPortOverride);
        }

        services.AddChabokyaarInMemoryFakes(
            new InMemoryInventoryOptions(RegisteredBusiness: true, CatalogAvailable: true, RichDemoData: true));
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task AtelierDashboardAndWorkshopSettingsReturnExpectedBaselineAndPersistChanges()
    {
        await using var provider = CreateProvider();

        var dashboardHandler = provider.GetRequiredService<IQueryHandler<GetAtelierDashboardQuery, AtelierDashboardDto>>();
        var dashboard = await dashboardHandler.HandleAsync(new GetAtelierDashboardQuery(), CancellationToken.None);

        Assert.Equal(9, dashboard.ReadyEssenceCount);
        Assert.Equal(10, dashboard.PerfumesWithImageCount);
        Assert.Equal(6, dashboard.SavedFormulasCount);
        Assert.Equal(12, dashboard.TotalReferencePerfumesCount);
        Assert.Equal(1, dashboard.FormulasWithShortageCount);

        var getSettingsHandler = provider.GetRequiredService<IQueryHandler<GetWorkshopSettingsQuery, WorkshopSettingsDto>>();
        var initialSettings = await getSettingsHandler.HandleAsync(new GetWorkshopSettingsQuery(), CancellationToken.None);

        Assert.Equal(30m, initialSettings.DefaultBottleGrams);
        Assert.Equal(60m, initialSettings.DefaultConcentrationPercent);
        Assert.Equal(5, initialSettings.ShareStepPercent);
        Assert.Equal(4, initialSettings.MaxEssencesInBlend);
        Assert.Equal(SearchSpeedMode.Balanced, initialSettings.SearchSpeed);
        Assert.Equal(ProposalVarietyMode.BalancedVariety, initialSettings.ProposalVariety);
        Assert.True(initialSettings.IsOfflineDatabaseReady);

        var saveSettingsHandler = provider.GetRequiredService<ICommandHandler<SaveWorkshopSettingsCommand, AiFragranceResult<WorkshopSettingsDto>>>();
        var settingsRepo = provider.GetRequiredService<IWorkshopSettingsRepository>();
        long versionBefore = (await settingsRepo.ReadAsync(CancellationToken.None)).Version;

        var invalidStep = await saveSettingsHandler.HandleAsync(
            new SaveWorkshopSettingsCommand(new WorkshopSettingsInputDto(
                DefaultBottleGrams: 30m,
                DefaultConcentrationPercent: 60m,
                ShareStepPercent: 7,
                MaxEssencesInBlend: 4,
                SearchSpeed: SearchSpeedMode.Balanced,
                ProposalVariety: ProposalVarietyMode.BalancedVariety)),
            CancellationToken.None);

        Assert.False(invalidStep.IsSuccess);
        Assert.Equal("AiFragrance.InvalidShareStepPercent", invalidStep.Error!.Code);
        Assert.Equal(versionBefore, (await settingsRepo.ReadAsync(CancellationToken.None)).Version);

        var validSave = await saveSettingsHandler.HandleAsync(
            new SaveWorkshopSettingsCommand(new WorkshopSettingsInputDto(
                DefaultBottleGrams: 50m,
                DefaultConcentrationPercent: 80m,
                ShareStepPercent: 10,
                MaxEssencesInBlend: 3,
                SearchSpeed: SearchSpeedMode.Deep,
                ProposalVariety: ProposalVarietyMode.Distinct)),
            CancellationToken.None);

        Assert.True(validSave.IsSuccess);
        Assert.Equal(50m, validSave.Value!.DefaultBottleGrams);
        Assert.Equal(10, validSave.Value.ShareStepPercent);
        Assert.Equal(SearchSpeedMode.Deep, validSave.Value.SearchSpeed);

        var resetHandler = provider.GetRequiredService<ICommandHandler<ResetWorkshopSettingsCommand, AiFragranceResult<WorkshopSettingsDto>>>();
        var resetResult = await resetHandler.HandleAsync(new ResetWorkshopSettingsCommand(), CancellationToken.None);

        Assert.True(resetResult.IsSuccess);
        Assert.Equal(30m, resetResult.Value!.DefaultBottleGrams);
        Assert.Equal(60m, resetResult.Value.DefaultConcentrationPercent);
        Assert.Equal(5, resetResult.Value.ShareStepPercent);
    }

    [Fact]
    public async Task SmartProposalReturnsRankedDecimalBlendsAndHonorsExcludedAccords()
    {
        await using var provider = CreateProvider();

        var bootstrapHandler = provider.GetRequiredService<IQueryHandler<GetSmartProposalBootstrapQuery, SmartProposalBootstrapDto>>();
        var bootstrap = await bootstrapHandler.HandleAsync(new GetSmartProposalBootstrapQuery(BasePerfumeId: 104), CancellationToken.None);

        Assert.NotNull(bootstrap.BasePerfume);
        Assert.Equal("تام فورد عود وود", bootstrap.BasePerfume!.NameFa);
        Assert.NotEmpty(bootstrap.AvailableAccords);
        Assert.Equal(12, bootstrap.AvailableOccasions.Count);

        var searchHandler = provider.GetRequiredService<IQueryHandler<SearchSmartBlendsQuery, AiFragranceResult<SmartBlendSearchResultDto>>>();
        var searchResult = await searchHandler.HandleAsync(
            new SearchSmartBlendsQuery(new SmartBlendRequestDto(
                Gender: Gender.Male,
                Season: Season.Autumn,
                Daypart: Daypart.Night,
                TargetOccasions: [Occasion.ExecutiveFormal, Occasion.SalesMeeting],
                PreferredFamilies: [FragranceFamily.Woody, FragranceFamily.Citrus],
                TargetMoods: [Mood.Warm],
                BottleGrams: 30m,
                ConcentrationPercent: 60m,
                ExcludedAccordSlugs: ["vanilla", "sweet"],
                BasePerfumeId: null,
                ProposalCount: 3)),
            CancellationToken.None);

        Assert.True(searchResult.IsSuccess);
        Assert.Null(searchResult.Value!.EmptyReason);
        Assert.Equal(3, searchResult.Value.Proposals.Count);

        var hero = searchResult.Value.Proposals[0];
        Assert.True(hero.IsHero);
        Assert.Equal(1, hero.Rank);
        Assert.Equal(18.00m, hero.TotalEssenceGrams);
        Assert.Equal(12.00m, hero.FixativeGrams);
        Assert.Equal(100, hero.Ingredients.Sum(i => i.SharePercent));
        Assert.Equal(18.00m, hero.Ingredients.Sum(i => i.Grams));
        Assert.True(hero.EstimatedPriceRials > 0m);

        var refRepo = provider.GetRequiredService<IAiFragranceReferenceRepository>();
        foreach (var proposal in searchResult.Value.Proposals)
        {
            foreach (var ingredient in proposal.Ingredients)
            {
                var refEntry = await refRepo.FindByIdAsync(ingredient.EssencePerfumeId, CancellationToken.None);
                Assert.NotNull(refEntry);
                Assert.DoesNotContain(refEntry!.Profile.Accords, a =>
                    a.AccordSlug.Equals("vanilla", StringComparison.OrdinalIgnoreCase)
                    || a.AccordSlug.Equals("sweet", StringComparison.OrdinalIgnoreCase));
            }
        }

        var impossibleRedLines = await searchHandler.HandleAsync(
            new SearchSmartBlendsQuery(new SmartBlendRequestDto(
                Gender: Gender.Male,
                Season: Season.Winter,
                Daypart: Daypart.Night,
                TargetOccasions: [],
                PreferredFamilies: [],
                TargetMoods: [],
                BottleGrams: 30m,
                ConcentrationPercent: 60m,
                ExcludedAccordSlugs: ["citrus", "woody", "amber", "sweet", "vanilla", "floral", "marine", "oud", "leather"])),
            CancellationToken.None);

        Assert.True(impossibleRedLines.IsSuccess);
        Assert.Empty(impossibleRedLines.Value!.Proposals);
        Assert.False(string.IsNullOrWhiteSpace(impossibleRedLines.Value.EmptyReason));
    }

    [Fact]
    public async Task ManualWorkbenchDetectsUnbalancedSharesNormalizesToHundredAndComputesLiveSensoryVector()
    {
        await using var provider = CreateProvider();

        var workbenchBootstrap = await provider
            .GetRequiredService<IQueryHandler<GetWorkbenchBootstrapQuery, WorkbenchBootstrapDto>>()
            .HandleAsync(new GetWorkbenchBootstrapQuery(), CancellationToken.None);

        Assert.True(workbenchBootstrap.AvailableEssences.Count >= 9);

        var analyzeHandler = provider.GetRequiredService<IQueryHandler<AnalyzeManualBlendQuery, AiFragranceResult<ManualBlendAnalysisDto>>>();
        var unbalanced = await analyzeHandler.HandleAsync(
            new AnalyzeManualBlendQuery(new AnalyzeManualBlendRequestDto(
                Parts: [new(104, 55), new(102, 30), new(103, 20)],
                BottleGrams: 50m,
                ConcentrationPercent: 40m)),
            CancellationToken.None);

        Assert.True(unbalanced.IsSuccess);
        Assert.False(unbalanced.Value!.IsBalanced);
        Assert.Equal(105, unbalanced.Value.TotalPercent);
        Assert.False(string.IsNullOrWhiteSpace(unbalanced.Value.BalanceWarningFa));

        var normalizeHandler = provider.GetRequiredService<IQueryHandler<NormalizeWorkbenchSharesQuery, IReadOnlyList<int>>>();
        var normalizedShares = await normalizeHandler.HandleAsync(
            new NormalizeWorkbenchSharesQuery([55, 30, 20], StepPercent: 5),
            CancellationToken.None);

        Assert.Equal(3, normalizedShares.Count);
        Assert.Equal(100, normalizedShares.Sum());
        Assert.All(normalizedShares, share => Assert.Equal(0, share % 5));

        var balanced = await analyzeHandler.HandleAsync(
            new AnalyzeManualBlendQuery(new AnalyzeManualBlendRequestDto(
                Parts:
                [
                    new(104, normalizedShares[0]),
                    new(102, normalizedShares[1]),
                    new(103, normalizedShares[2])
                ],
                BottleGrams: 50m,
                ConcentrationPercent: 40m)),
            CancellationToken.None);

        Assert.True(balanced.IsSuccess);
        Assert.True(balanced.Value!.IsBalanced);
        Assert.Null(balanced.Value.BalanceWarningFa);
        Assert.Equal(20.00m, balanced.Value.TotalEssenceGrams);
        Assert.Equal(30.00m, balanced.Value.FixativeGrams);
        Assert.Equal(20.00m, balanced.Value.Lines.Sum(l => l.Grams));
        Assert.NotEmpty(balanced.Value.Notes.TopNotesFa);
        Assert.NotEmpty(balanced.Value.Notes.BaseNotesFa);
        Assert.NotEmpty(balanced.Value.BestOccasions);
    }

    [Fact]
    public async Task ShowcaseTagFiltersAndPerfumeDetailGenerateReadySimilarFormulasForInStockAndOutOfStockPerfumes()
    {
        await using var provider = CreateProvider();

        var filterOptions = await provider
            .GetRequiredService<IQueryHandler<GetPerfumeShowcaseFilterOptionsQuery, PerfumeShowcaseFilterOptionsDto>>()
            .HandleAsync(new GetPerfumeShowcaseFilterOptionsQuery(), CancellationToken.None);

        Assert.Contains("Chanel", filterOptions.Brands);
        Assert.NotEmpty(filterOptions.Notes);
        Assert.NotEmpty(filterOptions.Accords);

        var showcaseHandler = provider.GetRequiredService<IQueryHandler<GetPerfumeShowcaseQuery, PagedResult<PerfumeShowcaseCardDto>>>();
        var popularOnly = await showcaseHandler.HandleAsync(
            new GetPerfumeShowcaseQuery(new PageRequest(1, 20), PopularWithImageOnly: true),
            CancellationToken.None);
        var allPerfumes = await showcaseHandler.HandleAsync(
            new GetPerfumeShowcaseQuery(new PageRequest(1, 20), PopularWithImageOnly: false),
            CancellationToken.None);

        Assert.Equal(10, popularOnly.TotalCount);
        Assert.Equal(12, allPerfumes.TotalCount);

        var tagFiltered = await showcaseHandler.HandleAsync(
            new GetPerfumeShowcaseQuery(
                Page: new PageRequest(1, 20),
                Brands: ["Chanel"],
                NoteSlugs: ["ترنج"],
                AccordSlugs: ["woody"],
                PopularWithImageOnly: true,
                GenderFilter: Gender.Female),
            CancellationToken.None);

        var singleMatch = Assert.Single(tagFiltered.Items);
        Assert.Equal(108, singleMatch.PerfumeId);
        Assert.Equal("شنل کوکو مادمازل", singleMatch.NameFa);

        var detailHandler = provider.GetRequiredService<IQueryHandler<GetPerfumeProfileDetailQuery, AiFragranceResult<PerfumeProfileDetailDto>>>();

        var outOfStockDetail = await detailHandler.HandleAsync(
            new GetPerfumeProfileDetailQuery(PerfumeId: 112),
            CancellationToken.None);

        Assert.True(outOfStockDetail.IsSuccess);
        Assert.False(outOfStockDetail.Value!.IsEssenceInStock);
        Assert.Equal(2, outOfStockDetail.Value.SimilarReadyFormulas.Count);
        Assert.All(outOfStockDetail.Value.SimilarReadyFormulas, card =>
            Assert.DoesNotContain(card.Ingredients, ing => ing.EssencePerfumeId == 112));

        var inStockDetail = await detailHandler.HandleAsync(
            new GetPerfumeProfileDetailQuery(PerfumeId: 104, DefaultBottleGrams: 30m, DefaultConcentrationPercent: 60m),
            CancellationToken.None);

        Assert.True(inStockDetail.IsSuccess);
        Assert.True(inStockDetail.Value!.IsEssenceInStock);
        Assert.False(string.IsNullOrWhiteSpace(inStockDetail.Value.UnsuitableOccasionWarningFa));
        Assert.Equal(2, inStockDetail.Value.SimilarReadyFormulas.Count);
        Assert.Contains(inStockDetail.Value.SimilarReadyFormulas[1].Ingredients, ing => ing.EssencePerfumeId == 104 && ing.SharePercent == 60);
    }

    [Fact]
    public async Task CustomerFormulasNotebookFiltersCorrectlySavesAndSyncsToCommerceSalesSearch()
    {
        await using var provider = CreateProvider();

        var formulasHandler = provider.GetRequiredService<IQueryHandler<GetCustomerFormulasQuery, PagedResult<CustomerFormulaRowDto, CustomerFormulasSummaryDto>>>();
        var shortagePage = await formulasHandler.HandleAsync(
            new GetCustomerFormulasQuery(new PageRequest(1, 20), StockFilter: FormulaStockFilter.HasShortage),
            CancellationToken.None);

        Assert.Equal(6, shortagePage.Summary.TotalFormulasCount);
        Assert.Equal(5, shortagePage.Summary.ReadyToRefillCount);
        Assert.Equal(1, shortagePage.Summary.ShortageCount);
        var shortageFormula = Assert.Single(shortagePage.Items);
        Assert.False(shortageFormula.AllInStock);
        Assert.Contains("اسانس تام فورد توسکان لدر", shortageFormula.ShortageItems);

        var previewHandler = provider.GetRequiredService<IQueryHandler<CalculateFormulaRefillPreviewQuery, AiFragranceResult<FormulaRefillPreviewDto>>>();
        var shortagePreview = await previewHandler.HandleAsync(
            new CalculateFormulaRefillPreviewQuery(shortageFormula.FormulaId, BottleGrams: 50m, ConcentrationPercent: 60m),
            CancellationToken.None);

        Assert.True(shortagePreview.IsSuccess);
        Assert.False(shortagePreview.Value!.AllInStock);
        Assert.Equal(30.00m, shortagePreview.Value.TotalEssenceGrams);
        Assert.Equal(20.00m, shortagePreview.Value.FixativeGrams);

        var refillHandler = provider.GetRequiredService<ICommandHandler<RecordFormulaRefillCommand, AiFragranceResult<CustomerFormulaRowDto>>>();
        var blockedRefill = await refillHandler.HandleAsync(
            new RecordFormulaRefillCommand(shortageFormula.FormulaId, BottleGrams: 50m, ConcentrationPercent: 60m),
            CancellationToken.None);

        Assert.False(blockedRefill.IsSuccess);
        Assert.Equal("AiFragrance.InsufficientEssenceStock", blockedRefill.Error!.Code);

        var saveHandler = provider.GetRequiredService<ICommandHandler<SaveCustomerFormulaCommand, AiFragranceResult<CustomerFormulaRowDto>>>();
        var saved = await saveHandler.HandleAsync(
            new SaveCustomerFormulaCommand(
                FormulaId: null,
                Title: "امضای بهاری تست آتلیه",
                CustomerPartyId: Guid.Parse("10000000-0000-0000-0000-000000000002"),
                CustomerName: null,
                CustomerPhone: null,
                DefaultBottleGrams: 30m,
                DefaultConcentrationPercent: 60m,
                Parts: [new FormulaPartInputDto(101, 60), new FormulaPartInputDto(103, 40)],
                SellerNote: "ثبت‌شده از تست یکپارچگی"),
            CancellationToken.None);

        Assert.True(saved.IsSuccess);
        Assert.Equal("امیر رضایی", saved.Value!.CustomerDisplayName);
        Assert.Equal(0, saved.Value.RefillCount);

        var successfulRefill = await refillHandler.HandleAsync(
            new RecordFormulaRefillCommand(saved.Value.FormulaId, BottleGrams: 30m, ConcentrationPercent: 60m),
            CancellationToken.None);

        Assert.True(successfulRefill.IsSuccess);
        Assert.Equal(1, successfulRefill.Value!.RefillCount);
        Assert.NotNull(successfulRefill.Value.LastRefilledOn);

        var catalog = await provider.GetRequiredService<ICatalogRepository>().ReadAsync(CancellationToken.None);
        var bottle = catalog.Items.First(i => i.Specification.Kind == CatalogItemKind.Bottle);
        var commerceFormulaSearch = provider.GetRequiredService<IQueryHandler<SearchAiFormulasQuery, IReadOnlyList<AiFormulaDto>>>();
        var foundInCommerce = await commerceFormulaSearch.HandleAsync(
            new SearchAiFormulasQuery(bottle.Id, "امضای بهاری تست آتلیه"),
            CancellationToken.None);

        var syncedFormula = Assert.Single(foundInCommerce);
        Assert.Equal(saved.Value.FormulaId, syncedFormula.Id);
        Assert.True(syncedFormula.IsAvailable);
    }

    [Fact]
    public async Task SyncPortFailureRollsBackFormulaSaveAndRefillWithoutMutatingNotebookState()
    {
        await using var provider = CreateProvider(new FailingFormulaSyncPort());
        var repo = provider.GetRequiredService<ICustomerFormulaRepository>();
        var stateBefore = await repo.ReadAsync(CancellationToken.None);
        var readyFormula = stateBefore.Formulas.First(f => f.Parts.All(p => p.EssencePerfumeId != 109));

        var saveHandler = provider.GetRequiredService<ICommandHandler<SaveCustomerFormulaCommand, AiFragranceResult<CustomerFormulaRowDto>>>();
        var saveAttempt = await saveHandler.HandleAsync(
            new SaveCustomerFormulaCommand(
                FormulaId: null,
                Title: "فرمول ناموفق",
                CustomerPartyId: null,
                CustomerName: null,
                CustomerPhone: null,
                DefaultBottleGrams: 30m,
                DefaultConcentrationPercent: 60m,
                Parts: [new FormulaPartInputDto(101, 50), new FormulaPartInputDto(102, 50)]),
            CancellationToken.None);

        Assert.False(saveAttempt.IsSuccess);
        Assert.Equal("AiFragrance.CatalogSyncFailed", saveAttempt.Error!.Code);

        var refillHandler = provider.GetRequiredService<ICommandHandler<RecordFormulaRefillCommand, AiFragranceResult<CustomerFormulaRowDto>>>();
        var refillAttempt = await refillHandler.HandleAsync(
            new RecordFormulaRefillCommand(readyFormula.FormulaId, BottleGrams: 30m, ConcentrationPercent: 60m),
            CancellationToken.None);

        Assert.False(refillAttempt.IsSuccess);
        Assert.Equal("AiFragrance.CatalogSyncFailed", refillAttempt.Error!.Code);

        var stateAfter = await repo.ReadAsync(CancellationToken.None);
        Assert.Equal(stateBefore.Version, stateAfter.Version);
        Assert.Equal(stateBefore.Formulas.Count, stateAfter.Formulas.Count);
        Assert.Equal(
            readyFormula.RefillCount,
            stateAfter.Formulas.Single(f => f.FormulaId == readyFormula.FormulaId).RefillCount);
    }

    private sealed class FailingFormulaSyncPort : IAiFragranceFormulaSyncPort
    {
        public Task SyncFormulaAsync(
            CustomerFormulaEntry formula,
            IReadOnlyList<ShopBulkEssenceEntry> essences,
            CancellationToken cancellationToken) =>
            throw new InvalidOperationException("شبیه‌سازی شکست پورت همگام‌سازی فرمول با فروش");
    }
}
