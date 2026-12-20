using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Core.Platform.Entities;
using Core.Platform.ValueObjects;

namespace Chabokyaar.Application.Modules.Platform.Ports;

public sealed record LogoReference(string Directory, string FileName);
public sealed record AppConfiguration(string FragranceDatabasePath, string PocketBaseDirectory,
    Uri PocketBaseAddress, LogoReference? Logo = null)
{
    public const string DefaultFragranceDatabasePath = @"%ProgramData%\Chabokyaar\fragrance.db";
    public const string DefaultPocketBaseDirectory = @"%LocalAppData%\Chabokyaar\server";
    public const string LogoDirectory = @"%AppData%\Chabokyaar\UserConfigurations\Logo";
    public static AppConfiguration Defaults { get; } = new(DefaultFragranceDatabasePath, DefaultPocketBaseDirectory, new Uri("http://127.0.0.1:8090"));
}
public interface IAppConfigurationStore { Task<AppConfiguration?> LoadAsync(CancellationToken cancellationToken); Task<AppError?> SaveAsync(AppConfiguration configuration, CancellationToken cancellationToken); }
public sealed record OnboardingProgress(Guid OperationId, OnboardingStep NextStep = OnboardingStep.BusinessProfile,
    LogoReference? Logo = null, CurrentSessionDto? Administrator = null, AccountingSetupStatus Accounting = AccountingSetupStatus.NotPrepared);
public interface IBootstrapState { string? PendingFragranceDatabasePath { get; set; } OnboardingProgress Progress { get; set; } }
public interface IPerfumeDatabaseHealthService { Task<DependencyHealth> CheckAsync(string path, CancellationToken cancellationToken); }
public interface IPocketBaseHealthService { Task<DependencyHealth> EnsureRunningAsync(string directory, Uri address, CancellationToken cancellationToken); }
public interface IBusinessProfileRepository { Task<BusinessProfile?> GetAsync(CancellationToken cancellationToken); Task<AppError?> SaveAsync(Guid operationId, BusinessProfile profile, CancellationToken cancellationToken); }
public sealed record LogoSaveOutcome(LogoReference? Reference, AppError? Error);
public interface IBusinessLogoStore { Task<LogoSaveOutcome> SaveAsync(Guid operationId, string fileName, ImmutableArray<byte> content, CancellationToken cancellationToken); Task<BusinessLogoDto?> GetAsync(LogoReference reference, CancellationToken cancellationToken); }
public sealed record UserAuthenticationOutcome(User User, PinAuthenticationResult Authentication);
public sealed record UserRegistrationOutcome(User? User, AppError? Error);
public interface IUserRepository
{
    Task<string?> GetDefaultUsernameAsync(CancellationToken cancellationToken);
    Task<UserRegistrationOutcome> AddAsync(Guid operationId, User user, CancellationToken cancellationToken);
    Task<UserAuthenticationOutcome?> UpdateAuthenticationAsync(Username username, Func<User, PinAuthenticationResult> authenticate, CancellationToken cancellationToken);
}
public interface IPinHasher { string Hash(PinCode pin); bool Verify(PinCode pin, string storedHash); }
public interface ICurrentUserSession { CurrentSessionDto? Current { get; } void Start(CurrentSessionDto session); void Clear(); }
public sealed record InitialTreasuryResources(FinancialOnboardingInputDto Input);
public interface ITreasuryOnboardingPort { Task<AppError?> CreateAsync(Guid operationId, InitialTreasuryResources resources, CancellationToken cancellationToken); }
public interface IInventoryOnboardingPort
{
    Task<AppError?> SetupWarehousesAsync(Guid operationId, WarehouseSetupInputDto input, CancellationToken cancellationToken);
}
public sealed record AccountingSetupOutcome(AccountingSetupStatus Status, AppError? Error);
public interface IAccountingOnboardingPort { Task<AccountingSetupOutcome> PrepareSampleAsync(Guid operationId, CancellationToken cancellationToken); }
public interface ICatalogProductCountReader { Task<int?> CountAsync(CancellationToken cancellationToken); }
