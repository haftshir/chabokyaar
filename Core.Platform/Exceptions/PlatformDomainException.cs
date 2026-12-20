using Core.SharedKernel;

namespace Core.Platform.Exceptions;

public sealed class PlatformDomainException(string code, string message) : DomainException(code, message);
