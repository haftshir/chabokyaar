using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Ports;

namespace Chabokyaar.Application.Modules.Commerce.Queries;

public sealed class GetTransactionHistoryQueryHandler(ITransactionHistoryReadRepository repository)
    : IQueryHandler<GetTransactionHistoryQuery, PagedResult<TransactionHistoryRowDto>>
{
    public async Task<PagedResult<TransactionHistoryRowDto>> HandleAsync(
        GetTransactionHistoryQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Validate(query);

        var documents = await repository.ReadAsync(cancellationToken);
        var matches = new List<TransactionHistoryReadModel>();
        foreach (var document in documents)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Matches(document, query))
                matches.Add(document);
        }

        var page = query.Page;
        var latestPage = matches.Count == 0 ? 1 : 1 + (matches.Count - 1) / page.PageSize;
        if (page.PageNumber > latestPage)
            throw new ArgumentOutOfRangeException(nameof(query.Page), "شمارهٔ صفحه از تعداد صفحات بیشتر است.");

        var rows = matches
            .OrderByDescending(document => document.TransactionDate)
            .ThenBy(document => document.InvoiceId.Value)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(ToRow)
            .ToArray();

        cancellationToken.ThrowIfCancellationRequested();
        return new PagedResult<TransactionHistoryRowDto>(
            Array.AsReadOnly(rows), matches.Count, page.PageNumber, page.PageSize);
    }

    private static void Validate(GetTransactionHistoryQuery query)
    {
        if (query.From > query.To)
            throw new ArgumentException("تاریخ شروع نباید بعد از تاریخ پایان باشد.", nameof(query.From));

        if (query.Page.PageNumber < 1 || query.Page.PageSize < 1)
            throw new ArgumentOutOfRangeException(nameof(query.Page), "شمارهٔ صفحه و تعداد ردیف‌ها باید مثبت باشند.");
    }

    private static bool Matches(TransactionHistoryReadModel document, GetTransactionHistoryQuery query) =>
        (query.From is null || document.TransactionDate >= query.From.Value) &&
        (query.To is null || document.TransactionDate <= query.To.Value) &&
        (query.Kind is null || document.Kind == query.Kind) &&
        (query.PersonId is null || document.PersonId == query.PersonId) &&
        (query.Status is null || document.Status == query.Status);

    private static TransactionHistoryRowDto ToRow(TransactionHistoryReadModel document) =>
        new(document.InvoiceId, document.PersonId, document.PersonNameSnapshot,
            document.Kind, document.TransactionDate, document.TotalRials, document.Status);
}
