using Core.SharedKernel;

namespace Core.Commerce.Exceptions;

public sealed class CommerceDomainException(string message, string code = "COMMERCE_RULE_VIOLATION")
    : DomainException(code, message);
