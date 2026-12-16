using Core.SharedKernel;

namespace Core.Catalog.Exceptions;

public sealed class CatalogDomainException(string message, string code = "CATALOG_RULE_VIOLATION")
    : DomainException(code, message);
