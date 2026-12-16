using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Media;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Models;
using Chabokyaar.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using WpfApp = System.Windows.Application;

namespace Chabokyaar.UI.ViewModels;

/// <summary>
/// ViewModel اصلی پوستهٔ برنامه (AppShell).
/// مسئولیت‌ها:
/// - پیاده‌سازی <see cref="INavigationService"/> با تاریخچهٔ بازگشت محدود (Bounded Stack)
/// - محافظت از تغییرات ذخیره‌نشده پیش از خروج از صفحه (<see cref="IDirtyState"/> / <see cref="IDraftable"/> — اصل بخشش بلوپرینت)
/// - مدیریت سایدبار ماژولار (حداکثر ۵ گروه اصلی مطابق قانون طلایی سایدبار در بلوپرینت)
/// - مدیریت Command Palette سراسری (<c>Ctrl+K</c> / <c>F2</c>) و کنترل‌های تم و مقیاس فونت
/// - اشتراک روی رویدادهای عمومی پوسته (<see cref="ModuleBadgeUpdatedEvent"/> و <see cref="NotificationToastEvent"/>)
/// </summary>
public partial class MainViewModel : ObservableObject, INavigationService
{
    private const int MaxHistoryDepth = 24;

    private readonly IServiceProvider? _services;
    private readonly IModuleEventBus _eventBus;
    private readonly CommandPaletteService _palette;
    private readonly LinkedList<(string ModuleKey, string PageKey, string Title, ObservableObject ViewModel)> _history = new();

    private bool _pendingNavigation;

    [ObservableProperty] private ObservableObject? currentViewModel;
    [ObservableProperty] private string currentModuleKey = "hub";
    [ObservableProperty] private string currentPageKey = "hub";
    [ObservableProperty] private string pageTitle = "پیشخوان هوشمند";
    [ObservableProperty] private string pageSubtitle = "نمای کلی وضعیت و دسترسی سریع به بخش‌ها";
    [ObservableProperty] private string breadcrumb = "خانه / پیشخوان هوشمند";
    [ObservableProperty] private string persianDate = "";
    [ObservableProperty] private bool isSidebarExpanded = true;

    // ─── Overlays ───
    [ObservableProperty] private bool isCommandPaletteOpen;
    [ObservableProperty] private CommandPaletteViewModel? commandPalette;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPendingUnsavedChanges))]
    private UnsavedChangesViewModel? pendingUnsavedChanges;

    public bool HasPendingUnsavedChanges => PendingUnsavedChanges is not null;

    // ─── Toast / Feedback state ───
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveToast))]
    private string? activeToastMessage;

    [ObservableProperty] private string activeToastSeverity = "info";
    public bool HasActiveToast => !string.IsNullOrWhiteSpace(ActiveToastMessage);

    // ─── Sidebar Navigation Tree (حداکثر ۵ گروه اصلی طبق قانون طلایی سایدبار ۶.۱) ───
    public NavItem HomeItem { get; }
    public NavItem SettingsItem { get; }
    public ObservableCollection<NavModule> Modules { get; } = new();

    // Design-time constructor
    public MainViewModel()
        : this(null, new ModuleEventBus(), new CommandPaletteService())
    {
        CurrentViewModel = new HubViewModel(_eventBus, this);
    }

    [ActivatorUtilitiesConstructor]
    public MainViewModel(
        IServiceProvider? services,
        IModuleEventBus eventBus,
        CommandPaletteService palette)
    {
        _services = services;
        _eventBus = eventBus;
        _palette = palette;

        PersianDate = BuildPersianDate();

        HomeItem = new NavItem
        {
            Key = "hub",
            Title = "خانه (پیشخوان)",
            Icon = G("Icon.Home"),
            IsActive = true
        };

        SettingsItem = new NavItem
        {
            Key = "settings",
            Title = "تنظیمات نمایش",
            Icon = G("Icon.Settings")
        };

        BuildSidebarModules();
        RegisterDefaultCommands();
        SubscribeShellEvents();

        // صفحهٔ آغازین: HubView
    }
    public void Initialize()
    {
        CurrentViewModel ??= CreateHubViewModel();
    }

    // ═══════════════════════════════════════════════════════════════
    // INavigationService Implementation
    // ═══════════════════════════════════════════════════════════════

    public void NavigateToHub()
    {
        var vm = CreateHubViewModel();
        _ = NavigateInternalAsync("hub", "hub", vm, "پیشخوان هوشمند", "نمای کلی شاخص‌ها و ماژول‌ها");
    }

    public void NavigateToSettings()
    {
        var vm = _services?.GetService<SettingsViewModel>() ?? new SettingsViewModel();
        _ = NavigateInternalAsync("system", "settings", vm, "تنظیمات", "شخصی‌سازی تم، مقیاس تایپوگرافی و تراکم رابط");
    }

    public void NavigateToModule(string moduleKey)
    {
        if (string.IsNullOrWhiteSpace(moduleKey) || moduleKey == "hub")
        {
            NavigateToHub();
            return;
        }

        if (moduleKey == "system" || moduleKey == "settings")
        {
            NavigateToSettings();
            return;
        }

        var module = Modules.FirstOrDefault(m => string.Equals(m.Key, moduleKey, StringComparison.OrdinalIgnoreCase));
        if (module is not null)
        {
            module.IsExpanded = true;
            var defaultKey = !string.IsNullOrWhiteSpace(module.DefaultPageKey)
                ? module.DefaultPageKey
                : module.Items.FirstOrDefault()?.Key ?? "overview";
            NavigateToPage(module.Key, defaultKey);
            return;
        }

        NavigateToPage(moduleKey, "overview");
    }

    public void NavigateToPage(string moduleKey, string pageKey, object? parameter = null)
    {
        var module = Modules.FirstOrDefault(m => string.Equals(m.Key, moduleKey, StringComparison.OrdinalIgnoreCase));
        var navItem = module?.Items.FirstOrDefault(i => string.Equals(i.Key, pageKey, StringComparison.OrdinalIgnoreCase));

        string title = navItem?.Title ?? module?.Title ?? pageKey;
        var targetVm = ResolveViewModel(moduleKey, pageKey, title, parameter);
        _ = NavigateInternalAsync(moduleKey, pageKey, targetVm, title);
    }

    [RelayCommand]
    public void GoBack()
    {
        if (_history.Last is not { } lastNode) return;
        var entry = lastNode.Value;
        _history.RemoveLast();
        _ = NavigateWithoutPushAsync(entry.ModuleKey, entry.PageKey, entry.ViewModel, entry.Title);
    }

    // ═══════════════════════════════════════════════════════════════
    // Core Navigation & Unsaved Changes Guard (Forgiveness Pillar)
    // ═══════════════════════════════════════════════════════════════

    private async Task<bool> NavigateInternalAsync(
        string moduleKey,
        string pageKey,
        ObservableObject? targetVm,
        string title,
        string? subtitle = null)
    {
        if (targetVm is null || _pendingNavigation || PendingUnsavedChanges is not null)
            return false;

        _pendingNavigation = true;
        try
        {
            if (!await CanNavigateAwayAsync())
                return false;

            if (CurrentViewModel is not null && !ReferenceEquals(CurrentViewModel, targetVm))
            {
                PushBounded(CurrentModuleKey, CurrentPageKey, PageTitle, CurrentViewModel);
            }

            ApplyNavigationState(moduleKey, pageKey, targetVm, title, subtitle);
            return true;
        }
        finally
        {
            _pendingNavigation = false;
        }
    }

    private async Task<bool> NavigateWithoutPushAsync(
        string moduleKey,
        string pageKey,
        ObservableObject targetVm,
        string title)
    {
        if (_pendingNavigation || PendingUnsavedChanges is not null)
            return false;

        _pendingNavigation = true;
        try
        {
            if (!await CanNavigateAwayAsync())
                return false;

            ApplyNavigationState(moduleKey, pageKey, targetVm, title, null);
            return true;
        }
        finally
        {
            _pendingNavigation = false;
        }
    }

    private void ApplyNavigationState(
        string moduleKey,
        string pageKey,
        ObservableObject targetVm,
        string title,
        string? subtitle)
    {
        CurrentViewModel = targetVm;
        CurrentModuleKey = moduleKey;
        CurrentPageKey = pageKey;
        PageTitle = title;
        PageSubtitle = subtitle ?? "";
        Breadcrumb = BuildBreadcrumb(moduleKey, title);
        UpdateSidebarActiveState(moduleKey, pageKey);
    }

    private async Task<bool> CanNavigateAwayAsync()
    {
        if (CurrentViewModel is not IDirtyState dirty || !dirty.HasUnsavedChanges)
            return true;

        var dialog = new UnsavedChangesViewModel(PageTitle, dirty.UnsavedChangesDescription);
        PendingUnsavedChanges = dialog;
        var result = await dialog.Result;
        PendingUnsavedChanges = null;

        switch (result)
        {
            case UnsavedChangesResult.Save:
                if (CurrentViewModel is IDraftable draftable)
                {
                    var outcome = await draftable.SaveAsync();
                    if (!outcome.Success)
                    {
                        ActiveToastSeverity = "danger";
                        ActiveToastMessage = outcome.ErrorMessage ?? "ذخیرهٔ تغییرات انجام نشد.";
                        return false;
                    }
                }
                return true;

            case UnsavedChangesResult.Discard:
                if (CurrentViewModel is IDraftable discardable)
                {
                    discardable.DiscardChanges();
                }
                return true;

            default:
                return false;
        }
    }

    private void PushBounded(string moduleKey, string pageKey, string title, ObservableObject vm)
    {
        _history.AddLast((moduleKey, pageKey, title, vm));
        while (_history.Count > MaxHistoryDepth)
        {
            _history.RemoveFirst();
        }
    }

    private ObservableObject ResolveViewModel(string moduleKey, string pageKey, string title, object? parameter = null)
    {
        if (moduleKey == "hub" && pageKey == "hub")
            return CreateHubViewModel();

        if (pageKey == "dashboard" || (moduleKey == "analytics" && pageKey == "overview"))
            return _services?.GetService<DashboardViewModel>() ?? new DashboardViewModel();

        if (moduleKey == "system" && pageKey == "settings")
            return _services?.GetService<SettingsViewModel>() ?? new SettingsViewModel();

        string detailSuffix = parameter is not null ? $" (شناسه: {parameter})" : "";
        return new PlaceholderViewModel
        {
            Title = title + detailSuffix,
            Message = "این فضا در پوستهٔ پایه آماده است و ماژول اختصاصی آن به‌صورت مستقل به INavigationService متصل می‌شود."
        };
    }

    private HubViewModel CreateHubViewModel()
        => _services?.GetService<HubViewModel>() ?? new HubViewModel(_eventBus, this);

    // ═══════════════════════════════════════════════════════════════
    // Sidebar Commands & Structure (حداکثر ۵ گروه اصلی)
    // ═══════════════════════════════════════════════════════════════

    private void BuildSidebarModules()
    {
        Modules.Clear();

        Modules.Add(new NavModule
        {
            Key = "analytics",
            Title = "پایش و گزارش‌ها",
            Icon = G("Icon.Dashboard"),
            DefaultPageKey = "overview",
            IsExpanded = true,
            Items = new ObservableCollection<NavItem>
            {
                new() { Key = "overview", Title = "داشبورد عملیاتی", Icon = G("Icon.Dashboard") },
                new() { Key = "reports", Title = "گزارش‌های تحلیلی", Icon = G("Icon.Reports") }
            }
        });

        Modules.Add(new NavModule
        {
            Key = "operations",
            Title = "عملیات و سفارش‌ها",
            Icon = G("Icon.Sales"),
            DefaultPageKey = "orders",
            BadgeText = "۱۲",
            BadgeKind = "mint",
            Items = new ObservableCollection<NavItem>
            {
                new() { Key = "orders", Title = "ثبت و مدیریت سفارش", Icon = G("Icon.Sales"), BadgeText = "۱۲", BadgeKind = "mint" },
                new() { Key = "customers", Title = "مخاطبان و مشتریان", Icon = G("Icon.Customers") }
            }
        });

        Modules.Add(new NavModule
        {
            Key = "resources",
            Title = "منابع و موجودی",
            Icon = G("Icon.Warehouse"),
            DefaultPageKey = "inventory-overview",
            BadgeText = "۳",
            BadgeKind = "warn",
            Items = new ObservableCollection<NavItem>
            {
                new() { Key = "inventory-overview", Title = "نمای موجودی", Icon = G("Icon.Inventory") },
                new() { Key = "thresholds", Title = "آستانه‌های هشدار", Icon = G("Icon.Threshold"), BadgeText = "۳", BadgeKind = "warn" },
                new() { Key = "catalog", Title = "کاتالوگ اقلام", Icon = G("Icon.Catalog") }
            }
        });

        Modules.Add(new NavModule
        {
            Key = "finance",
            Title = "مالی و تسویه",
            Icon = G("Icon.Treasury"),
            DefaultPageKey = "treasury-overview",
            Items = new ObservableCollection<NavItem>
            {
                new() { Key = "treasury-overview", Title = "خزانه و حساب‌ها", Icon = G("Icon.Treasury") },
                new() { Key = "journals", Title = "اسناد و دفاتر", Icon = G("Icon.Journal") },
                new() { Key = "commitments", Title = "سررسیدها و تعهدات", Icon = G("Icon.Cheque") }
            }
        });

        Modules.Add(new NavModule
        {
            Key = "assistant",
            Title = "دستیار هوشمند",
            Icon = G("Icon.Sparkles"),
            DefaultPageKey = "suggestions",
            BadgeText = "جدید",
            BadgeKind = "accent",
            Items = new ObservableCollection<NavItem>
            {
                new() { Key = "suggestions", Title = "پیشنهادهای هوشمند", Icon = G("Icon.Sparkles") },
                new() { Key = "automations", Title = "جریان‌های خودکار", Icon = G("Icon.Lightning") }
            }
        });
    }

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;

    [RelayCommand]
    private void ToggleModule(NavModule? module)
    {
        if (module is null) return;

        if (!IsSidebarExpanded)
        {
            IsSidebarExpanded = true;
            module.IsExpanded = true;
            NavigateToModule(module.Key);
            return;
        }

        module.IsExpanded = !module.IsExpanded;
    }

    [RelayCommand]
    private void SelectNavItem(NavItem? item)
    {
        if (item is null) return;

        foreach (var m in Modules)
        {
            if (m.Items.Contains(item))
            {
                var vm = ResolveViewModel(m.Key, item.Key, item.Title);
                _ = NavigateInternalAsync(m.Key, item.Key, vm, item.Title);
                return;
            }
        }
    }

    [RelayCommand] private void SelectHome() => NavigateToHub();
    [RelayCommand] private void SelectSettings() => NavigateToSettings();

    private void UpdateSidebarActiveState(string moduleKey, string pageKey)
    {
        HomeItem.IsActive = moduleKey == "hub";
        SettingsItem.IsActive = moduleKey == "system" && pageKey == "settings";

        foreach (var m in Modules)
        {
            bool moduleMatch = string.Equals(m.Key, moduleKey, StringComparison.OrdinalIgnoreCase);
            m.IsActive = moduleMatch;
            if (moduleMatch) m.IsExpanded = true;

            foreach (var item in m.Items)
            {
                item.IsActive = moduleMatch && string.Equals(item.Key, pageKey, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    // ═══════════════════════════════════════════════════════════════
    // Command Palette (Ctrl+K / F2)
    // ═══════════════════════════════════════════════════════════════

    [RelayCommand]
    private void ToggleCommandPalette()
    {
        if (IsCommandPaletteOpen) CloseCommandPalette();
        else OpenCommandPalette();
    }

    public void OpenCommandPalette()
    {
        CommandPalette = new CommandPaletteViewModel(_palette)
        {
            OnCloseRequested = CloseCommandPalette
        };
        IsCommandPaletteOpen = true;
    }

    public void CloseCommandPalette()
    {
        IsCommandPaletteOpen = false;
        CommandPalette = null;
    }

    private void RegisterDefaultCommands()
    {
        _palette.Clear();

        _palette.Register(new CommandItem
        {
            Title = "رفتن به خانه (پیشخوان هوشمند)",
            Category = "ناوبری",
            Icon = G("Icon.Home"),
            Execute = () => { NavigateToHub(); return Task.CompletedTask; }
        });

        _palette.Register(new CommandItem
        {
            Title = "داشبورد عملیاتی و شاخص‌ها",
            Category = "ناوبری",
            Icon = G("Icon.Dashboard"),
            Execute = () => { NavigateToPage("analytics", "overview"); return Task.CompletedTask; }
        });

        foreach (var module in Modules)
        {
            foreach (var item in module.Items)
            {
                var mKey = module.Key;
                var pKey = item.Key;
                _palette.Register(new CommandItem
                {
                    Title = $"{module.Title} — {item.Title}",
                    Category = "بخش‌ها",
                    Icon = item.Icon,
                    Execute = () => { NavigateToPage(mKey, pKey); return Task.CompletedTask; }
                });
            }
        }

        _palette.Register(new CommandItem
        {
            Title = "تنظیمات نمایش، تم و اندازهٔ فونت",
            Category = "سیستم",
            Icon = G("Icon.Settings"),
            Execute = () => { NavigateToSettings(); return Task.CompletedTask; }
        });

        _palette.Register(new CommandItem
        {
            Title = "تغییر تم (روشن / تاریک)",
            Category = "سیستم",
            Icon = G("Icon.Sun"),
            Execute = () => { ThemeService.ToggleTheme(); return Task.CompletedTask; }
        });
    }

    // ═══════════════════════════════════════════════════════════════
    // Shell Events & Theme / Font Accessibility Commands
    // ═══════════════════════════════════════════════════════════════

    private void SubscribeShellEvents()
    {
        _eventBus.Subscribe<ModuleBadgeUpdatedEvent>(evt =>
        {
            var mod = Modules.FirstOrDefault(m => string.Equals(m.Key, evt.ModuleKey, StringComparison.OrdinalIgnoreCase));
            if (mod is not null)
            {
                mod.BadgeText = evt.BadgeText;
                mod.BadgeKind = evt.BadgeKind;
            }
        });

        _eventBus.Subscribe<NotificationToastEvent>(evt =>
        {
            ActiveToastSeverity = evt.Severity;
            ActiveToastMessage = evt.Message;
        });
    }

    [RelayCommand] private void DismissToast() => ActiveToastMessage = null;
    [RelayCommand] private void ToggleTheme() => ThemeService.ToggleTheme();
    [RelayCommand] private void IncreaseFont() => ThemeService.ApplyFontScale(ThemeService.CurrentFontScale + ThemeService.FontScaleStep);
    [RelayCommand] private void DecreaseFont() => ThemeService.ApplyFontScale(ThemeService.CurrentFontScale - ThemeService.FontScaleStep);

    // ═══════════════════════════════════════════════════════════════
    // Helpers
    // ═══════════════════════════════════════════════════════════════

    private static Geometry G(string resourceKey)
        => WpfApp.Current?.TryFindResource(resourceKey) as Geometry ?? Geometry.Empty;

    private string BuildBreadcrumb(string moduleKey, string pageTitle)
    {
        if (moduleKey == "hub") return $"خانه / {pageTitle}";
        if (moduleKey == "system") return $"سیستم / {pageTitle}";

        var mod = Modules.FirstOrDefault(m => string.Equals(m.Key, moduleKey, StringComparison.OrdinalIgnoreCase));
        string groupTitle = mod?.Title ?? moduleKey;
        return $"{groupTitle} / {pageTitle}";
    }

    private static string BuildPersianDate()
    {
        var pc = new PersianCalendar();
        var today = DateTime.Today;
        int y = pc.GetYear(today), m = pc.GetMonth(today), d = pc.GetDayOfMonth(today);
        string yStr = PersianDigits.FormatNumber(y);
        string mStr = PersianDigits.FormatNumber(m).PadLeft(2, '۰');
        string dStr = PersianDigits.FormatNumber(d).PadLeft(2, '۰');
        string dayName = today.DayOfWeek switch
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
        return $"{yStr}/{mStr}/{dStr} — {dayName}";
    }
}
