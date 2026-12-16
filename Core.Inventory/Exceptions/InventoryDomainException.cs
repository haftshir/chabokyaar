using Core.SharedKernel;

namespace Core.Inventory.Exceptions;

public sealed class InventoryDomainException(string message, string code = "INVENTORY_RULE_VIOLATION")
    : DomainException(code, message);
