using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Treasury.Commands;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Queries;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Treasury;

public partial class TreasuryReceiptsPaymentsViewModel : PageViewModelBase
{
    private readonly IQueryHandler<GetTreasuryReceiptsPaymentsQuery, TreasuryResult<PagedResult<TreasuryReceiptPaymentRowDto>>>? _query;
    private readonly ICommandHandler<CreateTreasuryReceiptCommand, TreasuryResult<TreasuryLedgerRowDto>>? _receipt;
    private readonly ICommandHandler<CreateTreasuryPaymentCommand, TreasuryResult<TreasuryLedgerRowDto>>? _payment;
    [ObservableProperty] private IReadOnlyList<TreasuryReceiptPaymentRow> rows = [];
    public TreasuryReceiptsPaymentsViewModel() { Loaded = true; IsEmpty = true; }
    public TreasuryReceiptsPaymentsViewModel(IQueryHandler<GetTreasuryReceiptsPaymentsQuery, TreasuryResult<PagedResult<TreasuryReceiptPaymentRowDto>>> query, ICommandHandler<CreateTreasuryReceiptCommand, TreasuryResult<TreasuryLedgerRowDto>> receipt, ICommandHandler<CreateTreasuryPaymentCommand, TreasuryResult<TreasuryLedgerRowDto>> payment) { _query = query; _receipt = receipt; _payment = payment; }
    [RelayCommand] public Task ReloadAsync() => RunSafeAsync(async token =>
    {
        if (_query is null) return;
        var result = await _query.HandleAsync(new(), token);
        if (!result.Succeeded || result.Value is null) throw new InvalidOperationException(result.Errors.FirstOrDefault()?.Message ?? "دریافت‌ها و پرداخت‌ها در دسترس نیستند.");
        Rows = result.Value.Items.Select(x => new TreasuryReceiptPaymentRow(x)).ToArray(); IsEmpty = Rows.Count == 0;
    }, "خواندن دریافت و پرداخت ناموفق بود.", "دوباره تلاش کنید.");
}
public sealed record TreasuryReceiptPaymentRow(TreasuryReceiptPaymentRowDto Source)
{
    public string Date => TreasuryUiFormatting.Date(Source.OccurredOnUtc);
    public string Kind => TreasuryUiFormatting.Kind(Source.Kind);
    public string Amount => TreasuryUiFormatting.Money(Source.AmountRials);
    public string Resource => Source.ResourceId.ToString()[..8];
    public string Party => Source.PartyId.ToString()[..8];
}
