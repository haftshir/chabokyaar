using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Core.AiFragrance.Domain;

namespace Chabokyaar.Application.Modules.AiFragrance.Queries;

public sealed record GetAtelierDashboardQuery();

public sealed record GetSmartProposalBootstrapQuery(int? BasePerfumeId = null);

public sealed record SearchSmartBlendsQuery(SmartBlendRequestDto Request);

public sealed record GetWorkbenchBootstrapQuery();

public sealed record AnalyzeManualBlendQuery(AnalyzeManualBlendRequestDto Request);

public sealed record NormalizeWorkbenchSharesQuery(
    IReadOnlyList<int> Shares,
    int? StepPercent = null);

public sealed record GetPerfumeShowcaseFilterOptionsQuery();

public sealed record GetPerfumeShowcaseQuery(
    PageRequest Page,
    IReadOnlyList<string>? Brands = null,
    IReadOnlyList<string>? NoteSlugs = null,
    IReadOnlyList<string>? AccordSlugs = null,
    bool PopularWithImageOnly = true,
    bool InStockOnly = false,
    Gender? GenderFilter = null);

public sealed record GetPerfumeProfileDetailQuery(
    int PerfumeId,
    decimal? DefaultBottleGrams = null,
    decimal? DefaultConcentrationPercent = null);

public sealed record GetCustomerFormulasQuery(
    PageRequest Page,
    FormulaStockFilter StockFilter = FormulaStockFilter.All);

public sealed record CalculateFormulaRefillPreviewQuery(
    Guid FormulaId,
    decimal BottleGrams,
    decimal ConcentrationPercent);

public sealed record GetWorkshopSettingsQuery();
