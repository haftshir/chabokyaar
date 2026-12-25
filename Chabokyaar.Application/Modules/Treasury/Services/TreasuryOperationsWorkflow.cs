using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Treasury.Commands;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Ports;
using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Entities;
using Core.Treasury.Services;

namespace Chabokyaar.Application.Modules.Treasury.Services;

public sealed class TreasuryOperationsWorkflow(
    ITreasuryRepository repository,
    ITreasuryAccountingPort accounting,
    ITreasuryPartyPort parties)
{
    public Task<TreasuryResult<TreasuryResourceDto>> SaveCashBoxAsync(SaveCashBoxCommand command, CancellationToken token) =>
        SaveResourceAsync(command.Id, command.Input.Title, TreasuryResourceKind.CashBox, command.Input.OpeningBalanceRials,
            null, null, null, null, command.Input.IsDefault, token);

    public Task<TreasuryResult<TreasuryResourceDto>> SaveBankAccountAsync(SaveBankAccountCommand command, CancellationToken token) =>
        SaveResourceAsync(command.Id, command.Input.Title, TreasuryResourceKind.BankAccount, command.Input.OpeningBalanceRials,
            command.Input.BankName, command.Input.CardNumber, command.Input.AccountNumber, command.Input.Iban, false, token);

    public Task<TreasuryResult<TreasuryResourceDto>> SavePosTerminalAsync(SavePosTerminalCommand command, CancellationToken token) =>
        SavePeripheralAsync(command.Id, command.Input.Title, TreasuryResourceKind.PosTerminal, command.Input.BankAccountId,
            command.Input.IsDefault, command.Input.TerminalNumber, token);

    public Task<TreasuryResult<TreasuryResourceDto>> SavePaymentGatewayAsync(SavePaymentGatewayCommand command, CancellationToken token) =>
        SavePeripheralAsync(command.Id, command.Input.Title, TreasuryResourceKind.PaymentGateway, command.Input.BankAccountId,
            false, command.Input.GatewayCode, token);

    public async Task<TreasuryResult<TreasuryResourceDto>> SetActiveAsync(SetTreasuryResourceActiveCommand command, CancellationToken token)
    {
        var state = await repository.ReadAsync(token);
        if (!state.Resources.TryGetValue(command.ResourceId, out var current) || current.Kind != command.Kind)
            return TreasuryResult<TreasuryResourceDto>.Failure(new("TREASURY.RESOURCE_NOT_FOUND", "منبع خزانه پیدا نشد."));
        if (current.IsActive == command.IsActive)
            return TreasuryResult<TreasuryResourceDto>.Success(ToDto(current));
        var nextResource = current with { IsActive = command.IsActive };
        var next = state with { Resources = state.Resources.SetItem(current.Id, nextResource) };
        if (!await repository.TryCommitAsync(state.Version, next, token))
            return TreasuryResult<TreasuryResourceDto>.Failure(new("TREASURY.CONCURRENT_UPDATE", "وضعیت خزانه هم‌زمان تغییر کرده است."));
        return TreasuryResult<TreasuryResourceDto>.Success(ToDto(nextResource));
    }

    public async Task<TreasuryResult<TreasuryLedgerRowDto>> CreateTransferAsync(CreateTreasuryTransferCommand command, CancellationToken token)
    {
        var state = await repository.ReadAsync(token);
        return await ApplyTransferAsync(state, command.Input, token);
    }

    private async Task<TreasuryResult<TreasuryLedgerRowDto>> ApplyTransferAsync(
        TreasuryState state,
        CreateTreasuryTransferInputDto input,
        CancellationToken token,
        Guid? originalEntryId = null)
    {
        var validation = await ValidateOperationAsync(input.AmountRials, input.PartyId, token);
        if (validation is not null) return TreasuryResult<TreasuryLedgerRowDto>.Failure(validation);
        if (!TryGetMonetaryResources(state, input.SourceResourceId, input.TargetResourceId, out var source, out var target, out var error))
            return TreasuryResult<TreasuryLedgerRowDto>.Failure(error!);
        try
        {
            var sourceCore = ToCore(source!);
            var targetCore = ToCore(target!);
            var operation = (sourceCore, targetCore) switch
            {
                (CashBox cashSource, CashBox cashTarget) => TreasuryOperations.Transfer(cashSource, cashTarget, Money.FromRials(input.AmountRials), new PartyId(input.PartyId)),
                (BankAccount bankSource, BankAccount bankTarget) => TreasuryOperations.Transfer(bankSource, bankTarget, Money.FromRials(input.AmountRials), new PartyId(input.PartyId)),
                (CashBox cashSource, BankAccount bankTarget) => TreasuryOperations.Transfer(cashSource, bankTarget, Money.FromRials(input.AmountRials), new PartyId(input.PartyId)),
                (BankAccount bankSource, CashBox cashTarget) => TreasuryOperations.Transfer(bankSource, cashTarget, Money.FromRials(input.AmountRials), new PartyId(input.PartyId)),
                _ => throw new InvalidOperationException("نوع منبع انتقال معتبر نیست.")
            };
            var journalId = await accounting.PostAsync(new(operation.Id, TreasuryEntryKind.Transfer, input.AmountRials, input.SourceResourceId, input.TargetResourceId, input.PartyId, null, operation.OccurredOnUtc, input.Description), token);
            var entry = new TreasuryLedgerEntrySnapshot(operation.Id, TreasuryEntryKind.Transfer, input.SourceResourceId, input.TargetResourceId, input.PartyId,
                input.AmountRials, null, operation.OccurredOnUtc, BalanceOf(sourceCore), BalanceOf(targetCore),
                journalId, originalEntryId.HasValue, originalEntryId, input.Description);
            var nextResources = state.Resources.SetItem(source!.Id, FromCore(source, sourceCore)).SetItem(target!.Id, FromCore(target, targetCore));
            var next = state with { Resources = nextResources, LedgerEntries = state.LedgerEntries.Add(entry) };
            if (!await repository.TryCommitAsync(state.Version, next, token))
                return TreasuryResult<TreasuryLedgerRowDto>.Failure(new("TREASURY.CONCURRENT_UPDATE", "وضعیت خزانه هم‌زمان تغییر کرده است."));
            return TreasuryResult<TreasuryLedgerRowDto>.Success(ToDto(entry));
        }
        catch (Exception exception)
        {
            return TreasuryResult<TreasuryLedgerRowDto>.Failure(new("TREASURY.OPERATION_INVALID", exception.Message));
        }
    }

    public async Task<TreasuryResult<TreasuryLedgerRowDto>> CreateReceiptAsync(CreateTreasuryReceiptCommand command, CancellationToken token)
    {
        var state = await repository.ReadAsync(token);
        var input = command.Input;
        return await ApplySingleResourceOperationAsync(state, input.ResourceId, input.PartyId, input.AmountRials,
            TreasuryEntryKind.Receipt, input.ReferenceDocumentId, input.Description, token);
    }

    public async Task<TreasuryResult<TreasuryLedgerRowDto>> CreatePaymentAsync(CreateTreasuryPaymentCommand command, CancellationToken token)
    {
        var state = await repository.ReadAsync(token);
        var input = command.Input;
        return await ApplySingleResourceOperationAsync(state, input.ResourceId, input.PartyId, input.AmountRials,
            TreasuryEntryKind.Payment, input.ReferenceDocumentId, input.Description, token);
    }

    public async Task<TreasuryResult<TreasuryLedgerRowDto>> ReverseAsync(ReverseTreasuryDocumentCommand command, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(command.Reason))
            return TreasuryResult<TreasuryLedgerRowDto>.Failure(new("TREASURY.REVERSAL_REASON_REQUIRED", "دلیل سند معکوس اجباری است."));
        var state = await repository.ReadAsync(token);
        var original = state.LedgerEntries.FirstOrDefault(item => item.Id == command.OriginalDocumentId);
        if (original is null || original.IsReversal ||
            state.LedgerEntries.Any(item => item.OriginalEntryId == original.Id))
            return TreasuryResult<TreasuryLedgerRowDto>.Failure(new("TREASURY.REVERSAL_SOURCE_INVALID", "سند قابل معکوس‌سازی پیدا نشد."));

        var reason = command.Reason.Trim();
        return (original.Kind, original.SourceResourceId, original.TargetResourceId) switch
        {
            (TreasuryEntryKind.Transfer, Guid source, Guid target) =>
                await ApplyTransferAsync(state, new(target, source, original.AmountRials, original.PartyId, reason),
                    token, original.Id),
            (TreasuryEntryKind.Payment, Guid source, _) =>
                await ApplySingleResourceOperationAsync(state, source, original.PartyId, original.AmountRials,
                    TreasuryEntryKind.Receipt, original.ReferenceDocumentId, reason, token, original.Id),
            (TreasuryEntryKind.Receipt, _, Guid target) =>
                await ApplySingleResourceOperationAsync(state, target, original.PartyId, original.AmountRials,
                    TreasuryEntryKind.Payment, original.ReferenceDocumentId, reason, token, original.Id),
            _ => TreasuryResult<TreasuryLedgerRowDto>.Failure(
                new("TREASURY.REVERSAL_SOURCE_INVALID", "سند قابل معکوس‌سازی پیدا نشد."))
        };
    }

    private async Task<TreasuryResult<TreasuryLedgerRowDto>> ApplySingleResourceOperationAsync(
        TreasuryState state,
        Guid resourceId,
        Guid partyId,
        decimal amount,
        TreasuryEntryKind kind,
        Guid? referenceDocumentId,
        string description,
        CancellationToken token,
        Guid? originalEntryId = null)
    {
        var validation = await ValidateOperationAsync(amount, partyId, token);
        if (validation is not null) return TreasuryResult<TreasuryLedgerRowDto>.Failure(validation);
        if (!state.Resources.TryGetValue(resourceId, out var resource) || resource.Kind is TreasuryResourceKind.PosTerminal or TreasuryResourceKind.PaymentGateway)
            return TreasuryResult<TreasuryLedgerRowDto>.Failure(new("TREASURY.RESOURCE_NOT_FOUND", "منبع نقدی یا بانکی پیدا نشد."));
        try
        {
            var core = ToCore(resource);
            var operation = kind == TreasuryEntryKind.Receipt
                ? core switch { CashBox cash => TreasuryOperations.Receive(cash, Money.FromRials(amount), new PartyId(partyId), referenceDocumentId), BankAccount bank => TreasuryOperations.Receive(bank, Money.FromRials(amount), new PartyId(partyId), referenceDocumentId), _ => throw new InvalidOperationException() }
                : core switch { CashBox cash => TreasuryOperations.Pay(cash, Money.FromRials(amount), new PartyId(partyId), referenceDocumentId), BankAccount bank => TreasuryOperations.Pay(bank, Money.FromRials(amount), new PartyId(partyId), referenceDocumentId), _ => throw new InvalidOperationException() };
            var journalId = await accounting.PostAsync(new(operation.Id, kind, amount, kind == TreasuryEntryKind.Payment ? resourceId : null, kind == TreasuryEntryKind.Receipt ? resourceId : null, partyId, referenceDocumentId, operation.OccurredOnUtc, description), token);
            var entry = new TreasuryLedgerEntrySnapshot(operation.Id, kind, kind == TreasuryEntryKind.Payment ? resourceId : null, kind == TreasuryEntryKind.Receipt ? resourceId : null,
                partyId, amount, referenceDocumentId, operation.OccurredOnUtc, kind == TreasuryEntryKind.Payment ? BalanceOf(core) : null, kind == TreasuryEntryKind.Receipt ? BalanceOf(core) : null,
                journalId, originalEntryId.HasValue, originalEntryId, description);
            var next = state with { Resources = state.Resources.SetItem(resourceId, FromCore(resource, core)), LedgerEntries = state.LedgerEntries.Add(entry) };
            if (!await repository.TryCommitAsync(state.Version, next, token))
                return TreasuryResult<TreasuryLedgerRowDto>.Failure(new("TREASURY.CONCURRENT_UPDATE", "وضعیت خزانه هم‌زمان تغییر کرده است."));
            return TreasuryResult<TreasuryLedgerRowDto>.Success(ToDto(entry));
        }
        catch (Exception exception)
        {
            return TreasuryResult<TreasuryLedgerRowDto>.Failure(new("TREASURY.OPERATION_INVALID", exception.Message));
        }
    }

    private async Task<AppError?> ValidateOperationAsync(decimal amount, Guid partyId, CancellationToken token)
    {
        if (amount <= 0) return new("TREASURY.AMOUNT_INVALID", "مبلغ عملیات باید مثبت باشد.");
        if (partyId == Guid.Empty || !await parties.ExistsAsync(partyId, token)) return new("TREASURY.PARTY_REQUIRED", "طرف‌حساب معتبر اجباری است.");
        return null;
    }

    private async Task<TreasuryResult<TreasuryResourceDto>> SaveResourceAsync(Guid? id, string title, TreasuryResourceKind kind, decimal opening,
        string? bankName, string? card, string? account, string? iban, bool isDefault, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(title) || (!id.HasValue && opening < 0))
            return TreasuryResult<TreasuryResourceDto>.Failure(new("TREASURY.RESOURCE_INPUT_INVALID", "اطلاعات منبع معتبر نیست."));
        var state = await repository.ReadAsync(token);
        TreasuryResourceSnapshot? existing = null;
        if (id.HasValue && (!state.Resources.TryGetValue(id.Value, out existing) || existing.Kind != kind))
            return TreasuryResult<TreasuryResourceDto>.Failure(new("TREASURY.RESOURCE_NOT_FOUND", "منبع خزانه پیدا نشد."));
        var resourceId = id ?? Guid.NewGuid();
        var ledgerId = existing?.LedgerAccountId ?? Guid.NewGuid();
        var balance = existing?.BalanceRials ?? opening;
        try
        {
            if (kind == TreasuryResourceKind.CashBox)
                CashBox.Create(title, Money.FromRials(balance), new LedgerAccountId(ledgerId), isDefault);
            else
                BankAccount.Create(bankName!, title, card!, new LedgerAccountId(ledgerId), Money.FromRials(balance), account, iban);
        }
        catch (Exception exception) when (exception is Core.Treasury.Exceptions.TreasuryDomainException)
        {
            return TreasuryResult<TreasuryResourceDto>.Failure(new("TREASURY.RESOURCE_INPUT_INVALID", exception.Message));
        }
        var snapshot = new TreasuryResourceSnapshot(
            resourceId, kind, title.Trim(), bankName, card, account, iban, balance, ledgerId,
            existing?.IsActive ?? true, isDefault, null, existing?.HasOperationalHistory ?? false);
        var next = state with { Resources = state.Resources.SetItem(resourceId, snapshot) };
        if (!await repository.TryCommitAsync(state.Version, next, token)) return TreasuryResult<TreasuryResourceDto>.Failure(new("TREASURY.CONCURRENT_UPDATE", "وضعیت خزانه هم‌زمان تغییر کرده است."));
        return TreasuryResult<TreasuryResourceDto>.Success(ToDto(snapshot));
    }

    private async Task<TreasuryResult<TreasuryResourceDto>> SavePeripheralAsync(Guid? id, string title, TreasuryResourceKind kind, Guid bankId,
        bool isDefault, string code, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(code)) return TreasuryResult<TreasuryResourceDto>.Failure(new("TREASURY.RESOURCE_INPUT_INVALID", "اطلاعات منبع معتبر نیست."));
        var state = await repository.ReadAsync(token);
        if (!state.Resources.TryGetValue(bankId, out var bank) || bank.Kind != TreasuryResourceKind.BankAccount) return TreasuryResult<TreasuryResourceDto>.Failure(new("TREASURY.BANK_REQUIRED", "حساب بانکی معتبر اجباری است."));
        var resourceId = id ?? Guid.NewGuid();
        var snapshot = new TreasuryResourceSnapshot(resourceId, kind, title.Trim(), null, code.Trim(), null, null, 0m, Guid.NewGuid(), true, isDefault, bankId, false);
        var next = state with { Resources = state.Resources.SetItem(resourceId, snapshot) };
        if (!await repository.TryCommitAsync(state.Version, next, token)) return TreasuryResult<TreasuryResourceDto>.Failure(new("TREASURY.CONCURRENT_UPDATE", "وضعیت خزانه هم‌زمان تغییر کرده است."));
        return TreasuryResult<TreasuryResourceDto>.Success(ToDto(snapshot));
    }

    private static bool TryGetMonetaryResources(TreasuryState state, Guid sourceId, Guid targetId, out TreasuryResourceSnapshot? source, out TreasuryResourceSnapshot? target, out AppError? error)
    {
        state.Resources.TryGetValue(sourceId, out source); state.Resources.TryGetValue(targetId, out target);
        if (source is null || target is null || source.Kind is TreasuryResourceKind.PosTerminal or TreasuryResourceKind.PaymentGateway || target.Kind is TreasuryResourceKind.PosTerminal or TreasuryResourceKind.PaymentGateway)
        { error = new("TREASURY.RESOURCE_NOT_FOUND", "مبدأ و مقصد باید صندوق یا حساب بانکی باشند."); return false; }
        error = null; return true;
    }

    private static object ToCore(TreasuryResourceSnapshot item) => item.Kind == TreasuryResourceKind.CashBox
        ? RestoreCashBox(item) : RestoreBankAccount(item);

    private static CashBox RestoreCashBox(TreasuryResourceSnapshot item)
    {
        var cash = CashBox.Create(item.Title, Money.FromRials(item.BalanceRials), new LedgerAccountId(item.LedgerAccountId), item.IsDefault);
        if (!item.IsActive) cash.Deactivate();
        if (item.HasOperationalHistory) cash.MarkOperationalHistory();
        return cash;
    }

    private static BankAccount RestoreBankAccount(TreasuryResourceSnapshot item)
    {
        var bank = BankAccount.Create(item.BankName!, item.Title, item.CardNumber!, new LedgerAccountId(item.LedgerAccountId), Money.FromRials(item.BalanceRials), item.AccountNumber, item.Iban);
        if (!item.IsActive) bank.Deactivate();
        if (item.HasOperationalHistory) bank.MarkOperationalHistory();
        return bank;
    }

    private static decimal BalanceOf(object core) => core switch { CashBox cash => cash.Balance.Rials, BankAccount bank => bank.Balance.Rials, _ => 0m };
    private static TreasuryResourceSnapshot FromCore(TreasuryResourceSnapshot original, object core) => original with { BalanceRials = BalanceOf(core), HasOperationalHistory = true };
    private static TreasuryResourceDto ToDto(TreasuryResourceSnapshot item) => new(item.Id, item.Kind, item.Title, item.BankName, item.CardNumber, item.AccountNumber, item.Iban, item.BalanceRials, item.LedgerAccountId, item.IsActive, item.IsDefault, item.BankAccountId);
    private static TreasuryLedgerRowDto ToDto(TreasuryLedgerEntrySnapshot item) => new(item.Id, item.Kind, item.SourceResourceId, item.TargetResourceId, item.PartyId, item.AmountRials, item.OccurredOnUtc, item.BalanceAfterSourceRials, item.BalanceAfterTargetRials, item.JournalEntryId, item.IsReversal, item.OriginalEntryId, item.Description);
}
