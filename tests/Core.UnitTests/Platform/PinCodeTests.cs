using Core.Platform.Exceptions;
using Core.Platform.ValueObjects;

namespace Core.UnitTests.Platform;

public sealed class PinCodeTests
{
    [Theory]
    [InlineData("0123", "0123")]
    [InlineData("۰۱۲۳۴", "01234")]
    [InlineData("٠١٢٣٤٥", "012345")]
    public void AcceptsFourToSixDecimalDigitsAndPreservesLeadingZeros(string input, string expected)
    {
        var pin = new PinCode(input);

        Assert.Equal(expected, pin.Value);
        Assert.Equal(new PinCode(expected), pin);
        Assert.DoesNotContain(expected, pin.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("1234567")]
    [InlineData("123A")]
    [InlineData(" 1234")]
    [InlineData("12 34")]
    [InlineData("123²")]
    public void RejectsInvalidPins(string input)
    {
        Assert.Equal("PLT.INVALID_PIN_FORMAT", Assert.Throws<PlatformDomainException>(() => new PinCode(input)).Code);
    }
}
