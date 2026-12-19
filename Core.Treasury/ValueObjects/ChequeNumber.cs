using Core.Treasury.Exceptions;

namespace Core.Treasury.ValueObjects;

public sealed record ChequeNumber
{
    public string Value { get; }

    private ChequeNumber(string value) => Value = value;

    public static ChequeNumber Create(string value)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
            throw new TreasuryDomainException("شماره چک اجباری است.", "TREASURY_CHEQUE_NUMBER_REQUIRED");
        return new ChequeNumber(normalized);
    }
}
