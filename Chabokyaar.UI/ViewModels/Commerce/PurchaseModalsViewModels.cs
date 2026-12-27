using System.Collections.ObjectModel;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.Catalog.ValueObjects;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class PurchaseCatalogPickerViewModel : ObservableObject
{
    private readonly CatalogItemKind _kind;
    private readonly Guid? _defaultWarehouseId;
    private readonly IQueryHandler<SearchPurchaseCatalogQuery, IReadOnlyList<PurchaseCatalogItemDto>> _search;
    private readonly IInteractionService _interactions;
    private readonly Func<PurchaseCatalogItemDto, Guid?, Action<PurchaseLineInputDto>, PurchaseLineEntryViewModel> _lineEntryFactory;
    private readonly Func<CatalogItemKind, Guid?, Action<PurchaseLineInputDto>, QuickCreateCatalogItemViewModel> _quickCreateFactory;
    private readonly Action<PurchaseLineInputDto> _accept;

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string? errorMessage;

    public ObservableCollection<PurchaseCatalogItemDto> Items { get; } = [];

    public PurchaseCatalogPickerViewModel(
        CatalogItemKind kind,
        Guid? defaultWarehouseId,
        IQueryHandler<SearchPurchaseCatalogQuery, IReadOnlyList<PurchaseCatalogItemDto>> search,
        IInteractionService interactions,
        Func<PurchaseCatalogItemDto, Guid?, Action<PurchaseLineInputDto>, PurchaseLineEntryViewModel> lineEntryFactory,
        Func<CatalogItemKind, Guid?, Action<PurchaseLineInputDto>, QuickCreateCatalogItemViewModel> quickCreateFactory,
        Action<PurchaseLineInputDto> accept)
    {
        _kind = kind;
        _defaultWarehouseId = defaultWarehouseId;
        _search = search;
        _interactions = interactions;
        _lineEntryFactory = lineEntryFactory;
        _quickCreateFactory = quickCreateFactory;
        _accept = accept;
        _ = LoadAsync();
    }

    public string Title => _kind == CatalogItemKind.Essence ? "انتخاب عطر گرمی (بدون AI)" : "انتخاب ادکلن و پرفیوم";

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var list = await _search.HandleAsync(new SearchPurchaseCatalogQuery(_kind, SearchText), CancellationToken.None);
            Items.Clear();
            foreach (var item in list)
                Items.Add(item);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SelectItemAsync(PurchaseCatalogItemDto? item)
    {
        if (item is null)
            return;

        var res = await _interactions.ShowModalAsync<PurchaseLineEntryViewModel, PurchaseLineInputDto>(
            item.Title,
            accept => _lineEntryFactory(item, _defaultWarehouseId, accept));
        if (res.Value is not null)
            _accept(res.Value);
    }

    [RelayCommand]
    private async Task OpenQuickCreateAsync()
    {
        var res = await _interactions.ShowModalAsync<QuickCreateCatalogItemViewModel, PurchaseLineInputDto>(
            "ساخت سریع کالای جدید",
            accept => _quickCreateFactory(_kind, _defaultWarehouseId, accept));
        if (res.Value is not null)
            _accept(res.Value);
    }
}

public sealed partial class PurchaseStandardItemPickerViewModel : ObservableObject
{
    private readonly CatalogItemKind _kind;
    private readonly Guid? _defaultWarehouseId;
    private readonly IQueryHandler<SearchPurchaseCatalogQuery, IReadOnlyList<PurchaseCatalogItemDto>> _search;
    private readonly IInteractionService _interactions;
    private readonly Func<PurchaseCatalogItemDto, Guid?, Action<PurchaseLineInputDto>, PurchaseLineEntryViewModel> _lineEntryFactory;
    private readonly Func<CatalogItemKind, Guid?, Action<PurchaseLineInputDto>, QuickCreateCatalogItemViewModel> _quickCreateFactory;
    private readonly Action<PurchaseLineInputDto> _accept;

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private bool isBusy;

    public ObservableCollection<PurchaseCatalogItemDto> Items { get; } = [];

    public PurchaseStandardItemPickerViewModel(
        CatalogItemKind kind,
        Guid? defaultWarehouseId,
        IQueryHandler<SearchPurchaseCatalogQuery, IReadOnlyList<PurchaseCatalogItemDto>> search,
        IInteractionService interactions,
        Func<PurchaseCatalogItemDto, Guid?, Action<PurchaseLineInputDto>, PurchaseLineEntryViewModel> lineEntryFactory,
        Func<CatalogItemKind, Guid?, Action<PurchaseLineInputDto>, QuickCreateCatalogItemViewModel> quickCreateFactory,
        Action<PurchaseLineInputDto> accept)
    {
        _kind = kind;
        _defaultWarehouseId = defaultWarehouseId;
        _search = search;
        _interactions = interactions;
        _lineEntryFactory = lineEntryFactory;
        _quickCreateFactory = quickCreateFactory;
        _accept = accept;
        _ = LoadAsync();
    }

    public string Title => _kind == CatalogItemKind.Other ? "انتخاب دئودورانت و مام" : "انتخاب شیشه و ملزومات";

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var list = await _search.HandleAsync(new SearchPurchaseCatalogQuery(_kind, SearchText), CancellationToken.None);
            Items.Clear();
            foreach (var item in list)
                Items.Add(item);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SelectItemAsync(PurchaseCatalogItemDto? item)
    {
        if (item is null)
            return;

        var res = await _interactions.ShowModalAsync<PurchaseLineEntryViewModel, PurchaseLineInputDto>(
            item.Title,
            accept => _lineEntryFactory(item, _defaultWarehouseId, accept));
        if (res.Value is not null)
            _accept(res.Value);
    }

    [RelayCommand]
    private async Task OpenQuickCreateAsync()
    {
        var res = await _interactions.ShowModalAsync<QuickCreateCatalogItemViewModel, PurchaseLineInputDto>(
            "ساخت سریع کالای جدید",
            accept => _quickCreateFactory(_kind, _defaultWarehouseId, accept));
        if (res.Value is not null)
            _accept(res.Value);
    }
}

public sealed partial class PurchaseLineEntryViewModel : ObservableObject
{
    private readonly PurchaseCatalogItemDto _item;
    private readonly Guid? _warehouseId;
    private readonly Action<PurchaseLineInputDto> _accept;
    private bool _syncing;

    [ObservableProperty] private decimal quantity = 1m;
    [ObservableProperty] private decimal unitPurchasePriceRials;
    [ObservableProperty] private decimal totalLinePriceRials;
    [ObservableProperty] private decimal? optionalReplacementPriceRials;
    [ObservableProperty] private string? qualityGrade;
    [ObservableProperty] private string? errorText;

    public PurchaseLineEntryViewModel(
        PurchaseCatalogItemDto item,
        Guid? warehouseId,
        Action<PurchaseLineInputDto> accept)
    {
        _item = item;
        _warehouseId = warehouseId;
        _accept = accept;
        qualityGrade = item.QualityGrade;
        optionalReplacementPriceRials = item.ReplacementPriceRials > 0 ? item.ReplacementPriceRials : null;
    }

    public string ItemTitle => _item.Title;
    public string UnitTitle => _item.UnitTitle;
    public string CurrentStockText => $"موجودی فعلی: {_item.CurrentStockQuantity:0.##} {_item.UnitTitle}";

    partial void OnQuantityChanged(decimal value) => RecalcTotal();
    partial void OnUnitPurchasePriceRialsChanged(decimal value) => RecalcTotal();

    partial void OnTotalLinePriceRialsChanged(decimal value)
    {
        if (_syncing || Quantity <= 0)
            return;
        _syncing = true;
        UnitPurchasePriceRials = Math.Round(value / Quantity, 0);
        _syncing = false;
    }

    private void RecalcTotal()
    {
        if (_syncing)
            return;
        _syncing = true;
        TotalLinePriceRials = Quantity * UnitPurchasePriceRials;
        _syncing = false;
    }

    [RelayCommand]
    private void Confirm()
    {
        if (Quantity <= 0 || UnitPurchasePriceRials <= 0)
        {
            ErrorText = "مقدار ورودی و قیمت خرید باید بزرگ‌تر از صفر باشند.";
            return;
        }

        _accept(new PurchaseLineInputDto(
            _item.CatalogItemId,
            _item.Title,
            _item.UnitTitle,
            QualityGrade,
            Quantity,
            UnitPurchasePriceRials,
            OptionalReplacementPriceRials,
            _warehouseId));
    }
}

public sealed partial class QuickCreateCatalogItemViewModel : ObservableObject
{
    private readonly CatalogItemKind _kind;
    private readonly Guid? _defaultWarehouseId;
    private readonly ICommandHandler<QuickCreateCatalogItemForPurchaseCommand, SalesResult<PurchaseCatalogItemDto>> _create;
    private readonly Action<PurchaseLineInputDto> _accept;

    [ObservableProperty] private string name = "";
    [ObservableProperty] private string brandName = "";
    [ObservableProperty] private string? qualityGrade;
    [ObservableProperty] private decimal initialQuantity = 1m;
    [ObservableProperty] private decimal unitPurchasePriceRials;
    [ObservableProperty] private decimal? optionalReplacementPriceRials;
    [ObservableProperty] private string? errorText;
    [ObservableProperty] private bool isBusy;

    public QuickCreateCatalogItemViewModel(
        CatalogItemKind kind,
        Guid? defaultWarehouseId,
        ICommandHandler<QuickCreateCatalogItemForPurchaseCommand, SalesResult<PurchaseCatalogItemDto>> create,
        Action<PurchaseLineInputDto> accept)
    {
        _kind = kind;
        _defaultWarehouseId = defaultWarehouseId;
        _create = create;
        _accept = accept;
    }

    public bool IsEssence => _kind == CatalogItemKind.Essence;

    [RelayCommand]
    private async Task CreateAndAddAsync()
    {
        if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(BrandName))
        {
            ErrorText = "نام کالا و برند الزامی هستند.";
            return;
        }

        if (InitialQuantity <= 0 || UnitPurchasePriceRials <= 0)
        {
            ErrorText = "مقدار ورودی و قیمت خرید باید بزرگ‌تر از صفر باشند.";
            return;
        }

        IsBusy = true;
        ErrorText = null;
        try
        {
            var result = await _create.HandleAsync(new QuickCreateCatalogItemForPurchaseCommand(
                _kind,
                Name.Trim(),
                BrandName.Trim(),
                QualityGrade,
                InitialQuantity,
                UnitPurchasePriceRials,
                OptionalReplacementPriceRials), CancellationToken.None);

            if (!result.IsSuccess || result.Value is null)
            {
                ErrorText = result.Error?.Message ?? "ساخت کالا ناموفق بود.";
                return;
            }

            var created = result.Value;
            _accept(new PurchaseLineInputDto(
                created.CatalogItemId,
                created.Title,
                created.UnitTitle,
                created.QualityGrade,
                InitialQuantity,
                UnitPurchasePriceRials,
                OptionalReplacementPriceRials,
                _defaultWarehouseId));
        }
        finally
        {
            IsBusy = false;
        }
    }
}

public sealed partial class PurchaseSupplierPickerViewModel : ObservableObject
{
    private readonly IQueryHandler<SearchPurchaseSuppliersQuery, IReadOnlyList<PurchaseSupplierCardDto>> _search;
    private readonly ICommandHandler<QuickCreateSupplierCommand, SalesResult<PurchaseSupplierCardDto>> _create;
    private readonly Action<PurchaseSupplierCardDto> _accept;

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private string newFullName = "";
    [ObservableProperty] private string newPhoneNumber = "";
    [ObservableProperty] private string? errorText;

    public ObservableCollection<PurchaseSupplierCardDto> Suppliers { get; } = [];

    public PurchaseSupplierPickerViewModel(
        IQueryHandler<SearchPurchaseSuppliersQuery, IReadOnlyList<PurchaseSupplierCardDto>> search,
        ICommandHandler<QuickCreateSupplierCommand, SalesResult<PurchaseSupplierCardDto>> create,
        Action<PurchaseSupplierCardDto> accept)
    {
        _search = search;
        _create = create;
        _accept = accept;
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        var list = await _search.HandleAsync(new SearchPurchaseSuppliersQuery(SearchText), CancellationToken.None);
        Suppliers.Clear();
        foreach (var item in list)
            Suppliers.Add(item);
    }

    [RelayCommand]
    private void SelectSupplier(PurchaseSupplierCardDto? supplier)
    {
        if (supplier is not null)
            _accept(supplier);
    }

    [RelayCommand]
    private async Task CreateSupplierAsync()
    {
        if (string.IsNullOrWhiteSpace(NewFullName) || string.IsNullOrWhiteSpace(NewPhoneNumber))
        {
            ErrorText = "نام و شماره تماس تأمین‌کننده الزامی است.";
            return;
        }

        var res = await _create.HandleAsync(new QuickCreateSupplierCommand(NewFullName.Trim(), NewPhoneNumber.Trim()), CancellationToken.None);
        if (!res.IsSuccess || res.Value is null)
        {
            ErrorText = res.Error?.Message ?? "ثبت تأمین‌کننده ناموفق بود.";
            return;
        }

        _accept(res.Value);
    }
}

public sealed class SupplierBalancePlaceholderViewModel
{
    public SupplierBalancePlaceholderViewModel(PurchaseSupplierCardDto supplier)
    {
        SupplierName = supplier.FullName;
        PreviousDebtText = $"{supplier.PreviousDebtRials / 10m:N0} ت";
    }

    public string SupplierName { get; }
    public string PreviousDebtText { get; }
    public string NoticeText => "دفتر معین تفصیلی تأمین‌کنندگان در فاز حسابداری (ACC-01) متصل می‌شود. مبلغ بالا ماندهٔ فعلی ثبت‌شده در سامانه است.";
}
