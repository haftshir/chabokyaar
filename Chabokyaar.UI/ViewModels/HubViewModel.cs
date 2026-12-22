using System.Globalization;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Platform.Queries;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.UI.ViewModels.Inventory;
using System.Windows;
using System.Windows.Media;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WpfApp = System.Windows.Application;

namespace Chabokyaar.UI.ViewModels;

public partial class HubViewModel : PageViewModelBase
{
    private readonly IModuleEventBus _events;
    private readonly INavigationService? _nav;
    private readonly InitialStockSession? _stockSession;
    private readonly IQueryHandler<GetPlatformDashboardQuery, PlatformDashboardDto>? _dashboard;
    [ObservableProperty] private bool showFirstProductBanner;

    [ObservableProperty] private string greetingName = "سامی";
    [ObservableProperty] private string todayLabel = "";

    // ─── 4 Hero KPIs (Tabular Numbers) ───
    [ObservableProperty] private string salesTodayLabel = "۰";
    [ObservableProperty] private string salesTodayDeltaLabel = "+۰٪";
    [ObservableProperty] private bool isSalesPositive = true;

    [ObservableProperty] private string lowStockLabel = "۰";
    [ObservableProperty] private bool hasLowStock;
    [ObservableProperty] private string attentionCount = "—";
    [ObservableProperty] private string alertError = "";

    [ObservableProperty] private string treasuryBalanceLabel = "۰";
    [ObservableProperty] private string upcomingChequesLabel = "۰";

    // ─── Lists ───
    public RangeObservableCollection<HubModuleCard> Modules { get; } = new();
    public RangeObservableCollection<HubAttentionItem> AttentionItems { get; } = new();
    public RangeObservableCollection<HubActivityItem> RecentActivities { get; } = new();

    public bool HasAttentionItems => AttentionItems.Count > 0;
    public bool HasRecentActivities => RecentActivities.Count > 0;

    // Design-time constructor
    public HubViewModel()
        : this(new ModuleEventBus(), null)
    {
    }

    public HubViewModel(IModuleEventBus events, INavigationService? nav, InitialStockSession? stockSession = null,
        IQueryHandler<GetPlatformDashboardQuery, PlatformDashboardDto>? dashboard = null)
    {
        _events = events;
        _nav = nav;
        _stockSession = stockSession;
        _dashboard = dashboard;

        TodayLabel = BuildTodayLabel();
        BuildModules();

        TrackSubscription(_events.SubscribeDisposable<NotificationToastEvent>(evt =>
        {
            RecentActivities.Insert(0, new HubActivityItem
            {
                AccentColor = evt.Severity == "danger" ? "#C93B3B" : "#1F8F5C",
                Message = evt.Message,
                RelativeTime = "هم‌اکنون"
            });
            OnPropertyChanged(nameof(HasRecentActivities));
        }));

        if (_stockSession is null) LoadMockData();
        else LowStockLabel = "—";
        Loaded = true;
    }

    [RelayCommand]
    public Task RefreshProductsAsync() => RunSafeAsync(async token =>
    {
        ShowFirstProductBanner = false;
        if (_dashboard is null) return;
        var result = await _dashboard.HandleAsync(new(), token);
        ShowFirstProductBanner = result.Error is null && result.ProductCount == 0 && result.ShowFirstProductBanner;
        await LoadInventoryAlertsAsync(token);
    }, "خواندن شمارش کالا انجام نشد.", "دوباره تلاش کنید.");

    [RelayCommand]
    private async Task AddFirstProductAsync()
    {
        if (_stockSession?.Open(true) == true) await RefreshProductsAsync();
    }

    [RelayCommand]
    private Task ReloadAsync() => RefreshProductsAsync();

    [RelayCommand] private void OpenAlerts() => _nav?.NavigateToPage("inventory", "alerts");

    private async Task LoadInventoryAlertsAsync(CancellationToken token)
    {
        if (_stockSession is null) return;
        LowStockLabel = "—"; AttentionCount = "—"; AlertError = "";
        AttentionItems.Clear(); OnPropertyChanged(nameof(HasAttentionItems));
        try
        {
            var summary = await _stockSession.Query<GetInventoryAlertSummaryQuery, InventoryResult<InventoryAlertSummaryDto>>(new(), token);
            if (summary.Error is not null || summary.Value is null) throw new InvalidOperationException(summary.Error?.Message);
            var items = new List<HubAttentionItem>();
            for (int page = 1; ; page++)
            {
                var result = await _stockSession.Query<GetInventoryAlertProductsQuery, InventoryResult<PagedResult<InventoryAlertProductDto>>>(new(PageNumber: page), token);
                if (result.Error is not null || result.Value is null) throw new InvalidOperationException(result.Error?.Message);
                foreach (var item in result.Value.Items)
                    items.Add(new HubAttentionItem { Title = item.Item.Name,
                        Subtitle = $"{InventoryInsightViewModel.AlertLabel(item)} · مجموع {InventoryInsightViewModel.Number(item.TotalQuantity)} {InventoryInsightViewModel.Unit(item.Item)} · آستانه {InventoryInsightViewModel.Number(item.EffectiveThreshold)}",
                        Kind = item.AlertKind == InventoryAlertKind.OutOfStock ? "danger" : "warn" });
                if (items.Count >= result.Value.TotalCount || result.Value.Items.Count == 0) break;
            }
            token.ThrowIfCancellationRequested();
            LowStockLabel = InventoryInsightViewModel.Number(summary.Value.LowStockCount);
            AttentionCount = $"{InventoryInsightViewModel.Number(summary.Value.NeedsAttentionCount)} مورد";
            foreach (var item in items) AttentionItems.Add(item);
            OnPropertyChanged(nameof(HasAttentionItems));
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex) { AlertError = $"خواندن هشدارها ناموفق بود. {ex.Message}"; }
    }

    [RelayCommand] private void GoToModules() => _nav?.NavigateToModule("analytics");
    [RelayCommand] private void GoToAllActivities() => _nav?.NavigateToPage("analytics", "reports");

    [RelayCommand]
    private void NavigateToModule(string? moduleKey)
    {
        if (!string.IsNullOrWhiteSpace(moduleKey))
            _nav?.NavigateToModule(moduleKey);
    }

    private void BuildModules()
    {
        Modules.Clear();
        Modules.Add(new HubModuleCard
        {
            Key = "operations",
            Title = "عملیات و سفارش‌ها",
            Subtitle = "ثبت سفارش، پیگیری و مشتریان",
            StatusLabel = "۱۲ سفارش فعال",
            StatusKind = "mint",
            IconKey = "Icon.Sales",
            IconBrush = MakeGradient("#1F8F5C", "#6ABF91")
        });
        Modules.Add(new HubModuleCard
        {
            Key = "inventory",
            Title = "منابع و موجودی",
            Subtitle = "موجودی، آستانه‌ها و کاتالوگ",
            StatusLabel = "مشاهده موجودی",
            StatusKind = "warn",
            IconKey = "Icon.Warehouse",
            IconBrush = MakeGradient("#3EA874", "#1F8F5C")
        });
        Modules.Add(new HubModuleCard
        {
            Key = "finance",
            Title = "مالی و تسویه",
            Subtitle = "خزانه، دفاتر و سررسیدها",
            StatusLabel = "تراز پایدار",
            StatusKind = "surface",
            IconKey = "Icon.Treasury",
            IconBrush = MakeGradient("#14724A", "#1F8F5C")
        });
        Modules.Add(new HubModuleCard
        {
            Key = "analytics",
            Title = "پایش و گزارش‌ها",
            Subtitle = "داشبورد عملیاتی و روندها",
            StatusLabel = "به‌روزرسانی زنده",
            StatusKind = "mint",
            IconKey = "Icon.Dashboard",
            IconBrush = MakeGradient("#2E8B57", "#1F8F5C")
        });
        Modules.Add(new HubModuleCard
        {
            Key = "assistant",
            Title = "دستیار هوشمند",
            Subtitle = "پیشنهادها و جریان‌های خودکار",
            StatusLabel = "۳ پیشنهاد آماده",
            StatusKind = "accent",
            IconKey = "Icon.Sparkles",
            IconBrush = MakeGradient("#6ABF91", "#3EA874")
        });
    }

    private static string BuildTodayLabel()
    {
        var pc = new PersianCalendar();
        var today = DateTime.Today;
        int y = pc.GetYear(today), m = pc.GetMonth(today), d = pc.GetDayOfMonth(today);
        var dayName = today.DayOfWeek switch
        {
            DayOfWeek.Saturday => "شنبه",
            DayOfWeek.Sunday => "یکشنبه",
            DayOfWeek.Monday => "دوشنبه",
            DayOfWeek.Tuesday => "سه‌شنبه",
            DayOfWeek.Wednesday => "چهارشنبه",
            DayOfWeek.Thursday => "پنجشنبه",
            DayOfWeek.Friday => "جمعه",
            _ => ""
        };
        return $"{dayName} {PersianDigits.FormatNumber(d)} {GetMonthName(m)} {PersianDigits.FormatNumber(y)}";
    }

    private static string GetMonthName(int m) => m switch
    {
        1 => "فروردین", 2 => "اردیبهشت", 3 => "خرداد", 4 => "تیر",
        5 => "مرداد", 6 => "شهریور", 7 => "مهر", 8 => "آبان",
        9 => "آذر", 10 => "دی", 11 => "بهمن", 12 => "اسفند", _ => ""
    };

    internal static LinearGradientBrush MakeGradient(string from, string to) => new()
    {
        StartPoint = new Point(0, 0),
        EndPoint = new Point(1, 1),
        GradientStops = new GradientStopCollection
        {
            new GradientStop((Color)ColorConverter.ConvertFromString(from), 0),
            new GradientStop((Color)ColorConverter.ConvertFromString(to), 1)
        }
    };

    partial void OnLowStockLabelChanged(string value)
    {
        HasLowStock = LowStockLabel != "۰" && LowStockLabel != "—";
    }
}

public sealed class HubModuleCard
{
    public string Key { get; init; } = "";
    public string Title { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public string StatusLabel { get; init; } = "";
    public string StatusKind { get; init; } = "mint"; // mint|warn|danger|accent|surface
    public string IconKey { get; init; } = "";
    public Brush IconBrush { get; init; } = Brushes.Gray;

    private Geometry? _icon;
    public Geometry Icon => _icon ??= (WpfApp.Current?.TryFindResource(IconKey) as Geometry ?? Geometry.Empty);
}

public sealed class HubAttentionItem
{
    public string Kind { get; init; } = "warn"; // warn|danger|info
    public string Title { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public string ActionLabel { get; init; } = "بررسی";
    public string ActionKind { get; init; } = "primary"; // primary|outline
    public Action? OnAction { get; init; }
}

public sealed class HubActivityItem
{
    public string AccentColor { get; init; } = "#1F8F5C";
    public string Message { get; init; } = "";
    public string RelativeTime { get; init; } = "";
}
