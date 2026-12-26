using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Core.Commerce.Entities;

namespace Chabokyaar.Application.Modules.Commerce.Queries;

public sealed class SearchTransactionPeopleQueryHandler(ITransactionHistoryReadRepository repository)
    : IQueryHandler<SearchTransactionPeopleQuery, IReadOnlyList<TransactionPersonCardDto>>
{
    public async Task<IReadOnlyList<TransactionPersonCardDto>> HandleAsync(
        SearchTransactionPeopleQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (query.Limit < 1)
            throw new ArgumentOutOfRangeException(nameof(query.Limit), "تعداد نتایج جست‌وجو باید مثبت باشد.");

        var terms = NormalizeName(query.SearchText).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var documents = await repository.ReadAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        var cards = new List<TransactionPersonCardDto>();
        foreach (var history in documents.GroupBy(document => document.PersonId))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var newest = history
                .OrderByDescending(document => document.TransactionDate)
                .ThenBy(document => document.InvoiceId.Value)
                .First();

            var normalizedName = NormalizeName(newest.PersonNameSnapshot);
            if (!terms.All(term => normalizedName.Contains(term, StringComparison.Ordinal)))
                continue;

            cards.Add(new TransactionPersonCardDto(
                newest.PersonId,
                newest.PersonNameSnapshot,
                history.Any(document => document.Kind == InvoiceKind.Sale),
                history.Any(document => document.Kind == InvoiceKind.Purchase),
                newest.IsWalkIn));
        }

        var results = cards
            .OrderBy(card => NormalizeName(card.DisplayName), StringComparer.Ordinal)
            .ThenBy(card => card.PersonId.Value)
            .Take(query.Limit)
            .ToArray();

        cancellationToken.ThrowIfCancellationRequested();
        return Array.AsReadOnly(results);
    }

    private static string NormalizeName(string value)
    {
        var normalized = value
            .Replace('\u064A', '\u06CC')
            .Replace('\u0649', '\u06CC')
            .Replace('\u0643', '\u06A9')
            .Replace('\u200C', ' ')
            .ToUpperInvariant();

        return string.Join(' ', normalized.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
