using Core.Platform.Exceptions;

namespace Core.Platform.ValueObjects;

public sealed record Username
{
    public Username(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new PlatformDomainException("PLT.USERNAME_REQUIRED", "نام کاربری الزامی است.");

        Value = value.Trim();
    }

    public string Value { get; }
}
