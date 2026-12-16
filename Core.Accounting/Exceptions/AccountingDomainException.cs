using Core.SharedKernel;

namespace Core.Accounting.Exceptions;

public sealed class AccountingDomainException(string message, string code = "ACCOUNTING_RULE_VIOLATION")
    : DomainException(code, message);
