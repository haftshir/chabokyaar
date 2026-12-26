using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Commerce.Fakes;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Core.Commerce.Entities;
using Core.SharedKernel.Ids;

namespace Chabokyaar.Application.UnitTests.Commerce;

public sealed class TransactionHistoryQueryTests
{
    private readonly GetTransactionHistoryQueryHandler _handler = new(new InMemoryTransactionHistoryReadRepository());

    [Fact]
    public async Task FiltersCombineAndIncludeBothDateBoundaries()
    {
        var maryam = await FindMaryamAsync();
        var query = new GetTransactionHistoryQuery(
            new PageRequest(PageSize: 1),
            From: new DateOnly(2026, 12, 23),
            To: new DateOnly(2026, 12, 26),
            Kind: InvoiceKind.Sale,
            PersonId: maryam);

        var first = await _handler.HandleAsync(query);
        var second = await _handler.HandleAsync(query with { Page = query.Page with { PageNumber = 2 } });
        var returned = await _handler.HandleAsync(query with { Status = InvoiceStatus.Returned });

        Assert.Equal(2, first.TotalCount);
        Assert.Equal(2, first.TotalPages);
        Assert.True(first.HasNextPage);
        Assert.Equal(new DateOnly(2026, 12, 26), Assert.Single(first.Items).TransactionDate);
        Assert.Equal(2, second.PageNumber);
        Assert.Equal(new DateOnly(2026, 12, 23), Assert.Single(second.Items).TransactionDate);
        Assert.Equal(1, returned.TotalCount);
        Assert.Equal(1_850_000m, Assert.Single(returned.Items).TotalRials);
    }

    [Fact]
    public async Task SameDateDocumentsHaveAStableOrderAcrossPages()
    {
        var first = await _handler.HandleAsync(new GetTransactionHistoryQuery(new PageRequest(PageSize: 1)));
        var second = await _handler.HandleAsync(new GetTransactionHistoryQuery(new PageRequest(PageNumber: 2, PageSize: 1)));
        var purchase = await _handler.HandleAsync(new GetTransactionHistoryQuery(new PageRequest(), Kind: InvoiceKind.Purchase));

        Assert.Equal(8, first.TotalCount);
        var firstRow = Assert.Single(first.Items);
        var secondRow = Assert.Single(second.Items);
        Assert.Equal(firstRow.TransactionDate, secondRow.TransactionDate);
        Assert.True(firstRow.InvoiceId.Value.CompareTo(secondRow.InvoiceId.Value) < 0);
        Assert.Equal(3, purchase.TotalCount);
        Assert.All(purchase.Items, row => Assert.Equal(InvoiceKind.Purchase, row.Kind));
    }

    [Fact]
    public async Task EmptyFilterResultAllowsFirstPageAndRejectsLaterPages()
    {
        var query = new GetTransactionHistoryQuery(new PageRequest(), PersonId: PartyId.New());

        var empty = await _handler.HandleAsync(query);

        Assert.Empty(empty.Items);
        Assert.Equal(0, empty.TotalCount);
        Assert.False(empty.HasNextPage);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _handler.HandleAsync(query with { Page = query.Page with { PageNumber = 2 } }));
    }

    [Fact]
    public async Task InvalidDateRangeAndPageAreRejected()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _handler.HandleAsync(new GetTransactionHistoryQuery(
            new PageRequest(), From: new DateOnly(2026, 12, 26), To: new DateOnly(2026, 12, 25))));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _handler.HandleAsync(new GetTransactionHistoryQuery(new PageRequest(PageSize: 0))));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _handler.HandleAsync(new GetTransactionHistoryQuery(new PageRequest(PageNumber: int.MaxValue))));
    }

    private static async Task<PartyId> FindMaryamAsync()
    {
        var handler = new SearchTransactionPeopleQueryHandler(new InMemoryTransactionHistoryReadRepository());
        return Assert.Single(await handler.HandleAsync(new SearchTransactionPeopleQuery("مریم"))).PersonId;
    }
}
