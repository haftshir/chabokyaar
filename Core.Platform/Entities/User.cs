using Core.Platform.Enums;
using Core.Platform.Exceptions;
using Core.Platform.ValueObjects;

namespace Core.Platform.Entities;

public sealed class User
{
    private const int MaxFailedPinAttempts = 5;
    private static readonly TimeSpan PinLockDuration = TimeSpan.FromMinutes(1);
    private readonly PinCredential _pinCredential;

    private User(string fullName, Username username, PinCredential pinCredential)
    {
        Id = UserId.New();
        FullName = fullName;
        Username = username;
        _pinCredential = pinCredential;
    }

    public UserId Id { get; }
    public string FullName { get; }
    public Username Username { get; }
    public UserRole Role { get; } = UserRole.Admin;
    public string PinHash => _pinCredential.PinHash;
    public string? PasswordHash { get; }
    public bool IsActive { get; private set; } = true;
    public int FailedPinAttempts { get; private set; }
    public DateTimeOffset? LockedUntil { get; private set; }

    public static User CreateAdmin(string fullName, Username username, PinCredential pinCredential)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new PlatformDomainException("PLT.FULL_NAME_REQUIRED", "نام کامل مدیر الزامی است.");

        ArgumentNullException.ThrowIfNull(username);
        ArgumentNullException.ThrowIfNull(pinCredential);
        return new User(fullName.Trim(), username, pinCredential);
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public PinAuthenticationResult AuthenticateWithPin(
        PinCode pin, DateTimeOffset now, Func<PinCode, string, bool> verifyPin)
    {
        ArgumentNullException.ThrowIfNull(pin);
        ArgumentNullException.ThrowIfNull(verifyPin);

        if (!IsActive)
            return PinAuthenticationResult.Inactive;

        if (LockedUntil is { } lockedUntil && now.ToUniversalTime() < lockedUntil)
            return PinAuthenticationResult.Locked;

        if (verifyPin(pin, _pinCredential.PinHash))
        {
            FailedPinAttempts = 0;
            LockedUntil = null;
            return PinAuthenticationResult.Authenticated;
        }

        var failedAttempts = LockedUntil.HasValue ? 1 : FailedPinAttempts + 1;
        var locksAccount = failedAttempts >= MaxFailedPinAttempts;
        LockedUntil = locksAccount ? now.ToUniversalTime().Add(PinLockDuration) : null;
        FailedPinAttempts = failedAttempts;
        return locksAccount ? PinAuthenticationResult.Locked : PinAuthenticationResult.InvalidPin;
    }
}
