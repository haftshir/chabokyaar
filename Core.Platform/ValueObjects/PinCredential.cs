using Core.Platform.Exceptions;

namespace Core.Platform.ValueObjects;

public sealed class PinCredential
{
    public PinCredential(string pinHash)
    {
        if (string.IsNullOrWhiteSpace(pinHash))
            throw new PlatformDomainException("PLT.PIN_HASH_REQUIRED", "هش پین الزامی است.");

        PinHash = pinHash;
    }

    public string PinHash { get; }
}
