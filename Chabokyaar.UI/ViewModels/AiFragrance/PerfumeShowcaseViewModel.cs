using System.Collections.ObjectModel;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Chabokyaar.Application.Modules.AiFragrance.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using Chabokyaar.UI.Views.Components;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.AiFragrance.Domain;

namespace Chabokyaar.UI.ViewModels.AiFragrance;

public sealed partial class PerfumeShowcaseViewModel : PagedPageViewModelBase<PerfumeShowcaseCardDto>
{
    private readonly IQueryHandler<GetPerfumeShowcaseQuery, PagedResult<PerfumeShowcaseCardDto>>? _query;
    private readonly IQueryHandler<GetPerfumeShowcaseFilterOptionsQuery, PerfumeShowcaseFilterOptionsDto>? _filtersQuery;
    private readonly INavigationService? _navigation;
    private bool _filtersLoaded;

    [ObservableProperty] private bool popularWithImageOnly = true;
    [ObservableProperty] private bool inStockOnly;
    [ObservableProperty] private string tagFilterInput = string.Empty;

    public ObservableCollection<TagChipItem> ActiveFilterTags { get; } = [];
    public ObservableCollection<TagChipItem> FilterSuggestions { get; } = [];
    public ObservableCollection<ChipOptionItem> GenderFilterChips { get; } = [];

    public PerfumeShowcaseViewModel()
    {
        InitGenderChips();
        if (DesignMode.IsInDesign)
            LoadDesignData();
    }

    public PerfumeShowcaseViewModel(
        IQueryHandler<GetPerfumeShowcaseQuery, PagedResult<PerfumeShowcaseCardDto>> query,
        IQueryHandler<GetPerfumeShowcaseFilterOptionsQuery, PerfumeShowcaseFilterOptionsDto> filtersQuery,
        INavigationService navigation)
    {
        _query = query;
        _filtersQuery = filtersQuery;
        _navigation = navigation;
        InitGenderChips();
    }

    private void InitGenderChips()
    {
        GenderFilterChips.Clear();
        GenderFilterChips.Add(new("All", "همه", null, true));
        GenderFilterChips.Add(new("Male", "مردانه", Gender.Male));
        GenderFilterChips.Add(new("Female", "زنانه", Gender.Female));
        GenderFilterChips.Add(new("Unisex", "اسپرت", Gender.Unisex));
    }

    public override async Task OnNavigatedToAsync()
    {
        if (!_filtersLoaded && _filtersQuery is not null)
        {
            var opts = await _filtersQuery.HandleAsync(new GetPerfumeShowcaseFilterOptionsQuery(), CancellationToken.None);
            FilterSuggestions.Clear();
            foreach (var b in opts.Brands)
                FilterSuggestions.Add(new($"brand:{b}", b, "برند", b));
            foreach (var n in opts.Notes)
                FilterSuggestions.Add(new($"note:{n.Slug}", n.TitleFa, "نت", n.Slug));
            foreach (var a in opts.Accords)
                FilterSuggestions.Add(new($"accord:{a.Slug}", a.TitleFa, "آکورد", a.Slug));
            _filtersLoaded = true;
        }

        await base.OnNavigatedToAsync();
    }

    protected override Task<PagedResult<PerfumeShowcaseCardDto>> FetchPageAsync(PageRequest request, CancellationToken cancellationToken)
    {
        if (_query is null)
            return Task.FromResult(new PagedResult<PerfumeShowcaseCardDto>([], 0, 1, 25));

        var brands = ActiveFilterTags.Where(t => t.Key.StartsWith("brand:", StringComparison.Ordinal)).Select(t => t.Label).ToList();
        var notes = ActiveFilterTags.Where(t => t.Key.StartsWith("note:", StringComparison.Ordinal)).Select(t => (string)t.Tag!).ToList();
        var accords = ActiveFilterTags.Where(t => t.Key.StartsWith("accord:", StringComparison.Ordinal)).Select(t => (string)t.Tag!).ToList();
        var gender = GenderFilterChips.FirstOrDefault(c => c.IsSelected)?.Tag as Gender?;

        return _query.HandleAsync(
            new GetPerfumeShowcaseQuery(
                Page: request,
                Brands: brands.Count > 0 ? brands : null,
                NoteSlugs: notes.Count > 0 ? notes : null,
                AccordSlugs: accords.Count > 0 ? accords : null,
                PopularWithImageOnly: PopularWithImageOnly,
                InStockOnly: InStockOnly,
                GenderFilter: gender),
            cancellationToken);
    }

    partial void OnPopularWithImageOnlyChanged(bool value) => _ = RefreshAsync();
    partial void OnInStockOnlyChanged(bool value) => _ = RefreshAsync();

    [RelayCommand]
    private void SelectGenderFilter(ChipOptionItem? chip) => _ = RefreshAsync();

    [RelayCommand]
    private void AddFilterTag(object? payload)
    {
        TagChipItem? item = payload switch
        {
            TagChipItem tag => tag,
            string text when !string.IsNullOrWhiteSpace(text) =>
                FilterSuggestions.FirstOrDefault(s => s.Label.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase)),
            _ => null
        };

        if (item is null || ActiveFilterTags.Any(t => t.Key == item.Key))
            return;

        ActiveFilterTags.Add(item);
        _ = RefreshAsync();
    }

    [RelayCommand]
    private void RemoveFilterTag(TagChipItem? item)
    {
        if (item is null)
            return;

        ActiveFilterTags.Remove(item);
        _ = RefreshAsync();
    }

    [RelayCommand]
    private Task OpenDetailAsync(PerfumeShowcaseCardDto? card)
    {
        if (card is null || _navigation is null)
            return Task.CompletedTask;

        return _navigation.NavigateToAsync("ai-fragrance/perfume-detail", new PerfumeDetailIntent(card.PerfumeId));
    }

    [RelayCommand]
    private Task OpenWizardAsync() =>
        _navigation is null ? Task.CompletedTask : _navigation.NavigateToAsync("ai-fragrance/wizard");

    partial void LoadDesignData();
}
