using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class EssenceQualityPickerViewModel : PageViewModelBase
{
    private readonly Action<SalesEssenceQualityDto>? _accept;

    [ObservableProperty] private string essenceTitle = "";
    [ObservableProperty] private string brand = "";
    [ObservableProperty] private IReadOnlyList<SalesEssenceQualityItem> qualities = [];
    [ObservableProperty] private SalesEssenceQualityItem? selectedQuality;

    public EssenceQualityPickerViewModel() => LoadDesignData();

    public EssenceQualityPickerViewModel(
        SalesCatalogCardDto essenceCard,
        Action<SalesEssenceQualityDto> accept)
    {
        _accept = accept;
        EssenceTitle = essenceCard.Title;
        Brand = essenceCard.Brand;
        Qualities = essenceCard.Qualities
            .Select(q => new SalesEssenceQualityItem(q))
            .ToList();
        SelectedQuality = Qualities.FirstOrDefault(q => q.Dto.AvailableGrams > 0m) ?? Qualities.FirstOrDefault();
        IsEmpty = Qualities.Count == 0;
        Loaded = Qualities.Count > 0;
    }

    [RelayCommand]
    private void SelectQuality(SalesEssenceQualityItem? item)
    {
        if (item is null)
            return;
        SelectedQuality = item;
        _accept?.Invoke(item.Dto);
    }

    [RelayCommand]
    private void ConfirmSelection()
    {
        if (SelectedQuality is not null)
            _accept?.Invoke(SelectedQuality.Dto);
    }

    partial void LoadDesignData();
}

public sealed record SalesEssenceQualityItem(SalesEssenceQualityDto Dto)
{
    public string Quality => Dto.Quality;
    public string AvailableGramsText => $"{SalesFormatting.FormatNumber(Dto.AvailableGrams)} گرم";
    public string SalePriceTomansText => $"{SalesFormatting.FormatTomans(Dto.SalePricePerGramRials)} تومان / گرم";
    public bool HasStock => Dto.AvailableGrams > 0m;
}
