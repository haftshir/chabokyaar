using Core.Inventory.Exceptions;

namespace Core.Inventory.Entities;

public sealed class Warehouse
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; private set; }
    public string? Code { get; private set; }
    public string? Description { get; private set; }
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Warehouse(string name, string? code, string? description, bool isDefault)
    {
        Name = ValidateName(name);
        Code = Normalize(code);
        Description = Normalize(description);
        IsDefault = isDefault;
    }

    public static Warehouse Create(string name, string? code = null, string? description = null, bool isDefault = false)
        => new(name, code, description, isDefault);

    public void UpdateDetails(string name, string? code, string? description)
    {
        Name = ValidateName(name);
        Code = Normalize(code);
        Description = Normalize(description);
    }

    public void SetDefault(bool isDefault) => IsDefault = isDefault;

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private static string ValidateName(string name) =>
        Normalize(name) ?? throw new InventoryDomainException("نام انبار را وارد کنید.", "INVENTORY_WAREHOUSE_NAME_REQUIRED");

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
