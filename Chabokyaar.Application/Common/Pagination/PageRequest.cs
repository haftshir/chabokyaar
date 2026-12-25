namespace Chabokyaar.Application.Common;

public sealed record PageRequest(
    int PageNumber = 1,
    int PageSize = 25,
    string? SearchTerm = null,
    string? SortBy = null,
    bool SortDescending = false)
{
    public int Skip
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(PageNumber, 1);
            ArgumentOutOfRangeException.ThrowIfLessThan(PageSize, 1);

            return checked((PageNumber - 1) * PageSize);
        }
    }
}
