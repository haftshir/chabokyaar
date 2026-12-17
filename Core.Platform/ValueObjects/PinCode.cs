using System.Globalization;
using System.Text;
using Core.Platform.Exceptions;

namespace Core.Platform.ValueObjects;

public sealed record PinCode
{
    public PinCode(string value)
    {
        if (value is null)
            throw InvalidFormat();

        Span<char> digits = stackalloc char[6];
        var length = 0;
        foreach (var rune in value.EnumerateRunes())
        {
            if (length == digits.Length || Rune.GetUnicodeCategory(rune) != UnicodeCategory.DecimalDigitNumber)
                throw InvalidFormat();

            digits[length++] = (char)('0' + (int)Rune.GetNumericValue(rune));
        }

        if (length < 4)
            throw InvalidFormat();

        Value = new string(digits[..length]);
    }

    public string Value { get; }

    public override string ToString() => nameof(PinCode);

    private static PlatformDomainException InvalidFormat() =>
        new("PLT.INVALID_PIN_FORMAT", "پین باید از ۴ تا ۶ رقم تشکیل شود.");
}
