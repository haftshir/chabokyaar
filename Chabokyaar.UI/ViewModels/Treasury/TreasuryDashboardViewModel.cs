using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Queries;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.Input;
using System.ComponentModel;
using System.Windows;

namespace Chabokyaar.UI.ViewModels.Treasury;

public partial class TreasuryDashboardViewModel : PageViewModelBase
{
    private readonly IQueryHandler<GetTreasuryDashboardQuery, TreasuryResult<TreasuryDashboardDto>>? _query;
    private readonly IToastService? _toast;
    public TreasuryDashboardDto? Dashboard { get; private set; }
    public string TotalBalance => Dashboard is null ? "۰" : TreasuryUiFormatting.Money(Dashboard.TotalBalanceRials) + " ریال";
    public IReadOnlyList<TreasuryResourceRow> Resources => Dashboard?.Resources.Select(x => new TreasuryResourceRow(x)).ToArray() ?? [];
    public IReadOnlyList<TreasuryEntryRow> RecentEntries => Dashboard?.RecentEntries.Select(x => new TreasuryEntryRow(x)).ToArray() ?? [];
    public TreasuryDashboardViewModel() { if (DesignerProperties.GetIsInDesignMode(new DependencyObject())) LoadDesignData(); }
    public TreasuryDashboardViewModel(IQueryHandler<GetTreasuryDashboardQuery, TreasuryResult<TreasuryDashboardDto>> query, IToastService toast) { _query = query; _toast = toast; }
    [RelayCommand] public Task ReloadAsync() => RunSafeAsync(async token =>
    {
        if (_query is null) return;
        var result = await _query.HandleAsync(new(), token);
        if (!result.Succeeded || result.Value is null) throw new InvalidOperationException(result.Errors.FirstOrDefault()?.Message ?? "داشبورد خزانه در دسترس نیست.");
        Dashboard = result.Value;
        OnPropertyChanged(nameof(TotalBalance)); OnPropertyChanged(nameof(Resources)); OnPropertyChanged(nameof(RecentEntries));
        IsEmpty = Dashboard.Resources.Length == 0;
    }, "خواندن داشبورد خزانه ناموفق بود.", "دوباره تلاش کنید.");
    [RelayCommand] private void EmptyAction() => _toast?.Show("ابتدا یک منبع خزانه تعریف کنید.");
    partial void LoadDesignData();
}

public sealed record TreasuryResourceRow(TreasuryResourceDto Source)
{
    public string Title => Source.Title;
    public string Kind => Source.Kind switch { TreasuryResourceKind.CashBox => "صندوق", TreasuryResourceKind.BankAccount => "حساب بانکی", TreasuryResourceKind.PosTerminal => "کارت‌خوان", _ => "درگاه" };
    public string Balance => TreasuryUiFormatting.Money(Source.BalanceRials);
    public string Status => Source.IsActive ? "فعال" : "غیرفعال";
}
public sealed record TreasuryEntryRow(TreasuryLedgerRowDto Source)
{
    public string Date => TreasuryUiFormatting.Date(Source.OccurredOnUtc);
    public string Kind => TreasuryUiFormatting.Kind(Source.Kind);
    public string Amount => TreasuryUiFormatting.Money(Source.AmountRials);
    public string Description => Source.Description;
    public string SourceName => Source.SourceResourceTitle ?? "—";
    public string TargetName => Source.TargetResourceTitle ?? "—";
    public string PartyName => Source.PartyName ?? "—";
}
