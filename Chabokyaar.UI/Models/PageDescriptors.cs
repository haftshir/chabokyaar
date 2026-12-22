namespace Chabokyaar.UI.Models;

public sealed record ModuleDescriptor(string Key, string Title, string IconResourceKey, int Order,
    string? DefaultPageKey = null, bool ShowInSidebar = true, bool InitiallyExpanded = false,
    string? BadgeText = null, string? BadgeKind = null);

public sealed record PageDescriptor(string RouteKey, string ModuleKey, string Title, string Subtitle,
    string IconResourceKey, Type ViewModelType, Type ViewType, bool ShowInSidebar = true,
    string SearchKeywords = "", string? BadgeText = null, string? BadgeKind = null, bool CollapseSidebarOnEntry = false)
{
    public string PageKey => RouteKey[(RouteKey.IndexOf('/') + 1)..];
}
