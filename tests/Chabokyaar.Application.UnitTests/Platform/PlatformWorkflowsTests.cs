using System.Collections.Immutable;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Platform.Commands;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Fakes;
using Chabokyaar.Application.Modules.Platform.Ports;
using Chabokyaar.Application.Modules.Platform.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.Application.UnitTests.Platform;

public sealed class PlatformWorkflowsTests
{
    private static readonly CompleteOnboardingCommand Example = new(
        new("عطرسرای آزمایشی"), new(Skip: true), new(Skip: true), new("سارا احمدی", "admin", "۰۱۲۳"));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MissingDatabaseBlocksStartupAndValidSelectionFollowsRegistrationState(bool registered)
    {
        var samplePath = InMemoryPlatformOptions.ExampleFragranceDatabasePath;
        using var services = Build(new()
        {
            RegisteredBusiness = registered,
            FragranceDatabases = ImmutableDictionary<string, DependencyHealth>.Empty.Add(samplePath, DependencyHealth.Available)
        });

        var blocked = await Command<InitializePlatformCommand, InitializationResult>(services, new());
        Assert.Equal(StartupDestination.SelectFragranceDatabase, blocked.Startup.Destination);
        Assert.Equal(DependencyHealth.NotChecked, blocked.PocketBaseHealth);
        Assert.Equal("PLT.FRAGRANCE_DATABASE_MISSING", blocked.Error?.Code);

        var badSelection = await Command<SelectFragranceDatabaseCommand, FragranceDatabaseSelectionResult>(services, new("missing.db"));
        Assert.Equal("PLT.FRAGRANCE_DATABASE_MISSING", badSelection.Error?.Code);
        Assert.Equal(AppConfiguration.DefaultFragranceDatabasePath, badSelection.Startup.FragranceDatabasePath);

        var selected = await Command<SelectFragranceDatabaseCommand, FragranceDatabaseSelectionResult>(services, new(samplePath));
        Assert.Null(selected.Error);
        Assert.Equal(registered ? StartupDestination.SignIn : StartupDestination.Onboarding, selected.Startup.Destination);
        Assert.Equal(samplePath, (await Query<GetStartupStatusQuery, StartupStatusDto>(services, new())).FragranceDatabasePath);
        var settings = await services.GetRequiredService<IAppConfigurationStore>().LoadAsync(default);
        Assert.Equal(registered ? samplePath : null, settings?.FragranceDatabasePath);
    }

    [Fact]
    public async Task UnavailableLocalServicePreventsStartupAndDoesNotCreateSession()
    {
        using var services = Build(new() { RegisteredBusiness = true, PocketBaseHealth = DependencyHealth.Unavailable });
        var initialized = await Command<InitializePlatformCommand, InitializationResult>(services, new());
        Assert.Equal("PLT.POCKETBASE_UNAVAILABLE", initialized.Error?.Code);
        Assert.Equal(DependencyHealth.Unavailable, initialized.PocketBaseHealth);

        var signIn = await Command<SignInWithPinCommand, SignInResult>(services, new("admin", "1234"));
        Assert.Equal("PLT.POCKETBASE_UNAVAILABLE", signIn.Error?.Code);
        Assert.Null(await Query<GetCurrentSessionQuery, CurrentSessionDto?>(services, new()));
    }

    [Fact]
    public async Task OnboardingCreatesDefaultsPreservesOriginalLogoAndSignsInDirectly()
    {
        using var services = Build();
        var selectedPath = InMemoryPlatformOptions.ExampleFragranceDatabasePath;
        await Command<SelectFragranceDatabaseCommand, FragranceDatabaseSelectionResult>(services, new(selectedPath));
        var command = Example with { Logo = new("Original.webp", [0x01, 0x02, 0x03]) };

        var result = await Command<CompleteOnboardingCommand, OnboardingResult>(services, command);

        Assert.Null(result.Error);
        Assert.Equal(OnboardingStep.Complete, result.NextStep);
        Assert.Equal(AccountingSetupStatus.SampleOnly, result.Accounting);
        Assert.Equal("admin", result.Session?.Username);
        Assert.Equal(result.Session, await Query<GetCurrentSessionQuery, CurrentSessionDto?>(services, new()));
        Assert.Equal("صندوق اصلی", Assert.Single(Treasury(services).Accounts).Name);
        Assert.Equal("انبار اصلی", Assert.Single(Inventory(services).Warehouses));
        Assert.Equal(5, ((InMemoryAccountingOnboarding)services.GetRequiredService<IAccountingOnboardingPort>()).SampleAccounts.Length);

        var configuration = await services.GetRequiredService<IAppConfigurationStore>().LoadAsync(default);
        Assert.Equal(selectedPath, configuration?.FragranceDatabasePath);
        Assert.Equal(new LogoReference(AppConfiguration.LogoDirectory, "Original.webp"), configuration?.Logo);
        var dashboard = await Query<GetPlatformDashboardQuery, PlatformDashboardDto>(services, new());
        Assert.Equal("عطرسرای آزمایشی", dashboard.BusinessName);
        Assert.NotNull(dashboard.Logo);
        Assert.Equal(command.Logo.Content.ToArray(), dashboard.Logo.Content.ToArray());
        Assert.Equal(0, dashboard.ProductCount);
        Assert.True(dashboard.ShowFirstProductBanner);
    }

    [Fact]
    public async Task WarehouseFailureResumesWithoutRepeatingSuccessfulSteps()
    {
        var inventory = new FailingInventory();
        using var services = Build(configure: container => container.AddSingleton<IInventoryOnboardingPort>(inventory));
        var command = Example with
        {
            Treasury = new(false, new("حساب فروش", "0000000000000000")),
            Warehouse = new(false, "انبار فروش")
        };

        var first = await Command<CompleteOnboardingCommand, OnboardingResult>(services, command);
        Assert.Equal(OnboardingStep.Warehouse, first.NextStep);
        Assert.Equal("TEST.WAREHOUSE", first.Error?.Code);
        Assert.Null(first.Session);
        Assert.Null(await services.GetRequiredService<IAppConfigurationStore>().LoadAsync(default));
        Assert.Equal(OnboardingStep.Warehouse, (await Query<GetStartupStatusQuery, StartupStatusDto>(services, new())).NextOnboardingStep);
        var storedProfile = await services.GetRequiredService<IBusinessProfileRepository>().GetAsync(default);
        var storedAccount = Assert.Single(Treasury(services).Accounts);

        var retry = await Command<CompleteOnboardingCommand, OnboardingResult>(services, command with
        {
            Business = new("نباید جایگزین شود"),
            Treasury = new(false, new("نباید جایگزین شود", "1111111111111111"))
        });

        Assert.Equal(OnboardingStep.Complete, retry.NextStep);
        Assert.NotNull(retry.Session);
        Assert.Equal(storedProfile?.Id, (await services.GetRequiredService<IBusinessProfileRepository>().GetAsync(default))?.Id);
        Assert.Equal(storedAccount, Assert.Single(Treasury(services).Accounts));
        Assert.Equal("حساب فروش", storedAccount.Name);
        Assert.Equal("0000000000000000", storedAccount.BankAccount?.CardNumber);
        Assert.Null(storedAccount.BankAccount?.Iban);
        Assert.Null(storedAccount.BankAccount?.AccountNumber);
        Assert.Equal("انبار فروش", Assert.Single(inventory.Inner.Warehouses));
        Assert.Equal(2, inventory.Attempts);
    }

    [Fact]
    public async Task CardIsRequiredAndOptionalBankFieldsAreStoredOnRetry()
    {
        using var services = Build();
        var command = Example with { Treasury = new(false, new("حساب نمونه", " ")) };
        var invalid = await Command<CompleteOnboardingCommand, OnboardingResult>(services, command);
        Assert.Equal(OnboardingStep.Treasury, invalid.NextStep);
        Assert.Equal("PLT.BANK_CARD_REQUIRED", invalid.Error?.Code);
        Assert.Empty(Treasury(services).Accounts);

        var retry = await Command<CompleteOnboardingCommand, OnboardingResult>(services, command with
        {
            Treasury = new(false, new("حساب نمونه", "0000000000000000", " IR001 ", " 001 "))
        });
        Assert.Null(retry.Error);
        var bank = Assert.Single(Treasury(services).Accounts).BankAccount;
        Assert.Equal("IR001", bank?.Iban);
        Assert.Equal("001", bank?.AccountNumber);
    }

    [Fact]
    public async Task ConfigurationFailureDoesNotStartSessionAndRetriesOnlyFinalization()
    {
        var store = new FailingConfiguration();
        using var services = Build(configure: container => container.AddSingleton<IAppConfigurationStore>(store));
        var failed = await Command<CompleteOnboardingCommand, OnboardingResult>(services, Example);
        Assert.Equal(OnboardingStep.Finalize, failed.NextStep);
        Assert.Null(await Query<GetCurrentSessionQuery, CurrentSessionDto?>(services, new()));

        var completed = await Command<CompleteOnboardingCommand, OnboardingResult>(services,
            Example with { Administrator = new("نام جایگزین", "different", "not-a-pin") });
        Assert.Null(completed.Error);
        Assert.Equal("admin", completed.Session?.Username);
        Assert.Single(Treasury(services).Accounts);
        Assert.Single(Inventory(services).Warehouses);

        var repeated = await Command<CompleteOnboardingCommand, OnboardingResult>(services, Example);
        Assert.Equal("PLT.ALREADY_REGISTERED", repeated.Error?.Code);
    }

    [Fact]
    public async Task SignInObservesLockoutAcrossCallsAndSignOutClearsSession()
    {
        var clock = new TestClock();
        using var services = Build(new() { RegisteredBusiness = true }, container => container.AddSingleton<TimeProvider>(clock));
        for (var attempt = 0; attempt < 4; attempt++)
        {
            var wrong = await Command<SignInWithPinCommand, SignInResult>(services, new("admin", "9999"));
            Assert.Equal("PLT.INVALID_PIN", wrong.Error?.Code);
        }

        var locked = await Command<SignInWithPinCommand, SignInResult>(services, new("ADMIN", "9999"));
        Assert.Equal("PLT.USER_LOCKED", locked.Error?.Code);
        Assert.Equal(clock.Now.AddMinutes(1), locked.LockedUntil);
        var denied = await Command<SignInWithPinCommand, SignInResult>(services, new("admin", "1234"));
        Assert.Null(denied.Session);

        clock.Now = clock.Now.AddMinutes(1);
        var permitted = await Command<SignInWithPinCommand, SignInResult>(services, new("admin", "۱۲۳۴"));
        Assert.Equal("admin", permitted.Session?.Username);
        Assert.Equal(permitted.Session, await Query<GetCurrentSessionQuery, CurrentSessionDto?>(services, new()));

        Assert.True((await Command<SignOutCommand, SignOutResult>(services, new())).IsSignedOut);
        Assert.Null(await Query<GetCurrentSessionQuery, CurrentSessionDto?>(services, new()));
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, 5)]
    public async Task DashboardNeverTreatsUnknownOrPositiveCatalogCountAsEmpty(bool available, int? expectedCount)
    {
        using var services = Build(new() { RegisteredBusiness = true, CatalogAvailable = available });
        var anonymous = await Query<GetPlatformDashboardQuery, PlatformDashboardDto>(services, new());
        Assert.Equal("PLT.SIGN_IN_REQUIRED", anonymous.Error?.Code);

        await Command<SignInWithPinCommand, SignInResult>(services, new("admin", "1234"));
        var dashboard = await Query<GetPlatformDashboardQuery, PlatformDashboardDto>(services, new());
        Assert.Equal(expectedCount, dashboard.ProductCount);
        Assert.False(dashboard.ShowFirstProductBanner);
    }

    private static ServiceProvider Build(InMemoryPlatformOptions? options = null, Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        configure?.Invoke(services);
        return services.AddChabokyaarApplication().AddChabokyaarInMemoryFakes(options ?? new())
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private static Task<TResult> Command<TCommand, TResult>(ServiceProvider services, TCommand command) =>
        services.GetRequiredService<ICommandHandler<TCommand, TResult>>().HandleAsync(command);

    private static Task<TResult> Query<TQuery, TResult>(ServiceProvider services, TQuery query) =>
        services.GetRequiredService<IQueryHandler<TQuery, TResult>>().HandleAsync(query);

    private static InMemoryTreasuryOnboarding Treasury(ServiceProvider services) =>
        (InMemoryTreasuryOnboarding)services.GetRequiredService<ITreasuryOnboardingPort>();

    private static InMemoryInventoryOnboarding Inventory(ServiceProvider services) =>
        (InMemoryInventoryOnboarding)services.GetRequiredService<IInventoryOnboardingPort>();

    private sealed class FailingInventory : IInventoryOnboardingPort
    {
        public InMemoryInventoryOnboarding Inner { get; } = new(new());
        public int Attempts { get; private set; }

        public Task<AppError?> CreateWarehouseAsync(Guid operationId, string name, CancellationToken cancellationToken) =>
            ++Attempts == 1 ? Task.FromResult<AppError?>(new("TEST.WAREHOUSE", "خطای آزمایشی"))
                : Inner.CreateWarehouseAsync(operationId, name, cancellationToken);
    }

    private sealed class FailingConfiguration : IAppConfigurationStore
    {
        private readonly InMemoryAppConfigurationStore _inner = new(new());
        private bool _failed;

        public Task<AppConfiguration?> LoadAsync(CancellationToken cancellationToken) => _inner.LoadAsync(cancellationToken);

        public Task<AppError?> SaveAsync(AppConfiguration configuration, CancellationToken cancellationToken)
        {
            if (_failed)
                return _inner.SaveAsync(configuration, cancellationToken);
            _failed = true;
            return Task.FromResult<AppError?>(new("TEST.CONFIGURATION", "خطای آزمایشی"));
        }
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
