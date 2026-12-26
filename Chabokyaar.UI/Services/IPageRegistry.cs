using System.Windows;
using Chabokyaar.UI.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Chabokyaar.UI.Services;

public interface IPageRegistry
{
    IReadOnlyList<ModuleDescriptor> Modules { get; }
    IReadOnlyList<PageDescriptor> Pages { get; }
    void RegisterModule(ModuleDescriptor module);
    void RegisterPage(PageDescriptor page);
    PageDescriptor? Find(string routeKey);
}

public sealed class PageRegistry : IPageRegistry
{
    private readonly Dictionary<string, ModuleDescriptor> _modules = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, PageDescriptor> _pages = new(StringComparer.OrdinalIgnoreCase);
    private bool _sealed;

    public IReadOnlyList<ModuleDescriptor> Modules => _modules.Values.OrderBy(module => module.Order).ToArray();
    public IReadOnlyList<PageDescriptor> Pages => _pages.Values.ToArray();

    public void RegisterModule(ModuleDescriptor module)
    {
        EnsureOpen();
        if (string.IsNullOrWhiteSpace(module.Key) || module.Key.Contains('/'))
            throw new ArgumentException("A module must have a valid key.", nameof(module));
        if (module.ShowInSidebar && _modules.Values.Count(item => item.ShowInSidebar) >= 5)
            throw new InvalidOperationException("The sidebar supports at most five modules.");
        _modules.Add(module.Key, module);
    }

    public void RegisterPage(PageDescriptor page)
    {
        EnsureOpen();
        if (!_modules.ContainsKey(page.ModuleKey) || string.IsNullOrWhiteSpace(page.PageKey) ||
            page.PageKey.Split('/').Any(string.IsNullOrWhiteSpace) ||
            !string.Equals(page.RouteKey, $"{page.ModuleKey}/{page.PageKey}", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Register the module first and use a route with nonempty page segments.", nameof(page));
        if (!typeof(ObservableObject).IsAssignableFrom(page.ViewModelType) || page.ViewModelType.IsAbstract ||
            !typeof(FrameworkElement).IsAssignableFrom(page.ViewType) || page.ViewType.IsAbstract ||
            page.ViewType.GetConstructor(Type.EmptyTypes) is null)
            throw new ArgumentException("A page requires a concrete view model and a view with a public default constructor.", nameof(page));
        if (_pages.Values.Any(item => item.ViewModelType == page.ViewModelType && item.ViewType != page.ViewType))
            throw new InvalidOperationException("A view model type can only map to one view type.");
        if (page.ShowInSidebar && _pages.Values.Count(item => item.ShowInSidebar &&
            string.Equals(item.ModuleKey, page.ModuleKey, StringComparison.OrdinalIgnoreCase)) >= 7)
            throw new InvalidOperationException("A module supports at most seven sidebar pages.");
        _pages.Add(page.RouteKey, page);
    }

    public PageDescriptor? Find(string routeKey) => _pages.GetValueOrDefault(routeKey);

    internal void Seal()
    {
        foreach (var module in Modules)
            if (module.DefaultPageKey is { } key && Find($"{module.Key}/{key}") is null)
                throw new InvalidOperationException($"The default page for '{module.Key}' is missing.");
        _sealed = true;
    }

    private void EnsureOpen()
    {
        if (_sealed) throw new InvalidOperationException("Register modules before building the shell.");
    }
}
