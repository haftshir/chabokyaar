using Core.SharedKernel;

namespace Core.Treasury.Exceptions;

public sealed class TreasuryDomainException(string message, string code = "TREASURY_RULE_VIOLATION")
    : DomainException(code, message);
