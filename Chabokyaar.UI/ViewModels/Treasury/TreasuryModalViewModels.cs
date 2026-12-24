using System.Globalization;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Treasury.Commands;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Treasury;

public enum TreasuryEditorKind { CashBox, BankAccount, PosTerminal, PaymentGateway }

public partial class TreasuryResourceEditorViewModel : ObservableObject, IDirtyState
{
    private readonly ICommandHandler<SaveCashBoxCommand, TreasuryResult<TreasuryResourceDto>> _cashBox;
    private readonly ICommandHandler<SaveBankAccountCommand, TreasuryResult<TreasuryResourceDto>> _bank;
    private readonly ICommandHandler<SavePosTerminalCommand, TreasuryResult<TreasuryResourceDto>> _pos;
    private readonly ICommandHandler<SavePaymentGatewayCommand, TreasuryResult<TreasuryResourceDto>> _gateway;
    private readonly IToastService _toast;
    private readonly IModuleEventBus _events;
    public TreasuryEditorKind Kind { get; }
    public IReadOnlyList<TreasuryResourceRow> Banks { get; }
    [ObservableProperty] private string title = "";
    [ObservableProperty] private string bankName = "";
    [ObservableProperty] private string cardNumber = "";
    [ObservableProperty] private string accountNumber = "";
    [ObservableProperty] private string iban = "";
    [ObservableProperty] private string terminalNumber = "";
    [ObservableProperty] private string gatewayCode = "";
    [ObservableProperty] private string openingBalance = "";
    [ObservableProperty] private TreasuryResourceRow? selectedBank;
    [ObservableProperty] private string validationMessage = "";
    public bool HasUnsavedChanges => true;
    public string UnsavedChangesDescription => "اطلاعات منبع خزانه تغییر کرده است.";
    public event Action? CloseRequested;
    public TreasuryResourceEditorViewModel(TreasuryEditorKind kind, IReadOnlyList<TreasuryResourceRow> banks,
        ICommandHandler<SaveCashBoxCommand, TreasuryResult<TreasuryResourceDto>> cashBox,
        ICommandHandler<SaveBankAccountCommand, TreasuryResult<TreasuryResourceDto>> bank,
        ICommandHandler<SavePosTerminalCommand, TreasuryResult<TreasuryResourceDto>> pos,
        ICommandHandler<SavePaymentGatewayCommand, TreasuryResult<TreasuryResourceDto>> gateway,
        IToastService toast, IModuleEventBus events)
    { Kind = kind; Banks = banks.Where(x => x.Source.Kind == TreasuryResourceKind.BankAccount).ToArray(); _cashBox = cashBox; _bank = bank; _pos = pos; _gateway = gateway; _toast = toast; _events = events; }
    [RelayCommand] private async Task SaveAsync()
    {
        ValidationMessage = Validate(); if (ValidationMessage.Length > 0) return;
        var amount = ParseAmount(OpeningBalance);
        TreasuryResult<TreasuryResourceDto> result = Kind switch
        {
            TreasuryEditorKind.CashBox => await _cashBox.HandleAsync(new(new(Title, amount))),
            TreasuryEditorKind.BankAccount => await _bank.HandleAsync(new(new(BankName, Title, CardNumber, Empty(AccountNumber), Empty(Iban), amount))),
            TreasuryEditorKind.PosTerminal => await _pos.HandleAsync(new(new(Title, TerminalNumber, SelectedBank!.Source.Id))),
            _ => await _gateway.HandleAsync(new(new(Title, GatewayCode, SelectedBank!.Source.Id)))
        };
        if (!result.Succeeded) { ValidationMessage = result.Errors.FirstOrDefault()?.Message ?? "ذخیره انجام نشد."; return; }
        _toast.ShowSuccess("منبع خزانه با موفقیت ذخیره شد."); _events.Publish(new TreasuryChangedEvent()); CloseRequested?.Invoke();
    }
    private string Validate() => Kind switch
    {
        TreasuryEditorKind.CashBox when string.IsNullOrWhiteSpace(Title) => "عنوان صندوق الزامی است.",
        TreasuryEditorKind.BankAccount when string.IsNullOrWhiteSpace(BankName) || string.IsNullOrWhiteSpace(Title) || string.IsNullOrWhiteSpace(CardNumber) => "نام بانک، عنوان و شماره کارت الزامی است.",
        TreasuryEditorKind.PosTerminal when string.IsNullOrWhiteSpace(Title) || string.IsNullOrWhiteSpace(TerminalNumber) || SelectedBank is null => "عنوان، شماره پایانه و حساب بانکی الزامی است.",
        TreasuryEditorKind.PaymentGateway when string.IsNullOrWhiteSpace(Title) || string.IsNullOrWhiteSpace(GatewayCode) || SelectedBank is null => "عنوان، کد درگاه و حساب بانکی الزامی است.",
        _ => ""
    };
    private static decimal ParseAmount(string text) => decimal.TryParse(PersianDigits.ToEn(text), NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : 0m;
    private static string? Empty(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed record TreasuryChangedEvent;

public enum TreasuryOperationKind { Transfer, Receipt, Payment }

public partial class TreasuryOperationModalViewModel : ObservableObject, IDirtyState
{
    private readonly ICommandHandler<CreateTreasuryTransferCommand, TreasuryResult<TreasuryLedgerRowDto>>? _transfer;
    private readonly ICommandHandler<CreateTreasuryReceiptCommand, TreasuryResult<TreasuryLedgerRowDto>>? _receipt;
    private readonly ICommandHandler<CreateTreasuryPaymentCommand, TreasuryResult<TreasuryLedgerRowDto>>? _payment;
    private readonly IToastService _toast; private readonly IModuleEventBus _events;
    public TreasuryOperationKind Kind { get; }
    public IReadOnlyList<TreasuryResourceRow> Resources { get; }
    public IReadOnlyList<TreasuryPartyDto> Parties { get; }
    [ObservableProperty] private TreasuryResourceRow? selectedResource;
    [ObservableProperty] private TreasuryResourceRow? selectedTarget;
    [ObservableProperty] private TreasuryPartyDto? selectedParty;
    [ObservableProperty] private string amount = "";
    [ObservableProperty] private string description = "";
    [ObservableProperty] private string validationMessage = "";
    public bool HasUnsavedChanges => true; public string UnsavedChangesDescription => "عملیات خزانه هنوز ثبت نشده است.";
    public event Action? CloseRequested;
    public TreasuryOperationModalViewModel(TreasuryOperationKind kind, IReadOnlyList<TreasuryResourceRow> resources, IReadOnlyList<TreasuryPartyDto> parties,
        ICommandHandler<CreateTreasuryTransferCommand, TreasuryResult<TreasuryLedgerRowDto>>? transfer,
        ICommandHandler<CreateTreasuryReceiptCommand, TreasuryResult<TreasuryLedgerRowDto>>? receipt,
        ICommandHandler<CreateTreasuryPaymentCommand, TreasuryResult<TreasuryLedgerRowDto>>? payment,
        IToastService toast, IModuleEventBus events)
    { Kind = kind; Resources = resources.Where(x => x.Source.IsActive).ToArray(); Parties = parties; _transfer = transfer; _receipt = receipt; _payment = payment; _toast = toast; _events = events; }
    [RelayCommand] private async Task SaveAsync()
    {
        ValidationMessage = Validate(); if (ValidationMessage.Length > 0) return;
        var value = decimal.TryParse(PersianDigits.ToEn(Amount), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0m;
        var result = Kind switch
        {
            TreasuryOperationKind.Transfer when _transfer is not null => await _transfer.HandleAsync(new(new(SelectedResource!.Source.Id, SelectedTarget!.Source.Id, value, SelectedParty!.Id, Description))),
            TreasuryOperationKind.Receipt when _receipt is not null => await _receipt.HandleAsync(new(new(SelectedResource!.Source.Id, SelectedParty!.Id, value, null, Description))),
            TreasuryOperationKind.Payment when _payment is not null => await _payment.HandleAsync(new(new(SelectedResource!.Source.Id, SelectedParty!.Id, value, null, Description))),
            _ => TreasuryResult<TreasuryLedgerRowDto>.Failure(new("TREASURY.HANDLER_MISSING", "عملیات خزانه در دسترس نیست.") )
        };
        if (!result.Succeeded) { ValidationMessage = result.Errors.FirstOrDefault()?.Message ?? "ثبت عملیات ناموفق بود."; return; }
        _toast.ShowSuccess("عملیات خزانه با موفقیت ثبت شد."); _events.Publish(new TreasuryChangedEvent()); CloseRequested?.Invoke();
    }
    private string Validate() { if (SelectedResource is null || SelectedParty is null || !decimal.TryParse(PersianDigits.ToEn(Amount), NumberStyles.Number, CultureInfo.InvariantCulture, out var value) || value <= 0) return "منبع، طرف‌حساب و مبلغ مثبت الزامی است."; if (Kind == TreasuryOperationKind.Transfer && (SelectedTarget is null || SelectedTarget.Source.Id == SelectedResource.Source.Id)) return "مبدأ و مقصد باید متفاوت باشند."; return ""; }
}

public partial class ReverseTreasuryModalViewModel : ObservableObject
{
    private readonly ICommandHandler<ReverseTreasuryDocumentCommand, TreasuryResult<TreasuryLedgerRowDto>> _handler; private readonly IToastService _toast; private readonly IModuleEventBus _events;
    public TreasuryEntryRow Entry { get; }
    [ObservableProperty] private string reason = "";
    [ObservableProperty] private string validationMessage = "";
    public event Action? CloseRequested;
    public ReverseTreasuryModalViewModel(TreasuryEntryRow entry, ICommandHandler<ReverseTreasuryDocumentCommand, TreasuryResult<TreasuryLedgerRowDto>> handler, IToastService toast, IModuleEventBus events) { Entry = entry; _handler = handler; _toast = toast; _events = events; }
    [RelayCommand] private async Task SaveAsync() { if (string.IsNullOrWhiteSpace(Reason)) { ValidationMessage = "دلیل معکوس‌سازی الزامی است."; return; } var result = await _handler.HandleAsync(new(Entry.Source.Id, Reason.Trim())); if (!result.Succeeded) { ValidationMessage = result.Errors.FirstOrDefault()?.Message ?? "معکوس‌سازی ناموفق بود."; return; } _toast.ShowSuccess("سند معکوس ثبت شد."); _events.Publish(new TreasuryChangedEvent()); CloseRequested?.Invoke(); }
}
