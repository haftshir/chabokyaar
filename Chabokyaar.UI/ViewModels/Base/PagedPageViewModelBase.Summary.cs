using Chabokyaar.Application.Common;

namespace Chabokyaar.UI.ViewModels.Base;

public abstract class PagedPageViewModelBase<TItem, TSummary> : PagedPageViewModelBase<TItem>
{
    public TSummary? Summary { get; private set; }

    protected abstract Task<PagedResult<TItem, TSummary>> FetchPageWithSummaryAsync(
        PageRequest request, CancellationToken cancellationToken);

    protected sealed override async Task<PagedResult<TItem>> FetchPageAsync(
        PageRequest request, CancellationToken cancellationToken)
        => await FetchPageWithSummaryAsync(request, cancellationToken);

    protected sealed override void ApplySummary(PagedResult<TItem> result)
    {
        Summary = ((PagedResult<TItem, TSummary>)result).Summary;
        OnPropertyChanged(nameof(Summary));
    }
}
