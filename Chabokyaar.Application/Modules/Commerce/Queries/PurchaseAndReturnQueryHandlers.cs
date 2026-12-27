using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Chabokyaar.Application.Modules.Commerce.Services;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Treasury.Ports;
using Core.Catalog.ValueObjects;

namespace Chabokyaar.Application.Modules.Commerce.Queries;

public sealed class GetPurchaseBootstrapQueryHandler(
    IInventoryRepository inventoryRepository,
    ITreasuryRepository treasuryRepository,
    ICommerceSettingsReader settingsReader,
    TimeProvider timeProvider) : IQueryHandler<GetPurchaseBootstrapQuery, PurchaseBootstrapDto>
{
    public async Task<PurchaseBootstrapDto> HandleAsync(
        GetPurchaseBootstrapQuery query,
        CancellationToken cancellationToken)
    {
        var inventory = await inventoryRepository.ReadAsync(cancellationToken);
        var treasury = await treasuryRepository.ReadAsync(cancellationToken);
        var settings = await settingsReader.ReadAsync(cancellationToken);

        var defaultPurchaseWarehouseId = settings.DefaultPurchaseWarehouseId
            ?? inventory.Defaults.PurchaseId
            ?? inventory.Warehouses.Values.FirstOrDefault(w => w.IsActive && w.Code != SalesPricingHelper.CustomerVirtualWarehouseCode)?.Id;

        var warehouses = inventory.Warehouses.Values
            .Where(w => w.IsActive && w.Code != SalesPricingHelper.CustomerVirtualWarehouseCode)
            .OrderBy(w => w.Name)
            .Select(w => new PurchaseWarehouseOptionDto(
                w.Id,
                w.Code,
                w.Name,
                w.Id == defaultPurchaseWarehouseId))
            .ToList();

        var treasuryAccounts = treasury.Resources.Values
            .Where(r => r.IsActive)
            .OrderBy(r => r.Kind)
            .ThenBy(r => r.Title)
            .Select(r => new PurchaseTreasuryAccountOptionDto(r.Id, r.Kind, r.Title, r.BalanceRials, r.IsDefault))
            .ToList();

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var suggestedNumber = $"P-1405-{Random.Shared.Next(100, 999)}";

        return new PurchaseBootstrapDto(
            suggestedNumber,
            today,
            defaultPurchaseWarehouseId,
            warehouses,
            treasuryAccounts);
    }
}

public sealed class SearchPurchaseCatalogQueryHandler(
    ICatalogRepository catalogRepository,
    IInventoryRepository inventoryRepository,
    ICommerceSettingsReader settingsReader) : IQueryHandler<SearchPurchaseCatalogQuery, IReadOnlyList<PurchaseCatalogItemDto>>
{
    public async Task<IReadOnlyList<PurchaseCatalogItemDto>> HandleAsync(
        SearchPurchaseCatalogQuery query,
        CancellationToken cancellationToken)
    {
        var catalog = await catalogRepository.ReadAsync(cancellationToken);
        var inventory = await inventoryRepository.ReadAsync(cancellationToken);
        var settings = await settingsReader.ReadAsync(cancellationToken);

        var warehouseId = settings.DefaultPurchaseWarehouseId
            ?? inventory.Defaults.PurchaseId
            ?? Guid.Empty;

        var term = NormalizePersian(query.SearchText);
        var brandFilter = NormalizePersian(query.BrandFilter);

        var results = new List<PurchaseCatalogItemDto>();
        foreach (var item in catalog.Items.Where(i => i.IsActive && i.Specification.Kind == query.CategoryKind))
        {
            var spec = item.Specification;
            var brandName = catalog.Fragrances.FirstOrDefault(f => f.Id == spec.FragranceProfileId)?.Brand
                ?? catalog.Products.FirstOrDefault(p => p.Id == spec.ProductProfileId)?.Brand
                ?? spec.FixativeBrand
                ?? "بدون برند";

            if (!string.IsNullOrWhiteSpace(term))
            {
                var matchesTitle = NormalizePersian(item.Title).Contains(term, StringComparison.OrdinalIgnoreCase);
                var matchesBrand = NormalizePersian(brandName).Contains(term, StringComparison.OrdinalIgnoreCase);
                if (!matchesTitle && !matchesBrand)
                    continue;
            }

            if (!string.IsNullOrWhiteSpace(brandFilter) &&
                !NormalizePersian(brandName).Contains(brandFilter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var stock = warehouseId == Guid.Empty
                ? 0m
                : SalesPricingHelper.GetAvailableStock(inventory, warehouseId, item.Id);

            var unitTitle = item.Unit == CatalogUnit.Counted ? "عدد" : "گرم";

            results.Add(new PurchaseCatalogItemDto(
                item.Id,
                item.Title,
                brandName,
                spec.Kind,
                unitTitle,
                spec.EssenceQuality,
                stock,
                item.ReplacementPrice.Rials,
                item.IsActive));
        }

        return results;
    }

    private static string NormalizePersian(string? input) =>
        (input ?? string.Empty).Trim().Replace('ي', 'ی').Replace('ك', 'ک');
}

public sealed class SearchPurchaseSuppliersQueryHandler(
    IPurchaseSupplierRepository suppliers) : IQueryHandler<SearchPurchaseSuppliersQuery, IReadOnlyList<PurchaseSupplierCardDto>>
{
    public Task<IReadOnlyList<PurchaseSupplierCardDto>> HandleAsync(
        SearchPurchaseSuppliersQuery query,
        CancellationToken cancellationToken) =>
        suppliers.SearchAsync(query.SearchText, query.Limit, cancellationToken);
}

public sealed class GetInvoiceForReturnQueryHandler(
    ICommerceInvoiceStore invoiceStore) : IQueryHandler<GetInvoiceForReturnQuery, SalesResult<ReturnInvoiceDetailDto>>
{
    public async Task<SalesResult<ReturnInvoiceDetailDto>> HandleAsync(
        GetInvoiceForReturnQuery query,
        CancellationToken cancellationToken)
    {
        var stored = await invoiceStore.FindByIdAsync(query.InvoiceId, cancellationToken);
        if (stored is null)
            return SalesResult<ReturnInvoiceDetailDto>.Failure("Commerce.InvoiceNotFound", "فاکتور مورد نظر یافت نشد.");

        var inv = stored.Invoice;
        var lines = inv.Lines.Select(line =>
        {
            var prevReturned = stored.ReturnedQuantitiesByLine.GetValueOrDefault(line.Id);
            var remaining = Math.Max(0m, line.Quantity - prevReturned);
            var isBlend = stored.FragranceBlendLineFlags.GetValueOrDefault(line.Id);

            return new ReturnSourceLineDto(
                line.Id,
                line.CatalogItemId.Value,
                line.ItemTitleSnapshot,
                line.UnitTitleSnapshot,
                line.Quantity,
                prevReturned,
                remaining,
                line.UnitPrice.Rials,
                line.Total.Rials,
                isBlend);
        }).ToList();

        return SalesResult<ReturnInvoiceDetailDto>.Success(new ReturnInvoiceDetailDto(
            inv.Id.Value,
            stored.InvoiceNumber,
            inv.Kind,
            inv.Status,
            inv.Party.Id.Value,
            inv.Party.DisplayName,
            inv.Party.IsWalkIn,
            stored.InvoiceDate,
            inv.Subtotal.Rials,
            inv.DiscountAmount.Rials,
            inv.TaxAmount.Rials,
            inv.TotalPayable.Rials,
            stored.HasUnclearedCheque,
            lines));
    }
}
