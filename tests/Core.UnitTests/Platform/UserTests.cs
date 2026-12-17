using Core.Platform.Entities;
using Core.Platform.Enums;
using Core.Platform.Exceptions;
using Core.Platform.ValueObjects;

namespace Core.UnitTests.Platform;

public sealed class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 18, 12, 0, 0, TimeSpan.FromHours(3.5));
    private static readonly PinCode CorrectPin = new("0123");
    private static readonly PinCode WrongPin = new("4321");
    private const string StoredHash = "test-credential-hash";

    [Fact]
    public void CreatesActiveAdminWithItsOwnIdentityAndPinHash()
    {
        var user = NewAdmin();

        Assert.NotEqual(Guid.Empty, user.Id.Value);
        Assert.NotEqual(user.Id, NewAdmin().Id);
        Assert.Equal("مدیر نمونه", user.FullName);
        Assert.Equal(new Username("admin"), user.Username);
        Assert.Equal(UserRole.Admin, user.Role);
        Assert.Equal(StoredHash, user.PinHash);
        Assert.Null(user.PasswordHash);
        Assert.True(user.IsActive);
    }

    [Fact]
    public void RejectsMissingNameUsernameAndHash()
    {
        Assert.Equal("PLT.FULL_NAME_REQUIRED", Assert.Throws<PlatformDomainException>(() =>
            User.CreateAdmin(" ", new Username("admin"), new PinCredential(StoredHash))).Code);
        Assert.Equal("PLT.USERNAME_REQUIRED", Assert.Throws<PlatformDomainException>(() => new Username(" ")).Code);
        Assert.Equal("PLT.PIN_HASH_REQUIRED", Assert.Throws<PlatformDomainException>(() => new PinCredential(" ")).Code);
    }

    [Fact]
    public void FifthFailureLocksForOneMinuteAndBlocksEvenACorrectPin()
    {
        var user = NewAdmin();
        for (var attempt = 1; attempt < 5; attempt++)
        {
            Assert.Equal(PinAuthenticationResult.InvalidPin, user.AuthenticateWithPin(WrongPin, Now, VerifyPin));
            Assert.Equal(attempt, user.FailedPinAttempts);
            Assert.Null(user.LockedUntil);
        }

        var fifthAttemptAt = Now.AddSeconds(7);
        var unlocksAt = fifthAttemptAt.ToUniversalTime().AddMinutes(1);
        Assert.Equal(PinAuthenticationResult.Locked, user.AuthenticateWithPin(WrongPin, fifthAttemptAt, VerifyPin));
        Assert.Equal(unlocksAt, user.LockedUntil);
        Assert.Equal(TimeSpan.Zero, user.LockedUntil?.Offset);
        Assert.Equal(PinAuthenticationResult.Locked, user.AuthenticateWithPin(CorrectPin, unlocksAt.AddTicks(-1), RejectUnexpectedVerification));
        Assert.Equal(5, user.FailedPinAttempts);
        Assert.Equal(unlocksAt, user.LockedUntil);

        Assert.True(user.AuthenticateWithPin(CorrectPin, unlocksAt, VerifyPin).IsAuthenticated);
        Assert.Equal(0, user.FailedPinAttempts);
        Assert.Null(user.LockedUntil);
    }

    [Fact]
    public void FirstFailureAfterExpiryStartsANewSeries()
    {
        var user = NewAdmin();
        for (var attempt = 0; attempt < 5; attempt++)
            user.AuthenticateWithPin(WrongPin, Now, VerifyPin);

        Assert.Equal(PinAuthenticationResult.InvalidPin, user.AuthenticateWithPin(WrongPin, Now.AddMinutes(1), VerifyPin));
        Assert.Equal(1, user.FailedPinAttempts);
        Assert.Null(user.LockedUntil);
    }

    [Fact]
    public void SuccessfulSignInBreaksSeriesOfFailures()
    {
        var user = NewAdmin();
        for (var attempt = 0; attempt < 4; attempt++)
            user.AuthenticateWithPin(WrongPin, Now, VerifyPin);

        Assert.True(user.AuthenticateWithPin(CorrectPin, Now, VerifyPin).IsAuthenticated);
        Assert.Equal(0, user.FailedPinAttempts);
        Assert.Equal(PinAuthenticationResult.InvalidPin, user.AuthenticateWithPin(WrongPin, Now, VerifyPin));
        Assert.Equal(1, user.FailedPinAttempts);
    }

    [Fact]
    public void InactiveUserCannotSignInOrChangeAttemptCount()
    {
        var user = NewAdmin();
        user.AuthenticateWithPin(WrongPin, Now, VerifyPin);
        user.Deactivate();

        Assert.Equal(PinAuthenticationResult.Inactive, user.AuthenticateWithPin(CorrectPin, Now, RejectUnexpectedVerification));
        Assert.Equal(1, user.FailedPinAttempts);
        Assert.Null(user.LockedUntil);

        user.Activate();
        Assert.True(user.AuthenticateWithPin(CorrectPin, Now, VerifyPin).IsAuthenticated);
    }

    private static User NewAdmin() => User.CreateAdmin(" مدیر نمونه ", new Username(" admin "), new PinCredential(StoredHash));

    private static bool VerifyPin(PinCode pin, string hash) => pin == CorrectPin && hash == StoredHash;

    private static bool RejectUnexpectedVerification(PinCode pin, string hash) =>
        throw new InvalidOperationException("PIN verification must be skipped for blocked accounts.");
}
