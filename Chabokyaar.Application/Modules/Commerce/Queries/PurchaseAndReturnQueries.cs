using Core.Catalog.ValueObjects;

namespace Chabokyaar.Application.Modules.Commerce.Queries;

public sealed record GetPurchaseBootstrapQuery();

public sealed record SearchPurchaseCatalogQuery(
    CatalogItemKind CategoryKind,
    string? SearchText,
    string? BrandFilter = null);

public sealed record SearchPurchaseSuppliersQuery(
    string? SearchText,
    int Limit = 25);

public sealed record GetInvoiceForReturnQuery(
    Guid InvoiceId);
