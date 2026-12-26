using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Fakes;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Core.Commerce.Entities;
using Core.Commerce.ValueObjects;
using Core.SharedKernel.Ids;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.Application.UnitTests.Commerce;

public sealed class TransactionPeopleQueryTests
{
    [Theory]
    [InlineData(" نازنين   محمدي ")]
    [InlineData("محمدی نازنین")]
    public async Task SearchNormalizesNamesAndKeepsRolesFromBothTransactionTypes(string searchText)
    {
        var handler = new SearchTransactionPeopleQueryHandler(new InMemoryTransactionHistoryReadRepository());

        var person = Assert.Single(await handler.HandleAsync(new SearchTransactionPeopleQuery(searchText)));

        Assert.Equal("نازنین محمدی", person.DisplayName);
        Assert.True(person.HasSales);
        Assert.True(person.HasPurchases);
        Assert.False(person.IsWalkIn);
    }

    [Fact]
    public async Task EmptySearchListsPeopleWithALimitAndWalkInHasItsOwnFlag()
    {
        var handler = new SearchTransactionPeopleQueryHandler(new InMemoryTransactionHistoryReadRepository());

        Assert.Equal(5, (await handler.HandleAsync(new SearchTransactionPeopleQuery(""))).Count);
        Assert.Equal(2, (await handler.HandleAsync(new SearchTransactionPeopleQuery("", Limit: 2))).Count);
        Assert.True(Assert.Single(await handler.HandleAsync(new SearchTransactionPeopleQuery("رهگذر"))).IsWalkIn);
        Assert.Empty(await handler.HandleAsync(new SearchTransactionPeopleQuery("نام ناموجود")));
    }

    [Fact]
    public async Task SameNamePeopleStaySeparateAndEarlierDocumentsKeepTheirRecordedName()
    {
        var firstPerson = PartyId.New();
        var secondPerson = PartyId.New();
        var repository = new SnapshotRepository(
        [
            new(InvoiceId.New(), firstPerson, "محمد نوری", InvoiceKind.Sale,
                new DateOnly(2026, 12, 24), 1_000m, InvoiceStatus.Confirmed),
            new(InvoiceId.New(), firstPerson, "محمد رضایی", InvoiceKind.Purchase,
                new DateOnly(2026, 12, 25), 2_000m, InvoiceStatus.Confirmed),
            new(InvoiceId.New(), secondPerson, "محمد رضایی", InvoiceKind.Sale,
                new DateOnly(2026, 12, 26), 3_000m, InvoiceStatus.Confirmed)
        ]);
        var peopleHandler = new SearchTransactionPeopleQueryHandler(repository);
        var historyHandler = new GetTransactionHistoryQueryHandler(repository);

        var people = await peopleHandler.HandleAsync(new SearchTransactionPeopleQuery("محمد رضایی"));
        var history = await historyHandler.HandleAsync(new GetTransactionHistoryQuery(new PageRequest(), PersonId: firstPerson));

        Assert.Equal(2, people.Count);
        Assert.Contains(people, person => person.PersonId == secondPerson);
        var firstCard = Assert.Single(people, person => person.PersonId == firstPerson);
        Assert.True(firstCard.HasSales && firstCard.HasPurchases);
        Assert.Equal(new[] { "محمد رضایی", "محمد نوری" }, history.Items.Select(row => row.PersonNameSnapshot));
    }

    [Fact]
    public async Task BothHandlersUseTheRegisteredReadRepositoryAndRespectCancellation()
    {
        using var provider = new ServiceCollection()
            .AddChabokyaarApplication()
            .AddChabokyaarInMemoryFakes()
            .BuildServiceProvider();
        var history = provider.GetRequiredService<IQueryHandler<GetTransactionHistoryQuery, PagedResult<TransactionHistoryRowDto>>>();
        var people = provider.GetRequiredService<IQueryHandler<SearchTransactionPeopleQuery, IReadOnlyList<TransactionPersonCardDto>>>();
        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        Assert.Same(firstScope.ServiceProvider.GetRequiredService<ITransactionHistoryReadRepository>(),
            secondScope.ServiceProvider.GetRequiredService<ITransactionHistoryReadRepository>());
        Assert.NotEmpty((await history.HandleAsync(new GetTransactionHistoryQuery(new PageRequest()))).Items);
        Assert.NotEmpty(await people.HandleAsync(new SearchTransactionPeopleQuery("")));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            people.HandleAsync(new SearchTransactionPeopleQuery(""), cancelled.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            history.HandleAsync(new GetTransactionHistoryQuery(new PageRequest()), cancelled.Token));
    }

    private sealed class SnapshotRepository(IReadOnlyList<TransactionHistoryReadModel> documents)
        : ITransactionHistoryReadRepository
    {
        public Task<IReadOnlyList<TransactionHistoryReadModel>> ReadAsync(CancellationToken cancellationToken) =>
            Task.FromResult(documents);
    }
}
