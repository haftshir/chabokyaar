using System.Collections.ObjectModel;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.Commerce.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class PartialTransactionReturnViewModel : PageViewModelBase, INavigationAware
{
    private readonly IQueryHandler<GetInvoiceForReturnQuery, SalesResult<ReturnInvoiceDetailDto>>? _getInvoice;
    private readonly ICommandHandler<RecordPartialReturnCommand, SalesResult<InvoiceReturnResultDto>>? _recordReturn;
    private readonly INavigationService? _navigation;
    private readonly IToastService? _toast;
    private readonly IConfirmationService? _confirm;
    private readonly IModuleEventBus? _events;

    private Guid _sourceInvoiceId;

    [ObservableProperty] private string invoiceNumber = "";
    [ObservableProperty] private string partyName = "";
    [ObservableProperty] private string invoiceKindText = "";
    [ObservableProperty] private decimal totalPayableRials;
    [ObservableProperty] private ReturnSettlementMode selectedSettlementMode = ReturnSettlementMode.ImmediateRefund;
    [ObservableProperty] private string? validationBanner;

    public ObservableCollection<ReturnLineItemViewModel> Lines { get; } = [];
    public IReadOnlyList<ReturnSettlementOption> SettlementOptions { get; } =
    [
        new(ReturnSettlementMode.ImmediateRefund, "بازپرداخت / استرداد وجه نقد یا بانکی"),
        new(ReturnSettlementMode.AdjustPartyBalance, "ثبت در بستانکاری / تراز طرف‌حساب")
    ];

    public PartialTransactionReturnViewModel() => LoadDesignData();

    [ActivatorUtilitiesConstructor]
    public PartialTransactionReturnViewModel(
        IQueryHandler<GetInvoiceForReturnQuery, SalesResult<ReturnInvoiceDetailDto>> getInvoice,
        ICommandHandler<RecordPartialReturnCommand, SalesResult<InvoiceReturnResultDto>> recordReturn,
        INavigationService navigation,
        IToastService toast,
        IConfirmationService confirm,
        IModuleEventBus events)
    {
        _getInvoice = getInvoice;
        _recordReturn = recordReturn;
        _navigation = navigation;
        _toast = toast;
        _confirm = confirm;
        _events = events;
    }

    public new bool IsEmpty => Lines.Count == 0;
    public decimal EstimatedReturnRials => Lines.Where(x => x.IsSelected).Sum(x => x.EstimatedRefundRials);
    public string TotalPayableFormatted => $"{TotalPayableRials / 10m:N0} ت";
    public string EstimatedReturnFormatted => $"{EstimatedReturnRials / 10m:N0} ت";

    public async Task OnNavigatedToAsync(object? parameter)
    {
        if (parameter is PartialTransactionReturnIntent intent)
        {
            _sourceInvoiceId = intent.InvoiceId.Value;
            await LoadInvoiceAsync();
        }
    }

    [RelayCommand]
    private Task RetryAsync() => LoadInvoiceAsync();

    private Task LoadInvoiceAsync() => RunSafeAsync(async ct =>
    {
        if (_getInvoice is null || _sourceInvoiceId == Guid.Empty)
            return;

        var res = await _getInvoice.HandleAsync(new GetInvoiceForReturnQuery(_sourceInvoiceId), ct);
        if (!res.IsSuccess || res.Value is null)
            throw new InvalidOperationException(res.Error?.Message ?? "اطلاعات فاکتور برای مرجوعی یافت نشد.");

        var dto = res.Value;
        InvoiceNumber = dto.InvoiceNumber;
        PartyName = dto.PartyName;
        InvoiceKindText = dto.Kind == InvoiceKind.Sale ? "فروش" : "خرید";
        TotalPayableRials = dto.TotalPayableRials;

        Lines.Clear();
        foreach (var line in dto.Lines)
            Lines.Add(new ReturnLineItemViewModel(line, isFullReturn: false, () => OnPropertyChanged(nameof(EstimatedReturnFormatted))));

        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(EstimatedReturnFormatted));
    }, "خطا در بارگذاری مرجوعی جزئی", "دوباره تلاش کنید.", "اطلاعات فاکتور مبدأ خوانده نشد.");

    [RelayCommand]
    private void Back() => _navigation?.GoBack();

    [RelayCommand]
    private async Task SubmitReturnAsync()
    {
        if (_recordReturn is null)
            return;

        var selected = Lines.Where(l => l.IsSelected && l.ReturnedQuantity > 0).ToList();
        if (selected.Count == 0)
        {
            ValidationBanner = "حداقل یک قلم با مقدار مرجوعی معتبر انتخاب کنید.";
            return;
        }

        if (_confirm is not null)
        {
            var ok = await _confirm.ConfirmMediumRiskAsync(
                "تأیید مرجوعی جزئی",
                $"آیا مرجوعی جزئی به مبلغ تقریبی {EstimatedReturnFormatted} ثبت شود؟");
            if (!ok)
                return;
        }

        await RunSafeAsync(async ct =>
        {
            var inputLines = selected.Select(l => new ReturnLineInputDto(
                l.SourceLineId,
                l.ReturnedQuantity,
                l.Disposition,
                l.IsFragranceBlend)).ToList();

            var cashRefund = SelectedSettlementMode == ReturnSettlementMode.ImmediateRefund ? EstimatedReturnRials : 0m;
            var cmd = new RecordPartialReturnCommand(_sourceInvoiceId, inputLines, SelectedSettlementMode, cashRefund);

            var res = await _recordReturn.HandleAsync(cmd, ct);
            if (!res.IsSuccess || res.Value is null)
            {
                ValidationBanner = res.Error?.Message ?? "ثبت مرجوعی جزئی ناموفق بود.";
                return;
            }

            _toast?.ShowSuccess("مرجوعی جزئی با موفقیت ثبت شد.");
            _events?.Publish(new CommerceSalesChangedEvent(_sourceInvoiceId, InvoiceNumber));
            if (_navigation is not null)
                await _navigation.NavigateToAsync(CommerceRoutes.History);
        }, "خطا در ثبت مرجوعی جزئی", "مقادیر مرجوعی را بررسی کنید.", "تراکنش مرجوعی انجام نشد.");
    }

    private void LoadDesignData()
    {
        InvoiceNumber = "F-1405-0842";
        PartyName = "مریم احمدی";
        InvoiceKindText = "فروش";
        TotalPayableRials = 11_000_000m;
        Lines.Clear();
        Lines.Add(new ReturnLineItemViewModel(
            new ReturnSourceLineDto(Guid.NewGuid(), Guid.NewGuid(), "اونتوس دست‌ساز ۵۰میل", "عدد", 1m, 0m, 1m, 8_000_000m, 8_000_000m, true),
            false,
            () => { }) { IsSelected = true, ReturnedQuantity = 1m });
    }
}

public sealed partial class FullTransactionReturnViewModel : PageViewModelBase, INavigationAware
{
    private readonly IQueryHandler<GetInvoiceForReturnQuery, SalesResult<ReturnInvoiceDetailDto>>? _getInvoice;
    private readonly ICommandHandler<RecordFullReturnCommand, SalesResult<InvoiceReturnResultDto>>? _recordReturn;
    private readonly INavigationService? _navigation;
    private readonly IToastService? _toast;
    private readonly IConfirmationService? _confirm;
    private readonly IModuleEventBus? _events;

    private Guid _sourceInvoiceId;

    [ObservableProperty] private string invoiceNumber = "";
    [ObservableProperty] private string partyName = "";
    [ObservableProperty] private string invoiceKindText = "";
    [ObservableProperty] private decimal totalPayableRials;
    [ObservableProperty] private ReturnSettlementMode selectedSettlementMode = ReturnSettlementMode.ImmediateRefund;
    [ObservableProperty] private string? validationBanner;

    public ObservableCollection<ReturnLineItemViewModel> Lines { get; } = [];
    public IReadOnlyList<ReturnSettlementOption> SettlementOptions { get; } =
    [
        new(ReturnSettlementMode.ImmediateRefund, "بازپرداخت / استرداد وجه نقد یا بانکی"),
        new(ReturnSettlementMode.AdjustPartyBalance, "ثبت در بستانکاری / تراز طرف‌حساب")
    ];

    public FullTransactionReturnViewModel() => LoadDesignData();

    [ActivatorUtilitiesConstructor]
    public FullTransactionReturnViewModel(
        IQueryHandler<GetInvoiceForReturnQuery, SalesResult<ReturnInvoiceDetailDto>> getInvoice,
        ICommandHandler<RecordFullReturnCommand, SalesResult<InvoiceReturnResultDto>> recordReturn,
        INavigationService navigation,
        IToastService toast,
        IConfirmationService confirm,
        IModuleEventBus events)
    {
        _getInvoice = getInvoice;
        _recordReturn = recordReturn;
        _navigation = navigation;
        _toast = toast;
        _confirm = confirm;
        _events = events;
    }

    public new bool IsEmpty => Lines.Count == 0;
    public string TotalPayableFormatted => $"{TotalPayableRials / 10m:N0} ت";

    public async Task OnNavigatedToAsync(object? parameter)
    {
        if (parameter is FullTransactionReturnIntent intent)
        {
            _sourceInvoiceId = intent.InvoiceId.Value;
            await LoadInvoiceAsync();
        }
    }

    [RelayCommand]
    private Task RetryAsync() => LoadInvoiceAsync();

    private Task LoadInvoiceAsync() => RunSafeAsync(async ct =>
    {
        if (_getInvoice is null || _sourceInvoiceId == Guid.Empty)
            return;

        var res = await _getInvoice.HandleAsync(new GetInvoiceForReturnQuery(_sourceInvoiceId), ct);
        if (!res.IsSuccess || res.Value is null)
            throw new InvalidOperationException(res.Error?.Message ?? "اطلاعات فاکتور برای مرجوعی کامل یافت نشد.");

        var dto = res.Value;
        InvoiceNumber = dto.InvoiceNumber;
        PartyName = dto.PartyName;
        InvoiceKindText = dto.Kind == InvoiceKind.Sale ? "فروش" : "خرید";
        TotalPayableRials = dto.TotalPayableRials;

        Lines.Clear();
        foreach (var line in dto.Lines)
            Lines.Add(new ReturnLineItemViewModel(line, isFullReturn: true, () => { }));

        OnPropertyChanged(nameof(IsEmpty));
    }, "خطا در بارگذاری مرجوعی کامل", "دوباره تلاش کنید.", "اطلاعات فاکتور مبدأ خوانده نشد.");

    [RelayCommand]
    private void Back() => _navigation?.GoBack();

    [RelayCommand]
    private async Task SubmitReturnAsync()
    {
        if (_recordReturn is null)
            return;

        if (_confirm is not null)
        {
            var ok = await _confirm.ConfirmMediumRiskAsync(
                "تأیید مرجوعی کامل",
                $"آیا کل فاکتور {InvoiceNumber} به مبلغ {TotalPayableFormatted} مرجوع شود؟");
            if (!ok)
                return;
        }

        await RunSafeAsync(async ct =>
        {
            var inputLines = Lines.Select(l => new ReturnLineInputDto(
                l.SourceLineId,
                l.ReturnedQuantity,
                l.Disposition,
                l.IsFragranceBlend)).ToList();

            var cashRefund = SelectedSettlementMode == ReturnSettlementMode.ImmediateRefund ? TotalPayableRials : 0m;
            var cmd = new RecordFullReturnCommand(_sourceInvoiceId, inputLines, SelectedSettlementMode, cashRefund);

            var res = await _recordReturn.HandleAsync(cmd, ct);
            if (!res.IsSuccess || res.Value is null)
            {
                ValidationBanner = res.Error?.Message ?? "ثبت مرجوعی کامل ناموفق بود.";
                return;
            }

            _toast?.ShowSuccess("مرجوعی کامل با موفقیت ثبت شد.");
            _events?.Publish(new CommerceSalesChangedEvent(_sourceInvoiceId, InvoiceNumber));
            if (_navigation is not null)
                await _navigation.NavigateToAsync(CommerceRoutes.History);
        }, "خطا در ثبت مرجوعی کامل", "وضعیت اقلام را بررسی کنید.", "تراکنش مرجوعی کامل انجام نشد.");
    }

    private void LoadDesignData()
    {
        InvoiceNumber = "F-1405-0842";
        PartyName = "مریم احمدی";
        InvoiceKindText = "فروش";
        TotalPayableRials = 11_000_000m;
        Lines.Clear();
        Lines.Add(new ReturnLineItemViewModel(
            new ReturnSourceLineDto(Guid.NewGuid(), Guid.NewGuid(), "اونتوس دست‌ساز ۵۰میل", "عدد", 1m, 0m, 1m, 8_000_000m, 8_000_000m, true),
            true,
            () => { }));
    }
}

public sealed record ReturnSettlementOption(ReturnSettlementMode Mode, string Title);
public sealed record ReturnDispositionOption(ReturnLineDisposition Disposition, string Title);

public sealed partial class ReturnLineItemViewModel : ObservableObject
{
    private readonly Action _changed;

    public ReturnLineItemViewModel(ReturnSourceLineDto dto, bool isFullReturn, Action changed)
    {
        SourceLineId = dto.SourceLineId;
        ItemTitle = dto.ItemTitle;
        UnitTitle = dto.UnitTitle;
        RemainingReturnableQuantity = dto.RemainingReturnableQuantity;
        UnitPriceRials = dto.UnitPriceRials;
        IsFragranceBlend = dto.IsFragranceBlend;
        _changed = changed;
        isSelected = isFullReturn;
        returnedQuantity = isFullReturn ? dto.RemainingReturnableQuantity : 0m;
        DispositionOptions = dto.IsFragranceBlend
            ? [
                new(ReturnLineDisposition.ConvertToShowcaseReadyProduct, "تبدیل به آمادهٔ ویترین (بدون AI)"),
                new(ReturnLineDisposition.RecordAsWaste, "ثبت به‌عنوان ضایعات")
              ]
            : [
                new(ReturnLineDisposition.RestockToInventory, "سالم (بازگشت به انبار)"),
                new(ReturnLineDisposition.RecordAsWaste, "ثبت به‌عنوان ضایعات")
              ];
        selectedDispositionOption = DispositionOptions[0];
        disposition = selectedDispositionOption.Disposition;
    }

    public Guid SourceLineId { get; }
    public string ItemTitle { get; }
    public string UnitTitle { get; }
    public decimal RemainingReturnableQuantity { get; }
    public decimal UnitPriceRials { get; }
    public bool IsFragranceBlend { get; }
    public IReadOnlyList<ReturnDispositionOption> DispositionOptions { get; }

    [ObservableProperty] private bool isSelected;
    [ObservableProperty] private decimal returnedQuantity;
    [ObservableProperty] private ReturnLineDisposition disposition;
    [ObservableProperty] private ReturnDispositionOption selectedDispositionOption;

    public string RemainingText => $"{PersianDigits.FormatQuantity(RemainingReturnableQuantity)} {UnitTitle}";
    public string EstimatedRefundFormatted => SalesFormatting.FormatTomansWithUnit(EstimatedRefundRials);
    public decimal EstimatedRefundRials => ReturnedQuantity * UnitPriceRials;

    partial void OnSelectedDispositionOptionChanged(ReturnDispositionOption value)
    {
        if (value is not null)
            Disposition = value.Disposition;
    }

    partial void OnIsSelectedChanged(bool value) => _changed();
    partial void OnReturnedQuantityChanged(decimal value)
    {
        OnPropertyChanged(nameof(EstimatedRefundFormatted));
        _changed();
    }
}
