using Core.Treasury.Exceptions;

namespace Core.Treasury.ValueObjects;

public sealed record BankAccountNumber
{
    public string Value { get; }

    private BankAccountNumber(string value) => Value = value;

    public static BankAccountNumber Create(string value)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrWhiteSpace(normalized) || !normalized.All(char.IsDigit))
            throw new TreasuryDomainException("شماره حساب بانک باید فقط شامل رقم باشد.", "TREASURY_BANK_ACCOUNT_INVALID");
        return new BankAccountNumber(normalized);
    }
}
