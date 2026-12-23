using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Treasury.Commands;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Queries;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Treasury;

public partial class TreasuryLedgerViewModel : PageViewModelBase
{
    private readonly IQueryHandler<GetTreasuryLedgerQuery, TreasuryResult<PagedResult<TreasuryLedgerRowDto>>>? _query;
    private readonly ICommandHandler<ReverseTreasuryDocumentCommand, TreasuryResult<TreasuryLedgerRowDto>>? _reverse;
    private readonly IConfirmationService? _confirmation;
    [ObservableProperty] private IReadOnlyList<TreasuryEntryRow> rows = [];
    [ObservableProperty] private string search = "";
    [ObservableProperty] private int page = 1;
    public TreasuryLedgerViewModel() { Loaded = true; IsEmpty = true; }
    public TreasuryLedgerViewModel(IQueryHandler<GetTreasuryLedgerQuery, TreasuryResult<PagedResult<TreasuryLedgerRowDto>>> query, ICommandHandler<ReverseTreasuryDocumentCommand, TreasuryResult<TreasuryLedgerRowDto>> reverse, IConfirmationService confirmation) { _query = query; _reverse = reverse; _confirmation = confirmation; }
    [RelayCommand] public Task ReloadAsync() => RunSafeAsync(async token =>
    {
        if (_query is null) return;
        var result = await _query.HandleAsync(new(SearchTerm: Search, PageNumber: Page), token);
        if (!result.Succeeded || result.Value is null) throw new InvalidOperationException(result.Errors.FirstOrDefault()?.Message ?? "کاردکس در دسترس نیست.");
        Rows = result.Value.Items.Select(x => new TreasuryEntryRow(x)).ToArray(); IsEmpty = Rows.Count == 0;
    }, "خواندن کاردکس ناموفق بود.", "دوباره تلاش کنید.");
    [RelayCommand] private async Task ReverseAsync(TreasuryEntryRow? row)
    {
        if (row is null || _reverse is null || _confirmation is null || !await _confirmation.ConfirmMediumRiskAsync("معکوس‌سازی سند خزانه", $"سند {row.Description} با مبلغ {row.Amount} ریال معکوس شود؟")) return;
        var result = await _reverse.HandleAsync(new(row.Source.Id, "معکوس‌سازی از کاردکس"));
        if (!result.Succeeded) throw new InvalidOperationException(result.Errors.FirstOrDefault()?.Message ?? "معکوس‌سازی انجام نشد.");
        await ReloadAsync();
    }
}
