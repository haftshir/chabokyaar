using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Treasury.Commands;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Queries;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using Chabokyaar.UI.Views.Treasury;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.ComponentModel;
using System.Windows;
namespace Chabokyaar.UI.ViewModels.Treasury;
public partial class TreasuryReceiptsPaymentsViewModel : PageViewModelBase
{
    private readonly IQueryHandler<GetTreasuryReceiptsPaymentsQuery, TreasuryResult<PagedResult<TreasuryReceiptPaymentRowDto>>>? _query;
    private readonly ICommandHandler<CreateTreasuryReceiptCommand, TreasuryResult<TreasuryLedgerRowDto>>? _receipt;
    private readonly ICommandHandler<CreateTreasuryPaymentCommand, TreasuryResult<TreasuryLedgerRowDto>>? _payment;
    private readonly IQueryHandler<GetTreasuryAccountsQuery, TreasuryResult<PagedResult<TreasuryResourceDto>>>? _accounts;
    private readonly IQueryHandler<GetTreasuryPartiesQuery, TreasuryResult<IReadOnlyList<TreasuryPartyDto>>>? _parties;
    private readonly IToastService? _toast; private readonly IModuleEventBus? _events;
    [ObservableProperty] private IReadOnlyList<TreasuryReceiptPaymentRow> rows = [];
    public TreasuryReceiptsPaymentsViewModel() { if (DesignerProperties.GetIsInDesignMode(new DependencyObject())) LoadDesignData(); }
    public TreasuryReceiptsPaymentsViewModel(IQueryHandler<GetTreasuryReceiptsPaymentsQuery, TreasuryResult<PagedResult<TreasuryReceiptPaymentRowDto>>> query, ICommandHandler<CreateTreasuryReceiptCommand, TreasuryResult<TreasuryLedgerRowDto>> receipt, ICommandHandler<CreateTreasuryPaymentCommand, TreasuryResult<TreasuryLedgerRowDto>> payment, IQueryHandler<GetTreasuryAccountsQuery, TreasuryResult<PagedResult<TreasuryResourceDto>>> accounts, IQueryHandler<GetTreasuryPartiesQuery, TreasuryResult<IReadOnlyList<TreasuryPartyDto>>> parties, IToastService toast, IModuleEventBus events) { _query = query; _receipt = receipt; _payment = payment; _accounts = accounts; _parties = parties; _toast = toast; _events = events; }
    [RelayCommand] public Task ReloadAsync() => RunSafeAsync(async token => { if (_query is null) return; var result = await _query.HandleAsync(new(), token); if (!result.Succeeded || result.Value is null) throw new InvalidOperationException(result.Errors.FirstOrDefault()?.Message ?? "دریافت‌ها و پرداخت‌ها در دسترس نیستند."); Rows = result.Value.Items.Select(x => new TreasuryReceiptPaymentRow(x)).ToArray(); IsEmpty = Rows.Count == 0; }, "خواندن دریافت و پرداخت ناموفق بود.", "دوباره تلاش کنید.");
    [RelayCommand] private Task OpenReceiptAsync() => OpenOperationAsync(TreasuryOperationKind.Receipt, new CreateReceiptModal());
    [RelayCommand] private Task OpenPaymentAsync() => OpenOperationAsync(TreasuryOperationKind.Payment, new CreatePaymentModal());
    private async Task OpenOperationAsync(TreasuryOperationKind kind, System.Windows.Window window) { if (_accounts is null || _parties is null || _toast is null || _events is null) return; var resources = await _accounts.HandleAsync(new(ActiveOnly: true)); var parties = await _parties.HandleAsync(new()); if (resources.Value is null || parties.Value is null) return; var modal = new TreasuryOperationModalViewModel(kind, resources.Value.Items.Select(x => new TreasuryResourceRow(x)).ToArray(), parties.Value, null, kind == TreasuryOperationKind.Receipt ? _receipt : null, kind == TreasuryOperationKind.Payment ? _payment : null, _toast, _events); modal.CloseRequested += () => { window.DialogResult = true; window.Close(); _ = ReloadAsync(); }; window.DataContext = modal; window.Owner = System.Windows.Application.Current.MainWindow; window.ShowDialog(); }
}
partial class TreasuryReceiptsPaymentsViewModel { partial void LoadDesignData(); }
public sealed record TreasuryReceiptPaymentRow(TreasuryReceiptPaymentRowDto Source) { public string Date => TreasuryUiFormatting.Date(Source.OccurredOnUtc); public string Kind => TreasuryUiFormatting.Kind(Source.Kind); public string Amount => TreasuryUiFormatting.Money(Source.AmountRials); public string Resource => Source.ResourceTitle; public string Party => Source.PartyName; }
