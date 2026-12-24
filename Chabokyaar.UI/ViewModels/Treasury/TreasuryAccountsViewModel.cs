using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Treasury.Commands;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Queries;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows;
using System.ComponentModel;
using Chabokyaar.UI.Views.Treasury;

namespace Chabokyaar.UI.ViewModels.Treasury;

public partial class TreasuryAccountsViewModel : PageViewModelBase
{
    private readonly IQueryHandler<GetTreasuryAccountsQuery, TreasuryResult<PagedResult<TreasuryResourceDto>>>? _query;
    private readonly ICommandHandler<SetTreasuryResourceActiveCommand, TreasuryResult<TreasuryResourceDto>>? _active;
    private readonly IToastService? _toast;
    private readonly IModuleEventBus? _events;
    private readonly ICommandHandler<SaveCashBoxCommand, TreasuryResult<TreasuryResourceDto>>? _cashBox;
    private readonly ICommandHandler<SaveBankAccountCommand, TreasuryResult<TreasuryResourceDto>>? _bank;
    private readonly ICommandHandler<SavePosTerminalCommand, TreasuryResult<TreasuryResourceDto>>? _pos;
    private readonly ICommandHandler<SavePaymentGatewayCommand, TreasuryResult<TreasuryResourceDto>>? _gateway;
    [ObservableProperty] private string search = "";
    [ObservableProperty] private bool activeOnly;
    [ObservableProperty] private IReadOnlyList<TreasuryResourceRow> rows = [];
    public TreasuryAccountsViewModel() { if (DesignerProperties.GetIsInDesignMode(new DependencyObject())) LoadDesignData(); }
    public TreasuryAccountsViewModel(IQueryHandler<GetTreasuryAccountsQuery, TreasuryResult<PagedResult<TreasuryResourceDto>>> query, ICommandHandler<SetTreasuryResourceActiveCommand, TreasuryResult<TreasuryResourceDto>> active, IToastService toast, IModuleEventBus events,
        ICommandHandler<SaveCashBoxCommand, TreasuryResult<TreasuryResourceDto>> cashBox, ICommandHandler<SaveBankAccountCommand, TreasuryResult<TreasuryResourceDto>> bank,
        ICommandHandler<SavePosTerminalCommand, TreasuryResult<TreasuryResourceDto>> pos, ICommandHandler<SavePaymentGatewayCommand, TreasuryResult<TreasuryResourceDto>> gateway) { _query = query; _active = active; _toast = toast; _events = events; _cashBox = cashBox; _bank = bank; _pos = pos; _gateway = gateway; }
    [RelayCommand] public Task ReloadAsync() => RunSafeAsync(async token =>
    {
        if (_query is null) return;
        var result = await _query.HandleAsync(new(Search, ActiveOnly), token);
        if (!result.Succeeded || result.Value is null) throw new InvalidOperationException(result.Errors.FirstOrDefault()?.Message ?? "منابع خزانه در دسترس نیستند.");
        Rows = result.Value.Items.Select(x => new TreasuryResourceRow(x)).ToArray(); IsEmpty = Rows.Count == 0;
    }, "خواندن منابع خزانه ناموفق بود.", "دوباره تلاش کنید.");
    [RelayCommand] private async Task ToggleAsync(TreasuryResourceRow? row)
    {
        if (row is null || _active is null) return;
        var result = await _active.HandleAsync(new(row.Source.Id, row.Source.Kind, !row.Source.IsActive));
        if (!result.Succeeded) { _toast?.Show(result.Errors.FirstOrDefault()?.Message ?? "تغییر وضعیت انجام نشد.", "danger"); return; }
        _toast?.ShowSuccess("وضعیت منبع تغییر کرد."); await ReloadAsync();
    }
    [RelayCommand] private void OpenCashBox() => OpenEditor(TreasuryEditorKind.CashBox, new CashBoxEditorModal());
    [RelayCommand] private void OpenBankAccount() => OpenEditor(TreasuryEditorKind.BankAccount, new BankAccountEditorModal());
    [RelayCommand] private void OpenPosTerminal() => OpenEditor(TreasuryEditorKind.PosTerminal, new PosTerminalEditorModal());
    [RelayCommand] private void OpenPaymentGateway() => OpenEditor(TreasuryEditorKind.PaymentGateway, new PaymentGatewayEditorModal());
    private void OpenEditor(TreasuryEditorKind kind, Window window)
    {
        if (_cashBox is null || _bank is null || _pos is null || _gateway is null || _toast is null || _events is null) return;
        var modal = new TreasuryResourceEditorViewModel(kind, Rows, _cashBox, _bank, _pos, _gateway, _toast, _events);
        modal.CloseRequested += () => { window.DialogResult = true; window.Close(); _ = ReloadAsync(); };
        window.DataContext = modal; window.Owner = System.Windows.Application.Current.MainWindow; window.ShowDialog();
    }
    partial void LoadDesignData();
}
