using Core.Platform.Entities;
using Core.Platform.Enums;
using Core.Platform.Exceptions;
using Core.Platform.ValueObjects;

namespace Core.UnitTests.Platform;

public sealed class OnboardingTests
{
    [Theory]
    [InlineData(false, false, StartupRequirement.SelectFragranceDatabase)]
    [InlineData(true, false, StartupRequirement.SelectFragranceDatabase)]
    [InlineData(false, true, StartupRequirement.Onboarding)]
    [InlineData(true, true, StartupRequirement.SignIn)]
    public void DeterminesStartupRequirement(bool configurationExists, bool databaseAvailable, StartupRequirement expected)
    {
        var onboarding = OnboardingState.FromConfigurationPresence(configurationExists);

        Assert.Equal(configurationExists, onboarding.IsCompleted);
        Assert.Equal(expected, onboarding.GetStartupRequirement(databaseAvailable));
    }

    [Fact]
    public void BusinessProfileRequiresANameButAllowsOmittingContactDetails()
    {
        Assert.Equal("PLT.BUSINESS_NAME_REQUIRED", Assert.Throws<PlatformDomainException>(() => BusinessProfile.Create(" ")).Code);

        var profile = BusinessProfile.Create(" فروشگاه نمونه ");
        Assert.NotEqual(Guid.Empty, profile.Id.Value);
        Assert.Equal("فروشگاه نمونه", profile.Name);
        Assert.Null(profile.Address);
        Assert.Null(profile.PhoneNumber);
    }

    [Fact]
    public void BusinessProfileKeepsProvidedContactDetails()
    {
        var profile = BusinessProfile.Create("فروشگاه نمونه", " تهران ", " 02112345678 ");

        Assert.Equal("تهران", profile.Address);
        Assert.Equal("02112345678", profile.PhoneNumber);
    }
}
