using Core.Platform.Enums;

namespace Core.Platform.ValueObjects;

public readonly record struct OnboardingState(bool IsCompleted)
{
    public static OnboardingState FromConfigurationPresence(bool configurationExists) => new(configurationExists);

    public StartupRequirement GetStartupRequirement(bool fragranceDatabaseAvailable) =>
        !fragranceDatabaseAvailable ? StartupRequirement.SelectFragranceDatabase :
        IsCompleted ? StartupRequirement.SignIn : StartupRequirement.Onboarding;
}
