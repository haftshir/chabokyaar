using System.Collections.Immutable;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Ports;

namespace Chabokyaar.Application.Modules.Treasury.Fakes;

public sealed class InMemoryTreasuryRepository : ITreasuryRepository
{
    private readonly object _gate = new();
    private TreasuryState _state;

    public InMemoryTreasuryRepository()
    {
        var cashId = Guid.NewGuid();
        var bankId = Guid.NewGuid();
        var posId = Guid.NewGuid();
        var gatewayId = Guid.NewGuid();
        var cashLedger = Guid.NewGuid();
        var bankLedger = Guid.NewGuid();
        var cash = new TreasuryResourceSnapshot(cashId, TreasuryResourceKind.CashBox, "صندوق اصلی", null, null, null, null,
            25_000_000m, cashLedger, true, true, null, true);
        var bank = new TreasuryResourceSnapshot(bankId, TreasuryResourceKind.BankAccount, "حساب جاری", "ملت", "6037991234567890",
            "123456789", "IR120170000000123456789012", 100_000_000m, bankLedger, true, false, null, true);
        var pos = new TreasuryResourceSnapshot(posId, TreasuryResourceKind.PosTerminal, "کارت‌خوان فروشگاه", null, null, null, null,
            0m, Guid.NewGuid(), true, true, bankId, false);
        var gateway = new TreasuryResourceSnapshot(gatewayId, TreasuryResourceKind.PaymentGateway, "درگاه فروشگاه", null, null, null, null,
            0m, Guid.NewGuid(), true, false, bankId, false);
        _state = new TreasuryState(0, ImmutableDictionary<Guid, TreasuryResourceSnapshot>.Empty
            .Add(cashId, cash).Add(bankId, bank).Add(posId, pos).Add(gatewayId, gateway), []);
    }

    public Task<TreasuryState> ReadAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
            return Task.FromResult(_state);
    }

    public Task<bool> TryCommitAsync(long expectedVersion, TreasuryState nextState, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_state.Version != expectedVersion)
                return Task.FromResult(false);
            _state = nextState with { Version = expectedVersion + 1 };
            return Task.FromResult(true);
        }
    }
}

public sealed class InMemoryTreasuryPartyPort : ITreasuryPartyPort
{
    private readonly IReadOnlyList<TreasuryPartyDto> _parties =
    [
        new(Guid.Parse("11111111-1111-1111-1111-111111111111"), "فروشگاه مرکزی"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222222"), "تأمین‌کننده عطرستان")
    ];

    public Task<bool> ExistsAsync(Guid partyId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(partyId != Guid.Empty && _parties.Any(item => item.Id == partyId));
    }

    public Task<IReadOnlyList<TreasuryPartyDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_parties);
    }
}

public sealed class InMemoryTreasuryAccountingPort : ITreasuryAccountingPort
{
    public Task<Guid> PostAsync(TreasuryPostingRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Guid.NewGuid());
    }
}
