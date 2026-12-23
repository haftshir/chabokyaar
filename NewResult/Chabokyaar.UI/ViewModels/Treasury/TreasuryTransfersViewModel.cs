using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Treasury.Commands;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Queries;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Treasury;

public partial class TreasuryTransfersViewModel : PageViewModelBase
{
    private readonly IQueryHandler<GetTreasuryTransferHistoryQuery, TreasuryResult<PagedResult<TreasuryTransferRowDto>>>? _query;
    private readonly ICommandHandler<CreateTreasuryTransferCommand, TreasuryResult<TreasuryLedgerRowDto>>? _create;
    [ObservableProperty] private IReadOnlyList<TreasuryTransferRow> rows = [];
    public TreasuryTransfersViewModel() { Loaded = true; IsEmpty = true; }
    public TreasuryTransfersViewModel(IQueryHandler<GetTreasuryTransferHistoryQuery, TreasuryResult<PagedResult<TreasuryTransferRowDto>>> query, ICommandHandler<CreateTreasuryTransferCommand, TreasuryResult<TreasuryLedgerRowDto>> create) { _query = query; _create = create; }
    [RelayCommand] public Task ReloadAsync() => RunSafeAsync(async token =>
    {
        if (_query is null) return;
        var result = await _query.HandleAsync(new(), token);
        if (!result.Succeeded || result.Value is null) throw new InvalidOperationException(result.Errors.FirstOrDefault()?.Message ?? "سابقه انتقال در دسترس نیست.");
        Rows = result.Value.Items.Select(x => new TreasuryTransferRow(x)).ToArray(); IsEmpty = Rows.Count == 0;
    }, "خواندن انتقال‌ها ناموفق بود.", "دوباره تلاش کنید.");
}
public sealed record TreasuryTransferRow(TreasuryTransferRowDto Source)
{
    public string Date => TreasuryUiFormatting.Date(Source.OccurredOnUtc);
    public string Amount => TreasuryUiFormatting.Money(Source.AmountRials);
    public string SourceId => Source.SourceResourceId.ToString()[..8];
    public string TargetId => Source.TargetResourceId.ToString()[..8];
}
