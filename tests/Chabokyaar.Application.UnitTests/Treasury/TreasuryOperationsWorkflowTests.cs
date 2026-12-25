using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Treasury.Commands;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Ports;
using Chabokyaar.Application.Modules.Treasury.Queries;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Chabokyaar.Application.UnitTests.Treasury;

public sealed class TreasuryOperationsWorkflowTests
{
    private static readonly Guid PartyId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public async Task TransferStagesBothResourcesAndWritesOneLedgerEntry()
    {
        using var services = Build();
        var dashboard = await Query<GetTreasuryDashboardQuery, TreasuryDashboardDto>(services, new());
        var cash = dashboard.Value!.Resources.Single(item => item.Kind == TreasuryResourceKind.CashBox);
        var bank = dashboard.Value.Resources.Single(item => item.Kind == TreasuryResourceKind.BankAccount);

        var result = await Command<CreateTreasuryTransferCommand, TreasuryLedgerRowDto>(services,
            new(new(cash.Id, bank.Id, 1_000_000m, PartyId, "انتقال آزمایشی")));

        Assert.True(result.Succeeded);
        Assert.Equal(TreasuryEntryKind.Transfer, result.Value!.Kind);
        var after = await Query<GetTreasuryDashboardQuery, TreasuryDashboardDto>(services, new());
        Assert.Equal(24_000_000m, after.Value!.Resources.Single(item => item.Id == cash.Id).BalanceRials);
        Assert.Equal(101_000_000m, after.Value.Resources.Single(item => item.Id == bank.Id).BalanceRials);
    }

    [Fact]
    public async Task PaymentWithInsufficientFundsLeavesStateUntouched()
    {
        using var services = Build();
        var before = await Query<GetTreasuryDashboardQuery, TreasuryDashboardDto>(services, new());
        var bank = before.Value!.Resources.Single(item => item.Kind == TreasuryResourceKind.BankAccount);

        var result = await Command<CreateTreasuryPaymentCommand, TreasuryLedgerRowDto>(services,
            new(new(bank.Id, PartyId, 999_000_000m, Description: "پرداخت نامعتبر")));

        Assert.False(result.Succeeded);
        var after = await Query<GetTreasuryDashboardQuery, TreasuryDashboardDto>(services, new());
        Assert.Equal(before.Value.TotalBalanceRials, after.Value!.TotalBalanceRials);
        Assert.Equal(before.Value.RecentEntries.Length, after.Value.RecentEntries.Length);
    }

    [Fact]
    public async Task AccountingFailureDoesNotCommitBalanceOrLedger()
    {
        using var services = Build(new ThrowingTreasuryAccountingPort());
        var before = await Query<GetTreasuryDashboardQuery, TreasuryDashboardDto>(services, new());
        var cash = before.Value!.Resources.Single(item => item.Kind == TreasuryResourceKind.CashBox);

        var result = await Command<CreateTreasuryReceiptCommand, TreasuryLedgerRowDto>(services,
            new(new(cash.Id, PartyId, 500_000m, Description: "شکست پورت")));

        Assert.False(result.Succeeded);
        var after = await Query<GetTreasuryDashboardQuery, TreasuryDashboardDto>(services, new());
        Assert.Equal(before.Value.TotalBalanceRials, after.Value!.TotalBalanceRials);
        Assert.Equal(before.Value.RecentEntries.Length, after.Value.RecentEntries.Length);
        Assert.Equal(25_000_000m, after.Value.Resources.Single(item => item.Id == cash.Id).BalanceRials);
    }

    [Fact]
    public async Task ReceiptAndPaymentRequireKnownPartyAndAppearInFilteredLedger()
    {
        using var services = Build();
        var dashboard = await Query<GetTreasuryDashboardQuery, TreasuryDashboardDto>(services, new());
        var cash = dashboard.Value!.Resources.Single(item => item.Kind == TreasuryResourceKind.CashBox);

        var receipt = await Command<CreateTreasuryReceiptCommand, TreasuryLedgerRowDto>(services,
            new(new(cash.Id, PartyId, 2_000_000m, Description: "دریافت نقدی")));
        Assert.True(receipt.Succeeded);

        var invalid = await Command<CreateTreasuryPaymentCommand, TreasuryLedgerRowDto>(services,
            new(new(cash.Id, Guid.NewGuid(), 1_000m)));
        Assert.False(invalid.Succeeded);

        var ledger = await Query<GetTreasuryLedgerQuery, PagedResult<TreasuryLedgerRowDto>>(services,
            new(cash.Id, PageSize: 50));
        Assert.Contains(ledger.Value!.Items, item => item.Id == receipt.Value!.Id && item.Kind == TreasuryEntryKind.Receipt);
    }

    [Fact]
    public async Task DashboardAndAccountsExposeSeededPersianResources()
    {
        using var services = Build();
        var dashboard = await Query<GetTreasuryDashboardQuery, TreasuryDashboardDto>(services, new());
        var accounts = await Query<GetTreasuryAccountsQuery, PagedResult<TreasuryResourceDto>>(services, new());

        Assert.Equal(125_000_000m, dashboard.Value!.TotalBalanceRials);
        Assert.Contains(accounts.Value!.Items, item => item.Title == "صندوق اصلی");
        Assert.Contains(accounts.Value.Items, item => item.Title == "حساب جاری");
    }

    [Theory]
    [InlineData(TreasuryResourceKind.CashBox)]
    [InlineData(TreasuryResourceKind.BankAccount)]
    public async Task EditingResourceAfterReceiptPreservesBalanceAndStatus(TreasuryResourceKind kind)
    {
        using var services = Build();
        var dashboard = await Query<GetTreasuryDashboardQuery, TreasuryDashboardDto>(services, new());
        var resource = dashboard.Value!.Resources.Single(item => item.Kind == kind);
        var receipt = await Command<CreateTreasuryReceiptCommand, TreasuryLedgerRowDto>(services,
            new(new(resource.Id, PartyId, 2_000_000m)));
        Assert.True(receipt.Succeeded);
        var deactivated = await Command<SetTreasuryResourceActiveCommand, TreasuryResourceDto>(services,
            new(resource.Id, kind, false));
        Assert.True(deactivated.Succeeded);

        var edited = kind == TreasuryResourceKind.CashBox
            ? await Command<SaveCashBoxCommand, TreasuryResourceDto>(services,
                new(new("عنوان جدید", OpeningBalanceRials: 0m), resource.Id))
            : await Command<SaveBankAccountCommand, TreasuryResourceDto>(services,
                new(new(resource.BankName!, "عنوان جدید", resource.CardNumber!, OpeningBalanceRials: 0m), resource.Id));

        Assert.True(edited.Succeeded);
        var repository = services.GetRequiredService<ITreasuryRepository>();
        var saved = (await repository.ReadAsync()).Resources[resource.Id];
        Assert.Equal("عنوان جدید", saved.Title);
        Assert.Equal(resource.BalanceRials + 2_000_000m, saved.BalanceRials);
        Assert.Equal(resource.LedgerAccountId, saved.LedgerAccountId);
        Assert.False(saved.IsActive);
        Assert.True(saved.HasOperationalHistory);
    }

    [Theory]
    [InlineData(TreasuryEntryKind.Receipt, TreasuryEntryKind.Payment)]
    [InlineData(TreasuryEntryKind.Payment, TreasuryEntryKind.Receipt)]
    [InlineData(TreasuryEntryKind.Transfer, TreasuryEntryKind.Transfer)]
    public async Task ReversalRestoresBalancesAndAppendsLinkedEntryInOneCommit(
        TreasuryEntryKind originalKind,
        TreasuryEntryKind reverseKind)
    {
        using var services = Build();
        var repository = services.GetRequiredService<ITreasuryRepository>();
        var initial = await repository.ReadAsync();
        var cash = initial.Resources.Values.Single(item => item.Kind == TreasuryResourceKind.CashBox);
        var bank = initial.Resources.Values.Single(item => item.Kind == TreasuryResourceKind.BankAccount);
        var original = originalKind switch
        {
            TreasuryEntryKind.Receipt => await Command<CreateTreasuryReceiptCommand, TreasuryLedgerRowDto>(
                services, new(new(cash.Id, PartyId, 1_000_000m))),
            TreasuryEntryKind.Payment => await Command<CreateTreasuryPaymentCommand, TreasuryLedgerRowDto>(
                services, new(new(cash.Id, PartyId, 1_000_000m))),
            _ => await Command<CreateTreasuryTransferCommand, TreasuryLedgerRowDto>(
                services, new(new(cash.Id, bank.Id, 1_000_000m, PartyId)))
        };
        Assert.True(original.Succeeded);
        var before = await repository.ReadAsync();

        var reversal = await Command<ReverseTreasuryDocumentCommand, TreasuryLedgerRowDto>(services,
            new(original.Value!.Id, "اصلاح ثبت"));

        Assert.True(reversal.Succeeded);
        var after = await repository.ReadAsync();
        Assert.Equal(before.Version + 1, after.Version);
        Assert.Equal(before.LedgerEntries.Length + 1, after.LedgerEntries.Length);
        Assert.Equal(before.LedgerEntries.AsEnumerable(), after.LedgerEntries.Take(before.LedgerEntries.Length));
        var entry = after.LedgerEntries[^1];
        Assert.Equal(reverseKind, entry.Kind);
        Assert.True(entry.IsReversal);
        Assert.Equal(original.Value.Id, entry.OriginalEntryId);
        Assert.Equal(entry.Id, reversal.Value!.Id);
        Assert.Equal(cash.BalanceRials, after.Resources[cash.Id].BalanceRials);
        Assert.Equal(bank.BalanceRials, after.Resources[bank.Id].BalanceRials);

        var duplicate = await Command<ReverseTreasuryDocumentCommand, TreasuryLedgerRowDto>(services,
            new(original.Value.Id, "درخواست تکراری"));
        Assert.False(duplicate.Succeeded);
        Assert.Equal(after, await repository.ReadAsync());
    }

    [Fact]
    public async Task ReversalPostingFailureLeavesBalanceAndLedgerUntouched()
    {
        var accounting = new ThrowingTreasuryAccountingPort { RejectPosting = false };
        using var services = Build(accounting);
        var repository = services.GetRequiredService<ITreasuryRepository>();
        var initial = await repository.ReadAsync();
        var cash = initial.Resources.Values.Single(item => item.Kind == TreasuryResourceKind.CashBox);
        var receipt = await Command<CreateTreasuryReceiptCommand, TreasuryLedgerRowDto>(services,
            new(new(cash.Id, PartyId, 1_000_000m)));
        Assert.True(receipt.Succeeded);
        var before = await repository.ReadAsync();
        accounting.RejectPosting = true;

        var reversal = await Command<ReverseTreasuryDocumentCommand, TreasuryLedgerRowDto>(services,
            new(receipt.Value!.Id, "اصلاح ثبت"));

        Assert.False(reversal.Succeeded);
        Assert.Equal(before, await repository.ReadAsync());
    }

    private static ServiceProvider Build(ITreasuryAccountingPort? accounting = null)
    {
        var services = new ServiceCollection().AddChabokyaarApplication().AddChabokyaarInMemoryFakes();
        if (accounting is not null)
        {
            services.RemoveAll<ITreasuryAccountingPort>();
            services.AddSingleton(accounting);
        }
        return services.BuildServiceProvider();
    }

    private static Task<TreasuryResult<TResult>> Command<TCommand, TResult>(ServiceProvider services, TCommand command) =>
        services.GetRequiredService<ICommandHandler<TCommand, TreasuryResult<TResult>>>().HandleAsync(command);

    private static Task<TreasuryResult<TResult>> Query<TQuery, TResult>(ServiceProvider services, TQuery query) =>
        services.GetRequiredService<IQueryHandler<TQuery, TreasuryResult<TResult>>>().HandleAsync(query);

    private sealed class ThrowingTreasuryAccountingPort : ITreasuryAccountingPort
    {
        public bool RejectPosting { get; set; } = true;

        public Task<Guid> PostAsync(TreasuryPostingRequest request, CancellationToken cancellationToken = default) =>
            RejectPosting
                ? throw new InvalidOperationException("accounting port failure")
                : Task.FromResult(Guid.NewGuid());
    }
}
