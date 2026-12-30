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
        var cheque = Cheque.Create(ChequeDirection.Payable, PartyId.New(), Money.FromRials(250m), new DateOnly(2026, 12, 25), "1001", "1234567890123456", "ملت", bank.Id);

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
        var cheque = Cheque.Create(ChequeDirection.Received, PartyId.New(), Money.FromRials(300m), new DateOnly(2026, 12, 25), "2002", "1234567890123456", "ملت", bank.Id);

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
        Assert.Throws<TreasuryDomainException>(() => Cheque.Create(ChequeDirection.Received, default, Money.FromRials(10m), DateOnly.FromDateTime(DateTime.Today), "1", "123", "ملت", BankAccountId.New()));
        Assert.Throws<TreasuryDomainException>(() => Cheque.Create(ChequeDirection.Received, PartyId.New(), Money.Zero, DateOnly.FromDateTime(DateTime.Today), "1", "123", "ملت", BankAccountId.New()));
        Assert.Throws<TreasuryDomainException>(() => Cheque.Create(ChequeDirection.Received, PartyId.New(), Money.FromRials(10m), DateOnly.FromDateTime(DateTime.Today), "1", "", "ملت", BankAccountId.New()));

        var bank = BankAccount.Create("ملت", "اصلی", "6037991234567890", LedgerAccountId.New(), Money.FromRials(100m));
        var cheque = Cheque.Create(ChequeDirection.Received, PartyId.New(), Money.FromRials(10m), DateOnly.FromDateTime(DateTime.Today), "1", "123", "ملت", bank.Id);
        var otherBank = BankAccount.Create("ملت", "دیگر", "6037991234567890", LedgerAccountId.New());
        Assert.Throws<TreasuryDomainException>(() => cheque.Clear(otherBank, "وصول", "کاربر", DateTimeOffset.UtcNow));
        Assert.Equal(0m, otherBank.Balance.Rials);
    }

    [Fact]
    public void ReceiptsPaymentsAndTransfersChangeOnlyTheExpectedBalances()
    {
        var party = PartyId.New();
        var source = CashBox.Create("اول", Money.FromRials(1_000m), LedgerAccountId.New());
        var target = CashBox.Create("دوم", Money.Zero, LedgerAccountId.New());

        TreasuryOperations.Receive(source, Money.FromRials(250m), party);
        TreasuryOperations.Pay(source, Money.FromRials(100m), party);
        var transfer = TreasuryOperations.Transfer(source, target, Money.FromRials(300m));

        Assert.Equal(850m, source.Balance.Rials);
        Assert.Equal(300m, target.Balance.Rials);
        Assert.Null(transfer.PartyId);
    }

    [Fact]
    public void PaidExpensesRequirePartyOnlyForWages()
    {
        var party = PartyId.New();
        var cash = CashBox.Create("صندوق", Money.FromRials(500m), LedgerAccountId.New());
        var paid = cash.RecordPaidExpense(Money.FromRials(100m), "برق");

        Assert.Equal(400m, cash.Balance.Rials);
        Assert.Equal(ExpenseSettlementStatus.Settled, paid.Status);
        Assert.Null(paid.PartyId);
        Assert.Equal(cash.Id.Value, paid.SourceResourceId);
        Assert.Throws<TreasuryDomainException>(() => cash.RecordPaidExpense(Money.FromRials(150m), "دستمزد", true));
        Assert.Equal(400m, cash.Balance.Rials);
        cash.RecordPaidExpense(Money.FromRials(150m), "دستمزد", true, party);
        Assert.Equal(250m, cash.Balance.Rials);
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
        var cheque = Cheque.Create(ChequeDirection.Received, PartyId.New(), Money.FromRials(300m), new DateOnly(2026, 12, 25), "2003", "123", "ملت", bank.Id);
        var journal = LedgerAccountId.New();

        cheque.Bounce("موجودی کافی نیست", "کاربر", DateTimeOffset.UtcNow, journal);

        Assert.Equal(ChequeStatus.Bounced, cheque.Status);
        Assert.Single(cheque.History);
        Assert.Equal("موجودی کافی نیست", cheque.History[0].Reason);
        Assert.Equal(journal, cheque.History[0].JournalEntryId);
        Assert.Throws<TreasuryDomainException>(() => cheque.Deposit("واگذاری", "کاربر", DateTimeOffset.UtcNow));
    }

    [Fact]
    public void ChequeClearValidatesHistoryBeforeChangingBalanceAndCannotBeReversed()
    {
        var bank = BankAccount.Create("ملت", "اصلی", "6037991234567890", LedgerAccountId.New(), Money.FromRials(500m));
        var cheque = Cheque.Create(ChequeDirection.Payable, PartyId.New(), Money.FromRials(200m), new DateOnly(2027, 1, 1), "1", "123", "ملت", bank.Id);

        Assert.Throws<TreasuryDomainException>(() => cheque.Clear(bank, "", "کاربر", DateTimeOffset.UtcNow));
        Assert.Equal(500m, bank.Balance.Rials);
        Assert.Equal(ChequeStatus.Issued, cheque.Status);
        cheque.Clear(bank, "پرداخت", "کاربر", DateTimeOffset.UtcNow);
        Assert.Throws<TreasuryDomainException>(() => cheque.Bounce("برگشت", "کاربر", DateTimeOffset.UtcNow));
        Assert.Equal(300m, bank.Balance.Rials);
    }

    [Fact]
    public void BouncedChequeCanReturnToCirculationWithoutChangingBankBalance()
    {
        var bank = BankAccount.Create("ملت", "اصلی", "6037991234567890", LedgerAccountId.New());
        var cheque = Cheque.Create(ChequeDirection.Received, PartyId.New(), Money.FromRials(200m), new DateOnly(2027, 1, 1), "1", "123", "ملت", bank.Id);

        cheque.Bounce("برگشت", "کاربر", DateTimeOffset.UtcNow);
        cheque.ReturnToCirculation("جریان مجدد", "کاربر", DateTimeOffset.UtcNow);

        Assert.Equal(ChequeStatus.InCirculation, cheque.Status);
        Assert.Equal(2, cheque.History.Count);
        Assert.Equal(0m, bank.Balance.Rials);
    }

    [Fact]
    public void ReceivedChequeCanSelectBankWhenDeposited()
    {
        var bank = BankAccount.Create("ملت", "اصلی", "6037991234567890", LedgerAccountId.New());
        var cheque = Cheque.Create(ChequeDirection.Received, PartyId.New(), Money.FromRials(200m), new DateOnly(2027, 1, 1), "1", "123", "ملت");

        cheque.Deposit(bank.Id, "واگذاری", "کاربر", DateTimeOffset.UtcNow);
        Assert.Equal(0m, bank.Balance.Rials);
        cheque.Clear(bank, "وصول", "کاربر", DateTimeOffset.UtcNow);

        Assert.Equal(bank.Id, cheque.SettlementBankAccountId);
        Assert.Equal(200m, bank.Balance.Rials);
    }

    [Fact]
    public void ReceivedChequeCanSelectBankWhenClearedDirectly()
    {
        var bank = BankAccount.Create("ملت", "اصلی", "6037991234567890", LedgerAccountId.New());
        var cheque = Cheque.Create(ChequeDirection.Received, PartyId.New(), Money.FromRials(200m), new DateOnly(2027, 1, 1), "1", "123", "ملت");

        cheque.Clear(bank, "وصول", "کاربر", DateTimeOffset.UtcNow);

        Assert.Equal(bank.Id, cheque.SettlementBankAccountId);
        Assert.Equal(200m, bank.Balance.Rials);
    }

    [Fact]
    public void PosReceiptKeepsOriginalBankAfterTerminalIsRelinked()
    {
        var first = BankAccount.Create("ملت", "اول", "6037991234567890", LedgerAccountId.New());
        var second = BankAccount.Create("ملت", "دوم", "6037991234567890", LedgerAccountId.New());
        var terminal = PosTerminal.Create("کارت‌خوان", "1", first.Id);
        var receipt = TreasuryOperations.Receive(first, terminal, Money.FromRials(200m), PartyId.New(), " پیگیری ");

        terminal.ChangeBankAccount(second.Id);

        Assert.Equal(first.Id.Value, receipt.PaymentDetails!.ResourceId);
        Assert.Equal(terminal.Id.Value, receipt.PaymentDetails.ChannelId);
        Assert.Equal("پیگیری", receipt.PaymentDetails.TrackingNumber);
        Assert.Equal(200m, first.Balance.Rials);
        Assert.Throws<TreasuryDomainException>(() => TreasuryOperations.Receive(first, terminal, Money.FromRials(10m), PartyId.New()));
        Assert.Equal(200m, first.Balance.Rials);
    }

    [Fact]
    public void GatewayReceiptRejectsInactiveChannelWithoutChangingBalance()
    {
        var bank = BankAccount.Create("ملت", "اصلی", "6037991234567890", LedgerAccountId.New());
        var gateway = PaymentGateway.Create("درگاه", "1", bank.Id);
        gateway.Deactivate();

        Assert.Throws<TreasuryDomainException>(() => TreasuryOperations.Receive(bank, gateway, Money.FromRials(100m), PartyId.New()));
        Assert.Equal(0m, bank.Balance.Rials);
    }

    [Fact]
    public void EndorsedChequeTracksRecipientAndMayClearWithoutBankMovement()
    {
        var bank = BankAccount.Create("ملت", "اصلی", "6037991234567890", LedgerAccountId.New());
        var cheque = Cheque.Create(ChequeDirection.Received, PartyId.New(), Money.FromRials(100m), new DateOnly(2027, 1, 1), "1", "123", "ملت");
        var recipient = PartyId.New();

        Assert.Throws<TreasuryDomainException>(() => cheque.Endorse(default, "خرج", "کاربر", DateTimeOffset.UtcNow));
        cheque.Endorse(recipient, "خرج", "کاربر", DateTimeOffset.UtcNow);
        cheque.ClearEndorsed("وصول", "کاربر", DateTimeOffset.UtcNow);

        Assert.Equal(recipient, cheque.History[0].EndorsedToPartyId);
        Assert.Equal(ChequeStatus.Cleared, cheque.Status);
        Assert.Equal(0m, bank.Balance.Rials);
        Assert.Throws<TreasuryDomainException>(() => cheque.Bounce("برگشت", "کاربر", DateTimeOffset.UtcNow));
    }
}
