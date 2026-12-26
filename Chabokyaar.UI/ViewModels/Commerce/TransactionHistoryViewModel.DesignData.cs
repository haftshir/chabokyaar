using Chabokyaar.Application.Common;
using Core.Commerce.Entities;
using Core.Commerce.ValueObjects;
using Core.SharedKernel.Ids;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class TransactionHistoryViewModel
{
    partial void LoadDesignData() => _ = RefreshAsync();

    private static PagedResult<TransactionHistoryRow> CreateDesignPage(PageRequest request)
    {
        TransactionHistoryRow[] rows =
        [
            new(new(InvoiceId.New(), PartyId.New(), "مریم احمدی", InvoiceKind.Sale,
                new DateOnly(2026, 12, 26), 2_500_000m, InvoiceStatus.Confirmed)),
            new(new(InvoiceId.New(), PartyId.New(), "نازنین محمدی", InvoiceKind.Purchase,
                new DateOnly(2026, 12, 22), 11_250_000m, InvoiceStatus.Delivered))
        ];

        return new PagedResult<TransactionHistoryRow>(rows, rows.Length, request.PageNumber, request.PageSize);
    }
}
