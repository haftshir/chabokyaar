using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class SalesCatalogPickerViewModel : PageViewModelBase
{
    private readonly IQueryHandler<SearchSalesCatalogQuery, PagedResult<SalesCatalogCardDto>>? _catalogQuery;
    private readonly IQueryHandler<GetSalesBottlesQuery, IReadOnlyList<SalesBottleOptionDto>>? _bottlesQuery;
    private readonly IQueryHandler<CalculatePerfumeSalePreviewQuery, SalesResult<SalesPerfumePreviewDto>>? _previewQuery;
    private readonly IInteractionService? _interactions;
    private readonly Action<SalesInvoiceLineInputDto>? _accept;
    private bool _initialized;
    private bool _suppressFilterSearch;

    [ObservableProperty] private SalesCatalogGroup group = SalesCatalogGroup.Essence;
    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private string? selectedBrand;
    [ObservableProperty] private string? selectedFamily;
    [ObservableProperty] private IReadOnlyList<string> brandOptions = ["همه"];
    [ObservableProperty] private IReadOnlyList<string> familyOptions = ["همه"];
    [ObservableProperty] private IReadOnlyList<SalesCatalogCardItem> cards = [];
    [ObservableProperty] private SalesCatalogCardItem? selectedCard;
    [ObservableProperty] private SalesEssenceQualityDto? selectedQuality;
    [ObservableProperty] private IReadOnlyList<SalesBottleOptionItem> bottles = [];
    [ObservableProperty] private SalesBottleOptionItem? selectedBottle;
    [ObservableProperty] private IReadOnlyList<SalesConcentrationItem> concentrations = [];
    [ObservableProperty] private SalesConcentrationItem? selectedConcentration;
    [ObservableProperty] private int quantity = 1;
    [ObservableProperty] private string? previewError;
    [ObservableProperty] private int currentPage = 1;
    [ObservableProperty] private int totalPages = 1;
    [ObservableProperty] private int totalCount;

    public SalesCatalogPickerViewModel() => LoadDesignData();

    public SalesCatalogPickerViewModel(
        SalesCatalogGroup group,
        IQueryHandler<SearchSalesCatalogQuery, PagedResult<SalesCatalogCardDto>> catalogQuery,
        IQueryHandler<GetSalesBottlesQuery, IReadOnlyList<SalesBottleOptionDto>> bottlesQuery,
        IQueryHandler<CalculatePerfumeSalePreviewQuery, SalesResult<SalesPerfumePreviewDto>> previewQuery,
        IInteractionService interactions,
        Action<SalesInvoiceLineInputDto> accept)
    {
        Group = group;
        _catalogQuery = catalogQuery;
        _bottlesQuery = bottlesQuery;
        _previewQuery = previewQuery;
        _interactions = interactions;
        _accept = accept;
    }

    public bool IsEssenceMode => Group == SalesCatalogGroup.Essence;
    public bool IsCologneMode => Group == SalesCatalogGroup.Cologne;
    public bool HasSelectedCard => SelectedCard is not null;
    public string SelectedQualityLabel => SelectedQuality is null ? "انتخاب نشده" : $"{SelectedQuality.Quality} ({SalesFormatting.FormatNumber(SelectedQuality.AvailableGrams)} گرم)";
    public string QuantityText => PersianDigits.FormatNumber(Quantity);
    public string ResultCountText => $"{PersianDigits.FormatNumber(TotalCount)} مورد";
    public string PageSummaryText => $"صفحه {PersianDigits.FormatNumber(CurrentPage)} از {PersianDigits.FormatNumber(TotalPages)}";
    public bool CanGoPreviousPage => CurrentPage > 1 && !IsBusy;
    public bool CanGoNextPage => CurrentPage < TotalPages && !IsBusy;
    public bool CanConfirm => SelectedCard is not null && (IsCologneMode
        ? SelectedCard.Dto.TotalAvailableQuantity >= Quantity
        : SelectedQuality is not null && SelectedBottle is not null && SelectedConcentration is { IsAvailable: true });

    public string ConfirmSummaryPriceText
    {
        get
        {
            if (SelectedCard is null)
                return "۰ تومان";
            if (IsCologneMode)
                return $"{SalesFormatting.FormatTomans(SelectedCard.Dto.MinPriceRials * Quantity)} تومان";
            if (SelectedConcentration is not null)
                return $"{SalesFormatting.FormatTomans(SelectedConcentration.Dto.UnitPriceRials * Quantity)} تومان";
            return "۰ تومان";
        }
    }

    public Task InitializeAsync()
    {
        if (_initialized || _catalogQuery is null)
            return Task.CompletedTask;
        _initialized = true;
        return LoadInitialAsync();
    }

    private Task LoadInitialAsync()
        => RunSafeAsync(async cancellationToken =>
        {
            if (IsEssenceMode && _bottlesQuery is not null)
            {
                var bottleDtos = await _bottlesQuery.HandleAsync(new GetSalesBottlesQuery(), cancellationToken);
                Bottles = bottleDtos.Select(b => new SalesBottleOptionItem(b)).ToList();
                SelectedBottle = Bottles.FirstOrDefault(b => b.Dto.AvailableCount > 0m) ?? Bottles.FirstOrDefault();
            }

            await FetchCardsAsync(cancellationToken);
        }, "فهرست کالاهای فروش بارگذاری نشد.", "دوباره تلاش کنید.", emptyIsLoaded: false);

    partial void OnGroupChanged(SalesCatalogGroup value)
    {
        OnPropertyChanged(nameof(IsEssenceMode));
        OnPropertyChanged(nameof(IsCologneMode));
        OnPropertyChanged(nameof(CanConfirm));
        ConfirmSelectionCommand.NotifyCanExecuteChanged();
    }

    partial void OnSearchTextChanged(string value)
    {
        if (_initialized && !_suppressFilterSearch)
        {
            CurrentPage = 1;
            _ = SearchCardsAsync(debounce: true);
        }
    }

    partial void OnSelectedBrandChanged(string? value)
    {
        if (_initialized && !_suppressFilterSearch)
        {
            CurrentPage = 1;
            _ = SearchCardsAsync(debounce: false);
        }
    }

    partial void OnSelectedFamilyChanged(string? value)
    {
        if (_initialized && !_suppressFilterSearch)
        {
            CurrentPage = 1;
            _ = SearchCardsAsync(debounce: false);
        }
    }

    partial void OnSelectedBottleChanged(SalesBottleOptionItem? value)
    {
        foreach (var bottle in Bottles)
            bottle.IsSelected = ReferenceEquals(bottle, value);

        if (_initialized && IsEssenceMode)
            _ = RefreshEssencePreviewAsync();
    }

    partial void OnSelectedCardChanged(SalesCatalogCardItem? value)
    {
        foreach (var item in Cards)
            item.IsSelected = ReferenceEquals(item, value);
    }

    partial void OnSelectedConcentrationChanged(SalesConcentrationItem? value)
    {
        foreach (var conc in Concentrations)
            conc.IsSelected = ReferenceEquals(conc, value);

        OnPropertyChanged(nameof(ConfirmSummaryPriceText));
        OnPropertyChanged(nameof(CanConfirm));
        ConfirmSelectionCommand.NotifyCanExecuteChanged();
    }

    partial void OnQuantityChanged(int value)
    {
        OnPropertyChanged(nameof(QuantityText));
        OnPropertyChanged(nameof(ConfirmSummaryPriceText));
        OnPropertyChanged(nameof(CanConfirm));
        ConfirmSelectionCommand.NotifyCanExecuteChanged();
        if (_initialized && IsEssenceMode)
            _ = RefreshEssencePreviewAsync();
    }

    [RelayCommand]
    private Task RetryAsync() => SearchCardsAsync(debounce: false);

    private Task SearchCardsAsync(bool debounce)
        => RunSafeAsync(async cancellationToken =>
        {
            if (debounce)
                await Task.Delay(260, cancellationToken);
            await FetchCardsAsync(cancellationToken);
        }, "جست‌وجوی کالاها انجام نشد.", "دوباره تلاش کنید.", emptyIsLoaded: false);

    private async Task FetchCardsAsync(CancellationToken cancellationToken)
    {
        if (_catalogQuery is null)
            return;

        var brandFilter = SelectedBrand is null or "همه" ? null : SelectedBrand;
        var familyFilter = SelectedFamily is null or "همه" ? null : SelectedFamily;
        var result = await _catalogQuery.HandleAsync(
            new SearchSalesCatalogQuery(Group, new PageRequest(CurrentPage, 20), SearchText, brandFilter, familyFilter),
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        var list = result.Items.Select(c => new SalesCatalogCardItem(c)).ToList();
        Cards = list;
        TotalCount = result.TotalCount;
        TotalPages = Math.Max(1, result.TotalPages);
        IsEmpty = list.Count == 0;
        OnPropertyChanged(nameof(ResultCountText));
        OnPropertyChanged(nameof(PageSummaryText));
        OnPropertyChanged(nameof(CanGoPreviousPage));
        OnPropertyChanged(nameof(CanGoNextPage));
        PreviousPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();

        _suppressFilterSearch = true;
        try
        {
            if (BrandOptions.Count <= 1)
            {
                BrandOptions = ["همه", .. list.Select(x => x.Brand).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x)];
                SelectedBrand ??= "همه";
            }
            if (FamilyOptions.Count <= 1)
            {
                FamilyOptions = ["همه", .. list.Select(x => x.FragranceFamily).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x)];
                SelectedFamily ??= "همه";
            }
        }
        finally
        {
            _suppressFilterSearch = false;
        }

        if (SelectedCard is null && list.Count > 0)
            await SelectCardAsync(list[0], openQualityModalIfMultiple: false);
        else if (SelectedCard is not null)
        {
            var match = list.FirstOrDefault(x => x.Dto.PrimaryCatalogItemId == SelectedCard.Dto.PrimaryCatalogItemId);
            if (match is not null)
                match.IsSelected = true;
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoPreviousPage))]
    private Task PreviousPageAsync()
    {
        if (CurrentPage <= 1)
            return Task.CompletedTask;
        CurrentPage--;
        return SearchCardsAsync(debounce: false);
    }

    [RelayCommand(CanExecute = nameof(CanGoNextPage))]
    private Task NextPageAsync()
    {
        if (CurrentPage >= TotalPages)
            return Task.CompletedTask;
        CurrentPage++;
        return SearchCardsAsync(debounce: false);
    }

    [RelayCommand]
    private void SelectBottle(SalesBottleOptionItem? bottle)
    {
        if (bottle is not null)
            SelectedBottle = bottle;
    }

    [RelayCommand]
    private Task SelectCardAsync(SalesCatalogCardItem? card)
        => SelectCardAsync(card, openQualityModalIfMultiple: true);

    private async Task SelectCardAsync(SalesCatalogCardItem? card, bool openQualityModalIfMultiple)
    {
        if (card is null)
            return;

        SelectedCard = card;
        OnPropertyChanged(nameof(HasSelectedCard));
        Quantity = 1;

        if (IsCologneMode)
        {
            OnPropertyChanged(nameof(ConfirmSummaryPriceText));
            OnPropertyChanged(nameof(CanConfirm));
            ConfirmSelectionCommand.NotifyCanExecuteChanged();
            return;
        }

        if (openQualityModalIfMultiple && card.Dto.Qualities.Count > 1 && _interactions is not null)
        {
            var picked = await _interactions.ShowModalAsync<EssenceQualityPickerViewModel, SalesEssenceQualityDto>(
                "انتخاب کیفیت اسانس",
                done => new EssenceQualityPickerViewModel(card.Dto, done),
                InteractionContentLayout.FormShell);
            if (picked.IsAccepted && picked.Value is not null)
                SelectedQuality = picked.Value;
        }
        else
        {
            SelectedQuality = card.Dto.Qualities.FirstOrDefault(q => q.AvailableGrams > 0m) ?? card.Dto.Qualities.FirstOrDefault();
        }

        OnPropertyChanged(nameof(SelectedQualityLabel));
        await RefreshEssencePreviewAsync();
    }

    [RelayCommand]
    private async Task ChangeQualityAsync()
    {
        if (SelectedCard is null || _interactions is null || SelectedCard.Dto.Qualities.Count == 0)
            return;

        var picked = await _interactions.ShowModalAsync<EssenceQualityPickerViewModel, SalesEssenceQualityDto>(
            "انتخاب کیفیت اسانس",
            done => new EssenceQualityPickerViewModel(SelectedCard.Dto, done),
            InteractionContentLayout.FormShell);

        if (picked.IsAccepted && picked.Value is not null)
        {
            SelectedQuality = picked.Value;
            OnPropertyChanged(nameof(SelectedQualityLabel));
            await RefreshEssencePreviewAsync();
        }
    }

    private async Task RefreshEssencePreviewAsync()
    {
        if (_previewQuery is null || SelectedQuality is null || SelectedBottle is null)
        {
            Concentrations = [];
            SelectedConcentration = null;
            OnPropertyChanged(nameof(CanConfirm));
            ConfirmSelectionCommand.NotifyCanExecuteChanged();
            return;
        }

        PreviewError = null;
        var preview = await _previewQuery.HandleAsync(
            new CalculatePerfumeSalePreviewQuery(SelectedQuality.CatalogItemId, SelectedBottle.Dto.CatalogItemId, Quantity),
            CancellationToken.None);

        if (!preview.IsSuccess || preview.Value is null)
        {
            PreviewError = preview.Error?.Message ?? "محاسبهٔ قیمت انجام نشد.";
            Concentrations = [];
            SelectedConcentration = null;
        }
        else
        {
            Concentrations = preview.Value.Concentrations.Select(c => new SalesConcentrationItem(c)).ToList();
            SelectedConcentration = Concentrations.FirstOrDefault(c => c.Dto.Percentage == 60m && c.IsAvailable)
                                    ?? Concentrations.FirstOrDefault(c => c.IsAvailable)
                                    ?? Concentrations.FirstOrDefault();
        }

        OnPropertyChanged(nameof(ConfirmSummaryPriceText));
        OnPropertyChanged(nameof(CanConfirm));
        ConfirmSelectionCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void SelectConcentration(SalesConcentrationItem? item)
    {
        if (item is not null && item.IsAvailable)
            SelectedConcentration = item;
    }

    [RelayCommand]
    private void IncreaseQuantity() => Quantity++;

    [RelayCommand]
    private void DecreaseQuantity()
    {
        if (Quantity > 1)
            Quantity--;
    }

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void ConfirmSelection()
    {
        if (SelectedCard is null)
            return;

        if (IsCologneMode)
        {
            _accept?.Invoke(new SalesInvoiceLineInputDto(
                SelectedCard.Dto.PrimaryCatalogItemId,
                SelectedCard.Title,
                "عدد",
                Quantity,
                SelectedCard.Dto.MinPriceRials,
                SalesLineKind.Cologne));
            return;
        }

        if (SelectedQuality is null || SelectedBottle is null || SelectedConcentration is null)
            return;

        var title = $"{SelectedCard.Title} {SelectedQuality.Quality} • {SelectedBottle.Title} • {SelectedConcentration.Title}";
        _accept?.Invoke(new SalesInvoiceLineInputDto(
            SelectedQuality.CatalogItemId,
            title,
            "عدد",
            Quantity,
            SelectedConcentration.Dto.UnitPriceRials,
            SalesLineKind.PerfumeSingle,
            BottleCatalogItemId: SelectedBottle.Dto.CatalogItemId,
            BottleCount: Quantity,
            FixativeMl: SelectedConcentration.Dto.RequiredFixativeMl * Quantity));
    }

    partial void LoadDesignData();
}

public sealed partial class SalesCatalogCardItem(SalesCatalogCardDto dto) : ObservableObject
{
    public SalesCatalogCardDto Dto { get; } = dto;
    [ObservableProperty] private bool isSelected;
    public string Title => Dto.Title;
    public string Brand => Dto.Brand;
    public string FragranceFamily => Dto.FragranceFamily;
    public string? ImageKey => Dto.ImageKey;
    public bool HasImage => Dto.HasImage;
    public string PriceRangeText => $"از {SalesFormatting.FormatTomans(Dto.MinPriceRials)} تومان";
    public string StockText => Dto.Group == SalesCatalogGroup.Essence
        ? $"موجودی: {SalesFormatting.FormatNumber(Dto.TotalAvailableQuantity)} گرم"
        : $"موجودی: {SalesFormatting.FormatNumber(Dto.TotalAvailableQuantity)} عدد";
}

public sealed partial class SalesBottleOptionItem(SalesBottleOptionDto dto) : ObservableObject
{
    public SalesBottleOptionDto Dto { get; } = dto;
    [ObservableProperty] private bool isSelected;
    public string Title => Dto.Title;
    public string VolumeBadgeText => $"{SalesFormatting.FormatNumber(Dto.VolumeMl)} میل";
    public string AvailableBadgeText => $"({SalesFormatting.FormatNumber(Dto.AvailableCount)})";
    public string DisplayLabel => $"{Dto.Title} ({SalesFormatting.FormatNumber(Dto.VolumeMl)} میل • موجودی {SalesFormatting.FormatNumber(Dto.AvailableCount)})";
}

public sealed partial class SalesConcentrationItem(SalesConcentrationPriceDto dto) : ObservableObject
{
    public SalesConcentrationPriceDto Dto { get; } = dto;
    [ObservableProperty] private bool isSelected;
    public string Title => Dto.Title;
    public bool IsAvailable => Dto.IsAvailable;
    public string PriceTomansText => $"{SalesFormatting.FormatTomans(Dto.UnitPriceRials)} تومان";
    public string DetailText => Dto.IsAvailable
        ? $"{SalesFormatting.FormatNumber(Dto.RequiredEssenceGrams)} گرم اسانس + {SalesFormatting.FormatNumber(Dto.RequiredFixativeMl)} میل فیکساتور"
        : Dto.UnavailableReason ?? "ناموجود";
}
