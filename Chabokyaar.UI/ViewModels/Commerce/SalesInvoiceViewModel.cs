using System.Collections.ObjectModel;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using Chabokyaar.UI.Views.Components;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class SalesInvoiceViewModel : PageViewModelBase, INavigationAware, IDirtyState
{
    private readonly IQueryHandler<GetSalesBootstrapQuery, SalesResult<SalesBootstrapDto>>? _bootstrap;
    private readonly ICommandHandler<SaveSalesDraftCommand, SalesResult<SalesDraftDto>>? _saveDraft;
    private readonly ICommandHandler<FinalizeSalesInvoiceCommand, SalesResult<FinalizedSaleDto>>? _finalize;
    private readonly IInteractionService? _interactions;
    private readonly IToastService? _toast;
    private readonly INavigationService? _navigation;
    private readonly IModuleEventBus? _events;
    private readonly Func<SalesCatalogGroup, Action<SalesInvoiceLineInputDto>, SalesCatalogPickerViewModel>? _catalogPickerFactory;
    private readonly Func<Action<SalesInvoiceLineInputDto>, CustomBlendBuilderViewModel>? _customBlendFactory;
    private readonly Func<SalesCatalogGroup, Action<SalesInvoiceLineInputDto>, StandardItemPickerViewModel>? _standardPickerFactory;
    private readonly Func<Action<SalesCustomerCardDto>, SalesCustomerPickerViewModel>? _customerPickerFactory;

    private bool _bootstrapped;
    private bool _isDirty;
    private Guid? _draftId;
    private Guid _operationId = Guid.NewGuid();
    private bool _suppressPaymentRecalc;

    [ObservableProperty] private string invoiceNumber = "";
    [ObservableProperty] private DateTime? invoiceDate = DateTime.Today;
    [ObservableProperty] private string warehouseTitle = "انبار فروش";
    [ObservableProperty] private bool isSettlementStep;
    [ObservableProperty] private SalesCustomerCardDto? selectedCustomer;
    [ObservableProperty] private IReadOnlyList<TaxRateOptionDto> taxRates = [];
    [ObservableProperty] private TaxRateOptionDto? selectedTaxRate;
    [ObservableProperty] private bool isDiscountPercent;
    [ObservableProperty] private decimal? discountInput;
    [ObservableProperty] private string? walkInCreditError;
    [ObservableProperty] private string? validationBanner;

    public ObservableCollection<SalesCartLineItem> Lines { get; } = [];
    public ObservableCollection<SalesPaymentLineItem> PaymentChannels { get; } = [];
    public IReadOnlyList<SalesDiscountModeOption> DiscountModes { get; } =
    [
        new(false, "مبلغ (تومان)"),
        new(true, "درصد (٪)")
    ];

    public SalesInvoiceViewModel() => LoadDesignData();

    [ActivatorUtilitiesConstructor]
    public SalesInvoiceViewModel(
        IQueryHandler<GetSalesBootstrapQuery, SalesResult<SalesBootstrapDto>> bootstrap,
        ICommandHandler<SaveSalesDraftCommand, SalesResult<SalesDraftDto>> saveDraft,
        ICommandHandler<FinalizeSalesInvoiceCommand, SalesResult<FinalizedSaleDto>> finalize,
        IInteractionService interactions,
        IToastService toast,
        INavigationService navigation,
        IModuleEventBus events,
        Func<SalesCatalogGroup, Action<SalesInvoiceLineInputDto>, SalesCatalogPickerViewModel> catalogPickerFactory,
        Func<Action<SalesInvoiceLineInputDto>, CustomBlendBuilderViewModel> customBlendFactory,
        Func<SalesCatalogGroup, Action<SalesInvoiceLineInputDto>, StandardItemPickerViewModel> standardPickerFactory,
        Func<Action<SalesCustomerCardDto>, SalesCustomerPickerViewModel> customerPickerFactory)
    {
        _bootstrap = bootstrap;
        _saveDraft = saveDraft;
        _finalize = finalize;
        _interactions = interactions;
        _toast = toast;
        _navigation = navigation;
        _events = events;
        _catalogPickerFactory = catalogPickerFactory;
        _customBlendFactory = customBlendFactory;
        _standardPickerFactory = standardPickerFactory;
        _customerPickerFactory = customerPickerFactory;
    }

    public bool IsCartStep => !IsSettlementStep;
    public bool HasLines => Lines.Count > 0;
    public bool IsCartEmpty => Lines.Count == 0;
    public string StepSubtitle => IsSettlementStep ? "مرحلهٔ ۲ از ۲ — تسویه و ثبت نهایی فاکتور" : "مرحلهٔ ۱ از ۲ — انتخاب اقلام و تنظیم سبد فاکتور";
    public string DocumentStatusText => _draftId.HasValue ? "پیش‌نویس ذخیره‌شده" : "پیش‌نویس";
    public BadgeTone DocumentStatusTone => _draftId.HasValue ? BadgeTone.Info : BadgeTone.Neutral;
    public string PrimaryActionText => IsSettlementStep ? "ثبت نهایی و صدور فاکتور" : "ادامه به صفحه پرداخت ←";
    public IRelayCommand ActivePrimaryCommand => IsSettlementStep ? FinalizeSaleCommand : GoToSettlementCommand;

    public string CustomerDisplayName => SelectedCustomer?.FullName ?? "مشتری رهگذر";
    public string CustomerBalanceText => SelectedCustomer is null
        ? "۰ تومان"
        : SalesFormatting.FormatTomansWithUnit(SelectedCustomer.AccountBalanceRials);
    public bool IsWalkInCustomer => SelectedCustomer?.IsWalkIn ?? true;

    public decimal SubtotalRials => Lines.Sum(x => x.LineTotalRials);
    public decimal TaxPercentage => SelectedTaxRate?.Percentage ?? 0m;
    public decimal TaxAmountRials => Math.Round(SubtotalRials * TaxPercentage / 100m, 0, MidpointRounding.AwayFromZero);
    public decimal GrossAfterTaxRials => SubtotalRials + TaxAmountRials;

    public decimal DiscountAmountRials
    {
        get
        {
            if (DiscountInput is not > 0m || GrossAfterTaxRials <= 0m)
                return 0m;
            var raw = IsDiscountPercent
                ? Math.Round(GrossAfterTaxRials * Math.Min(100m, DiscountInput.Value) / 100m, 0, MidpointRounding.AwayFromZero)
                : SalesFormatting.TomansToRials(DiscountInput.Value);
            return Math.Min(GrossAfterTaxRials, Math.Max(0m, raw));
        }
    }

    public decimal TotalPayableRials => Math.Max(0m, GrossAfterTaxRials - DiscountAmountRials);
    public decimal TotalPaidRials => PaymentChannels.Sum(x => x.AmountRials);
    public decimal CreditRials => Math.Max(0m, TotalPayableRials - TotalPaidRials);
    public bool HasCreditBalance => CreditRials > 0m;

    public string SubtotalTomansText => SalesFormatting.FormatTomans(SubtotalRials);
    public string TaxAmountTomansText => SalesFormatting.FormatTomans(TaxAmountRials);
    public string DiscountAmountTomansText => SalesFormatting.FormatTomans(DiscountAmountRials);
    public string TotalPayableTomansText => SalesFormatting.FormatTomans(TotalPayableRials);
    public string TotalPaidTomansText => SalesFormatting.FormatTomans(TotalPaidRials);
    public string CreditTomansText => SalesFormatting.FormatTomans(CreditRials);

    public IReadOnlyList<SummaryMetricItem> FooterMetrics => IsSettlementStep
        ? [
            new("اقلام", Lines.Count, "ردیف", ValueFormat: "N0"),
            new("جمع اقلام", SalesFormatting.RialsToTomans(SubtotalRials), "تومان"),
            new("مالیات", SalesFormatting.RialsToTomans(TaxAmountRials), "تومان"),
            new("تخفیف", SalesFormatting.RialsToTomans(DiscountAmountRials), "تومان"),
            new("قابل پرداخت", SalesFormatting.RialsToTomans(TotalPayableRials), "تومان"),
            new("نسیه", SalesFormatting.RialsToTomans(CreditRials), "تومان")
        ]
        : [
            new("تعداد اقلام", Lines.Count, "قلم", ValueFormat: "N0"),
            new("جمع کل فاکتور", SalesFormatting.RialsToTomans(SubtotalRials), "تومان"),
            new("قابل پرداخت", SalesFormatting.RialsToTomans(TotalPayableRials), "تومان")
        ];

    public bool HasUnsavedChanges => _isDirty;
    public string UnsavedChangesDescription => "اقلام فاکتور فروش هنوز ثبت نهایی یا ذخیره نشده‌اند.";

    public Task OnNavigatedToAsync()
        => _bootstrapped || _bootstrap is null ? Task.CompletedTask : LoadBootstrapAsync();

    public Task OnNavigatedFromAsync() => Task.CompletedTask;

    private Task LoadBootstrapAsync()
        => RunSafeAsync(async cancellationToken =>
        {
            var result = await _bootstrap!.HandleAsync(new GetSalesBootstrapQuery(), cancellationToken);
            if (!result.IsSuccess || result.Value is null)
            {
                ValidationBanner = result.Error?.Message ?? "اطلاعات پایهٔ فروش بارگذاری نشد.";
                return;
            }

            ApplyBootstrap(result.Value);
            _bootstrapped = true;
            _isDirty = false;
        }, "اطلاعات پایهٔ فروش بارگذاری نشد.", "دوباره تلاش کنید.");

    private void ApplyBootstrap(SalesBootstrapDto data)
    {
        InvoiceNumber = data.NextInvoiceNumber;
        InvoiceDate = data.Today.ToDateTime(TimeOnly.MinValue);
        WarehouseTitle = data.DefaultSaleWarehouseName;
        SelectedCustomer = data.WalkInCustomer;
        TaxRates = data.TaxRates;
        SelectedTaxRate = data.TaxRates.FirstOrDefault(x => x.IsDefault) ?? data.TaxRates.FirstOrDefault();

        PaymentChannels.Clear();
        foreach (var ch in data.PaymentChannels)
        {
            var item = new SalesPaymentLineItem(ch);
            item.PropertyChanged += (_, _) =>
            {
                if (!_suppressPaymentRecalc)
                    NotifyTotalsChanged();
            };
            PaymentChannels.Add(item);
        }

        NotifyTotalsChanged();
    }

    partial void OnIsSettlementStepChanged(bool value)
    {
        OnPropertyChanged(nameof(IsCartStep));
        OnPropertyChanged(nameof(StepSubtitle));
        OnPropertyChanged(nameof(PrimaryActionText));
        OnPropertyChanged(nameof(ActivePrimaryCommand));
        OnPropertyChanged(nameof(FooterMetrics));
    }

    partial void OnSelectedCustomerChanged(SalesCustomerCardDto? value)
    {
        OnPropertyChanged(nameof(CustomerDisplayName));
        OnPropertyChanged(nameof(CustomerBalanceText));
        OnPropertyChanged(nameof(IsWalkInCustomer));
        UpdateWalkInWarning();
    }

    partial void OnSelectedTaxRateChanged(TaxRateOptionDto? value) => NotifyTotalsChanged();
    partial void OnIsDiscountPercentChanged(bool value) => NotifyTotalsChanged();
    partial void OnDiscountInputChanged(decimal? value) => NotifyTotalsChanged();

    private void NotifyTotalsChanged()
    {
        OnPropertyChanged(nameof(HasLines));
        OnPropertyChanged(nameof(IsCartEmpty));
        OnPropertyChanged(nameof(SubtotalRials));
        OnPropertyChanged(nameof(TaxPercentage));
        OnPropertyChanged(nameof(TaxAmountRials));
        OnPropertyChanged(nameof(DiscountAmountRials));
        OnPropertyChanged(nameof(TotalPayableRials));
        OnPropertyChanged(nameof(TotalPaidRials));
        OnPropertyChanged(nameof(CreditRials));
        OnPropertyChanged(nameof(HasCreditBalance));
        OnPropertyChanged(nameof(SubtotalTomansText));
        OnPropertyChanged(nameof(TaxAmountTomansText));
        OnPropertyChanged(nameof(DiscountAmountTomansText));
        OnPropertyChanged(nameof(TotalPayableTomansText));
        OnPropertyChanged(nameof(TotalPaidTomansText));
        OnPropertyChanged(nameof(CreditTomansText));
        OnPropertyChanged(nameof(FooterMetrics));
        UpdateWalkInWarning();
        GoToSettlementCommand.NotifyCanExecuteChanged();
        FinalizeSaleCommand.NotifyCanExecuteChanged();
        ClearCartCommand.NotifyCanExecuteChanged();
    }

    private void UpdateWalkInWarning()
    {
        WalkInCreditError = IsSettlementStep && CreditRials > 0m && IsWalkInCustomer
            ? "فروش نسیه به مشتری «رهگذر» مجاز نیست؛ لطفاً شخص را انتخاب یا تعریف کنید."
            : null;
    }

    private void AddCartLine(SalesInvoiceLineInputDto line)
    {
        var existing = Lines.FirstOrDefault(x =>
            x.Dto.Kind == line.Kind &&
            x.Dto.CatalogItemId == line.CatalogItemId &&
            x.Dto.BottleCatalogItemId == line.BottleCatalogItemId &&
            x.Dto.UnitPriceRials == line.UnitPriceRials &&
            x.Dto.Title == line.Title &&
            x.CanAdjustQuantity);

        if (existing is not null)
        {
            existing.UpdateQuantity(existing.Quantity + line.Quantity);
        }
        else
        {
            Lines.Add(new SalesCartLineItem(Lines.Count + 1, line));
        }

        _isDirty = true;
        ValidationBanner = null;
        NotifyTotalsChanged();
    }

    [RelayCommand]
    private Task OpenEssencePickerAsync() => OpenCatalogPickerAsync(SalesCatalogGroup.Essence, "افزودن عطر گرمی");

    [RelayCommand]
    private Task OpenColognePickerAsync() => OpenCatalogPickerAsync(SalesCatalogGroup.Cologne, "افزودن ادکلن و پرفیوم");

    private async Task OpenCatalogPickerAsync(SalesCatalogGroup group, string title)
    {
        if (_interactions is null || _catalogPickerFactory is null)
            return;

        var result = await _interactions.ShowModalAsync<SalesCatalogPickerViewModel, SalesInvoiceLineInputDto>(
            title,
            done => _catalogPickerFactory(group, done),
            InteractionContentLayout.FormShell);

        if (result.IsAccepted && result.Value is not null)
            AddCartLine(result.Value);
    }

    [RelayCommand]
    private async Task OpenCustomBlendAsync()
    {
        if (_interactions is null || _customBlendFactory is null)
            return;

        var result = await _interactions.ShowModalAsync<CustomBlendBuilderViewModel, SalesInvoiceLineInputDto>(
            "ساخت عطر دست‌ساز و هوش مصنوعی",
            done => _customBlendFactory(done),
            InteractionContentLayout.FormShell);

        if (result.IsAccepted && result.Value is not null)
            AddCartLine(result.Value);
    }

    [RelayCommand]
    private Task OpenStandardItemPickerAsync() => OpenStandardPickerAsync(SalesCatalogGroup.StandardItem, "افزودن دئودورانت، مام و اسپری");

    [RelayCommand]
    private Task OpenBottleSupplyPickerAsync() => OpenStandardPickerAsync(SalesCatalogGroup.Bottle, "افزودن شیشه و ملزومات");

    private async Task OpenStandardPickerAsync(SalesCatalogGroup group, string title)
    {
        if (_interactions is null || _standardPickerFactory is null)
            return;

        var result = await _interactions.ShowModalAsync<StandardItemPickerViewModel, SalesInvoiceLineInputDto>(
            title,
            done => _standardPickerFactory(group, done),
            InteractionContentLayout.FormShell);

        if (result.IsAccepted && result.Value is not null)
            AddCartLine(result.Value);
    }

    [RelayCommand]
    private async Task OpenCustomerPickerAsync()
    {
        if (_interactions is null || _customerPickerFactory is null)
            return;

        var result = await _interactions.ShowModalAsync<SalesCustomerPickerViewModel, SalesCustomerCardDto>(
            "انتخاب یا تعریف سریع مشتری",
            done => _customerPickerFactory(done),
            InteractionContentLayout.FormShell);

        if (result.IsAccepted && result.Value is not null)
        {
            SelectedCustomer = result.Value;
            _isDirty = true;
        }
    }

    [RelayCommand]
    private void IncreaseLineQuantity(SalesCartLineItem? line)
    {
        if (line is null || !line.CanAdjustQuantity)
            return;
        line.UpdateQuantity(line.Quantity + 1m);
        _isDirty = true;
        NotifyTotalsChanged();
    }

    [RelayCommand]
    private void DecreaseLineQuantity(SalesCartLineItem? line)
    {
        if (line is null || !line.CanAdjustQuantity)
            return;
        if (line.Quantity <= 1m)
        {
            RemoveLine(line);
            return;
        }
        line.UpdateQuantity(line.Quantity - 1m);
        _isDirty = true;
        NotifyTotalsChanged();
    }

    [RelayCommand]
    private void RemoveLine(SalesCartLineItem? line)
    {
        if (line is null || !Lines.Remove(line))
            return;
        for (var i = 0; i < Lines.Count; i++)
            Lines[i].UpdateRowNumber(i + 1);
        _isDirty = true;
        NotifyTotalsChanged();
    }

    private bool CanGoToSettlement() => Lines.Count > 0 && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanGoToSettlement))]
    private void GoToSettlement()
    {
        if (Lines.Count == 0)
        {
            ValidationBanner = "حداقل یک قلم به سبد فروش اضافه کنید.";
            return;
        }

        ValidationBanner = null;
        IsSettlementStep = true;

        if (TotalPaidRials == 0m)
        {
            var defaultPos = PaymentChannels.FirstOrDefault(x => x.Kind == SalesPaymentMethodKind.Pos && x.IsEnabled)
                             ?? PaymentChannels.FirstOrDefault(x => x.IsEnabled);
            if (defaultPos is not null)
                PayFullWithChannel(defaultPos);
        }

        NotifyTotalsChanged();
    }

    [RelayCommand]
    private void BackToCart()
    {
        ValidationBanner = null;
        IsSettlementStep = false;
        NotifyTotalsChanged();
    }

    [RelayCommand]
    private void PayFullWithChannel(SalesPaymentLineItem? channel)
    {
        if (channel is null || !channel.IsEnabled)
            return;

        _suppressPaymentRecalc = true;
        try
        {
            foreach (var item in PaymentChannels)
            {
                if (ReferenceEquals(item, channel))
                {
                    item.IsSelected = true;
                    item.AmountTomans = SalesFormatting.RialsToTomans(TotalPayableRials);
                }
                else
                {
                    item.IsSelected = false;
                    item.AmountTomans = 0m;
                }
            }
        }
        finally
        {
            _suppressPaymentRecalc = false;
        }

        NotifyTotalsChanged();
    }

    [RelayCommand]
    private Task SaveDraftAsync()
    {
        if (_saveDraft is null || SelectedCustomer is null || Lines.Count == 0)
        {
            ValidationBanner = "برای ذخیرهٔ پیش‌نویس حداقل یک قلم و مشتری لازم است.";
            return Task.CompletedTask;
        }

        var date = DateOnly.FromDateTime(InvoiceDate ?? DateTime.Today);
        var discountFixed = !IsDiscountPercent && DiscountInput is > 0m ? SalesFormatting.TomansToRials(DiscountInput.Value) : (decimal?)null;
        var discountPct = IsDiscountPercent && DiscountInput is > 0m ? DiscountInput.Value : (decimal?)null;

        return RunSafeAsync(async cancellationToken =>
        {
            var result = await _saveDraft.HandleAsync(new SaveSalesDraftCommand(
                _draftId,
                InvoiceNumber,
                date,
                SelectedCustomer.PartyId,
                Lines.Select(x => x.Dto).ToList(),
                SelectedTaxRate?.Id,
                discountFixed,
                discountPct), cancellationToken);

            if (!result.IsSuccess || result.Value is null)
            {
                ValidationBanner = result.Error?.Message ?? "ذخیرهٔ پیش‌نویس انجام نشد.";
                return;
            }

            _draftId = result.Value.DraftId;
            _isDirty = false;
            OnPropertyChanged(nameof(DocumentStatusText));
            OnPropertyChanged(nameof(DocumentStatusTone));
            _toast?.ShowSuccess("پیش‌نویس فاکتور فروش ذخیره شد.");
        }, "ذخیرهٔ پیش‌نویس انجام نشد.", "ورودی‌ها را بررسی و دوباره تلاش کنید.");
    }

    private bool CanFinalizeSale() => Lines.Count > 0 && SelectedTaxRate is not null && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanFinalizeSale))]
    private async Task FinalizeSaleAsync()
    {
        if (_finalize is null || _interactions is null || SelectedCustomer is null || SelectedTaxRate is null)
            return;

        if (CreditRials > 0m && SelectedCustomer.IsWalkIn)
        {
            UpdateWalkInWarning();
            _toast?.Show("فروش نسیه به مشتری رهگذر مجاز نیست.", "warning");
            return;
        }

        var summary = $"مشتری: {CustomerDisplayName} | قابل پرداخت: {TotalPayableTomansText} تومان | پرداختی: {TotalPaidTomansText} تومان | نسیه: {CreditTomansText} تومان";
        if (!await _interactions.ConfirmMediumRiskAsync("ثبت نهایی فاکتور فروش", summary))
            return;

        var date = DateOnly.FromDateTime(InvoiceDate ?? DateTime.Today);
        var discountFixed = !IsDiscountPercent && DiscountInput is > 0m ? SalesFormatting.TomansToRials(DiscountInput.Value) : (decimal?)null;
        var discountPct = IsDiscountPercent && DiscountInput is > 0m ? DiscountInput.Value : (decimal?)null;
        var payments = PaymentChannels
            .Where(x => x.IsSelected && x.AmountRials > 0m)
            .Select(x => new SalesPaymentAllocationInputDto(x.Kind, x.DefaultResourceId, x.AmountRials))
            .ToList();

        await RunSafeAsync(async cancellationToken =>
        {
            var result = await _finalize.HandleAsync(new FinalizeSalesInvoiceCommand(
                _operationId,
                InvoiceNumber,
                date,
                SelectedCustomer.PartyId,
                Lines.Select(x => x.Dto).ToList(),
                SelectedTaxRate.Id,
                discountFixed,
                discountPct,
                payments), cancellationToken);

            if (!result.IsSuccess || result.Value is null)
            {
                ValidationBanner = result.Error?.Message ?? "ثبت نهایی فاکتور انجام نشد.";
                return;
            }

            _events?.Publish(new CommerceSalesChangedEvent(result.Value.InvoiceId, result.Value.InvoiceNumber));
            _toast?.ShowSuccess($"فاکتور {result.Value.InvoiceNumber} با موفقیت ثبت قطعی شد.");
            await ResetForNextInvoiceAsync(cancellationToken);
        }, "ثبت نهایی فاکتور انجام نشد.", "موجودی، مبالغ پرداخت و انتخاب مشتری را بررسی کنید.");
    }

    private async Task ResetForNextInvoiceAsync(CancellationToken cancellationToken)
    {
        Lines.Clear();
        _draftId = null;
        _operationId = Guid.NewGuid();
        _isDirty = false;
        DiscountInput = null;
        IsDiscountPercent = false;
        IsSettlementStep = false;
        ValidationBanner = null;
        OnPropertyChanged(nameof(DocumentStatusText));
        OnPropertyChanged(nameof(DocumentStatusTone));

        if (_bootstrap is not null)
        {
            var next = await _bootstrap.HandleAsync(new GetSalesBootstrapQuery(), cancellationToken);
            if (next.IsSuccess && next.Value is not null)
                ApplyBootstrap(next.Value);
        }
    }

    private bool CanClearCart() => Lines.Count > 0 && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanClearCart))]
    private void ClearCart()
    {
        if (Lines.Count == 0)
            return;
        Lines.Clear();
        _isDirty = _draftId.HasValue;
        ValidationBanner = null;
        if (IsSettlementStep)
            IsSettlementStep = false;
        NotifyTotalsChanged();
    }

    [RelayCommand]
    private Task BackAsync()
    {
        if (IsSettlementStep)
        {
            BackToCart();
            return Task.CompletedTask;
        }
        return _navigation?.GoBackAsync() ?? Task.CompletedTask;
    }

    partial void LoadDesignData();
}
