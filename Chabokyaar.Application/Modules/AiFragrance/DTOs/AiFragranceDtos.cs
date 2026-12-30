using Chabokyaar.Application.Common;
using Core.AiFragrance.Domain;

namespace Chabokyaar.Application.Modules.AiFragrance.DTOs;

public sealed record AiFragranceResult<T>(T? Value, AppError? Error = null)
{
    public bool IsSuccess => Error is null;

    public static AiFragranceResult<T> Success(T value) => new(value, null);

    public static AiFragranceResult<T> Failure(string code, string message, string? actionHint = null) =>
        new(default, new AppError(code, message, actionHint));
}

public sealed record AtelierDashboardDto(
    int ReadyEssenceCount,
    int PerfumesWithImageCount,
    int SavedFormulasCount,
    int TotalReferencePerfumesCount = 0,
    int FormulasWithShortageCount = 0);

public sealed record WorkshopSettingsDto(
    decimal DefaultBottleGrams,
    decimal DefaultConcentrationPercent,
    int ShareStepPercent,
    int MaxEssencesInBlend,
    SearchSpeedMode SearchSpeed,
    ProposalVarietyMode ProposalVariety,
    bool IsOfflineDatabaseReady,
    int ReferencePerfumeCount,
    int ReferencePerfumesWithImageCount);

public sealed record WorkshopSettingsInputDto(
    decimal DefaultBottleGrams,
    decimal DefaultConcentrationPercent,
    int ShareStepPercent,
    int MaxEssencesInBlend,
    SearchSpeedMode SearchSpeed,
    ProposalVarietyMode ProposalVariety);

public sealed record AccordOptionDto(
    string Slug,
    string TitleFa);

public sealed record OccasionOptionDto(
    Occasion Occasion,
    string TitleFa,
    string SubtitleFa);

public sealed record MoodFamilyOptionDto(
    string Key,
    string TitleFa,
    FragranceFamily? Family,
    Mood? Mood);

public sealed record BasePerfumeBannerDto(
    int PerfumeId,
    string NameFa,
    string BrandName,
    Gender Gender,
    Season RecommendedSeason,
    Daypart RecommendedDaypart,
    IReadOnlyList<Occasion> SuggestedOccasions,
    IReadOnlyList<FragranceFamily> SuggestedFamilies,
    IReadOnlyList<Mood> SuggestedMoods);

public sealed record SmartProposalBootstrapDto(
    WorkshopSettingsDto Settings,
    IReadOnlyList<AccordOptionDto> AvailableAccords,
    BasePerfumeBannerDto? BasePerfume,
    IReadOnlyList<OccasionOptionDto> AvailableOccasions,
    IReadOnlyList<MoodFamilyOptionDto> AvailableMoodFamilies);

public sealed record SmartBlendRequestDto(
    Gender? Gender,
    Season? Season,
    Daypart? Daypart,
    IReadOnlyList<Occasion> TargetOccasions,
    IReadOnlyList<FragranceFamily> PreferredFamilies,
    IReadOnlyList<Mood> TargetMoods,
    decimal BottleGrams,
    decimal ConcentrationPercent,
    IReadOnlyList<string> ExcludedAccordSlugs,
    int? BasePerfumeId = null,
    int ProposalCount = 3);

public sealed record SensoryCharacterDto(
    int WarmthPercent,
    int FreshnessPercent,
    int SweetnessPercent,
    string LongevityLabelFa,
    string SillageLabelFa,
    int LongevityOutOfTen,
    int SillageOutOfTen,
    string TemperamentTitleFa);

public sealed record NotePyramidSummaryDto(
    IReadOnlyList<string> TopNotesFa,
    IReadOnlyList<string> HeartNotesFa,
    IReadOnlyList<string> BaseNotesFa,
    string FamilyTitleFa);

public sealed record OccasionChipDto(
    Occasion Occasion,
    string TitleFa,
    int AffinityPercent,
    string ExplanationFa);

public sealed record BlendProposalIngredientDto(
    int EssencePerfumeId,
    Guid? CatalogItemId,
    string EssenceTitleFa,
    string BrandName,
    int SharePercent,
    decimal Grams,
    decimal AvailableGrams,
    decimal PricePerGramRials,
    decimal LinePriceRials);

public sealed record BlendProposalCardDto(
    int Rank,
    bool IsHero,
    string TitleFa,
    string DistinctionBadgeFa,
    int HarmonyPercent,
    string TemperamentSummaryFa,
    string LongevityLabelFa,
    string SillageLabelFa,
    decimal BottleGrams,
    decimal ConcentrationPercent,
    decimal TotalEssenceGrams,
    decimal FixativeGrams,
    decimal EstimatedPriceRials,
    SensoryCharacterDto Character,
    IReadOnlyList<BlendProposalIngredientDto> Ingredients);

public sealed record SmartBlendSearchResultDto(
    IReadOnlyList<BlendProposalCardDto> Proposals,
    string? EmptyReason);

public sealed record ShopEssenceOptionDto(
    int EssencePerfumeId,
    Guid? CatalogItemId,
    string TitleFa,
    string BrandName,
    string DominantAccordFa,
    decimal AvailableGrams,
    decimal PricePerGramRials,
    bool IsInStock);

public sealed record WorkbenchBootstrapDto(
    WorkshopSettingsDto Settings,
    IReadOnlyList<ShopEssenceOptionDto> AvailableEssences);

public sealed record WorkbenchPartInputDto(
    int EssencePerfumeId,
    int SharePercent);

public sealed record AnalyzeManualBlendRequestDto(
    IReadOnlyList<WorkbenchPartInputDto> Parts,
    decimal BottleGrams,
    decimal ConcentrationPercent);

public sealed record WorkbenchLineCalculatedDto(
    int EssencePerfumeId,
    Guid? CatalogItemId,
    string EssenceTitleFa,
    string BrandName,
    int SharePercent,
    decimal Grams,
    decimal AvailableGrams,
    decimal PricePerGramRials,
    decimal LinePriceRials,
    bool HasSufficientStock);

public sealed record ManualBlendAnalysisDto(
    bool IsBalanced,
    int TotalPercent,
    string? BalanceWarningFa,
    decimal BottleGrams,
    decimal ConcentrationPercent,
    decimal TotalEssenceGrams,
    decimal FixativeGrams,
    decimal EstimatedPriceRials,
    int HarmonyPercent,
    IReadOnlyList<WorkbenchLineCalculatedDto> Lines,
    SensoryCharacterDto Character,
    NotePyramidSummaryDto Notes,
    IReadOnlyList<OccasionChipDto> BestOccasions);

public sealed record TagFilterOptionDto(
    string Slug,
    string TitleFa);

public sealed record PerfumeShowcaseFilterOptionsDto(
    IReadOnlyList<string> Brands,
    IReadOnlyList<TagFilterOptionDto> Notes,
    IReadOnlyList<TagFilterOptionDto> Accords);

public sealed record PerfumeShowcaseCardDto(
    int PerfumeId,
    string NameFa,
    string LatinName,
    string BrandName,
    Gender Gender,
    string GenderTitleFa,
    int? Year,
    string TemperamentAndKeyNoteFa,
    bool HasImage,
    string? ImageKey,
    bool IsEssenceInStock,
    decimal AvailableEssenceGrams,
    string StockBadgeFa,
    IReadOnlyList<string> TopAccordTitlesFa);

public sealed record PerfumeProfileDetailDto(
    int PerfumeId,
    string NameFa,
    string LatinName,
    string BrandName,
    Gender Gender,
    string GenderTitleFa,
    int? Year,
    string ShortNarrativeFa,
    bool HasImage,
    string? ImageKey,
    bool IsEssenceInStock,
    int? DirectShopEssencePerfumeId,
    decimal AvailableEssenceGrams,
    string StockStatusBadgeFa,
    string TemperamentTitleFa,
    string BestSeasonTitleFa,
    int LongevityOutOfTen,
    int SillageOutOfTen,
    SensoryCharacterDto Character,
    NotePyramidSummaryDto Notes,
    IReadOnlyList<OccasionChipDto> TopOccasions,
    string? UnsuitableOccasionWarningFa,
    decimal PreviewBottleGrams,
    decimal PreviewConcentrationPercent,
    IReadOnlyList<BlendProposalCardDto> SimilarReadyFormulas);

public sealed record FormulaPartInputDto(
    int EssencePerfumeId,
    int SharePercent);

public sealed record CustomerFormulaPartDto(
    int EssencePerfumeId,
    Guid? CatalogItemId,
    string EssenceTitleFa,
    int SharePercent,
    decimal DefaultGrams,
    decimal AvailableGrams,
    bool HasSufficientStock);

public sealed record CustomerFormulaRowDto(
    Guid FormulaId,
    string Title,
    Guid? CustomerPartyId,
    string CustomerDisplayName,
    string? CustomerPhone,
    bool IsPublicShowcase,
    decimal DefaultBottleGrams,
    decimal DefaultConcentrationPercent,
    decimal DefaultEssenceGrams,
    decimal DefaultFixativeGrams,
    decimal EstimatedPriceRials,
    IReadOnlyList<CustomerFormulaPartDto> Parts,
    string PartsSummaryFa,
    bool AllInStock,
    string StockStatusBadgeFa,
    IReadOnlyList<string> ShortageItems,
    int RefillCount,
    DateOnly? LastRefilledOn,
    DateTimeOffset UpdatedAt,
    string? SellerNote);

public sealed record CustomerFormulasSummaryDto(
    int TotalFormulasCount,
    int ReadyToRefillCount,
    int ShortageCount);

public sealed record RefillIngredientLineDto(
    int EssencePerfumeId,
    Guid? CatalogItemId,
    string EssenceTitleFa,
    int SharePercent,
    decimal RequiredGrams,
    decimal AvailableGrams,
    decimal PricePerGramRials,
    decimal LinePriceRials,
    bool HasSufficientStock);

public sealed record FormulaRefillPreviewDto(
    Guid FormulaId,
    string FormulaTitle,
    IReadOnlyList<RefillIngredientLineDto> Lines,
    decimal TotalEssenceGrams,
    decimal FixativeGrams,
    decimal TotalBottleGrams,
    decimal ConcentrationPercent,
    decimal EstimatedPriceRials,
    bool AllInStock,
    IReadOnlyList<string> ShortageItems);
