using System.Windows.Threading;
using Chabokyaar.Application.Common;
using Chabokyaar.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Base;

public abstract partial class PagedPageViewModelBase<TItem> : PageViewModelBase, INavigationAware
{
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private PageRequest _request = new();
    private PagedResult<TItem> _page = new([], 0, 1, 25);
    private bool _isActive;
    private bool _needsRefresh = true;
    private bool _disposed;
    private bool _refreshScheduled;

    [ObservableProperty] private string searchTerm = "";

    public IReadOnlyList<TItem> Items => _page.Items;
    public int PageNumber => _page.PageNumber;
    public int PageSize => _page.PageSize;
    public int TotalCount => _page.TotalCount;
    public int TotalPages => _page.TotalPages;
    public bool HasPreviousPage => _page.HasPreviousPage;
    public bool HasNextPage => _page.HasNextPage;

    protected abstract Task<PagedResult<TItem>> FetchPageAsync(PageRequest request, CancellationToken cancellationToken);

    public virtual Task OnNavigatedToAsync()
    {
        _isActive = true;
        return _needsRefresh || HasError ? RefreshAsync() : Task.CompletedTask;
    }

    public virtual Task OnNavigatedFromAsync()
    {
        _isActive = false;
        return Task.CompletedTask;
    }

    [RelayCommand]
    public Task RefreshAsync() => LoadAsync(_request);

    [RelayCommand]
    private Task SearchAsync()
        => LoadAsync(_request with { PageNumber = 1, SearchTerm = SearchTerm.Trim() });

    protected Task ApplySortAsync(string? sortBy, bool descending)
        => LoadAsync(_request with { PageNumber = 1, SortBy = sortBy, SortDescending = descending });

    protected Task LoadPageNumberAsync(int pageNumber)
        => LoadAsync(_request with { PageNumber = pageNumber });

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private Task NextPageAsync()
        => LoadAsync(_request with { PageNumber = PageNumber + 1 });

    private bool CanGoNext() => !IsBusy && HasNextPage;

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private Task PreviousPageAsync()
        => LoadAsync(_request with { PageNumber = PageNumber - 1 });

    private bool CanGoPrevious() => !IsBusy && HasPreviousPage;

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private Task FirstPageAsync() => LoadAsync(_request with { PageNumber = 1 });

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private Task LastPageAsync() => LoadAsync(_request with { PageNumber = TotalPages });

    private bool CanChangePageSize(int pageSize) => !IsBusy && pageSize > 0 && pageSize != PageSize;

    [RelayCommand(CanExecute = nameof(CanChangePageSize))]
    private Task ChangePageSizeAsync(int pageSize)
        => LoadAsync(_request with { PageNumber = 1, PageSize = pageSize });

    protected void SubscribeSmartRefresh<TEvent>(IModuleEventBus events, Func<TEvent, bool>? matches = null)
        where TEvent : class
    {
        TrackSubscription(events.SubscribeDisposable<TEvent>(message =>
        {
            _dispatcher.InvokeAsync(() =>
            {
                if (_disposed || (matches is not null && !matches(message)))
                    return;

                _needsRefresh = true;
                ScheduleRefresh();
            }, DispatcherPriority.DataBind);
        }));
    }

    private void ScheduleRefresh()
    {
        if (_disposed || !_isActive || IsBusy || !_needsRefresh || _refreshScheduled)
            return;

        _refreshScheduled = true;
        _dispatcher.InvokeAsync(async () =>
        {
            _refreshScheduled = false;
            if (!_disposed && _isActive && !IsBusy && _needsRefresh)
                await RefreshAsync();
        }, DispatcherPriority.Background);
    }

    private async Task LoadAsync(PageRequest request)
    {
        _request = request;
        _needsRefresh = false;
        var loading = RunSafeAsync(async token =>
        {
            var result = await FetchPageAsync(request, token);
            token.ThrowIfCancellationRequested();

            var lastPage = Math.Max(1, result.TotalPages);
            if (result.Items.Count == 0 && request.PageNumber > lastPage)
            {
                result = await FetchPageAsync(request with { PageNumber = lastPage }, token);
                token.ThrowIfCancellationRequested();
            }

            _request = request with { PageNumber = result.PageNumber, PageSize = result.PageSize };
            _page = result;
            ApplySummary(result);
            IsEmpty = result.Items.Count == 0;
            OnPropertyChanged(nameof(Items));
            OnPropertyChanged(nameof(PageNumber));
            OnPropertyChanged(nameof(PageSize));
            OnPropertyChanged(nameof(TotalCount));
            OnPropertyChanged(nameof(TotalPages));
            OnPropertyChanged(nameof(HasPreviousPage));
            OnPropertyChanged(nameof(HasNextPage));
        }, "بارگذاری داده‌ها انجام نشد.", "دوباره برای بارگذاری تلاش کنید.", emptyIsLoaded: false);

        UpdatePagerCommands();
        await loading;
        UpdatePagerCommands();
        ScheduleRefresh();
    }

    protected virtual void ApplySummary(PagedResult<TItem> result) { }

    private void UpdatePagerCommands()
    {
        FirstPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
        PreviousPageCommand.NotifyCanExecuteChanged();
        LastPageCommand.NotifyCanExecuteChanged();
        ChangePageSizeCommand.NotifyCanExecuteChanged();
    }

    public override void Dispose()
    {
        _disposed = true;
        base.Dispose();
    }
}
