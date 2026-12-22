using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Media;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Models;
using Chabokyaar.UI.Modules;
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
public partial class MainViewModel : ObservableObject, INavigationService, IDisposable
{
    private const int MaxHistoryDepth = 24;

    private readonly IServiceProvider? _services;
    private readonly IModuleEventBus _eventBus;
    private readonly CommandPaletteService _palette;
    private readonly IPageRegistry _registry;
    private readonly LinkedList<(string ModuleKey, string PageKey, string Title, ObservableObject ViewModel)> _history = new();

    private bool _pendingNavigation;
    private readonly List<IDisposable> _subscriptions = [];
    public ToastService Toasts { get; }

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


    // ─── Sidebar Navigation Tree (حداکثر ۵ گروه اصلی طبق قانون طلایی سایدبار ۶.۱) ───
    public NavItem HomeItem { get; }
    public NavItem SettingsItem { get; }
    public ObservableCollection<NavModule> Modules { get; } = new();

    // Design-time constructor
    public MainViewModel()
        : this(null, new ModuleEventBus(), new CommandPaletteService(), BuiltInModules.CreateRegistry(BuiltInModules.All))
    {
        CurrentViewModel = new HubViewModel(_eventBus, this);
    }

    [ActivatorUtilitiesConstructor]
    public MainViewModel(
        IServiceProvider? services,
        IModuleEventBus eventBus,
        CommandPaletteService palette,
        IPageRegistry registry,
        ToastService? toasts = null)
    {
        _services = services;
        _eventBus = eventBus;
        _palette = palette;
        _registry = registry;
        Toasts = toasts ?? new ToastService();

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
        if (CurrentViewModel is null && _registry.Find("hub/hub") is { } page)
            ApplyNavigationState(page.ModuleKey, page.PageKey, ResolveViewModel(page), page.Title, page.Subtitle);
    }

    // ═══════════════════════════════════════════════════════════════
    // INavigationService Implementation
    // ═══════════════════════════════════════════════════════════════

    public void NavigateToHub() => NavigateToPage("hub", "hub");

    public void NavigateToSettings() => NavigateToPage("system", "settings");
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

        var module = _registry.Modules.FirstOrDefault(item =>
            string.Equals(item.Key, moduleKey, StringComparison.OrdinalIgnoreCase));
        var key = module?.DefaultPageKey ?? _registry.Pages.FirstOrDefault(item =>
            string.Equals(item.ModuleKey, moduleKey, StringComparison.OrdinalIgnoreCase) && item.ShowInSidebar)?.PageKey;
        if (key is not null) NavigateToPage(moduleKey, key);
    }

    public void NavigateToPage(string moduleKey, string pageKey, object? parameter = null)
    {
        if (_pendingNavigation || PendingUnsavedChanges is not null ||
            _registry.Find($"{moduleKey}/{pageKey}") is not { } page)
            return;
        _ = NavigateInternalAsync(page.ModuleKey, page.PageKey, () => ResolveViewModel(page, parameter),
            page.Title, page.Subtitle);
    }
    void INavigationService.GoBack() => _ = GoBackAsync();

    [RelayCommand]
    public async Task GoBackAsync()
    {
        if (_history.Last is not { } lastNode) return;
        var entry = lastNode.Value;
        if (await NavigateWithoutPushAsync(entry.ModuleKey, entry.PageKey, entry.ViewModel, entry.Title))
            _history.Remove(lastNode);
    }

    // ═══════════════════════════════════════════════════════════════
    // Core Navigation & Unsaved Changes Guard (Forgiveness Pillar)
    // ═══════════════════════════════════════════════════════════════

    private async Task<bool> NavigateInternalAsync(
        string moduleKey,
        string pageKey,
        Func<ObservableObject> createTarget,
        string title,
        string? subtitle = null)
    {
        if (_pendingNavigation || PendingUnsavedChanges is not null)
            return false;

        _pendingNavigation = true;
        try
        {
            if (!await CanNavigateAwayAsync())
                return false;

            var targetVm = createTarget();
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

            var previous = CurrentViewModel;
            ApplyNavigationState(moduleKey, pageKey, targetVm, title, _registry.Find($"{moduleKey}/{pageKey}")?.Subtitle);
            if (!ReferenceEquals(previous, targetVm)) (previous as IDisposable)?.Dispose();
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
        if (_registry.Find($"{moduleKey}/{pageKey}")?.CollapseSidebarOnEntry == true)
            IsSidebarExpanded = false;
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
                        Toasts.Show(outcome.ErrorMessage ?? "ذخیرهٔ تغییرات انجام نشد.", "danger");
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
            var evicted = _history.First!.Value.ViewModel;
            _history.RemoveFirst();
            (evicted as IDisposable)?.Dispose();
        }
    }

    private ObservableObject ResolveViewModel(PageDescriptor page, object? parameter = null)
    {
        if (page.ViewModelType == typeof(PlaceholderViewModel))
            return new PlaceholderViewModel
            {
                Title = parameter is null ? page.Title : $"{page.Title} (شناسه: {parameter})",
                Message = page.Subtitle
            };

        return (ObservableObject)(_services is null
            ? Activator.CreateInstance(page.ViewModelType)!
            : ActivatorUtilities.CreateInstance(_services, page.ViewModelType));
    }

    private void BuildSidebarModules()
    {
        foreach (var module in _registry.Modules.Where(module => module.ShowInSidebar))
            Modules.Add(new NavModule
            {
                Key = module.Key,
                Title = module.Title,
                Icon = G(module.IconResourceKey),
                DefaultPageKey = module.DefaultPageKey ?? "",
                IsExpanded = module.InitiallyExpanded,
                BadgeText = module.BadgeText,
                BadgeKind = module.BadgeKind,
                Items = new ObservableCollection<NavItem>(_registry.Pages
                    .Where(page => page.ShowInSidebar && page.ModuleKey == module.Key)
                    .Select(page => new NavItem
                    {
                        Key = page.PageKey,
                        Title = page.Title,
                        Icon = G(page.IconResourceKey),
                        BadgeText = page.BadgeText,
                        BadgeKind = page.BadgeKind
                    }))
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
                NavigateToPage(m.Key, item.Key);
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

        _palette.RegisterRange(_registry.Pages.Select(page => new CommandItem
        {
            Id = page.RouteKey,
            Title = page.Title,
            Description = $"{page.Subtitle} {page.SearchKeywords}",
            Category = _registry.Modules.First(module => module.Key == page.ModuleKey).Title,
            Icon = G(page.IconResourceKey),
            Execute = () => { NavigateToPage(page.ModuleKey, page.PageKey); return Task.CompletedTask; }
        }));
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
        _subscriptions.Add(_eventBus.SubscribeDisposable<ModuleBadgeUpdatedEvent>(evt =>
        {
            var mod = Modules.FirstOrDefault(m => string.Equals(m.Key, evt.ModuleKey, StringComparison.OrdinalIgnoreCase));
            if (mod is not null)
            {
                mod.BadgeText = evt.BadgeText;
                mod.BadgeKind = evt.BadgeKind;
            }
        }));

        _subscriptions.Add(_eventBus.SubscribeDisposable<NotificationToastEvent>(evt =>
            Toasts.Show(evt.Message, evt.Severity)));
    }

    public void Dispose()
    {
        foreach (var subscription in _subscriptions) subscription.Dispose();
        foreach (var entry in _history) (entry.ViewModel as IDisposable)?.Dispose();
        (CurrentViewModel as IDisposable)?.Dispose();
        if (_services is null) Toasts.Dispose();
    }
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
        if (moduleKey == "system") return $"تنظیمات / {pageTitle}";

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
