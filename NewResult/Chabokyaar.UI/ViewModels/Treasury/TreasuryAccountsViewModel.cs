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

public partial class TreasuryAccountsViewModel : PageViewModelBase
{
    private readonly IQueryHandler<GetTreasuryAccountsQuery, TreasuryResult<PagedResult<TreasuryResourceDto>>>? _query;
    private readonly ICommandHandler<SetTreasuryResourceActiveCommand, TreasuryResult<TreasuryResourceDto>>? _active;
    private readonly IToastService? _toast;
    [ObservableProperty] private string search = "";
    [ObservableProperty] private bool activeOnly;
    [ObservableProperty] private IReadOnlyList<TreasuryResourceRow> rows = [];
    public TreasuryAccountsViewModel() { Loaded = true; IsEmpty = true; }
    public TreasuryAccountsViewModel(IQueryHandler<GetTreasuryAccountsQuery, TreasuryResult<PagedResult<TreasuryResourceDto>>> query, ICommandHandler<SetTreasuryResourceActiveCommand, TreasuryResult<TreasuryResourceDto>> active, IToastService toast) { _query = query; _active = active; _toast = toast; }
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
}
