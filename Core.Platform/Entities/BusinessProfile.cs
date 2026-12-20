using Core.Platform.Exceptions;
using Core.Platform.ValueObjects;

namespace Core.Platform.Entities;

public sealed class BusinessProfile
{
    private BusinessProfile(string name, string? address, string? phoneNumber)
    {
        Id = BusinessProfileId.New();
        Name = name;
        Address = address;
        PhoneNumber = phoneNumber;
    }

    public BusinessProfileId Id { get; }
    public string Name { get; }
    public string? Address { get; }
    public string? PhoneNumber { get; }

    public static BusinessProfile Create(string name, string? address = null, string? phoneNumber = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new PlatformDomainException("PLT.BUSINESS_NAME_REQUIRED", "نام کسب‌وکار الزامی است.");

        return new BusinessProfile(name.Trim(), Normalize(address), Normalize(phoneNumber));
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
