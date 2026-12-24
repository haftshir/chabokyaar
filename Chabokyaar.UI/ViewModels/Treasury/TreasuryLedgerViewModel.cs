using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Treasury.Commands;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Queries;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.ComponentModel;
using System.Windows;
using Chabokyaar.UI.Views.Treasury;

namespace Chabokyaar.UI.ViewModels.Treasury;

public partial class TreasuryLedgerViewModel : PageViewModelBase
{
    private readonly IQueryHandler<GetTreasuryLedgerQuery, TreasuryResult<PagedResult<TreasuryLedgerRowDto>>>? _query;
    private readonly ICommandHandler<ReverseTreasuryDocumentCommand, TreasuryResult<TreasuryLedgerRowDto>>? _reverse;
    private readonly IConfirmationService? _confirmation;
    private readonly IToastService? _toast; private readonly IModuleEventBus? _events;
    [ObservableProperty] private IReadOnlyList<TreasuryEntryRow> rows = [];
    [ObservableProperty] private string search = "";
    [ObservableProperty] private int page = 1;
    public TreasuryLedgerViewModel() { if (DesignerProperties.GetIsInDesignMode(new DependencyObject())) LoadDesignData(); }
    public TreasuryLedgerViewModel(IQueryHandler<GetTreasuryLedgerQuery, TreasuryResult<PagedResult<TreasuryLedgerRowDto>>> query, ICommandHandler<ReverseTreasuryDocumentCommand, TreasuryResult<TreasuryLedgerRowDto>> reverse, IConfirmationService confirmation, IToastService toast, IModuleEventBus events) { _query = query; _reverse = reverse; _confirmation = confirmation; _toast = toast; _events = events; }
    [RelayCommand] public Task ReloadAsync() => RunSafeAsync(async token =>
    {
        if (_query is null) return;
        var result = await _query.HandleAsync(new(SearchTerm: Search, PageNumber: Page), token);
        if (!result.Succeeded || result.Value is null) throw new InvalidOperationException(result.Errors.FirstOrDefault()?.Message ?? "کاردکس در دسترس نیست.");
        Rows = result.Value.Items.Select(x => new TreasuryEntryRow(x)).ToArray(); IsEmpty = Rows.Count == 0;
    }, "خواندن کاردکس ناموفق بود.", "دوباره تلاش کنید.");
    [RelayCommand] private async Task ReverseAsync(TreasuryEntryRow? row)
    {
        if (row is null || _reverse is null || _toast is null || _events is null) return;
        var window = new ReverseTreasuryDocumentModal(); var modal = new ReverseTreasuryModalViewModel(row, _reverse, _toast, _events); modal.CloseRequested += () => { window.DialogResult = true; window.Close(); _ = ReloadAsync(); }; window.DataContext = modal; window.Owner = System.Windows.Application.Current.MainWindow; window.ShowDialog();
    }
    partial void LoadDesignData();
}
