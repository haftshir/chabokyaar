using System.Collections.Immutable;
using Chabokyaar.Application.Common;

namespace Chabokyaar.Application.Modules.Platform.DTOs;

public enum StartupDestination
{
    SelectFragranceDatabase,
    Onboarding,
    SignIn
}

public enum OnboardingStep
{
    BusinessProfile,
    Treasury,
    Warehouse,
    AccountingPreview,
    Administrator,
    Finalize,
    Complete
}

public enum AccountingSetupStatus
{
    NotPrepared,
    SampleOnly
}

public enum DependencyHealth
{
    NotChecked,
    Available,
    Missing,
    Unavailable
}

public sealed record StartupStatusDto(
    bool IsRegistered,
    string FragranceDatabasePath,
    DependencyHealth FragranceDatabaseHealth,
    StartupDestination Destination,
    OnboardingStep? NextOnboardingStep);

public sealed record InitializationResult(StartupStatusDto Startup, DependencyHealth PocketBaseHealth, AppError? Error);
public sealed record FragranceDatabaseSelectionResult(StartupStatusDto Startup, AppError? Error);

public sealed record BusinessProfileInputDto(string Name, string? Address = null, string? PhoneNumber = null);
public sealed record LogoInputDto(string FileName, ImmutableArray<byte> Content);
public sealed record BankAccountInputDto(string Name, string CardNumber, string? Iban = null, string? AccountNumber = null)
{
    public override string ToString() => nameof(BankAccountInputDto);
}

public sealed record TreasurySetupInputDto(bool Skip, BankAccountInputDto? BankAccount = null);
public sealed record WarehouseSetupInputDto(bool Skip, string? Name = null,
    System.Collections.Immutable.ImmutableArray<Chabokyaar.Application.Modules.Inventory.DTOs.WarehouseInputDto> Warehouses = default,
    int GeneralIndex = 0, int PurchaseIndex = 0);
public sealed record AdminSetupInputDto(string FullName, string Username, string Pin)
{
    public override string ToString() => nameof(AdminSetupInputDto);
}

public sealed record OnboardingResult(
    OnboardingStep NextStep, CurrentSessionDto? Session, AccountingSetupStatus Accounting, AppError? Error);

public sealed record CurrentSessionDto(Guid UserId, string FullName, string Username, string Role);
public sealed record SignInResult(CurrentSessionDto? Session, DateTimeOffset? LockedUntil, AppError? Error);
public sealed record SignOutResult(bool IsSignedOut);

public sealed record BusinessLogoDto(string FileName, ImmutableArray<byte> Content);
public sealed record PlatformDashboardDto(
    string? BusinessName, BusinessLogoDto? Logo, int? ProductCount, bool ShowFirstProductBanner, AppError? Error);
