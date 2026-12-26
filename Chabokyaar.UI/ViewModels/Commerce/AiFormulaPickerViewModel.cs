using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class AiFormulaPickerViewModel : PageViewModelBase
{
    private readonly IQueryHandler<SearchAiFormulasQuery, IReadOnlyList<AiFormulaDto>>? _query;
    private readonly Guid _bottleCatalogItemId;
    private readonly Action<AiFormulaDto>? _accept;
    private bool _initialized;

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private IReadOnlyList<AiFormulaCardItem> formulas = [];
    [ObservableProperty] private AiFormulaCardItem? selectedFormula;

    public AiFormulaPickerViewModel() => LoadDesignData();

    public AiFormulaPickerViewModel(
        Guid bottleCatalogItemId,
        IQueryHandler<SearchAiFormulasQuery, IReadOnlyList<AiFormulaDto>> query,
        Action<AiFormulaDto> accept)
    {
        _bottleCatalogItemId = bottleCatalogItemId;
        _query = query;
        _accept = accept;
    }

    public Task InitializeAsync()
    {
        if (_initialized || _query is null)
            return Task.CompletedTask;
        _initialized = true;
        return SearchAsync(debounce: false);
    }

    partial void OnSearchTextChanged(string value)
    {
        if (_initialized)
            _ = SearchAsync(debounce: true);
    }

    [RelayCommand]
    private Task RetryAsync() => SearchAsync(debounce: false);

    private Task SearchAsync(bool debounce)
    {
        if (_query is null)
            return Task.CompletedTask;

        var term = SearchText;
        return RunSafeAsync(async cancellationToken =>
        {
            if (debounce)
                await Task.Delay(260, cancellationToken);

            var list = await _query.HandleAsync(new SearchAiFormulasQuery(_bottleCatalogItemId, term), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            Formulas = list.Select(f => new AiFormulaCardItem(f)).ToList();
            SelectedFormula = Formulas.FirstOrDefault(f => f.IsAvailable) ?? Formulas.FirstOrDefault();
            IsEmpty = Formulas.Count == 0;
        }, "فرمول‌های هوشمند بارگذاری نشدند.", "دوباره تلاش کنید.", emptyIsLoaded: false);
    }

    [RelayCommand]
    private void SelectFormula(AiFormulaCardItem? item)
    {
        if (item is null || !item.IsAvailable)
            return;
        SelectedFormula = item;
        _accept?.Invoke(item.Dto);
    }

    [RelayCommand]
    private void ConfirmSelection()
    {
        if (SelectedFormula is not null && SelectedFormula.IsAvailable)
            _accept?.Invoke(SelectedFormula.Dto);
    }

    partial void LoadDesignData();
}

public sealed record AiFormulaCardItem(AiFormulaDto Dto)
{
    public string Title => Dto.Title;
    public string Description => Dto.Description;
    public bool IsAvailable => Dto.IsAvailable;
    public string AvailabilityText => Dto.IsAvailable ? "موجودی کامل" : "کمبود موجودی";
    public string IngredientsSummary => string.Join(" + ", Dto.Ingredients.Select(i => $"{i.EssenceTitle} ({SalesFormatting.FormatNumber(i.SuggestedGrams)} گرم)"));
}
