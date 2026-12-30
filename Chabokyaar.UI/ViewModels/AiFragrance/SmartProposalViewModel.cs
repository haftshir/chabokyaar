using System.Collections.ObjectModel;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.AiFragrance.Commands;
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

public sealed partial class SmartProposalViewModel : PageViewModelBase, INavigationAware<ProposalWizardIntent>
{
    private readonly IQueryHandler<GetSmartProposalBootstrapQuery, SmartProposalBootstrapDto>? _bootstrapQuery;
    private readonly IQueryHandler<SearchSmartBlendsQuery, AiFragranceResult<SmartBlendSearchResultDto>>? _searchQuery;
    private readonly ICommandHandler<SaveCustomerFormulaCommand, AiFragranceResult<CustomerFormulaRowDto>>? _saveCommand;
    private readonly INavigationService? _navigation;
    private readonly IInteractionService? _interactions;
    private readonly IToastService? _toast;
    private readonly IModuleEventBus? _events;

    private int? _basePerfumeId;

    [ObservableProperty] private string? basePerfumeBannerText;
    [ObservableProperty] private bool hasBasePerfume;
    [ObservableProperty] private decimal bottleGrams = 30m;
    [ObservableProperty] private decimal concentrationPercent = 60m;
    [ObservableProperty] private string excludedAccordInput = string.Empty;
    [ObservableProperty] private bool showExcludedAccordsPanel;
    [ObservableProperty] private BlendProposalCardDto? heroProposal;
    [ObservableProperty] private string? emptyResultReason;
    [ObservableProperty] private bool hasProposals;

    public ObservableCollection<ChipOptionItem> GenderChips { get; } = [];
    public ObservableCollection<ChipOptionItem> SeasonChips { get; } = [];
    public ObservableCollection<ChipOptionItem> DaypartChips { get; } = [];
    public ObservableCollection<ChipOptionItem> OccasionChips { get; } = [];
    public ObservableCollection<ChipOptionItem> MoodFamilyChips { get; } = [];
    public ObservableCollection<ChipOptionItem> BottlePresetChips { get; } = [];
    public ObservableCollection<ChipOptionItem> ConcentrationChips { get; } = [];
    public ObservableCollection<TagChipItem> ExcludedAccordTags { get; } = [];
    public ObservableCollection<TagChipItem> AccordSuggestions { get; } = [];
    public ObservableCollection<BlendProposalCardDto> SecondaryProposals { get; } = [];

    public SmartProposalViewModel()
    {
        if (DesignMode.IsInDesign)
            LoadDesignData();
    }

    public SmartProposalViewModel(
        IQueryHandler<GetSmartProposalBootstrapQuery, SmartProposalBootstrapDto> bootstrapQuery,
        IQueryHandler<SearchSmartBlendsQuery, AiFragranceResult<SmartBlendSearchResultDto>> searchQuery,
        ICommandHandler<SaveCustomerFormulaCommand, AiFragranceResult<CustomerFormulaRowDto>> saveCommand,
        INavigationService navigation,
        IInteractionService interactions,
        IToastService toast,
        IModuleEventBus events)
    {
        _bootstrapQuery = bootstrapQuery;
        _searchQuery = searchQuery;
        _saveCommand = saveCommand;
        _navigation = navigation;
        _interactions = interactions;
        _toast = toast;
        _events = events;
    }

    public Task ApplyNavigationIntentAsync(ProposalWizardIntent intent)
    {
        _basePerfumeId = intent.BasePerfumeId;
        BasePerfumeBannerText = string.IsNullOrWhiteSpace(intent.BasePerfumeTitle)
            ? null
            : $"سلیقه و حال‌وهوا بر اساس عطر «{intent.BasePerfumeTitle}» تنظیم شد";
        HasBasePerfume = _basePerfumeId.HasValue;
        return Task.CompletedTask;
    }

    public Task OnNavigatedToAsync() => LoadBootstrapAsync();

    public Task OnNavigatedFromAsync() => Task.CompletedTask;

    private async Task LoadBootstrapAsync()
    {
        await RunSafeAsync(async ct =>
        {
            if (_bootstrapQuery is null)
            {
                LoadDesignData();
                return;
            }

            var dto = await _bootstrapQuery.HandleAsync(new GetSmartProposalBootstrapQuery(_basePerfumeId), ct);
            BottleGrams = dto.Settings.DefaultBottleGrams;
            ConcentrationPercent = dto.Settings.DefaultConcentrationPercent;

            InitStaticChips(dto);

            if (dto.BasePerfume is { } bp)
            {
                BasePerfumeBannerText = $"سلیقه و حال‌وهوا بر اساس عطر «{bp.NameFa}» ({bp.BrandName}) تنظیم شد";
                HasBasePerfume = true;
                ApplyBasePerfumeSelections(bp);
            }
            else
            {
                HasBasePerfume = false;
                BasePerfumeBannerText = null;
            }

            IsEmpty = false;
        },
        errorWhat: "بارگذاری فرم پیشنهاد هوشمند انجام نشد.",
        errorActionHint: "لطفاً دوباره تلاش کنید.");

        if (!HasError)
            await SearchProposalsAsync();
    }

    private void InitStaticChips(SmartProposalBootstrapDto dto)
    {
        GenderChips.Clear();
        GenderChips.Add(new("Male", "مردانه", Gender.Male));
        GenderChips.Add(new("Female", "زنانه", Gender.Female));
        GenderChips.Add(new("Unisex", "اسپرت", Gender.Unisex, isSelected: true));

        SeasonChips.Clear();
        SeasonChips.Add(new("Spring", "بهار", Season.Spring, isSelected: true));
        SeasonChips.Add(new("Summer", "تابستان", Season.Summer));
        SeasonChips.Add(new("Autumn", "پاییز", Season.Autumn));
        SeasonChips.Add(new("Winter", "زمستان", Season.Winter));

        DaypartChips.Clear();
        DaypartChips.Add(new("Day", "روزانه", Daypart.Day, isSelected: true));
        DaypartChips.Add(new("Night", "شب و مهمانی", Daypart.Night));

        OccasionChips.Clear();
        foreach (var occ in dto.AvailableOccasions)
            OccasionChips.Add(new(occ.Occasion.ToString(), occ.TitleFa, occ.Occasion, subtitle: occ.SubtitleFa));

        MoodFamilyChips.Clear();
        foreach (var mf in dto.AvailableMoodFamilies)
            MoodFamilyChips.Add(new(mf.Key, mf.TitleFa, mf));

        BottlePresetChips.Clear();
        foreach (var size in new[] { 20m, 30m, 50m, 100m })
            BottlePresetChips.Add(new(size.ToString("0"), $"{PersianDigits.FormatQuantity(size)} گرم", size, size == BottleGrams));

        ConcentrationChips.Clear();
        foreach (var conc in new[] { 20m, 40m, 60m, 80m, 100m })
            ConcentrationChips.Add(new(conc.ToString("0"), $"{PersianDigits.FormatQuantity(conc)}٪", conc, conc == ConcentrationPercent));

        AccordSuggestions.Clear();
        foreach (var acc in dto.AvailableAccords)
            AccordSuggestions.Add(new(acc.Slug, acc.TitleFa));
    }

    private void ApplyBasePerfumeSelections(BasePerfumeBannerDto bp)
    {
        foreach (var c in GenderChips)
            c.IsSelected = c.Tag is Gender g && g == bp.Gender;
        foreach (var c in SeasonChips)
            c.IsSelected = c.Tag is Season s && s == bp.RecommendedSeason;
        foreach (var c in DaypartChips)
            c.IsSelected = c.Tag is Daypart d && d == bp.RecommendedDaypart;
        foreach (var c in OccasionChips)
            c.IsSelected = c.Tag is Occasion o && bp.SuggestedOccasions.Contains(o);
        foreach (var c in MoodFamilyChips)
        {
            if (c.Tag is MoodFamilyOptionDto mf)
            {
                c.IsSelected = (mf.Family.HasValue && bp.SuggestedFamilies.Contains(mf.Family.Value)) ||
                               (mf.Mood.HasValue && bp.SuggestedMoods.Contains(mf.Mood.Value));
            }
        }
    }

    [RelayCommand]
    private void ClearBasePerfume()
    {
        _basePerfumeId = null;
        HasBasePerfume = false;
        BasePerfumeBannerText = null;
    }

    [RelayCommand]
    private void SelectBottlePreset(ChipOptionItem? chip)
    {
        if (chip?.Tag is decimal size)
            BottleGrams = size;
    }

    [RelayCommand]
    private void SelectConcentration(ChipOptionItem? chip)
    {
        if (chip?.Tag is decimal conc)
            ConcentrationPercent = conc;
    }

    [RelayCommand]
    private void AddExcludedAccord(object? payload)
    {
        TagChipItem? item = payload switch
        {
            TagChipItem tag => tag,
            string text when !string.IsNullOrWhiteSpace(text) =>
                AccordSuggestions.FirstOrDefault(a =>
                    a.Label.Equals(text.Trim(), StringComparison.OrdinalIgnoreCase) ||
                    a.Label.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? new TagChipItem(text.Trim().ToLowerInvariant(), text.Trim()),
            _ => null
        };

        if (item is null || ExcludedAccordTags.Any(t => t.Key == item.Key))
            return;

        ExcludedAccordTags.Add(item);
    }

    [RelayCommand]
    private void RemoveExcludedAccord(TagChipItem? item)
    {
        if (item is not null)
            ExcludedAccordTags.Remove(item);
    }

    [RelayCommand]
    private void ToggleExcludedAccordsPanel() => ShowExcludedAccordsPanel = !ShowExcludedAccordsPanel;

    [RelayCommand]
    private Task OpenWorkbenchDirectAsync() =>
        _navigation is null ? Task.CompletedTask : _navigation.NavigateToAsync("ai-fragrance/workbench");

    [RelayCommand]
    private async Task SearchProposalsAsync()
    {
        if (_searchQuery is null)
            return;

        await RunSafeAsync(async ct =>
        {
            var gender = GenderChips.FirstOrDefault(c => c.IsSelected)?.Tag as Gender?;
            var season = SeasonChips.FirstOrDefault(c => c.IsSelected)?.Tag as Season?;
            var daypart = DaypartChips.FirstOrDefault(c => c.IsSelected)?.Tag as Daypart?;
            var occasions = OccasionChips.Where(c => c.IsSelected && c.Tag is Occasion).Select(c => (Occasion)c.Tag!).ToList();
            var families = MoodFamilyChips
                .Where(c => c.IsSelected && c.Tag is MoodFamilyOptionDto { Family: not null })
                .Select(c => ((MoodFamilyOptionDto)c.Tag!).Family!.Value)
                .Distinct()
                .ToList();
            var moods = MoodFamilyChips
                .Where(c => c.IsSelected && c.Tag is MoodFamilyOptionDto { Mood: not null })
                .Select(c => ((MoodFamilyOptionDto)c.Tag!).Mood!.Value)
                .Distinct()
                .ToList();
            var excluded = ExcludedAccordTags.Select(t => t.Key).ToList();

            var request = new SmartBlendRequestDto(
                Gender: gender,
                Season: season,
                Daypart: daypart,
                TargetOccasions: occasions,
                PreferredFamilies: families,
                TargetMoods: moods,
                BottleGrams: BottleGrams,
                ConcentrationPercent: ConcentrationPercent,
                ExcludedAccordSlugs: excluded,
                BasePerfumeId: _basePerfumeId,
                ProposalCount: 3);

            var wrapped = await _searchQuery.HandleAsync(new SearchSmartBlendsQuery(request), ct);
            if (!wrapped.IsSuccess || wrapped.Value is null)
            {
                HeroProposal = null;
                SecondaryProposals.Clear();
                EmptyResultReason = wrapped.Error?.Message ?? "پیشنهادی یافت نشد.";
                HasProposals = false;
                return;
            }

            var result = wrapped.Value;
            HeroProposal = result.Proposals.FirstOrDefault();
            SecondaryProposals.Clear();
            foreach (var p in result.Proposals.Skip(1))
                SecondaryProposals.Add(p);

            EmptyResultReason = result.EmptyReason;
            HasProposals = HeroProposal is not null;
        },
        errorWhat: "جستجوی پیشنهاد هوشمند انجام نشد.",
        errorActionHint: "محدودیت‌ها یا خط قرمزها را کاهش دهید و دوباره تلاش کنید.");
    }

    [RelayCommand]
    private Task SendProposalToWorkbenchAsync(BlendProposalCardDto? proposal)
    {
        if (proposal is null || _navigation is null)
            return Task.CompletedTask;

        var parts = proposal.Ingredients
            .Select(i => new WorkbenchSeedPart(i.EssencePerfumeId, i.SharePercent))
            .ToList();
        return _navigation.NavigateToAsync(
            "ai-fragrance/workbench",
            new WorkbenchBlendIntent(parts, proposal.BottleGrams, proposal.ConcentrationPercent));
    }

    [RelayCommand]
    private async Task SaveProposalAsync(BlendProposalCardDto? proposal)
    {
        if (proposal is null || _interactions is null || _saveCommand is null)
            return;

        var parts = proposal.Ingredients
            .Select(i => new FormulaPartInputDto(i.EssencePerfumeId, i.SharePercent))
            .ToList();

        var result = await _interactions.ShowModalAsync<SaveFormulaModalViewModel, CustomerFormulaRowDto>(
            "ثبت فرمول در دفترچه",
            done => new SaveFormulaModalViewModel(
                initialTitle: proposal.TitleFa,
                bottleGrams: proposal.BottleGrams,
                concentrationPercent: proposal.ConcentrationPercent,
                totalEssenceGrams: proposal.TotalEssenceGrams,
                fixativeGrams: proposal.FixativeGrams,
                parts: parts,
                saveCommand: _saveCommand,
                complete: done),
            InteractionContentLayout.FormShell);

        if (result.IsAccepted && result.Value is not null)
        {
            _events?.Publish(new CustomerFormulasChanged());
            _toast?.ShowSuccess($"فرمول «{result.Value.Title}» در دفترچه مشتریان ثبت شد.");
        }
    }

    partial void LoadDesignData();
}
