using Chabokyaar.Application.Common;

namespace Chabokyaar.Application.UnitTests;

public sealed class PaginationTests
{
    [Fact]
    public void SkipRejectsInvalidPagesAndOffsetsThatCannotFitInAnInt()
    {
        Assert.Equal(0, new PageRequest().Skip);
        Assert.Equal(50, new PageRequest(PageNumber: 3).Skip);
        Assert.Throws<ArgumentOutOfRangeException>(() => new PageRequest(PageNumber: 0).Skip);
        Assert.Throws<ArgumentOutOfRangeException>(() => new PageRequest(PageSize: 0).Skip);
        Assert.Throws<OverflowException>(() => new PageRequest(PageNumber: int.MaxValue).Skip);
    }

    [Fact]
    public void SummaryResultReportsTheLastPartialPageWithoutOverflow()
    {
        var pageSize = int.MaxValue - 1;
        var result = new PagedResult<int, decimal>([1], int.MaxValue, 2, pageSize, 75m);

        Assert.Equal(2, result.TotalPages);
        Assert.True(result.HasPreviousPage);
        Assert.False(result.HasNextPage);
        Assert.Equal(75m, result.Summary);
    }
}
