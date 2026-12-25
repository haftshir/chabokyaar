namespace Chabokyaar.Application.Common;

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int PageNumber,
    int PageSize)
{
    public int TotalPages => TotalCount > 0 && PageSize > 0 ? 1 + (TotalCount - 1) / PageSize : 0;
    public bool HasPreviousPage => PageNumber > 1 && TotalPages > 0;
    public bool HasNextPage => PageNumber < TotalPages;
}

public sealed record PagedResult<TItem, TSummary>(
    IReadOnlyList<TItem> Items,
    int TotalCount,
    int PageNumber,
    int PageSize,
    TSummary Summary) : PagedResult<TItem>(Items, TotalCount, PageNumber, PageSize);
