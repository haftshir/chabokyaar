using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.Catalog.ValueObjects;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class QuickCreateCatalogItemViewModel : ObservableObject
{
    private readonly CatalogItemKind _kind;
    private readonly ICommandHandler<QuickCreateCatalogItemForPurchaseCommand, SalesResult<PurchaseCatalogItemDto>>? _create;
    private readonly Action<PurchaseLineInputDto>? _accept;

    [ObservableProperty] private string name = "";
    [ObservableProperty] private string brandName = "";
    [ObservableProperty] private string? qualityGrade = "A++";
    [ObservableProperty] private decimal? volumeMl;
    [ObservableProperty] private PerfumeEditionOption selectedEdition;
    [ObservableProperty] private decimal? initialQuantity = 1m;
    [ObservableProperty] private decimal? unitPurchasePriceTomans;
    [ObservableProperty] private decimal? optionalReplacementPriceTomans;
    [ObservableProperty] private PurchaseWarehouseOptionDto? selectedWarehouse;
    [ObservableProperty] private string? errorText;
    [ObservableProperty] private bool showValidationErrors;
    [ObservableProperty] private bool isBusy;

    public IReadOnlyList<PurchaseWarehouseOptionDto> Warehouses { get; }
    public IReadOnlyList<string> QualityOptions { get; } = ["A++", "A+", "A", "B", "C"];
    public IReadOnlyList<PerfumeEditionOption> EditionOptions { get; } =
    [
        new(PerfumeEdition.Company, "شرکتی"),
        new(PerfumeEdition.Original, "اورجینال")
    ];

    public QuickCreateCatalogItemViewModel()
    {
        _kind = CatalogItemKind.Essence;
        selectedEdition = EditionOptions[0];
        Warehouses = [new PurchaseWarehouseOptionDto(Guid.NewGuid(), "WH-PUR", "انبار مرکزی خرید", true)];
        LoadDesignData();
    }

    [ActivatorUtilitiesConstructor]
    public QuickCreateCatalogItemViewModel(
        CatalogItemKind kind,
        IReadOnlyList<PurchaseWarehouseOptionDto> warehouses,
        Guid? defaultWarehouseId,
        ICommandHandler<QuickCreateCatalogItemForPurchaseCommand, SalesResult<PurchaseCatalogItemDto>> create,
        Action<PurchaseLineInputDto> accept)
    {
        _kind = kind;
        Warehouses = warehouses;
        _create = create;
        _accept = accept;
        selectedEdition = EditionOptions[0];
        volumeMl = kind switch
        {
            CatalogItemKind.Perfume => 100m,
            CatalogItemKind.Bottle => 50m,
            _ => null
        };
        selectedWarehouse = warehouses.FirstOrDefault(w => w.WarehouseId == defaultWarehouseId)
            ?? warehouses.FirstOrDefault(w => w.IsDefaultPurchase)
            ?? warehouses.FirstOrDefault();
    }

    public bool IsEssence => _kind == CatalogItemKind.Essence;
    public bool IsPerfume => _kind == CatalogItemKind.Perfume;
    public bool IsBottle => _kind == CatalogItemKind.Bottle;
    public bool HasVolume => IsPerfume || IsBottle;
    public string CategoryTitle => _kind switch
    {
        CatalogItemKind.Essence => "عطر گرمی (واحد: گرم)",
        CatalogItemKind.Perfume => "ادکلن و پرفیوم (واحد: عدد)",
        CatalogItemKind.Bottle => "شیشه و ملزومات (واحد: عدد)",
        _ => "دئودورانت و مام (واحد: عدد)"
    };

    public string? NameError => string.IsNullOrWhiteSpace(Name) ? "نام کالا الزامی است." : null;
    public string? BrandNameError => string.IsNullOrWhiteSpace(BrandName) ? "برند کالا الزامی است." : null;

    partial void OnNameChanged(string value) => OnPropertyChanged(nameof(NameError));
    partial void OnBrandNameChanged(string value) => OnPropertyChanged(nameof(BrandNameError));

    [RelayCommand]
    private async Task CreateAndAddAsync()
    {
        ShowValidationErrors = true;
        if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(BrandName))
        {
            ErrorText = "نام کالا و برند الزامی هستند.";
            return;
        }

        if (HasVolume && VolumeMl is not > 0m)
        {
            ErrorText = "حجم (به میلی‌لیتر) باید بزرگ‌تر از صفر باشد.";
            return;
        }

        if (InitialQuantity is not > 0m || UnitPurchasePriceTomans is not > 0m)
        {
            ErrorText = "مقدار ورودی و قیمت خرید واحد باید بزرگ‌تر از صفر باشند.";
            return;
        }

        if (_create is null || _accept is null)
            return;

        IsBusy = true;
        ErrorText = null;
        try
        {
            var unitRials = SalesFormatting.TomansToRials(UnitPurchasePriceTomans.Value);
            decimal? replacementRials = OptionalReplacementPriceTomans is > 0m
                ? SalesFormatting.TomansToRials(OptionalReplacementPriceTomans.Value)
                : null;

            var result = await _create.HandleAsync(new QuickCreateCatalogItemForPurchaseCommand(
                _kind,
                Name.Trim(),
                BrandName.Trim(),
                IsEssence ? QualityGrade : null,
                InitialQuantity.Value,
                unitRials,
                replacementRials,
                null,
                HasVolume ? VolumeMl : null,
                IsPerfume ? SelectedEdition.Edition : null), CancellationToken.None);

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
                InitialQuantity.Value,
                unitRials,
                replacementRials,
                SelectedWarehouse?.WarehouseId));
        }
        finally
        {
            IsBusy = false;
        }
    }
}

public sealed record PerfumeEditionOption(PerfumeEdition Edition, string Title);
