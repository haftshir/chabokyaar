using Core.Treasury.Exceptions;

namespace Core.Treasury.ValueObjects;

public sealed record BankCardNumber
{
    public string Value { get; }

    private BankCardNumber(string value) => Value = value;

    public static BankCardNumber Create(string value)
    {
        var normalized = value?.Trim().Replace("-", string.Empty).Replace(" ", string.Empty);
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length != 16 || !normalized.All(char.IsDigit))
            throw new TreasuryDomainException("شماره کارت بانک باید ۱۶ رقم باشد.", "TREASURY_BANK_CARD_INVALID");
        return new BankCardNumber(normalized);
    }
}
