using Chabokyaar.Application.Modules.Commerce.Ports;
using Core.Commerce.Entities;
using Core.Commerce.ValueObjects;
using Core.SharedKernel.Ids;

namespace Chabokyaar.Application.Modules.Commerce.Fakes;

public sealed class InMemoryTransactionHistoryReadRepository : ITransactionHistoryReadRepository
{
    private readonly IReadOnlyList<TransactionHistoryReadModel> _snapshot = CreateSeed();

    public Task<IReadOnlyList<TransactionHistoryReadModel>> ReadAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_snapshot);
    }

    private static IReadOnlyList<TransactionHistoryReadModel> CreateSeed()
    {
        var maryam = SeedPersonId(1);
        var amir = SeedPersonId(2);
        var walkIn = SeedPersonId(3);
        var nazanin = SeedPersonId(4);
        var reza = SeedPersonId(5);

        return Array.AsReadOnly<TransactionHistoryReadModel>(
        [
            new(SeedInvoiceId(1), maryam, "مریم احمدی", InvoiceKind.Sale,
                new DateOnly(2026, 12, 26), 2_500_000m, InvoiceStatus.Confirmed),
            new(SeedInvoiceId(2), amir, "امیر رضایی", InvoiceKind.Sale,
                new DateOnly(2026, 12, 24), 6_400_000m, InvoiceStatus.Delivered),
            new(SeedInvoiceId(3), maryam, "مریم احمدی", InvoiceKind.Sale,
                new DateOnly(2026, 12, 23), 1_850_000m, InvoiceStatus.Returned),
            new(SeedInvoiceId(4), walkIn, "رهگذر", InvoiceKind.Sale,
                new DateOnly(2026, 12, 25), 890_000m, InvoiceStatus.Confirmed, IsWalkIn: true),
            new(SeedInvoiceId(5), nazanin, "نازنین محمدی", InvoiceKind.Sale,
                new DateOnly(2026, 12, 26), 4_200_000m, InvoiceStatus.Draft),
            new(SeedInvoiceId(6), nazanin, "نازنین محمدی", InvoiceKind.Purchase,
                new DateOnly(2026, 12, 22), 11_250_000m, InvoiceStatus.Confirmed),
            new(SeedInvoiceId(7), reza, "رضا کریمی", InvoiceKind.Purchase,
                new DateOnly(2026, 12, 20), 19_680_000m, InvoiceStatus.Delivered),
            new(SeedInvoiceId(8), reza, "رضا کریمی", InvoiceKind.Purchase,
                new DateOnly(2026, 12, 19), 3_780_000m, InvoiceStatus.Cancelled)
        ]);
    }

    private static InvoiceId SeedInvoiceId(int sequence) => new(new Guid(sequence, 0, 1, new byte[8]));

    private static PartyId SeedPersonId(int sequence) => new(new Guid(sequence, 0, 2, new byte[8]));
}
