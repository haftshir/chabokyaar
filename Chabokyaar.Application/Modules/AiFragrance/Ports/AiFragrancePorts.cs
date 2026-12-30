using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Core.AiFragrance.Domain;

namespace Chabokyaar.Application.Modules.AiFragrance.Ports;

public sealed record ReferencePerfumeEntry(
    PerfumeProfile Profile,
    string NameFa,
    string LatinName,
    string BrandName,
    bool HasImage,
    string? ImageKey,
    string ShortNarrativeFa);

public sealed record ShopBulkEssenceEntry(
    int EssencePerfumeId,
    Guid? CatalogItemId,
    string EssenceTitleFa,
    string BrandName,
    PerfumeProfile Profile,
    decimal AvailableGrams,
    decimal PricePerGramRials,
    bool IsActive = true);

public sealed record CustomerFormulaPartEntry(
    int EssencePerfumeId,
    int SharePercent);

public sealed record CustomerFormulaEntry(
    Guid FormulaId,
    string Title,
    Guid? CustomerPartyId,
    string? CustomerName,
    string? CustomerPhone,
    decimal DefaultBottleGrams,
    decimal DefaultConcentrationPercent,
    IReadOnlyList<CustomerFormulaPartEntry> Parts,
    int RefillCount,
    DateOnly? LastRefilledOn,
    DateTimeOffset UpdatedAt,
    string? SellerNote);

public sealed record CustomerFormulaStoreState(
    long Version,
    IReadOnlyList<CustomerFormulaEntry> Formulas);

public sealed record WorkshopSettingsState(
    long Version,
    decimal DefaultBottleGrams,
    decimal DefaultConcentrationPercent,
    int ShareStepPercent,
    int MaxEssencesInBlend,
    SearchSpeedMode SearchSpeed,
    ProposalVarietyMode ProposalVariety)
{
    public static WorkshopSettingsState CreateDefault(long version = 1) =>
        new(
            Version: version,
            DefaultBottleGrams: 30m,
            DefaultConcentrationPercent: 60m,
            ShareStepPercent: 5,
            MaxEssencesInBlend: 4,
            SearchSpeed: SearchSpeedMode.Balanced,
            ProposalVariety: ProposalVarietyMode.BalancedVariety);
}

public interface IAiFragranceReferenceRepository
{
    Task<IReadOnlyList<ReferencePerfumeEntry>> GetAllAsync(CancellationToken cancellationToken);

    Task<ReferencePerfumeEntry?> FindByIdAsync(int perfumeId, CancellationToken cancellationToken);
}

public interface IAiFragranceInventoryPort
{
    Task<IReadOnlyList<ShopBulkEssenceEntry>> GetBulkEssencesAsync(CancellationToken cancellationToken);
}

public interface ICustomerFormulaRepository
{
    Task<CustomerFormulaStoreState> ReadAsync(CancellationToken cancellationToken);

    Task<TResult> WriteAsync<TResult>(
        Func<CustomerFormulaStoreState, (CustomerFormulaStoreState NextState, TResult Result)> transaction,
        CancellationToken cancellationToken);
}

public interface IWorkshopSettingsRepository
{
    Task<WorkshopSettingsState> ReadAsync(CancellationToken cancellationToken);

    Task<TResult> WriteAsync<TResult>(
        Func<WorkshopSettingsState, (WorkshopSettingsState NextState, TResult Result)> transaction,
        CancellationToken cancellationToken);
}

public interface IAiFragranceFormulaSyncPort
{
    Task SyncFormulaAsync(
        CustomerFormulaEntry formula,
        IReadOnlyList<ShopBulkEssenceEntry> essences,
        CancellationToken cancellationToken);
}
