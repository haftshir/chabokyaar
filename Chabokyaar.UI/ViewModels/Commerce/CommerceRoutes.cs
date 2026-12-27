using Core.Commerce.ValueObjects;

namespace Chabokyaar.UI.ViewModels.Commerce;

internal static class CommerceRoutes
{
    public const string Module = "commerce";
    public const string SalesNewPage = "sales/new";
    public const string SalesNew = Module + "/" + SalesNewPage;
    public const string PurchasesNewPage = "purchases/new";
    public const string PurchasesNew = Module + "/" + PurchasesNewPage;
    public const string HistoryPage = "transactions/history";
    public const string History = Module + "/" + HistoryPage;
    public const string Details = Module + "/transactions/details";
    public const string PartialReturn = Module + "/transactions/partial-return";
    public const string FullReturn = Module + "/transactions/full-return";
}

public sealed record CommerceSalesChangedEvent(Guid InvoiceId, string InvoiceNumber);

public sealed record TransactionDetailsIntent(InvoiceId InvoiceId);

public sealed record PartialTransactionReturnIntent(InvoiceId InvoiceId);

public sealed record FullTransactionReturnIntent(InvoiceId InvoiceId);
