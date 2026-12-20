namespace Core.Platform.ValueObjects;

public sealed record PinAuthenticationResult
{
    private PinAuthenticationResult(string? errorCode, string? message)
    {
        ErrorCode = errorCode;
        Message = message;
    }

    public bool IsAuthenticated => ErrorCode is null;
    public string? ErrorCode { get; }
    public string? Message { get; }

    public static PinAuthenticationResult Authenticated { get; } = new(null, null);
    public static PinAuthenticationResult InvalidPin { get; } = new("PLT.INVALID_PIN", "نام کاربری یا پین درست نیست.");
    public static PinAuthenticationResult Locked { get; } = new("PLT.USER_LOCKED", "حساب کاربری به‌طور موقت قفل است.");
    public static PinAuthenticationResult Inactive { get; } = new("PLT.USER_INACTIVE", "حساب کاربری غیرفعال است.");
}
