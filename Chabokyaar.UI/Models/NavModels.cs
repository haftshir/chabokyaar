using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Chabokyaar.UI.Models;

/// <summary>یک آیتم ناوبری (صفحه).</summary>
public partial class NavItem : ObservableObject
{
    public string Key { get; init; } = "";
    public string Title { get; init; } = "";
    public Geometry Icon { get; init; } = Geometry.Empty;

    /// <summary>متن badge کنار آیتم (اختیاری).</summary>
    public string? BadgeText { get; init; }

    /// <summary>نوع badge: mint|warn|danger|accent|surface</summary>
    public string? BadgeKind { get; init; }

    [ObservableProperty] private bool isActive;
}

/// <summary>یک ماژول (گروه آیتم‌ها) در سایدبار.</summary>
public partial class NavModule : ObservableObject
{
    public string Key { get; init; } = "";
    public string Title { get; init; } = "";
    public Geometry Icon { get; init; } = Geometry.Empty;

    /// <summary>کلید صفحه‌ی پیش‌فرض ماژول (اولین آیتم).</summary>
    public string DefaultPageKey { get; init; } = "";

    public ObservableCollection<NavItem> Items { get; init; } = new();

    [ObservableProperty] private bool isExpanded;
    [ObservableProperty] private bool isActive;
    [ObservableProperty] private string? badgeText;
    [ObservableProperty] private string? badgeKind;
}
