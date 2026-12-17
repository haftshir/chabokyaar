namespace Core.Platform.Exceptions;

public sealed class PlatformDomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
