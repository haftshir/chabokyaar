using System.Collections.Immutable;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Treasury.Commands;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.Application.UnitTests.Treasury;

public sealed class FinancialOnboardingWorkflowTests
{
    [Fact]
    public async Task CompleteOnboardingCreatesResourcesLedgerLinksAndOpeningJournals()
    {
        using var services = Build();
        var command = new CompleteFinancialOnboardingCommand(Guid.NewGuid(), new(
            [new("صندوق اصلی", 100_000m, true)],
            [new("ملت", "حساب اصلی", "6037991234567890", OpeningBalanceRials: 250_000m)],
            [new("کارتخوان فروشگاه", "POS-01", 0, true)],
            [new("درگاه فروشگاه", "GATE-01", 0)],
            DateOnly.FromDateTime(DateTime.UtcNow)));

        var result = await Command<CompleteFinancialOnboardingCommand, FinancialOnboardingResultDto>(services, command);

        Assert.True(result.Succeeded);
        Assert.Single(result.Value!.CashBoxes);
        var bank = Assert.Single(result.Value.BankAccounts);
        Assert.NotEqual(Guid.Empty, bank.LedgerAccountId);
        Assert.Equal(bank.Id, Assert.Single(result.Value.PosTerminals).BankAccountId);
        Assert.Equal(bank.Id, Assert.Single(result.Value.PaymentGateways).BankAccountId);
        Assert.Equal(2, result.Value.OpeningJournalIds.Length);
        var readiness = await Query<GetFinancialOnboardingReadinessQuery, FinancialOnboardingReadinessDto>(services, new());
        Assert.Equal(1, readiness.Value!.CashBoxCount);
        Assert.Equal(1, readiness.Value.BankAccountCount);
        Assert.True(readiness.Value.CanComplete);
    }

    [Fact]
    public async Task InvalidBatchReturnsAllValidationErrorsAndPersistsNothing()
    {
        using var services = Build();
        var command = new CompleteFinancialOnboardingCommand(Guid.NewGuid(), new(
            [new("", -1m)],
            [new("", "", "bad", OpeningBalanceRials: -1m)],
            [new("", "", 2)],
            [new("", "", 3)],
            DateOnly.FromDateTime(DateTime.UtcNow)));

        var result = await Command<CompleteFinancialOnboardingCommand, FinancialOnboardingResultDto>(services, command);

        Assert.False(result.Succeeded);
        Assert.True(result.Errors.Length >= 9);
        var readiness = await Query<GetFinancialOnboardingReadinessQuery, FinancialOnboardingReadinessDto>(services, new());
        Assert.Equal(0, readiness.Value!.CashBoxCount);
        Assert.Equal(0, readiness.Value.BankAccountCount);
    }

    [Fact]
    public async Task ReplayingOperationReturnsSameResultWithoutDuplicatingResources()
    {
        using var services = Build();
        var command = new CompleteFinancialOnboardingCommand(Guid.NewGuid(), new(
            [], [new("ملت", "حساب اصلی", "6037991234567890")], [], [], DateOnly.FromDateTime(DateTime.UtcNow)));

        var first = await Command<CompleteFinancialOnboardingCommand, FinancialOnboardingResultDto>(services, command);
        var second = await Command<CompleteFinancialOnboardingCommand, FinancialOnboardingResultDto>(services, command);

        Assert.Equal(first.Value, second.Value);
        var readiness = await Query<GetFinancialOnboardingReadinessQuery, FinancialOnboardingReadinessDto>(services, new());
        Assert.Equal(1, readiness.Value!.BankAccountCount);
    }

    [Fact]
    public async Task SeparateOpeningBalanceCreatesOneJournalForExistingResource()
    {
        using var services = Build();
        var setup = new CompleteFinancialOnboardingCommand(Guid.NewGuid(), new(
            [], [new("ملت", "حساب اصلی", "6037991234567890")], [], [], DateOnly.FromDateTime(DateTime.UtcNow)));
        var created = await Command<CompleteFinancialOnboardingCommand, FinancialOnboardingResultDto>(services, setup);
        var bankId = Assert.Single(created.Value!.BankAccounts).Id;

        var opening = await Command<RegisterOpeningBalanceCommand, OpeningBalanceResultDto>(services,
            new(bankId, TreasuryResourceKind.BankAccount, 125_000m, Guid.NewGuid(), DateOnly.FromDateTime(DateTime.UtcNow)));

        Assert.True(opening.Succeeded);
        Assert.NotEqual(Guid.Empty, opening.Value!.JournalId);
        Assert.Equal(125_000m, opening.Value.AmountRials);
    }

    private static ServiceProvider Build() => new ServiceCollection()
        .AddChabokyaarApplication().AddChabokyaarInMemoryFakes().BuildServiceProvider();

    private static Task<FinancialOnboardingResult<TResult>> Command<TCommand, TResult>(ServiceProvider services, TCommand command) =>
        services.GetRequiredService<ICommandHandler<TCommand, FinancialOnboardingResult<TResult>>>().HandleAsync(command);

    private static Task<FinancialOnboardingResult<TResult>> Query<TQuery, TResult>(ServiceProvider services, TQuery query) =>
        services.GetRequiredService<IQueryHandler<TQuery, FinancialOnboardingResult<TResult>>>().HandleAsync(query);
}
