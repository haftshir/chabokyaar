namespace Core.SharedKernel.Ids;

public readonly record struct PartyId(Guid Value)
{
    public static PartyId New() => new(Guid.NewGuid());
}

public readonly record struct LedgerAccountId(Guid Value)
{
    public static LedgerAccountId New() => new(Guid.NewGuid());
}

public readonly record struct BankAccountId(Guid Value)
{
    public static BankAccountId New() => new(Guid.NewGuid());
}

public readonly record struct CashBoxId(Guid Value)
{
    public static CashBoxId New() => new(Guid.NewGuid());
}

public readonly record struct PosTerminalId(Guid Value)
{
    public static PosTerminalId New() => new(Guid.NewGuid());
}

public readonly record struct PaymentGatewayId(Guid Value)
{
    public static PaymentGatewayId New() => new(Guid.NewGuid());
}

public readonly record struct ChequeId(Guid Value)
{
    public static ChequeId New() => new(Guid.NewGuid());
}
