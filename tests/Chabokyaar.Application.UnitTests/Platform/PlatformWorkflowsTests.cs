using System.Collections.Immutable;
using Chabokyaar.Application;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Platform.Commands;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Fakes;
using Chabokyaar.Application.Modules.Platform.Ports;
using Chabokyaar.Application.Modules.Platform.Queries;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.Application.UnitTests.Platform;

public sealed class PlatformWorkflowsTests
{
    private static readonly CompleteOnboardingCommand Example = new(
        new("عطرسرای آزمایشی"), new(true), new(true), new("سارا احمدی", "admin", "۰۱۲۳"));

    [Fact]
    public async Task MissingDatabaseBlocksStartupUntilAValidPathIsSelected()
    {
        using var services = Build(new() { FragranceDatabases = ImmutableDictionary<string, DependencyHealth>.Empty.Add(InMemoryPlatformOptions.ExampleFragranceDatabasePath, DependencyHealth.Available) });
        var blocked = await Command<InitializePlatformCommand, InitializationResult>(services, new());
        Assert.Equal(StartupDestination.SelectFragranceDatabase, blocked.Startup.Destination);
        Assert.Equal("PLT.FRAGRANCE_DATABASE_MISSING", blocked.Error?.Code);

        var selected = await Command<SelectFragranceDatabaseCommand, FragranceDatabaseSelectionResult>(services, new(InMemoryPlatformOptions.ExampleFragranceDatabasePath));
        Assert.Null(selected.Error);
        Assert.Equal(StartupDestination.Onboarding, selected.Startup.Destination);
    }

    [Fact]
    public async Task OnboardingUsesFourStepsAndCreatesSessionOnDashboard()
    {
        using var services = Build();
        await Command<SelectFragranceDatabaseCommand, FragranceDatabaseSelectionResult>(services, new(InMemoryPlatformOptions.ExampleFragranceDatabasePath));
        var first = await Command<CompleteOnboardingCommand, OnboardingResult>(services, Example);
        Assert.Equal(OnboardingStep.Warehouse, first.NextStep);
        var second = await Command<CompleteOnboardingCommand, OnboardingResult>(services, Example);
        Assert.Equal(OnboardingStep.Treasury, second.NextStep);
        var third = await Command<CompleteOnboardingCommand, OnboardingResult>(services, Example);
        Assert.Equal(OnboardingStep.Administrator, third.NextStep);
        var fourth = await Command<CompleteOnboardingCommand, OnboardingResult>(services, Example);
        Assert.Equal(OnboardingStep.Finalize, fourth.NextStep);
        var completed = await Command<CompleteOnboardingCommand, OnboardingResult>(services, Example);
        Assert.Equal(OnboardingStep.Complete, completed.NextStep);
        Assert.Equal("admin", completed.Session?.Username);
        Assert.Equal(completed.Session, await Query<GetCurrentSessionQuery, CurrentSessionDto?>(services, new()));
    }

    [Fact]
    public async Task LoginPrefillsAdminUsernameConceptuallyButAllowsAnotherUsernameAndLocksPin()
    {
        using var services = Build(new() { RegisteredBusiness = true });
        var startup = await Query<GetStartupStatusQuery, StartupStatusDto>(services, new());
        Assert.Equal("admin", startup.DefaultUsername);
        var wrong = await Command<SignInWithPinCommand, SignInResult>(services, new("demo2", "9999"));
        Assert.Equal("PLT.INVALID_PIN", wrong.Error?.Code);
        var success = await Command<SignInWithPinCommand, SignInResult>(services, new("DEMO2", "۲۳۴۵"));
        Assert.Equal("demo2", success.Session?.Username);
        Assert.NotNull(await Query<GetCurrentSessionQuery, CurrentSessionDto?>(services, new()));
    }

    [Fact]
    public async Task OnboardingAcceptsMultipleTreasuryResourcesAndLinksEachTerminalToItsBank()
    {
        using var services = Build();
        await Command<SelectFragranceDatabaseCommand, FragranceDatabaseSelectionResult>(services, new(InMemoryPlatformOptions.ExampleFragranceDatabasePath));
        var command = new CompleteOnboardingCommand(
            new("عطرسرای چندمنبع"),
            new(false, Warehouses: [new("ویترین", Code: "WH-001")]),
            new(false,
                CashBoxes: [new("صندوق فروش", IsDefault: true), new("صندوق پشتیبان")],
                BankAccounts: [
                    new("ملت", "حساب ملت", "6037991234567890"),
                    new("سامان", "حساب سامان", "6219861034567890")],
                PosTerminals: [new("POS فروش", "POS-01", 0, true), new("POS پشتیبان", "POS-02", 1)],
                PaymentGateways: [new("درگاه فروش", "WEB-01", 1)]),
            new("سارا احمدی", "admin", "۰۱۲۳"));

        await Command<CompleteOnboardingCommand, OnboardingResult>(services, command);
        await Command<CompleteOnboardingCommand, OnboardingResult>(services, command);
        var third = await Command<CompleteOnboardingCommand, OnboardingResult>(services, command);

        Assert.Equal(OnboardingStep.Administrator, third.NextStep);
        var readiness = await services
            .GetRequiredService<IQueryHandler<Chabokyaar.Application.Modules.Treasury.Queries.GetFinancialOnboardingReadinessQuery,
                Chabokyaar.Application.Modules.Treasury.DTOs.FinancialOnboardingResult<Chabokyaar.Application.Modules.Treasury.DTOs.FinancialOnboardingReadinessDto>>>()
            .HandleAsync(new());
        Assert.Equal(2, readiness.Value!.CashBoxCount);
        Assert.Equal(2, readiness.Value.BankAccountCount);
        Assert.Equal(2, readiness.Value.PosTerminalCount);
        Assert.Equal(1, readiness.Value.PaymentGatewayCount);
    }

    [Fact]
    public async Task SessionIsClearedBySignOutAndDoesNotPretendToPersist()
    {
        using var services = Build(new() { RegisteredBusiness = true });
        await Command<SignInWithPinCommand, SignInResult>(services, new("admin", "1234"));
        Assert.NotNull(await Query<GetCurrentSessionQuery, CurrentSessionDto?>(services, new()));
        await Command<SignOutCommand, SignOutResult>(services, new());
        Assert.Null(await Query<GetCurrentSessionQuery, CurrentSessionDto?>(services, new()));
    }

    private static ServiceProvider Build(InMemoryPlatformOptions? options = null)
    {
        var services = new ServiceCollection();
        return services.AddChabokyaarApplication().AddChabokyaarInMemoryFakes(options ?? new())
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private static Task<TResult> Command<TCommand, TResult>(ServiceProvider services, TCommand command) =>
        services.GetRequiredService<ICommandHandler<TCommand, TResult>>().HandleAsync(command);

    private static Task<TResult> Query<TQuery, TResult>(ServiceProvider services, TQuery query) =>
        services.GetRequiredService<IQueryHandler<TQuery, TResult>>().HandleAsync(query);
}
