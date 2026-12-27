using System.Collections.ObjectModel;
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

public sealed partial class CustomBlendBuilderViewModel : PageViewModelBase
{
    private readonly IQueryHandler<GetSalesBottlesQuery, IReadOnlyList<SalesBottleOptionDto>>? _bottlesQuery;
    private readonly IQueryHandler<SearchSalesCatalogQuery, PagedResult<SalesCatalogCardDto>>? _essencesQuery;
    private readonly IQueryHandler<CalculateCustomBlendPreviewQuery, SalesResult<CustomBlendPreviewDto>>? _previewQuery;
    private readonly IInteractionService? _interactions;
    private readonly Func<Guid, Action<AiFormulaDto>, AiFormulaPickerViewModel>? _aiFormulaFactory;
    private readonly Action<SalesInvoiceLineInputDto>? _accept;
    private bool _initialized;

    [ObservableProperty] private IReadOnlyList<SalesBottleOptionItem> bottles = [];
    [ObservableProperty] private SalesBottleOptionItem? selectedBottle;
    [ObservableProperty] private bool fillWithFixative = true;
    [ObservableProperty] private bool isEssencePickerOpen;
    [ObservableProperty] private string essenceSearchText = "";
    [ObservableProperty] private IReadOnlyList<SalesCatalogCardItem> availableEssences = [];
    [ObservableProperty] private CustomBlendPreviewDto? preview;
    [ObservableProperty] private string? previewError;
    [ObservableProperty] private string customTitle = "عطر دست‌ساز اختصاصی";
    [ObservableProperty] private int quantity = 1;

    public ObservableCollection<CustomBlendIngredientRow> Ingredients { get; } = [];

    public CustomBlendBuilderViewModel() => LoadDesignData();

    public CustomBlendBuilderViewModel(
        IQueryHandler<GetSalesBottlesQuery, IReadOnlyList<SalesBottleOptionDto>> bottlesQuery,
        IQueryHandler<SearchSalesCatalogQuery, PagedResult<SalesCatalogCardDto>> essencesQuery,
        IQueryHandler<CalculateCustomBlendPreviewQuery, SalesResult<CustomBlendPreviewDto>> previewQuery,
        IInteractionService interactions,
        Func<Guid, Action<AiFormulaDto>, AiFormulaPickerViewModel> aiFormulaFactory,
        Action<SalesInvoiceLineInputDto> accept)
    {
        _bottlesQuery = bottlesQuery;
        _essencesQuery = essencesQuery;
        _previewQuery = previewQuery;
        _interactions = interactions;
        _aiFormulaFactory = aiFormulaFactory;
        _accept = accept;
    }

    public bool HasIngredients => Ingredients.Count > 0;
    public IReadOnlyList<CustomBlendIngredientRow> RightIngredients => Ingredients.Where((_, idx) => idx % 2 == 0).ToList();
    public IReadOnlyList<CustomBlendIngredientRow> LeftIngredients => Ingredients.Where((_, idx) => idx % 2 == 1).ToList();
    public decimal BottleVolumeMl => SelectedBottle?.Dto.VolumeMl ?? 50m;
    public decimal TotalEssenceGrams => Preview?.TotalEssenceGrams ?? Ingredients.Sum(x => x.Grams);
    public decimal FixativeMl => Preview?.FixativeMl ?? 0m;
    public string TotalEssenceText => $"{SalesFormatting.FormatNumber(TotalEssenceGrams)} گرم";
    public string FixativeText => $"{SalesFormatting.FormatNumber(FixativeMl)} میل";
    public string BottleCapacitySummaryText => $"شیشه {SalesFormatting.FormatNumber(BottleVolumeMl)} میل • {SalesFormatting.FormatNumber(TotalEssenceGrams)} گرم اسانس";
    public string FixativeButtonText => FillWithFixative ? "✓ پر شده با محلول ادکلن‌ساز" : "🧴 پر کردن ادامه با محلول ادکلن‌ساز";
    public string QuantityText => PersianDigits.FormatNumber(Quantity);
    public string UnitPriceTomansText => Preview is null ? "۰ تومان" : $"{SalesFormatting.FormatTomans(Preview.UnitPriceRials * Quantity)} تومان";
    public IReadOnlyList<string> Warnings => Preview?.Warnings ?? [];
    public bool HasWarnings => Warnings.Count > 0;
    public bool CanConfirm => Ingredients.Count > 0 && Preview is { IsAvailable: true } && SelectedBottle is not null;

    public double EssenceFillHeight => BottleVolumeMl <= 0m ? 0d : Math.Min(126d, (double)(TotalEssenceGrams / BottleVolumeMl) * 126d);
    public double FixativeFillHeight => BottleVolumeMl <= 0m ? 0d : Math.Min(126d - EssenceFillHeight, (double)(FixativeMl / BottleVolumeMl) * 126d);

    public Task InitializeAsync()
    {
        if (_initialized || _bottlesQuery is null || _essencesQuery is null)
            return Task.CompletedTask;
        _initialized = true;
        return RunSafeAsync(async cancellationToken =>
        {
            var bottleList = await _bottlesQuery.HandleAsync(new GetSalesBottlesQuery(), cancellationToken);
            Bottles = bottleList.Select(b => new SalesBottleOptionItem(b)).ToList();
            SelectedBottle = Bottles.FirstOrDefault(b => b.Dto.AvailableCount > 0m) ?? Bottles.FirstOrDefault();

            var essences = await _essencesQuery.HandleAsync(
                new SearchSalesCatalogQuery(SalesCatalogGroup.Essence, new PageRequest(1, 20), EssenceSearchText),
                cancellationToken);
            AvailableEssences = essences.Items.Select(x => new SalesCatalogCardItem(x)).ToList();
        }, "اطلاعات ترکیب دست‌ساز بارگذاری نشد.", "دوباره تلاش کنید.");
    }

    partial void OnEssenceSearchTextChanged(string value)
    {
        if (_initialized && _essencesQuery is not null)
            _ = SearchEssencesAsync();
    }

    partial void OnSelectedBottleChanged(SalesBottleOptionItem? value)
    {
        foreach (var bottle in Bottles)
            bottle.IsSelected = ReferenceEquals(bottle, value);

        OnPropertyChanged(nameof(BottleVolumeMl));
        OnPropertyChanged(nameof(BottleCapacitySummaryText));
        if (_initialized)
            _ = RefreshPreviewAsync();
    }

    partial void OnFillWithFixativeChanged(bool value)
    {
        OnPropertyChanged(nameof(FixativeButtonText));
        if (_initialized)
            _ = RefreshPreviewAsync();
    }

    partial void OnQuantityChanged(int value)
    {
        OnPropertyChanged(nameof(QuantityText));
        OnPropertyChanged(nameof(UnitPriceTomansText));
        if (_initialized)
            _ = RefreshPreviewAsync();
    }

    [RelayCommand]
    private void SelectBottle(SalesBottleOptionItem? bottle)
    {
        if (bottle is not null)
            SelectedBottle = bottle;
    }

    [RelayCommand]
    private void ToggleEssencePicker() => IsEssencePickerOpen = !IsEssencePickerOpen;

    [RelayCommand]
    private void ToggleFixative() => FillWithFixative = !FillWithFixative;

    [RelayCommand]
    private void IncreaseQuantity() => Quantity++;

    [RelayCommand]
    private void DecreaseQuantity()
    {
        if (Quantity > 1)
            Quantity--;
    }

    private async Task SearchEssencesAsync()
    {
        if (_essencesQuery is null)
            return;
        try
        {
            await Task.Delay(250);
            var essences = await _essencesQuery.HandleAsync(
                new SearchSalesCatalogQuery(SalesCatalogGroup.Essence, new PageRequest(1, 20), EssenceSearchText),
                CancellationToken.None);
            AvailableEssences = essences.Items.Select(x => new SalesCatalogCardItem(x)).ToList();
        }
        catch
        {
            // Keep existing list on transient cancel
        }
    }

    [RelayCommand]
    private async Task OpenAiFormulasAsync()
    {
        if (_interactions is null || _aiFormulaFactory is null || SelectedBottle is null)
            return;

        var result = await _interactions.ShowModalAsync<AiFormulaPickerViewModel, AiFormulaDto>(
            "فرمول‌های پیش‌ساختهٔ هوش مصنوعی",
            done => _aiFormulaFactory(SelectedBottle.Dto.CatalogItemId, done),
            InteractionContentLayout.FormShell);

        if (!result.IsAccepted || result.Value is null)
            return;

        Ingredients.Clear();
        CustomTitle = $"ترکیب AI: {result.Value.Title}";
        foreach (var ing in result.Value.Ingredients)
            AddOrMergeIngredient(ing.CatalogItemId, ing.EssenceTitle, ing.Quality, ing.SuggestedGrams);

        await RefreshPreviewAsync();
    }

    [RelayCommand]
    private async Task AddEssenceAsync(SalesCatalogCardItem? card)
    {
        if (card is null)
            return;

        SalesEssenceQualityDto? quality;
        if (card.Dto.Qualities.Count > 1 && _interactions is not null)
        {
            var picked = await _interactions.ShowModalAsync<EssenceQualityPickerViewModel, SalesEssenceQualityDto>(
                "انتخاب کیفیت اسانس",
                done => new EssenceQualityPickerViewModel(card.Dto, done),
                InteractionContentLayout.FormShell);
            if (!picked.IsAccepted || picked.Value is null)
                return;
            quality = picked.Value;
        }
        else
        {
            quality = card.Dto.Qualities.FirstOrDefault(q => q.AvailableGrams > 0m) ?? card.Dto.Qualities.FirstOrDefault();
        }

        if (quality is null)
            return;

        AddOrMergeIngredient(quality.CatalogItemId, card.Title, quality.Quality, 10m);
        await RefreshPreviewAsync();
    }

    private void AddOrMergeIngredient(Guid catalogItemId, string title, string quality, decimal grams)
    {
        var existing = Ingredients.FirstOrDefault(x => x.CatalogItemId == catalogItemId);
        if (existing is not null)
        {
            existing.Grams += grams;
            return;
        }

        var row = new CustomBlendIngredientRow(catalogItemId, title, quality, grams);
        row.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(CustomBlendIngredientRow.Grams) && _initialized)
                _ = RefreshPreviewAsync();
        };
        Ingredients.Add(row);
        OnPropertyChanged(nameof(HasIngredients));
        OnPropertyChanged(nameof(RightIngredients));
        OnPropertyChanged(nameof(LeftIngredients));
        IsEssencePickerOpen = false;
    }

    [RelayCommand]
    private async Task IncreaseIngredientAsync(CustomBlendIngredientRow? row)
    {
        if (row is null)
            return;
        row.Grams += 5m;
        await RefreshPreviewAsync();
    }

    [RelayCommand]
    private async Task DecreaseIngredientAsync(CustomBlendIngredientRow? row)
    {
        if (row is null)
            return;
        if (row.Grams <= 5m)
        {
            await RemoveIngredientAsync(row);
            return;
        }
        row.Grams -= 5m;
        await RefreshPreviewAsync();
    }

    [RelayCommand]
    private async Task RemoveIngredientAsync(CustomBlendIngredientRow? row)
    {
        if (row is null || !Ingredients.Remove(row))
            return;
        OnPropertyChanged(nameof(HasIngredients));
        OnPropertyChanged(nameof(RightIngredients));
        OnPropertyChanged(nameof(LeftIngredients));
        await RefreshPreviewAsync();
    }

    private async Task RefreshPreviewAsync()
    {
        if (_previewQuery is null || SelectedBottle is null || Ingredients.Count == 0)
        {
            Preview = null;
            PreviewError = null;
            NotifyPreviewChanged();
            return;
        }

        var inputs = Ingredients
            .Select(x => new CustomBlendIngredientInputDto(x.CatalogItemId, x.Quality, x.Grams))
            .ToList();

        var res = await _previewQuery.HandleAsync(
            new CalculateCustomBlendPreviewQuery(SelectedBottle.Dto.CatalogItemId, inputs, FillWithFixative, Quantity),
            CancellationToken.None);

        if (!res.IsSuccess || res.Value is null)
        {
            Preview = null;
            PreviewError = res.Error?.Message ?? "محاسبهٔ ترکیب انجام نشد.";
        }
        else
        {
            Preview = res.Value;
            PreviewError = null;
        }

        NotifyPreviewChanged();
    }

    private void NotifyPreviewChanged()
    {
        OnPropertyChanged(nameof(TotalEssenceGrams));
        OnPropertyChanged(nameof(FixativeMl));
        OnPropertyChanged(nameof(TotalEssenceText));
        OnPropertyChanged(nameof(FixativeText));
        OnPropertyChanged(nameof(BottleCapacitySummaryText));
        OnPropertyChanged(nameof(UnitPriceTomansText));
        OnPropertyChanged(nameof(Warnings));
        OnPropertyChanged(nameof(HasWarnings));
        OnPropertyChanged(nameof(CanConfirm));
        OnPropertyChanged(nameof(EssenceFillHeight));
        OnPropertyChanged(nameof(FixativeFillHeight));
        ConfirmSelectionCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void ConfirmSelection()
    {
        if (Preview is null || SelectedBottle is null || Ingredients.Count == 0)
            return;

        var summary = string.Join(" + ", Ingredients.Select(x => $"{x.Title} {SalesFormatting.FormatNumber(x.Grams)}g"));
        var lineTitle = $"{CustomTitle} ({summary}) • {SelectedBottle.Title}";
        var inputs = Ingredients.Select(x => new CustomBlendIngredientInputDto(x.CatalogItemId, x.Quality, x.Grams)).ToList();

        _accept?.Invoke(new SalesInvoiceLineInputDto(
            Ingredients[0].CatalogItemId,
            lineTitle,
            "عدد",
            Quantity,
            Preview.UnitPriceRials,
            SalesLineKind.PerfumeCustomBlend,
            BottleCatalogItemId: SelectedBottle.Dto.CatalogItemId,
            BottleCount: Quantity,
            FixativeMl: Preview.FixativeMl * Quantity,
            BlendIngredients: inputs));
    }

    partial void LoadDesignData();
}

public sealed partial class CustomBlendIngredientRow : ObservableObject
{
    public CustomBlendIngredientRow(Guid catalogItemId, string title, string quality, decimal grams)
    {
        CatalogItemId = catalogItemId;
        Title = title;
        Quality = quality;
        this.grams = grams;
    }

    public Guid CatalogItemId { get; }
    public string Title { get; }
    public string Quality { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GramsText))]
    private decimal grams;

    public string GramsText => $"{SalesFormatting.FormatNumber(Grams)} گرم";
}
