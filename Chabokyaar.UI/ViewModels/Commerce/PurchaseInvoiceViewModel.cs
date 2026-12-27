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
using Core.Catalog.ValueObjects;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class PurchaseInvoiceViewModel : PageViewModelBase, INavigationAware, IDirtyState
{
    private readonly IQueryHandler<GetPurchaseBootstrapQuery, PurchaseBootstrapDto>? _bootstrap;
    private readonly ICommandHandler<SavePurchaseDraftCommand, SalesResult<PurchaseDraftDto>>? _saveDraft;
    private readonly ICommandHandler<FinalizePurchaseInvoiceCommand, SalesResult<FinalizedPurchaseDto>>? _finalize;
    private readonly IInteractionService? _interactions;
    private readonly IToastService? _toast;
    private readonly INavigationService? _navigation;
    private readonly IConfirmationService? _confirm;
    private readonly IModuleEventBus? _events;

    private readonly Func<CatalogItemKind, IReadOnlyList<PurchaseWarehouseOptionDto>, Guid?, Action<PurchaseLineInputDto>, PurchaseCatalogPickerViewModel>? _catalogPickerFactory;
    private readonly Func<CatalogItemKind, IReadOnlyList<PurchaseWarehouseOptionDto>, Guid?, Action<PurchaseLineInputDto>, PurchaseStandardItemPickerViewModel>? _standardPickerFactory;
    private readonly Func<Action<PurchaseSupplierCardDto>, PurchaseSupplierPickerViewModel>? _supplierPickerFactory;
    private readonly Func<PurchaseSupplierCardDto, SupplierBalancePlaceholderViewModel>? _balancePlaceholderFactory;

    private bool _bootstrapped;
    private bool _isDirty;
    private Guid? _draftId;
    private bool _suppressPaymentRecalc;

    [ObservableProperty] private string invoiceNumber = "";
    [ObservableProperty] private DateTime? invoiceDate = DateTime.Today;
    [ObservableProperty] private IReadOnlyList<PurchaseWarehouseOptionDto> warehouses = [];
    [ObservableProperty] private PurchaseWarehouseOptionDto? selectedDefaultWarehouse;
    [ObservableProperty] private bool isSettlementStep;
    [ObservableProperty] private PurchaseSupplierCardDto? selectedSupplier;
    [ObservableProperty] private string? validationBanner;
    [ObservableProperty] private bool allowAdvancePrepayment;

    public ObservableCollection<PurchaseCartLineItem> Lines { get; } = [];
    public ObservableCollection<PurchasePaymentLineItem> PaymentChannels { get; } = [];

    public PurchaseInvoiceViewModel() => LoadDesignData();

    [ActivatorUtilitiesConstructor]
    public PurchaseInvoiceViewModel(
        IQueryHandler<GetPurchaseBootstrapQuery, PurchaseBootstrapDto> bootstrap,
        ICommandHandler<SavePurchaseDraftCommand, SalesResult<PurchaseDraftDto>> saveDraft,
        ICommandHandler<FinalizePurchaseInvoiceCommand, SalesResult<FinalizedPurchaseDto>> finalize,
        IInteractionService interactions,
        IToastService toast,
        INavigationService navigation,
        IConfirmationService confirm,
        IModuleEventBus events,
        Func<CatalogItemKind, IReadOnlyList<PurchaseWarehouseOptionDto>, Guid?, Action<PurchaseLineInputDto>, PurchaseCatalogPickerViewModel> catalogPickerFactory,
        Func<CatalogItemKind, IReadOnlyList<PurchaseWarehouseOptionDto>, Guid?, Action<PurchaseLineInputDto>, PurchaseStandardItemPickerViewModel> standardPickerFactory,
        Func<Action<PurchaseSupplierCardDto>, PurchaseSupplierPickerViewModel> supplierPickerFactory,
        Func<PurchaseSupplierCardDto, SupplierBalancePlaceholderViewModel> balancePlaceholderFactory)
    {
        _bootstrap = bootstrap;
        _saveDraft = saveDraft;
        _finalize = finalize;
        _interactions = interactions;
        _toast = toast;
        _navigation = navigation;
        _confirm = confirm;
        _events = events;
        _catalogPickerFactory = catalogPickerFactory;
        _standardPickerFactory = standardPickerFactory;
        _supplierPickerFactory = supplierPickerFactory;
        _balancePlaceholderFactory = balancePlaceholderFactory;

        Lines.CollectionChanged += (_, _) => NotifySummaryChanged();
    }

    public bool IsCartStep => !IsSettlementStep;
    public new bool IsEmpty => Lines.Count == 0;
    public string StepSubtitle => IsSettlementStep
        ? "مرحلهٔ ۲ از ۲ — تأمین‌کننده و تسویهٔ دو قسمتی خرید"
        : "مرحلهٔ ۱ از ۲ — انتخاب اقلام خرید، مقدار ورودی و قیمت خرید";
    public string DocumentStatusText => _draftId.HasValue ? "پیش‌نویس" : "سند جدید";
    public string DocumentStatusTone => _draftId.HasValue ? "Warning" : "Info";
    public string PrimaryActionText => IsSettlementStep ? "ثبت نهایی فاکتور خرید" : "ادامه به پرداخت ←";
    public IRelayCommand ActivePrimaryCommand => IsSettlementStep ? FinalizePurchaseCommand : GoToSettlementCommand;

    public int ItemCount => Lines.Count;
    public decimal TotalPurchaseRials => Lines.Sum(x => x.LineTotalRials);
    public decimal CashOrBankPaidRials => PaymentChannels.Where(x => x.IsSelected && x.Kind != PurchasePaymentMethodKind.PayableCheque).Sum(x => x.AmountRials);
    public decimal PayableChequeRials => PaymentChannels.Where(x => x.IsSelected && x.Kind == PurchasePaymentMethodKind.PayableCheque).Sum(x => x.AmountRials);
    public decimal TotalPaidRials => CashOrBankPaidRials + PayableChequeRials;
    public decimal PreviousSupplierDebtRials => SelectedSupplier?.PreviousDebtRials ?? 0m;
    public decimal RemainingCreditRials => Math.Max(0m, TotalPurchaseRials - TotalPaidRials);
    public decimal ExcessPaymentRials => Math.Max(0m, TotalPaidRials - TotalPurchaseRials);
    public decimal NewSupplierDebtRials => PreviousSupplierDebtRials + TotalPurchaseRials - TotalPaidRials;
    public bool HasExcessBeyondPreviousDebt => TotalPaidRials > (TotalPurchaseRials + PreviousSupplierDebtRials);

    public string ItemCountText => PersianDigits.FormatNumber(Lines.Count);
    public string TotalPurchaseFormatted => SalesFormatting.FormatTomansWithUnit(TotalPurchaseRials);
    public string PreviousDebtFormatted => SalesFormatting.FormatTomansWithUnit(PreviousSupplierDebtRials);
    public string TotalPaidFormatted => SalesFormatting.FormatTomansWithUnit(TotalPaidRials);
    public string RemainingCreditFormatted => SalesFormatting.FormatTomansWithUnit(RemainingCreditRials);
    public string ExcessPaymentFormatted => SalesFormatting.FormatTomansWithUnit(ExcessPaymentRials);
    public string NewSupplierDebtFormatted => SalesFormatting.FormatTomansWithUnit(NewSupplierDebtRials);
    public string SupplierTitle => SelectedSupplier?.FullName ?? "انتخاب تأمین‌کننده (الزامی)";
    public string SupplierMeta => SelectedSupplier is null
        ? "برای ثبت خرید باید تأمین‌کننده مشخص شود"
        : string.IsNullOrWhiteSpace(SelectedSupplier.PhoneNumber)
            ? $"مانده بدهی قبلی: {PreviousDebtFormatted}"
            : $"{SelectedSupplier.PhoneNumber} · بدهی قبلی: {PreviousDebtFormatted}";

    public bool HasUnsavedChanges => _isDirty;
    public string UnsavedChangesDescription => "تغییرات فاکتور خرید هنوز ذخیره نشده است.";

    public async Task OnNavigatedToAsync(object? parameter)
    {
        if (_bootstrapped || _bootstrap is null)
            return;

        await LoadBootstrapAsync();
    }

    public Task<bool> CanNavigateAwayAsync()
    {
        if (!_isDirty || _confirm is null)
            return Task.FromResult(true);

        return _confirm.ConfirmMediumRiskAsync(
            "تغییرات ذخیره‌نشده",
            "اطلاعات فاکتور خرید هنوز ثبت نهایی نشده است. آیا خارج می‌شوید؟");
    }

    [RelayCommand]
    private Task RetryAsync() => LoadBootstrapAsync();

    private Task LoadBootstrapAsync() => RunSafeAsync(async ct =>
    {
        if (_bootstrap is null)
            return;

        var dto = await _bootstrap.HandleAsync(new GetPurchaseBootstrapQuery(), ct);
        InvoiceNumber = dto.SuggestedInvoiceNumber;
        InvoiceDate = dto.InvoiceDate.ToDateTime(TimeOnly.MinValue);
        Warehouses = dto.Warehouses;
        SelectedDefaultWarehouse = dto.Warehouses.FirstOrDefault(w => w.WarehouseId == dto.DefaultPurchaseWarehouseId)
            ?? dto.Warehouses.FirstOrDefault();

        PaymentChannels.Clear();
        var defaultAccount = dto.TreasuryAccounts.FirstOrDefault(a => a.IsDefault) ?? dto.TreasuryAccounts.FirstOrDefault();
        PaymentChannels.Add(new PurchasePaymentLineItem(PurchasePaymentMethodKind.Pos, "کارتخوان", defaultAccount?.ResourceId, OnPaymentChanged));
        PaymentChannels.Add(new PurchasePaymentLineItem(PurchasePaymentMethodKind.Cash, "نقد", defaultAccount?.ResourceId, OnPaymentChanged));
        PaymentChannels.Add(new PurchasePaymentLineItem(PurchasePaymentMethodKind.CardToCard, "کارت‌به‌کارت", defaultAccount?.ResourceId, OnPaymentChanged));
        PaymentChannels.Add(new PurchasePaymentLineItem(PurchasePaymentMethodKind.BankTransfer, "حواله بانکی", defaultAccount?.ResourceId, OnPaymentChanged));
        PaymentChannels.Add(new PurchasePaymentLineItem(PurchasePaymentMethodKind.PayableCheque, "چک پرداختنی", null, OnPaymentChanged));

        _bootstrapped = true;
        NotifySummaryChanged();
    }, "خطا در بارگذاری فاکتور خرید", "دوباره تلاش کنید.", "اطلاعات پایهٔ خرید از سرور خوانده نشد.");

    partial void OnIsSettlementStepChanged(bool value)
    {
        OnPropertyChanged(nameof(IsCartStep));
        OnPropertyChanged(nameof(StepSubtitle));
        OnPropertyChanged(nameof(PrimaryActionText));
        OnPropertyChanged(nameof(ActivePrimaryCommand));
        ValidationBanner = null;
    }

    partial void OnSelectedSupplierChanged(PurchaseSupplierCardDto? value)
    {
        OnPropertyChanged(nameof(SupplierTitle));
        OnPropertyChanged(nameof(SupplierMeta));
        NotifySummaryChanged();
    }

    [RelayCommand]
    private void Back() => _navigation?.GoBack();

    [RelayCommand]
    private void BackToCart() => IsSettlementStep = false;

    [RelayCommand]
    private void ClearCart()
    {
        Lines.Clear();
        _isDirty = false;
        ValidationBanner = null;
        NotifySummaryChanged();
    }

    [RelayCommand]
    private async Task OpenEssencePickerAsync() => await OpenCatalogPickerAsync(CatalogItemKind.Essence);

    [RelayCommand]
    private async Task OpenColognePickerAsync() => await OpenCatalogPickerAsync(CatalogItemKind.Perfume);

    [RelayCommand]
    private async Task OpenDeodorantPickerAsync() => await OpenStandardPickerAsync(CatalogItemKind.Other);

    [RelayCommand]
    private async Task OpenSupplyPickerAsync() => await OpenStandardPickerAsync(CatalogItemKind.Bottle);

    private async Task OpenCatalogPickerAsync(CatalogItemKind kind)
    {
        if (_interactions is null || _catalogPickerFactory is null)
            return;

        var res = await _interactions.ShowModalAsync<PurchaseCatalogPickerViewModel, PurchaseLineInputDto>(
            kind == CatalogItemKind.Essence ? "انتخاب عطر گرمی" : "انتخاب ادکلن و پرفیوم",
            accept => _catalogPickerFactory(kind, Warehouses, SelectedDefaultWarehouse?.WarehouseId, accept),
            InteractionContentLayout.FormShell);
        if (res.IsAccepted && res.Value is not null)
            AddPurchaseLine(res.Value);
    }

    private async Task OpenStandardPickerAsync(CatalogItemKind kind)
    {
        if (_interactions is null || _standardPickerFactory is null)
            return;

        var res = await _interactions.ShowModalAsync<PurchaseStandardItemPickerViewModel, PurchaseLineInputDto>(
            kind == CatalogItemKind.Other ? "انتخاب دئودورانت و مام" : "انتخاب شیشه و ملزومات",
            accept => _standardPickerFactory(kind, Warehouses, SelectedDefaultWarehouse?.WarehouseId, accept),
            InteractionContentLayout.FormShell);
        if (res.IsAccepted && res.Value is not null)
            AddPurchaseLine(res.Value);
    }

    private void AddPurchaseLine(PurchaseLineInputDto line)
    {
        var warehouseName = Warehouses.FirstOrDefault(w => w.WarehouseId == line.DestinationWarehouseId)?.Name
            ?? SelectedDefaultWarehouse?.Name
            ?? "انبار پیش‌فرض";
        Lines.Add(new PurchaseCartLineItem(Lines.Count + 1, line, warehouseName, RemoveLine, NotifySummaryChanged));
        _isDirty = true;
        ValidationBanner = null;
        NotifySummaryChanged();
    }

    private void RemoveLine(PurchaseCartLineItem item)
    {
        Lines.Remove(item);
        for (var i = 0; i < Lines.Count; i++)
            Lines[i].UpdateRowNumber(i + 1);
        _isDirty = true;
        NotifySummaryChanged();
    }

    [RelayCommand]
    private async Task OpenSupplierPickerAsync()
    {
        if (_interactions is null || _supplierPickerFactory is null)
            return;

        var res = await _interactions.ShowModalAsync<PurchaseSupplierPickerViewModel, PurchaseSupplierCardDto>(
            "انتخاب یا تعریف تأمین‌کننده",
            accept => _supplierPickerFactory(accept),
            InteractionContentLayout.FormShell);
        if (res.IsAccepted && res.Value is not null)
        {
            SelectedSupplier = res.Value;
            _isDirty = true;
            ValidationBanner = null;
        }
    }

    [RelayCommand]
    private async Task OpenSupplierBalanceAsync()
    {
        if (SelectedSupplier is null || _interactions is null || _balancePlaceholderFactory is null)
            return;

        await _interactions.ShowModalAsync<SupplierBalancePlaceholderViewModel, bool>(
            "خلاصهٔ تراز مالی تأمین‌کننده",
            _ => _balancePlaceholderFactory(SelectedSupplier),
            InteractionContentLayout.FormShell);
    }

    [RelayCommand]
    private void QuickFillChannel(PurchasePaymentLineItem? channel)
    {
        if (channel is null)
            return;

        _suppressPaymentRecalc = true;
        try
        {
            foreach (var item in PaymentChannels)
            {
                item.IsSelected = ReferenceEquals(item, channel);
                item.AmountTomans = ReferenceEquals(item, channel)
                    ? SalesFormatting.RialsToTomans(TotalPurchaseRials)
                    : null;
            }
        }
        finally
        {
            _suppressPaymentRecalc = false;
        }

        NotifySummaryChanged();
    }

    [RelayCommand]
    private void GoToSettlement()
    {
        if (Lines.Count == 0)
        {
            ValidationBanner = "حداقل یک قلم به فاکتور خرید اضافه کنید.";
            return;
        }

        ValidationBanner = null;
        IsSettlementStep = true;
    }

    [RelayCommand]
    private async Task SaveDraftAsync()
    {
        if (_saveDraft is null)
            return;

        await RunSafeAsync(async ct =>
        {
            var cmd = new SavePurchaseDraftCommand(
                _draftId,
                InvoiceNumber.Trim(),
                DateOnly.FromDateTime(InvoiceDate ?? DateTime.Today),
                SelectedSupplier?.PartyId,
                Lines.Select(l => l.ToInputDto()).ToList());

            var result = await _saveDraft.HandleAsync(cmd, ct);
            if (!result.IsSuccess || result.Value is null)
            {
                ValidationBanner = result.Error?.Message ?? "ذخیرهٔ پیش‌نویس ناموفق بود.";
                return;
            }

            _draftId = result.Value.DraftId;
            _isDirty = false;
            OnPropertyChanged(nameof(DocumentStatusText));
            OnPropertyChanged(nameof(DocumentStatusTone));
            _toast?.ShowSuccess("پیش‌نویس فاکتور خرید ذخیره شد.");
        }, "خطا در ذخیره پیش‌نویس", "اطلاعات ردیف‌ها را بررسی کنید.", "ذخیرهٔ پیش‌نویس انجام نشد.");
    }

    [RelayCommand]
    private async Task FinalizePurchaseAsync()
    {
        if (_finalize is null)
            return;

        if (SelectedSupplier is null)
        {
            ValidationBanner = "انتخاب تأمین‌کننده برای ثبت قطعی خرید الزامی است.";
            return;
        }

        if (Lines.Count == 0)
        {
            ValidationBanner = "سبد خرید خالی است.";
            return;
        }

        if (HasExcessBeyondPreviousDebt && !AllowAdvancePrepayment && _confirm is not null)
        {
            var confirmed = await _confirm.ConfirmMediumRiskAsync(
                "پرداخت مازاد (پیش‌پرداخت)",
                $"مبلغ پرداختی ({TotalPaidFormatted}) از جمع فاکتور و بدهی قبلی تأمین‌کننده بیشتر است. به‌عنوان پیش‌پرداخت ثبت شود؟");
            if (!confirmed)
                return;
            AllowAdvancePrepayment = true;
        }

        await RunSafeAsync(async ct =>
        {
            var payments = PaymentChannels
                .Where(p => p.IsSelected && p.AmountRials > 0)
                .Select(p => new PurchasePaymentLineDto(
                    p.Kind,
                    p.ResourceId,
                    p.AmountRials,
                    p.ChequeNumber,
                    p.ChequeDueDate.HasValue ? DateOnly.FromDateTime(p.ChequeDueDate.Value) : null))
                .ToList();

            var cmd = new FinalizePurchaseInvoiceCommand(
                InvoiceNumber.Trim(),
                DateOnly.FromDateTime(InvoiceDate ?? DateTime.Today),
                SelectedSupplier.PartyId,
                Lines.Select(l => l.ToInputDto()).ToList(),
                payments,
                AllowAdvancePrepayment);

            var result = await _finalize.HandleAsync(cmd, ct);
            if (!result.IsSuccess || result.Value is null)
            {
                ValidationBanner = result.Error?.Message ?? "ثبت نهایی فاکتور خرید ناموفق بود.";
                return;
            }

            _isDirty = false;
            _toast?.ShowSuccess($"فاکتور خرید {result.Value.InvoiceNumber} با موفقیت ثبت شد.");
            _events?.Publish(new CommerceSalesChangedEvent(result.Value.InvoiceId, result.Value.InvoiceNumber));
            if (_navigation is not null)
                await _navigation.NavigateToAsync(CommerceRoutes.History);
        }, "خطا در ثبت نهایی خرید", "مقادیر و تسویه را بررسی کنید.", "تراکنش اتمیک خرید انجام نشد.");
    }

    private void OnPaymentChanged()
    {
        if (_suppressPaymentRecalc)
            return;

        _suppressPaymentRecalc = true;
        try
        {
            NotifySummaryChanged();
        }
        finally
        {
            _suppressPaymentRecalc = false;
        }
    }

    private void NotifySummaryChanged()
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(ItemCount));
        OnPropertyChanged(nameof(ItemCountText));
        OnPropertyChanged(nameof(TotalPurchaseRials));
        OnPropertyChanged(nameof(CashOrBankPaidRials));
        OnPropertyChanged(nameof(PayableChequeRials));
        OnPropertyChanged(nameof(TotalPaidRials));
        OnPropertyChanged(nameof(PreviousSupplierDebtRials));
        OnPropertyChanged(nameof(RemainingCreditRials));
        OnPropertyChanged(nameof(ExcessPaymentRials));
        OnPropertyChanged(nameof(NewSupplierDebtRials));
        OnPropertyChanged(nameof(HasExcessBeyondPreviousDebt));
        OnPropertyChanged(nameof(TotalPurchaseFormatted));
        OnPropertyChanged(nameof(PreviousDebtFormatted));
        OnPropertyChanged(nameof(TotalPaidFormatted));
        OnPropertyChanged(nameof(RemainingCreditFormatted));
        OnPropertyChanged(nameof(ExcessPaymentFormatted));
        OnPropertyChanged(nameof(NewSupplierDebtFormatted));
    }
}

public sealed partial class PurchaseCartLineItem : ObservableObject
{
    private readonly Action<PurchaseCartLineItem> _remove;
    private readonly Action _changed;

    public PurchaseCartLineItem(
        int rowNumber,
        PurchaseLineInputDto dto,
        string warehouseName,
        Action<PurchaseCartLineItem> remove,
        Action changed)
    {
        RowNumber = rowNumber;
        CatalogItemId = dto.CatalogItemId;
        Title = dto.Title;
        UnitTitle = dto.UnitTitle;
        QualityGrade = dto.QualityGrade;
        WarehouseName = warehouseName;
        quantity = dto.Quantity;
        unitPurchasePriceRials = dto.UnitPurchasePriceRials;
        optionalReplacementPriceRials = dto.OptionalReplacementPriceRials;
        DestinationWarehouseId = dto.DestinationWarehouseId;
        _remove = remove;
        _changed = changed;
    }

    public int RowNumber { get; private set; }
    public string RowNumberText => PersianDigits.FormatNumber(RowNumber);
    public Guid CatalogItemId { get; }
    public string Title { get; }
    public string UnitTitle { get; }
    public string? QualityGrade { get; }
    public string WarehouseName { get; }
    public Guid? DestinationWarehouseId { get; }

    [ObservableProperty] private decimal quantity;
    [ObservableProperty] private decimal unitPurchasePriceRials;
    [ObservableProperty] private decimal? optionalReplacementPriceRials;

    public decimal LineTotalRials => Quantity * UnitPurchasePriceRials;
    public string QuantityFormatted => $"{PersianDigits.FormatQuantity(Quantity)} {UnitTitle}";
    public string UnitPriceFormatted => SalesFormatting.FormatTomansWithUnit(UnitPurchasePriceRials);
    public string LineTotalFormatted => SalesFormatting.FormatTomansWithUnit(LineTotalRials);

    public void UpdateRowNumber(int newRowNumber)
    {
        RowNumber = newRowNumber;
        OnPropertyChanged(nameof(RowNumberText));
    }

    partial void OnQuantityChanged(decimal value)
    {
        OnPropertyChanged(nameof(LineTotalRials));
        OnPropertyChanged(nameof(QuantityFormatted));
        OnPropertyChanged(nameof(LineTotalFormatted));
        _changed();
    }

    partial void OnUnitPurchasePriceRialsChanged(decimal value)
    {
        OnPropertyChanged(nameof(LineTotalRials));
        OnPropertyChanged(nameof(UnitPriceFormatted));
        OnPropertyChanged(nameof(LineTotalFormatted));
        _changed();
    }

    [RelayCommand]
    private void Remove() => _remove(this);

    public PurchaseLineInputDto ToInputDto() => new(
        CatalogItemId,
        Title,
        UnitTitle,
        QualityGrade,
        Quantity,
        UnitPurchasePriceRials,
        OptionalReplacementPriceRials,
        DestinationWarehouseId);
}

public sealed partial class PurchasePaymentLineItem : ObservableObject
{
    private readonly Action _changed;

    public PurchasePaymentLineItem(PurchasePaymentMethodKind kind, string title, Guid? resourceId, Action changed)
    {
        Kind = kind;
        Title = title;
        ResourceId = resourceId;
        _changed = changed;
    }

    public PurchasePaymentMethodKind Kind { get; }
    public string Title { get; }
    public Guid? ResourceId { get; }
    public bool IsCheque => Kind == PurchasePaymentMethodKind.PayableCheque;
    public string QuickFillText => $"پرداخت با {Title}";
    public decimal AmountRials => SalesFormatting.TomansToRials(AmountTomans ?? 0m);

    [ObservableProperty] private bool isSelected;
    [ObservableProperty] private decimal? amountTomans;
    [ObservableProperty] private string? chequeNumber;
    [ObservableProperty] private DateTime? chequeDueDate = DateTime.Today.AddMonths(1);

    partial void OnIsSelectedChanged(bool value) => _changed();
    partial void OnAmountTomansChanged(decimal? value)
    {
        if (value is > 0m && !IsSelected)
            IsSelected = true;
        _changed();
    }
}
