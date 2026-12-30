using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Chabokyaar.Application.Modules.AiFragrance.Ports;
using Chabokyaar.Application.Modules.AiFragrance.Services;

namespace Chabokyaar.Application.Modules.AiFragrance.Queries;

public sealed class GetCustomerFormulasQueryHandler(
    ICustomerFormulaRepository formulaRepository,
    IAiFragranceInventoryPort inventoryPort)
    : IQueryHandler<GetCustomerFormulasQuery, PagedResult<CustomerFormulaRowDto, CustomerFormulasSummaryDto>>
{
    public async Task<PagedResult<CustomerFormulaRowDto, CustomerFormulasSummaryDto>> HandleAsync(
        GetCustomerFormulasQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page ?? new PageRequest(1, 25);
        var state = await formulaRepository.ReadAsync(cancellationToken);
        var essences = await inventoryPort.GetBulkEssencesAsync(cancellationToken);
        var essenceLookup = essences.ToDictionary(e => e.EssencePerfumeId);

        var allRows = state.Formulas
            .OrderByDescending(f => f.UpdatedAt)
            .Select(f => AiFragrancePresentationMapper.BuildCustomerFormulaRow(f, essenceLookup))
            .ToList();

        int totalNotebookCount = allRows.Count;
        int readyCount = allRows.Count(r => r.AllInStock);
        int shortageCount = totalNotebookCount - readyCount;

        var summary = new CustomerFormulasSummaryDto(
            TotalFormulasCount: totalNotebookCount,
            ReadyToRefillCount: readyCount,
            ShortageCount: shortageCount);

        string searchTerm = AiFragrancePresentationMapper.NormalizePersian(page.SearchTerm);

        var filtered = allRows.Where(row =>
        {
            if (query.StockFilter == FormulaStockFilter.ReadyToRefill && !row.AllInStock)
                return false;

            if (query.StockFilter == FormulaStockFilter.HasShortage && row.AllInStock)
                return false;

            if (!string.IsNullOrEmpty(searchTerm))
            {
                bool matchesTitle = AiFragrancePresentationMapper.NormalizePersian(row.Title)
                    .Contains(searchTerm, StringComparison.OrdinalIgnoreCase);
                bool matchesCustomer = AiFragrancePresentationMapper.NormalizePersian(row.CustomerDisplayName)
                    .Contains(searchTerm, StringComparison.OrdinalIgnoreCase);
                bool matchesPhone = !string.IsNullOrWhiteSpace(row.CustomerPhone)
                    && row.CustomerPhone.Contains(searchTerm, StringComparison.OrdinalIgnoreCase);
                bool matchesParts = AiFragrancePresentationMapper.NormalizePersian(row.PartsSummaryFa)
                    .Contains(searchTerm, StringComparison.OrdinalIgnoreCase);

                if (!matchesTitle && !matchesCustomer && !matchesPhone && !matchesParts)
                    return false;
            }

            return true;
        }).ToList();

        var items = filtered
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToList();

        return new PagedResult<CustomerFormulaRowDto, CustomerFormulasSummaryDto>(
            Items: items,
            TotalCount: filtered.Count,
            PageNumber: page.PageNumber,
            PageSize: page.PageSize,
            Summary: summary);
    }
}

public sealed class CalculateFormulaRefillPreviewQueryHandler(
    ICustomerFormulaRepository formulaRepository,
    IAiFragranceInventoryPort inventoryPort)
    : IQueryHandler<CalculateFormulaRefillPreviewQuery, AiFragranceResult<FormulaRefillPreviewDto>>
{
    public async Task<AiFragranceResult<FormulaRefillPreviewDto>> HandleAsync(
        CalculateFormulaRefillPreviewQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.FormulaId == Guid.Empty)
            return AiFragranceResult<FormulaRefillPreviewDto>.Failure(
                "AiFragrance.InvalidFormulaId",
                "شناسهٔ فرمول مشتری نامعتبر است.");

        if (query.BottleGrams <= 0m || query.BottleGrams > 5_000m)
            return AiFragranceResult<FormulaRefillPreviewDto>.Failure(
                "AiFragrance.InvalidBottleGrams",
                "حجم شیشه برای شارژ مجدد باید بزرگ‌تر از صفر باشد.");

        if (query.ConcentrationPercent is <= 0m or > 100m)
            return AiFragranceResult<FormulaRefillPreviewDto>.Failure(
                "AiFragrance.InvalidConcentration",
                "درصد غلظت اسانس باید بین ۱ تا ۱۰۰ باشد.");

        var state = await formulaRepository.ReadAsync(cancellationToken);
        var formula = state.Formulas.FirstOrDefault(f => f.FormulaId == query.FormulaId);
        if (formula is null)
            return AiFragranceResult<FormulaRefillPreviewDto>.Failure(
                "AiFragrance.FormulaNotFound",
                "فرمول موردنظر در دفترچهٔ مشتریان یافت نشد.");

        var essences = await inventoryPort.GetBulkEssencesAsync(cancellationToken);
        var essenceLookup = essences.ToDictionary(e => e.EssencePerfumeId);

        decimal totalEssenceGrams = AiFragrancePresentationMapper.CalculateEssenceGrams(query.BottleGrams, query.ConcentrationPercent);
        decimal fixativeGrams = AiFragrancePresentationMapper.CalculateFixativeGrams(query.BottleGrams, totalEssenceGrams);
        var shares = formula.Parts.Select(p => p.SharePercent).ToList();
        var requiredGramsList = AiFragrancePresentationMapper.AllocateComponentGrams(
            totalEssenceGrams,
            shares,
            isBalanced100: shares.Sum() == 100);

        var lines = new List<RefillIngredientLineDto>(formula.Parts.Count);
        var shortages = new List<string>();
        decimal estimatedPriceRials = 0m;

        for (int i = 0; i < formula.Parts.Count; i++)
        {
            var part = formula.Parts[i];
            decimal requiredGrams = requiredGramsList[i];
            essenceLookup.TryGetValue(part.EssencePerfumeId, out var essence);

            string title = essence?.EssenceTitleFa ?? $"اسانس #{part.EssencePerfumeId}";
            decimal available = (essence is not null && essence.IsActive) ? essence.AvailableGrams : 0m;
            decimal pricePerGram = essence?.PricePerGramRials ?? 180_000m;
            decimal linePrice = Math.Round(requiredGrams * pricePerGram, 0, MidpointRounding.AwayFromZero);
            bool sufficient = essence is not null && essence.IsActive && available >= requiredGrams;

            if (!sufficient)
                shortages.Add(title);

            estimatedPriceRials += linePrice;

            lines.Add(new RefillIngredientLineDto(
                EssencePerfumeId: part.EssencePerfumeId,
                CatalogItemId: essence?.CatalogItemId,
                EssenceTitleFa: title,
                SharePercent: part.SharePercent,
                RequiredGrams: requiredGrams,
                AvailableGrams: available,
                PricePerGramRials: pricePerGram,
                LinePriceRials: linePrice,
                HasSufficientStock: sufficient));
        }

        var preview = new FormulaRefillPreviewDto(
            FormulaId: formula.FormulaId,
            FormulaTitle: formula.Title,
            Lines: lines,
            TotalEssenceGrams: totalEssenceGrams,
            FixativeGrams: fixativeGrams,
            TotalBottleGrams: query.BottleGrams,
            ConcentrationPercent: query.ConcentrationPercent,
            EstimatedPriceRials: estimatedPriceRials,
            AllInStock: shortages.Count == 0,
            ShortageItems: shortages);

        return AiFragranceResult<FormulaRefillPreviewDto>.Success(preview);
    }
}

public sealed class GetWorkshopSettingsQueryHandler(
    IWorkshopSettingsRepository settingsRepository,
    IAiFragranceReferenceRepository referenceRepository)
    : IQueryHandler<GetWorkshopSettingsQuery, WorkshopSettingsDto>
{
    public async Task<WorkshopSettingsDto> HandleAsync(
        GetWorkshopSettingsQuery query,
        CancellationToken cancellationToken = default)
    {
        var state = await settingsRepository.ReadAsync(cancellationToken);
        var references = await referenceRepository.GetAllAsync(cancellationToken);
        return AiFragrancePresentationMapper.ToSettingsDto(state, references);
    }
}
