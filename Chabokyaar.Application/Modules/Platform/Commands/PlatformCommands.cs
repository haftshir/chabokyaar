using Chabokyaar.Application.Modules.Platform.DTOs;

namespace Chabokyaar.Application.Modules.Platform.Commands;

public sealed record InitializePlatformCommand;
public sealed record SelectFragranceDatabaseCommand(string Path);

public sealed record CompleteOnboardingCommand(
    BusinessProfileInputDto Business,
    TreasurySetupInputDto Treasury,
    WarehouseSetupInputDto Warehouse,
    AdminSetupInputDto Administrator,
    LogoInputDto? Logo = null);

public sealed record SignInWithPinCommand(string Username, string Pin)
{
    public override string ToString() => nameof(SignInWithPinCommand);
}

public sealed record SignOutCommand;
