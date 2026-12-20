using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Accounting.Ports;
using Chabokyaar.Application.Modules.Treasury.Commands;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Ports;
using Core.Accounting.Entities;
using Core.Accounting.Enums;
using Core.Accounting.Services;
using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Entities;

namespace Chabokyaar.Application.Modules.Treasury.Services;

public sealed class FinancialOnboardingWorkflows(IFinancialOnboardingRepository repository, IAccountingProvisioningPort accounting)
{
    public async Task<FinancialOnboardingResult<FinancialOnboardingResultDto>> CompleteAsync(
        CompleteFinancialOnboardingCommand command, CancellationToken cancellationToken)
    {
        var errors = Validate(command);
        if (!errors.IsDefaultOrEmpty)
            return FinancialOnboardingResult<FinancialOnboardingResultDto>.Failure(errors);

        return await repository.WriteAsync(state =>
        {
            if (state.CompletedOperations.TryGetValue(command.OperationId, out var replay))
                return (state, FinancialOnboardingResult<FinancialOnboardingResultDto>.Success(replay));

            var cashBoxes = new Dictionary<Guid, CashBox>();
            var banks = new Dictionary<Guid, BankAccount>();
            var terminals = new Dictionary<Guid, PosTerminal>();
            var gateways = new Dictionary<Guid, PaymentGateway>();
            var openingJournals = new List<JournalEntry>();

            foreach (var input in command.Input.CashBoxes)
            {
                var ledger = accounting.ProvisionTreasurySubAccount(state.AccountingDefaults,
                    Guid.NewGuid(), input.Title, SystemAccountKind.Cash);
                var cash = CashBox.Create(input.Title, Money.FromRials(input.OpeningBalanceRials), ledger.Id, input.IsDefault);
                cashBoxes.Add(cash.Id.Value, cash);
                if (input.OpeningBalanceRials > 0)
                    openingJournals.Add(accounting.CreateOpeningEntry(state.AccountingDefaults, state.FiscalYear,
                        cash.Id.Value, ledger.Id, input.OpeningBalanceRials,
                        command.Input.OpeningDate, $"افتتاح صندوق {input.Title}"));
            }

            foreach (var input in command.Input.BankAccounts)
            {
                var ledger = accounting.ProvisionTreasurySubAccount(state.AccountingDefaults,
                    Guid.NewGuid(), input.Title, SystemAccountKind.Bank);
                var bank = BankAccount.Create(input.BankName, input.Title, input.CardNumber, ledger.Id,
                    Money.FromRials(input.OpeningBalanceRials), input.AccountNumber, input.Iban);
                banks.Add(bank.Id.Value, bank);
                if (input.OpeningBalanceRials > 0)
                    openingJournals.Add(accounting.CreateOpeningEntry(state.AccountingDefaults, state.FiscalYear,
                        bank.Id.Value, ledger.Id, input.OpeningBalanceRials,
                        command.Input.OpeningDate, $"افتتاح حساب {input.Title}"));
            }

            foreach (var input in command.Input.PosTerminals)
            {
                var bankId = banks.Values.ElementAt(input.BankIndex).Id;
                var terminal = PosTerminal.Create(input.Title, input.TerminalNumber, bankId, input.IsDefault);
                terminals.Add(terminal.Id.Value, terminal);
            }

            foreach (var input in command.Input.PaymentGateways)
            {
                var bankId = banks.Values.ElementAt(input.BankIndex).Id;
                var gateway = PaymentGateway.Create(input.Title, input.GatewayCode, bankId);
                gateways.Add(gateway.Id.Value, gateway);
            }

            var result = ToResult(cashBoxes.Values, banks.Values, terminals.Values, gateways.Values, openingJournals);
            var next = new FinancialOnboardingState
            {
                AccountingDefaults = state.AccountingDefaults,
                FiscalYear = state.FiscalYear,
                CashBoxes = new(state.CashBoxes.Concat(cashBoxes)),
                BankAccounts = new(state.BankAccounts.Concat(banks)),
                PosTerminals = new(state.PosTerminals.Concat(terminals)),
                PaymentGateways = new(state.PaymentGateways.Concat(gateways)),
                OpeningJournals = [.. state.OpeningJournals, .. openingJournals],
                CompletedOperations = new(state.CompletedOperations) { [command.OperationId] = result }
            };
            return (next, FinancialOnboardingResult<FinancialOnboardingResultDto>.Success(result));
        }, cancellationToken);
    }

    public async Task<FinancialOnboardingResult<FinancialOnboardingReadinessDto>> ReadinessAsync(CancellationToken cancellationToken)
    {
        var state = await repository.ReadAsync(cancellationToken);
        var result = new FinancialOnboardingReadinessDto(state.CashBoxes.Count, state.BankAccounts.Count,
            state.PosTerminals.Count, state.PaymentGateways.Count,
            state.BankAccounts.Values.Count(item => item.LedgerAccountId.Value == Guid.Empty),
            state.CashBoxes.Values.Count(item => item.LedgerAccountId.Value == Guid.Empty), true);
        return FinancialOnboardingResult<FinancialOnboardingReadinessDto>.Success(result);
    }

    public async Task<FinancialOnboardingResult<OpeningBalanceResultDto>> RegisterOpeningBalanceAsync(
        RegisterOpeningBalanceCommand command, CancellationToken cancellationToken)
    {
        var errors = new List<AppError>();
        if (command.ResourceId == Guid.Empty) errors.Add(new("TREASURY.OPENING_RESOURCE_REQUIRED", "شناسهٔ منبع اجباری است."));
        if (command.ReferenceId == Guid.Empty) errors.Add(new("TREASURY.OPENING_REFERENCE_REQUIRED", "مرجع افتتاحیه اجباری است."));
        if (command.AmountRials < 0) errors.Add(new("TREASURY.OPENING_NEGATIVE", "موجودی افتتاحیه نمی‌تواند منفی باشد."));
        if (command.EntryDate == default) errors.Add(new("TREASURY.OPENING_DATE_REQUIRED", "تاریخ افتتاحیه اجباری است."));
        if (errors.Count > 0) return FinancialOnboardingResult<OpeningBalanceResultDto>.Failure(errors);

        return await repository.WriteAsync(state =>
        {
            LedgerAccountId ledger;
            switch (command.ResourceKind)
            {
                case TreasuryResourceKind.CashBox when state.CashBoxes.TryGetValue(command.ResourceId, out var cash):
                    cash.RegisterOpeningBalance(command.ReferenceId, Money.FromRials(command.AmountRials));
                    ledger = cash.LedgerAccountId;
                    break;
                case TreasuryResourceKind.BankAccount when state.BankAccounts.TryGetValue(command.ResourceId, out var bank):
                    bank.RegisterOpeningBalance(command.ReferenceId, Money.FromRials(command.AmountRials));
                    ledger = bank.LedgerAccountId;
                    break;
                default:
                    return (state, FinancialOnboardingResult<OpeningBalanceResultDto>.Failure([
                        new("TREASURY.OPENING_RESOURCE_NOT_FOUND", "منبع خزانه پیدا نشد.")
                    ]));
            }

            if (command.AmountRials == 0m)
                return (state, FinancialOnboardingResult<OpeningBalanceResultDto>.Success(
                    new(command.ResourceId, Guid.Empty, 0m)));
            var journal = accounting.CreateOpeningEntry(state.AccountingDefaults, state.FiscalYear,
                command.ResourceId, ledger, command.AmountRials,
                command.EntryDate, "ثبت افتتاحیه منبع خزانه");
            var next = new FinancialOnboardingState
            {
                AccountingDefaults = state.AccountingDefaults,
                FiscalYear = state.FiscalYear,
                CashBoxes = state.CashBoxes,
                BankAccounts = state.BankAccounts,
                PosTerminals = state.PosTerminals,
                PaymentGateways = state.PaymentGateways,
                OpeningJournals = [.. state.OpeningJournals, journal],
                CompletedOperations = state.CompletedOperations
            };
            return (next, FinancialOnboardingResult<OpeningBalanceResultDto>.Success(
                new(command.ResourceId, journal.Id, command.AmountRials)));
        }, cancellationToken);
    }

    private static ImmutableArray<AppError> Validate(CompleteFinancialOnboardingCommand command)
    {
        var errors = new List<AppError>();
        if (command.OperationId == Guid.Empty) errors.Add(new("TREASURY.ONBOARDING_OPERATION_REQUIRED", "شناسهٔ عملیات اجباری است."));
        if (command.Input.OpeningDate == default) errors.Add(new("TREASURY.ONBOARDING_DATE_REQUIRED", "تاریخ افتتاحیه اجباری است."));
        var banks = command.Input.BankAccounts;
        foreach (var (input, index) in command.Input.CashBoxes.Select((value, index) => (value, index)))
        {
            if (string.IsNullOrWhiteSpace(input.Title)) errors.Add(new("TREASURY.CASHBOX_TITLE_REQUIRED", $"عنوان صندوق ردیف {index + 1} اجباری است."));
            if (input.OpeningBalanceRials < 0) errors.Add(new("TREASURY.CASHBOX_OPENING_NEGATIVE", $"موجودی اولیه صندوق ردیف {index + 1} نمی‌تواند منفی باشد."));
        }
        foreach (var (input, index) in banks.Select((value, index) => (value, index)))
        {
            if (string.IsNullOrWhiteSpace(input.BankName)) errors.Add(new("TREASURY.BANK_NAME_REQUIRED", $"نام بانک ردیف {index + 1} اجباری است."));
            if (string.IsNullOrWhiteSpace(input.Title)) errors.Add(new("TREASURY.BANK_TITLE_REQUIRED", $"عنوان حساب بانکی ردیف {index + 1} اجباری است."));
            if (string.IsNullOrWhiteSpace(input.CardNumber)) errors.Add(new("TREASURY.BANK_CARD_REQUIRED", $"شماره کارت بانک ردیف {index + 1} اجباری است."));
            else if (input.CardNumber.Replace("-", string.Empty).Replace(" ", string.Empty).Length != 16 ||
                     !input.CardNumber.Replace("-", string.Empty).Replace(" ", string.Empty).All(char.IsDigit))
                errors.Add(new("TREASURY.BANK_CARD_INVALID", $"شماره کارت بانک ردیف {index + 1} معتبر نیست."));
            if (!string.IsNullOrWhiteSpace(input.Iban) &&
                (input.Iban.Replace(" ", string.Empty).Length != 26 || !input.Iban.Replace(" ", string.Empty).StartsWith("IR", StringComparison.OrdinalIgnoreCase) ||
                 !input.Iban.Replace(" ", string.Empty)[2..].All(char.IsDigit)))
                errors.Add(new("TREASURY.BANK_IBAN_INVALID", $"شبا بانک ردیف {index + 1} معتبر نیست."));
            if (!string.IsNullOrWhiteSpace(input.AccountNumber) && !input.AccountNumber.All(char.IsDigit))
                errors.Add(new("TREASURY.BANK_ACCOUNT_INVALID", $"شماره حساب بانک ردیف {index + 1} معتبر نیست."));
            if (input.OpeningBalanceRials < 0) errors.Add(new("TREASURY.BANK_OPENING_NEGATIVE", $"موجودی اولیه بانک ردیف {index + 1} نمی‌تواند منفی باشد."));
        }
        foreach (var (input, index) in command.Input.PosTerminals.Select((value, index) => (value, index)))
        {
            if (string.IsNullOrWhiteSpace(input.Title)) errors.Add(new("TREASURY.POS_TITLE_REQUIRED", $"عنوان کارتخوان ردیف {index + 1} اجباری است."));
            if (string.IsNullOrWhiteSpace(input.TerminalNumber)) errors.Add(new("TREASURY.POS_NUMBER_REQUIRED", $"شماره پایانه ردیف {index + 1} اجباری است."));
            if (input.BankIndex < 0 || input.BankIndex >= banks.Length) errors.Add(new("TREASURY.POS_BANK_REQUIRED", $"بانک کارتخوان ردیف {index + 1} معتبر نیست."));
        }
        foreach (var (input, index) in command.Input.PaymentGateways.Select((value, index) => (value, index)))
        {
            if (string.IsNullOrWhiteSpace(input.Title)) errors.Add(new("TREASURY.GATEWAY_TITLE_REQUIRED", $"عنوان درگاه ردیف {index + 1} اجباری است."));
            if (string.IsNullOrWhiteSpace(input.GatewayCode)) errors.Add(new("TREASURY.GATEWAY_CODE_REQUIRED", $"شناسه درگاه ردیف {index + 1} اجباری است."));
            if (input.BankIndex < 0 || input.BankIndex >= banks.Length) errors.Add(new("TREASURY.GATEWAY_BANK_REQUIRED", $"بانک درگاه ردیف {index + 1} معتبر نیست."));
        }
        return [.. errors];
    }

    private static FinancialOnboardingResultDto ToResult(IEnumerable<CashBox> cashBoxes, IEnumerable<BankAccount> banks,
        IEnumerable<PosTerminal> terminals, IEnumerable<PaymentGateway> gateways, IEnumerable<JournalEntry> journals) =>
        new([.. cashBoxes.Select(item => new CashBoxDto(item.Id.Value, item.Title, item.Balance.Rials, item.LedgerAccountId.Value, item.IsDefault))],
            [.. banks.Select(item => new BankAccountDto(item.Id.Value, item.BankName, item.Title, item.CardNumber.Value,
                item.AccountNumber?.Value, item.Iban?.Value, item.Balance.Rials, item.LedgerAccountId.Value))],
            [.. terminals.Select(item => new PosTerminalDto(item.Id.Value, item.Title, item.TerminalNumber, item.BankAccountId.Value, item.Id.Value, item.IsDefault))],
            [.. gateways.Select(item => new PaymentGatewayDto(item.Id.Value, item.Title, item.GatewayCode, item.BankAccountId.Value, item.Id.Value))],
            [.. journals.Select(item => item.Id)]);
}
