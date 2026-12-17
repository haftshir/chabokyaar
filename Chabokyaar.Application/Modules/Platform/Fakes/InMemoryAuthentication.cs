using System.Security.Cryptography;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;
using Core.Platform.Entities;
using Core.Platform.ValueObjects;

namespace Chabokyaar.Application.Modules.Platform.Fakes;

public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, User> _users = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<Guid, User> _registrations = new();

    public InMemoryUserRepository(InMemoryPlatformOptions options, IPinHasher pins)
    {
        if (!options.RegisteredBusiness)
            return;

        var demos = new (string Username, string FullName, string Pin)[]
        {
            ("admin", "سارا احمدی", "1234"),
            ("demo2", "نیما رضایی", "2345"),
            ("demo3", "لیلا محمدی", "3456"),
            ("demo4", "آرش اکبری", "4567"),
            ("demo5", "مینا بهرامی", "5678")
        };
        foreach (var (username, fullName, pin) in demos)
            _users.Add(username, User.CreateAdmin(
                fullName, new Username(username), new PinCredential(pins.Hash(new PinCode(pin)))));
    }

    public Task<UserRegistrationOutcome> AddAsync(Guid operationId, User user, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_registrations.TryGetValue(operationId, out var existing))
                return Task.FromResult(new UserRegistrationOutcome(existing, null));
            if (!_users.TryAdd(user.Username.Value, user))
                return Task.FromResult(new UserRegistrationOutcome(null,
                    new("PLT.USERNAME_TAKEN", "این نام کاربری قبلاً ثبت شده است.")));

            _registrations.Add(operationId, user);
            return Task.FromResult(new UserRegistrationOutcome(user, null));
        }
    }

    public Task<UserAuthenticationOutcome?> UpdateAuthenticationAsync(
        Username username, Func<User, PinAuthenticationResult> authenticate, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (!_users.TryGetValue(username.Value, out var entry))
                return Task.FromResult<UserAuthenticationOutcome?>(null);

            var outcome = authenticate(entry);
            return Task.FromResult<UserAuthenticationOutcome?>(new(entry, outcome));
        }
    }
}

public sealed class InMemoryPinHasher : IPinHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 600_000;

    public string Hash(PinCode pin)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Derive(pin, salt);
        return Convert.ToBase64String([.. salt, .. hash]);
    }

    public bool Verify(PinCode pin, string storedHash)
    {
        Span<byte> stored = stackalloc byte[SaltSize + HashSize];
        return Convert.TryFromBase64String(storedHash, stored, out var length) && length == stored.Length
            && CryptographicOperations.FixedTimeEquals(Derive(pin, stored[..SaltSize]), stored[SaltSize..]);
    }

    private static byte[] Derive(PinCode pin, ReadOnlySpan<byte> salt) =>
        Rfc2898DeriveBytes.Pbkdf2(pin.Value, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
}

public sealed class InMemoryCurrentUserSession : ICurrentUserSession
{
    private volatile CurrentSessionDto? _session;
    public CurrentSessionDto? Current => _session;
    public void Start(CurrentSessionDto session) => _session = session;
    public void Clear() => _session = null;
}
