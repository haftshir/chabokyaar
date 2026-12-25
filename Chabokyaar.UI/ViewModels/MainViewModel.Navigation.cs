using System.Diagnostics;
using Chabokyaar.UI.Models;
using Chabokyaar.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels;

public partial class MainViewModel
{
    private readonly LinkedList<NavigationEntry> _history = new();
    private NavigationEntry? _currentEntry;
    private bool _pendingNavigation;

    public void Initialize()
    {
        if (CurrentViewModel is null)
            NavigateToHub();
    }

    public void NavigateToHub() => NavigateToPage("hub", "hub");

    public void NavigateToSettings() => NavigateToPage("system", "settings");

    public void NavigateToModule(string moduleKey)
    {
        if (string.IsNullOrWhiteSpace(moduleKey) || moduleKey == "hub")
        {
            NavigateToHub();
            return;
        }

        if (moduleKey is "system" or "settings")
        {
            NavigateToSettings();
            return;
        }

        var module = _registry.Modules.FirstOrDefault(item =>
            string.Equals(item.Key, moduleKey, StringComparison.OrdinalIgnoreCase));
        var pageKey = module?.DefaultPageKey ?? _registry.Pages.FirstOrDefault(item =>
            item.ShowInSidebar && string.Equals(item.ModuleKey, moduleKey, StringComparison.OrdinalIgnoreCase))?.PageKey;
        if (pageKey is not null)
            NavigateToPage(moduleKey, pageKey);
    }

    public void NavigateToPage(string moduleKey, string pageKey, object? parameter = null)
    {
        if (_registry.Find($"{moduleKey}/{pageKey}") is { } page)
            _ = NavigateAsync(new NavigationEntry(page, () => ResolveViewModel(page, parameter)));
    }

    public Task<bool> NavigateToAsync(string routeKey)
        => _registry.Find(routeKey) is { } page
            ? NavigateAsync(new NavigationEntry(page, () => ResolveViewModel(page)))
            : Task.FromResult(false);

    public Task<bool> NavigateToAsync<TIntent>(string routeKey, TIntent intent)
    {
        var page = _registry.Find(routeKey);
        if (page is null)
            return Task.FromResult(false);

        if (!typeof(INavigationAware<TIntent>).IsAssignableFrom(page.ViewModelType))
        {
            Toasts.Show("این صفحه مقصد مناسبی برای درخواست نیست.", "warn");
            return Task.FromResult(false);
        }

        var target = new NavigationEntry(page, () => ResolveViewModel(page),
            viewModel => ((INavigationAware<TIntent>)viewModel).ApplyNavigationIntentAsync(intent));
        return NavigateAsync(target);
    }

    void INavigationService.GoBack() => _ = GoBackAsync();

    private bool CanGoBack() => _history.Count > 0 && !_pendingNavigation;

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    public async Task GoBackAsync()
    {
        if (_history.Last is { } last)
            await NavigateAsync(last.Value, isBack: true);
    }

    private async Task<bool> NavigateAsync(NavigationEntry target, bool isBack = false)
    {
        if (_pendingNavigation || Interactions.IsOpen)
            return false;

        _pendingNavigation = true;
        GoBackCommand.NotifyCanExecuteChanged();
        var previous = CurrentViewModel;
        var targetViewModel = target.Instance;
        var previousDeactivated = false;
        try
        {
            if (!await Interactions.ConfirmLeaveAsync(previous, Toasts))
                return false;

            if (targetViewModel is null)
            {
                targetViewModel = target.Create();
                if (target.ApplyIntent is not null)
                    await target.ApplyIntent(targetViewModel);
            }

            if (previous is INavigationAware leaving)
            {
                await leaving.OnNavigatedFromAsync();
                previousDeactivated = true;
            }

            if (targetViewModel is INavigationAware arriving)
                await arriving.OnNavigatedToAsync();

            CommitNavigation(target, targetViewModel, previous, isBack);
            return true;
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
            if (target.Instance is null)
                (targetViewModel as IDisposable)?.Dispose();
            if (previousDeactivated && ReferenceEquals(previous, CurrentViewModel) && previous is INavigationAware page)
                await RestorePageLifecycleAsync(page);
            Toasts.Show("باز کردن صفحه انجام نشد. دوباره تلاش کنید.", "danger");
            return false;
        }
        finally
        {
            _pendingNavigation = false;
            GoBackCommand.NotifyCanExecuteChanged();
        }
    }

    private static async Task RestorePageLifecycleAsync(INavigationAware page)
    {
        try
        {
            await page.OnNavigatedToAsync();
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
        }
    }

    private void CommitNavigation(NavigationEntry target, ObservableObject viewModel, ObservableObject? previous, bool isBack)
    {
        var canReuse = previous is not IDirtyState { HasUnsavedChanges: true };
        var keepPrevious = !isBack && _currentEntry is not null && canReuse;
        if (isBack)
        {
            _history.RemoveLast();
        }
        else if (_currentEntry is { } current)
        {
            current.Instance = keepPrevious ? previous : null;
            _history.AddLast(current);

            if (_history.Count > MaxHistoryDepth)
            {
                var oldest = _history.First!.Value;
                _history.RemoveFirst();
                (oldest.Instance as IDisposable)?.Dispose();
            }
        }

        _currentEntry = target;
        target.Instance = viewModel;
        var page = target.Page;
        ApplyNavigationState(page.ModuleKey, page.PageKey, viewModel, page.Title, page.Subtitle);

        if (!keepPrevious)
            (previous as IDisposable)?.Dispose();
    }

    private sealed record NavigationEntry(
        PageDescriptor Page, Func<ObservableObject> Create, Func<ObservableObject, Task>? ApplyIntent = null)
    {
        public ObservableObject? Instance { get; set; }
    }
}
