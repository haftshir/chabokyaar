using Core.Treasury.Exceptions;

namespace Core.Treasury.ValueObjects;

public sealed record Iban
{
    public string Value { get; }

    private Iban(string value) => Value = value;

    public static Iban Create(string value)
    {
        var normalized = value?.Trim().Replace(" ", string.Empty).ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length != 26 || !normalized.StartsWith("IR") || !normalized[2..].All(char.IsDigit))
            throw new TreasuryDomainException("شماره شبا باید با IR و ۲۴ رقم معتبر باشد.", "TREASURY_IBAN_INVALID");
        return new Iban(normalized);
    }
}
