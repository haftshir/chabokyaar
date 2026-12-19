using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Entities;
using Core.Treasury.Enums;
using Core.Treasury.Exceptions;
using Core.Treasury.Services;

namespace Core.UnitTests.Treasury;

public sealed class TreasuryDomainTests
{
    [Fact]
    public void BankAccountRequiresCardNumberAndAllowsOptionalAccountAndIban()
    {
        var account = BankAccount.Create("ملت", "حساب اصلی", "6037991234567890", LedgerAccountId.New());

        Assert.True(account.IsActive);
        Assert.Null(account.AccountNumber);
        Assert.Null(account.Iban);
        Assert.Equal(0m, account.Balance.Rials);
    }

    [Fact]
    public void PosAndGatewayMustBeLinkedToBankAccount()
    {
        var bank = BankAccount.Create("ملت", "اصلی", "6037991234567890", LedgerAccountId.New());

        Assert.Equal(bank.Id, PosTerminal.Create("پایانه", "T-1", bank.Id).BankAccountId);
        Assert.Equal(bank.Id, PaymentGateway.Create("درگاه", "PG-1", bank.Id).BankAccountId);
        Assert.Throws<TreasuryDomainException>(() => PosTerminal.Create("پایانه", "T-1", default));
        Assert.Throws<TreasuryDomainException>(() => PaymentGateway.Create("درگاه", "PG-1", default));
    }

    [Fact]
    public void ResourcesCanBeDeactivatedAndActivated()
    {
        var cashBox = CashBox.Create("صندوق", Money.FromRials(100m), LedgerAccountId.New());
        cashBox.Deactivate();
        Assert.False(cashBox.IsActive);
        cashBox.Activate();
        Assert.True(cashBox.IsActive);
    }

    [Fact]
    public void DefaultsPolicyKeepsAtMostOneCashBoxAndPosDefault()
    {
        var firstCashBox = CashBox.Create("اول", Money.Zero, LedgerAccountId.New(), true);
        var secondCashBox = CashBox.Create("دوم", Money.Zero, LedgerAccountId.New(), true);
        TreasuryDefaultsPolicy.SetCashBoxDefault([firstCashBox, secondCashBox], secondCashBox);

        var bank = BankAccount.Create("ملت", "اصلی", "6037991234567890", LedgerAccountId.New());
        var firstPos = PosTerminal.Create("اول", "1", bank.Id, true);
        var secondPos = PosTerminal.Create("دوم", "2", bank.Id, true);
        TreasuryDefaultsPolicy.SetPosDefault([firstPos, secondPos], firstPos);

        Assert.False(firstCashBox.IsDefault);
        Assert.True(secondCashBox.IsDefault);
        Assert.True(firstPos.IsDefault);
        Assert.False(secondPos.IsDefault);
    }

    [Fact]
    public void PayableChequeReducesBankBalanceOnlyWhenCleared()
    {
        var bank = BankAccount.Create("ملت", "اصلی", "6037991234567890", LedgerAccountId.New(), Money.FromRials(1_000m));
        var cheque = Cheque.Create(ChequeDirection.Payable, PartyId.New(), Money.FromRials(250m), new DateOnly(2026, 12, 25), "1001", "ملت", bank.Id);

        Assert.Equal(1_000m, bank.Balance.Rials);
        cheque.Clear(bank, "پرداخت به فروشنده", "کاربر", DateTimeOffset.UtcNow);

        Assert.Equal(ChequeStatus.Cleared, cheque.Status);
        Assert.Equal(750m, bank.Balance.Rials);
        Assert.Single(cheque.History);
    }

    [Fact]
    public void ReceivedChequeFollowsCirculationDepositAndClearLifecycle()
    {
        var bank = BankAccount.Create("ملت", "اصلی", "6037991234567890", LedgerAccountId.New());
        var cheque = Cheque.Create(ChequeDirection.Received, PartyId.New(), Money.FromRials(300m), new DateOnly(2026, 12, 25), "2002", "ملت", bank.Id);

        cheque.Deposit("واگذاری به بانک", "کاربر", DateTimeOffset.UtcNow);
        Assert.Equal(ChequeStatus.Deposited, cheque.Status);
        cheque.Clear(bank, "وصول چک", "کاربر", DateTimeOffset.UtcNow);

        Assert.Equal(ChequeStatus.Cleared, cheque.Status);
        Assert.Equal(300m, bank.Balance.Rials);
        Assert.Equal(2, cheque.History.Count);
    }

    [Fact]
    public void ChequeRejectsMissingRequiredFieldsAndInvalidTransitions()
    {
        Assert.Throws<TreasuryDomainException>(() => Cheque.Create(ChequeDirection.Received, default, Money.FromRials(10m), DateOnly.FromDateTime(DateTime.Today), "1", "ملت", BankAccountId.New()));
        Assert.Throws<TreasuryDomainException>(() => Cheque.Create(ChequeDirection.Received, PartyId.New(), Money.Zero, DateOnly.FromDateTime(DateTime.Today), "1", "ملت", BankAccountId.New()));

        var bank = BankAccount.Create("ملت", "اصلی", "6037991234567890", LedgerAccountId.New(), Money.FromRials(100m));
        var cheque = Cheque.Create(ChequeDirection.Received, PartyId.New(), Money.FromRials(10m), DateOnly.FromDateTime(DateTime.Today), "1", "ملت", bank.Id);
        Assert.Throws<TreasuryDomainException>(() => cheque.Clear(bank, "وصول", "کاربر", DateTimeOffset.UtcNow));
    }

    [Fact]
    public void ReceiptsPaymentsAndTransfersChangeOnlyTheExpectedBalances()
    {
        var party = PartyId.New();
        var source = CashBox.Create("اول", Money.FromRials(1_000m), LedgerAccountId.New());
        var target = CashBox.Create("دوم", Money.Zero, LedgerAccountId.New());

        TreasuryOperations.Receive(source, Money.FromRials(250m), party);
        TreasuryOperations.Pay(source, Money.FromRials(100m), party);
        TreasuryOperations.Transfer(source, target, Money.FromRials(300m), party);

        Assert.Equal(850m, source.Balance.Rials);
        Assert.Equal(300m, target.Balance.Rials);
    }

    [Fact]
    public void PaidAndCreditExpensesHaveSeparateFlows()
    {
        var party = PartyId.New();
        var cash = CashBox.Create("صندوق", Money.FromRials(500m), LedgerAccountId.New());
        var paid = cash.RecordPaidExpense(Money.FromRials(100m), party);
        var credit = Expense.RecordCredit(Money.FromRials(150m), party);

        Assert.Equal(400m, cash.Balance.Rials);
        Assert.Equal(ExpenseSettlementStatus.Settled, paid.Status);
        Assert.Equal(150m, credit.OutstandingAmount.Rials);
        cash.SettleCreditExpense(credit);
        Assert.Equal(250m, cash.Balance.Rials);
        Assert.Equal(ExpenseSettlementStatus.Settled, credit.Status);
        Assert.Throws<TreasuryDomainException>(() => cash.SettleCreditExpense(credit));
    }

    [Fact]
    public void OpeningBalanceCanBeRegisteredOnlyOnceFromWizardOrOpening()
    {
        var cash = CashBox.Create("صندوق", Money.Zero, LedgerAccountId.New());
        cash.RegisterOpeningBalance(Guid.NewGuid(), Money.FromRials(100m));
        Assert.Throws<TreasuryDomainException>(() => cash.RegisterOpeningBalance(Guid.NewGuid(), Money.FromRials(200m)));

        var bank = BankAccount.Create("ملت", "حساب", "6037991234567890", LedgerAccountId.New(), Money.FromRials(100m));
        Assert.Throws<TreasuryDomainException>(() => bank.RegisterOpeningBalance(Guid.NewGuid(), Money.FromRials(200m)));
    }

    [Fact]
    public void ResourceWithOperationalHistoryCannotBeDeleted()
    {
        var cash = CashBox.Create("صندوق", Money.Zero, LedgerAccountId.New());
        cash.Receive(Money.FromRials(10m), PartyId.New());
        Assert.Throws<TreasuryDomainException>(() => cash.Delete());

        var bank = BankAccount.Create("ملت", "حساب", "6037991234567890", LedgerAccountId.New());
        bank.Receive(Money.FromRials(10m), PartyId.New());
        Assert.Throws<TreasuryDomainException>(() => bank.Delete());
    }

    [Fact]
    public void ChequeBounceKeepsReasonAndJournalReferenceInAppendOnlyHistory()
    {
        var bank = BankAccount.Create("ملت", "اصلی", "6037991234567890", LedgerAccountId.New());
        var cheque = Cheque.Create(ChequeDirection.Received, PartyId.New(), Money.FromRials(300m), new DateOnly(2026, 12, 25), "2003", "ملت", bank.Id);
        var journal = LedgerAccountId.New();

        cheque.Bounce("موجودی کافی نیست", "کاربر", DateTimeOffset.UtcNow, journal);

        Assert.Equal(ChequeStatus.Bounced, cheque.Status);
        Assert.Single(cheque.History);
        Assert.Equal("موجودی کافی نیست", cheque.History[0].Reason);
        Assert.Equal(journal, cheque.History[0].JournalEntryId);
        Assert.Throws<TreasuryDomainException>(() => cheque.Deposit("واگذاری", "کاربر", DateTimeOffset.UtcNow));
    }
}
