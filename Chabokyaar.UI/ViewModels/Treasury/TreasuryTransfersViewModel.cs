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
public partial class TreasuryTransfersViewModel : PageViewModelBase
{
    private readonly IQueryHandler<GetTreasuryTransferHistoryQuery, TreasuryResult<PagedResult<TreasuryTransferRowDto>>>? _query;
    private readonly ICommandHandler<CreateTreasuryTransferCommand, TreasuryResult<TreasuryLedgerRowDto>>? _create;
    private readonly IQueryHandler<GetTreasuryAccountsQuery, TreasuryResult<PagedResult<TreasuryResourceDto>>>? _accounts;
    private readonly IQueryHandler<GetTreasuryPartiesQuery, TreasuryResult<IReadOnlyList<TreasuryPartyDto>>>? _parties;
    private readonly IToastService? _toast; private readonly IModuleEventBus? _events;
    [ObservableProperty] private IReadOnlyList<TreasuryTransferRow> rows = [];
    public TreasuryTransfersViewModel() { if (DesignerProperties.GetIsInDesignMode(new DependencyObject())) LoadDesignData(); }
    public TreasuryTransfersViewModel(IQueryHandler<GetTreasuryTransferHistoryQuery, TreasuryResult<PagedResult<TreasuryTransferRowDto>>> query, ICommandHandler<CreateTreasuryTransferCommand, TreasuryResult<TreasuryLedgerRowDto>> create, IQueryHandler<GetTreasuryAccountsQuery, TreasuryResult<PagedResult<TreasuryResourceDto>>> accounts, IQueryHandler<GetTreasuryPartiesQuery, TreasuryResult<IReadOnlyList<TreasuryPartyDto>>> parties, IToastService toast, IModuleEventBus events) { _query = query; _create = create; _accounts = accounts; _parties = parties; _toast = toast; _events = events; }
    [RelayCommand] public Task ReloadAsync() => RunSafeAsync(async token => { if (_query is null) return; var result = await _query.HandleAsync(new(), token); if (!result.Succeeded || result.Value is null) throw new InvalidOperationException(result.Errors.FirstOrDefault()?.Message ?? "سابقه انتقال در دسترس نیست."); Rows = result.Value.Items.Select(x => new TreasuryTransferRow(x)).ToArray(); IsEmpty = Rows.Count == 0; }, "خواندن انتقال‌ها ناموفق بود.", "دوباره تلاش کنید.");
    [RelayCommand] private async Task OpenTransferAsync() { if (_accounts is null || _parties is null || _create is null || _toast is null || _events is null) return; var resources = await _accounts.HandleAsync(new(ActiveOnly: true)); var parties = await _parties.HandleAsync(new()); if (resources.Value is null || parties.Value is null) return; var window = new CreateTreasuryTransferModal(); var modal = new TreasuryOperationModalViewModel(TreasuryOperationKind.Transfer, resources.Value.Items.Select(x => new TreasuryResourceRow(x)).ToArray(), parties.Value, _create, null, null, _toast, _events); modal.CloseRequested += () => { window.DialogResult = true; window.Close(); _ = ReloadAsync(); }; window.DataContext = modal; window.Owner = System.Windows.Application.Current.MainWindow; window.ShowDialog(); }
}
partial class TreasuryTransfersViewModel { partial void LoadDesignData(); }
public sealed record TreasuryTransferRow(TreasuryTransferRowDto Source) { public string Date => TreasuryUiFormatting.Date(Source.OccurredOnUtc); public string Amount => TreasuryUiFormatting.Money(Source.AmountRials); public string SourceName => Source.SourceResourceTitle; public string TargetName => Source.TargetResourceTitle; public string PartyName => Source.PartyName; }
