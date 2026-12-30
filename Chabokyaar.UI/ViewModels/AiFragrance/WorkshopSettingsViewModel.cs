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

namespace Chabokyaar.UI.ViewModels.AiFragrance;

public sealed partial class WorkshopSettingsViewModel : PageViewModelBase, INavigationAware, IDirtyState
{
    private readonly IQueryHandler<GetWorkshopSettingsQuery, WorkshopSettingsDto>? _query;
    private readonly ICommandHandler<SaveWorkshopSettingsCommand, AiFragranceResult<WorkshopSettingsDto>>? _saveCommand;
    private readonly ICommandHandler<ResetWorkshopSettingsCommand, AiFragranceResult<WorkshopSettingsDto>>? _resetCommand;
    private readonly IConfirmationService? _confirm;
    private readonly IToastService? _toast;

    private bool _isDirty;
    private bool _suppressDirty;

    [ObservableProperty] private decimal defaultBottleGrams = 30m;
    [ObservableProperty] private decimal defaultConcentrationPercent = 60m;
    [ObservableProperty] private int shareStepPercent = 5;
    [ObservableProperty] private int maxEssencesInBlend = 4;
    [ObservableProperty] private SearchSpeedMode searchSpeed = SearchSpeedMode.Balanced;
    [ObservableProperty] private ProposalVarietyMode proposalVariety = ProposalVarietyMode.BalancedVariety;
    [ObservableProperty] private bool isOfflineDatabaseReady = true;
    [ObservableProperty] private int referencePerfumeCount = 12;
    [ObservableProperty] private int referencePerfumesWithImageCount = 10;

    public ObservableCollection<ChipOptionItem> BottleChips { get; } = [];
    public ObservableCollection<ChipOptionItem> ConcentrationChips { get; } = [];
    public ObservableCollection<ChipOptionItem> StepChips { get; } = [];
    public ObservableCollection<ChipOptionItem> MaxEssencesChips { get; } = [];
    public ObservableCollection<ChipOptionItem> SpeedChips { get; } = [];
    public ObservableCollection<ChipOptionItem> VarietyChips { get; } = [];

    public WorkshopSettingsViewModel()
    {
        InitChips();
        if (DesignMode.IsInDesign)
            LoadDesignData();
    }

    public WorkshopSettingsViewModel(
        IQueryHandler<GetWorkshopSettingsQuery, WorkshopSettingsDto> query,
        ICommandHandler<SaveWorkshopSettingsCommand, AiFragranceResult<WorkshopSettingsDto>> saveCommand,
        ICommandHandler<ResetWorkshopSettingsCommand, AiFragranceResult<WorkshopSettingsDto>> resetCommand,
        IConfirmationService confirm,
        IToastService toast)
    {
        _query = query;
        _saveCommand = saveCommand;
        _resetCommand = resetCommand;
        _confirm = confirm;
        _toast = toast;
        InitChips();
    }

    public bool HasUnsavedChanges => _isDirty;
    public string UnsavedChangesDescription => "تغییرات تنظیمات کارگاه ذخیره نشده است.";

    private void InitChips()
    {
        BottleChips.Clear();
        foreach (var b in new[] { 20m, 30m, 50m, 100m })
            BottleChips.Add(new(b.ToString("0"), $"{PersianDigits.FormatQuantity(b)} گرم", b));

        ConcentrationChips.Clear();
        foreach (var c in new[] { 20m, 40m, 60m, 80m, 100m })
            ConcentrationChips.Add(new(c.ToString("0"), $"{PersianDigits.FormatQuantity(c)}٪", c));

        StepChips.Clear();
        StepChips.Add(new("5", "۵٪", 5));
        StepChips.Add(new("10", "۱۰٪", 10));

        MaxEssencesChips.Clear();
        foreach (var m in new[] { 2, 3, 4, 5 })
            MaxEssencesChips.Add(new(m.ToString(), $"{PersianDigits.FormatNumber(m)} اسانس", m));

        SpeedChips.Clear();
        SpeedChips.Add(new("Fast", "فوری", SearchSpeedMode.Fast));
        SpeedChips.Add(new("Balanced", "متعادل و دقیق", SearchSpeedMode.Balanced));
        SpeedChips.Add(new("Deep", "جستجوی عمیق‌تر", SearchSpeedMode.Deep));

        VarietyChips.Clear();
        VarietyChips.Add(new("Close", "نزدیک به هم", ProposalVarietyMode.Close));
        VarietyChips.Add(new("BalancedVariety", "متنوع", ProposalVarietyMode.BalancedVariety));
        VarietyChips.Add(new("Distinct", "کاملاً متفاوت", ProposalVarietyMode.Distinct));
    }

    public Task OnNavigatedToAsync() => LoadAsync();

    public Task OnNavigatedFromAsync() => Task.CompletedTask;

    private async Task LoadAsync()
    {
        await RunSafeAsync(async ct =>
        {
            if (_query is null)
            {
                LoadDesignData();
                return;
            }

            var dto = await _query.HandleAsync(new GetWorkshopSettingsQuery(), ct);
            ApplyDto(dto);
            IsEmpty = false;
        },
        errorWhat: "بارگذاری تنظیمات کارگاه انجام نشد.",
        errorActionHint: "دوباره تلاش کنید.");
    }

    private void ApplyDto(WorkshopSettingsDto dto)
    {
        _suppressDirty = true;
        try
        {
            DefaultBottleGrams = dto.DefaultBottleGrams;
            DefaultConcentrationPercent = dto.DefaultConcentrationPercent;
            ShareStepPercent = dto.ShareStepPercent;
            MaxEssencesInBlend = dto.MaxEssencesInBlend;
            SearchSpeed = dto.SearchSpeed;
            ProposalVariety = dto.ProposalVariety;
            IsOfflineDatabaseReady = dto.IsOfflineDatabaseReady;
            ReferencePerfumeCount = dto.ReferencePerfumeCount;
            ReferencePerfumesWithImageCount = dto.ReferencePerfumesWithImageCount;
            SyncChipSelections();
            _isDirty = false;
        }
        finally
        {
            _suppressDirty = false;
        }
    }

    private void SyncChipSelections()
    {
        foreach (var c in BottleChips) c.IsSelected = c.Tag is decimal d && d == DefaultBottleGrams;
        foreach (var c in ConcentrationChips) c.IsSelected = c.Tag is decimal d && d == DefaultConcentrationPercent;
        foreach (var c in StepChips) c.IsSelected = c.Tag is int s && s == ShareStepPercent;
        foreach (var c in MaxEssencesChips) c.IsSelected = c.Tag is int m && m == MaxEssencesInBlend;
        foreach (var c in SpeedChips) c.IsSelected = c.Tag is SearchSpeedMode sp && sp == SearchSpeed;
        foreach (var c in VarietyChips) c.IsSelected = c.Tag is ProposalVarietyMode v && v == ProposalVariety;
    }

    [RelayCommand]
    private void SelectBottle(ChipOptionItem? chip)
    {
        if (chip?.Tag is decimal v) { DefaultBottleGrams = v; MarkDirty(); }
    }

    [RelayCommand]
    private void SelectConcentration(ChipOptionItem? chip)
    {
        if (chip?.Tag is decimal v) { DefaultConcentrationPercent = v; MarkDirty(); }
    }

    [RelayCommand]
    private void SelectStep(ChipOptionItem? chip)
    {
        if (chip?.Tag is int v) { ShareStepPercent = v; MarkDirty(); }
    }

    [RelayCommand]
    private void SelectMaxEssences(ChipOptionItem? chip)
    {
        if (chip?.Tag is int v) { MaxEssencesInBlend = v; MarkDirty(); }
    }

    [RelayCommand]
    private void SelectSpeed(ChipOptionItem? chip)
    {
        if (chip?.Tag is SearchSpeedMode v) { SearchSpeed = v; MarkDirty(); }
    }

    [RelayCommand]
    private void SelectVariety(ChipOptionItem? chip)
    {
        if (chip?.Tag is ProposalVarietyMode v) { ProposalVariety = v; MarkDirty(); }
    }

    private void MarkDirty()
    {
        if (!_suppressDirty)
            _isDirty = true;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (_saveCommand is null)
            return;

        await RunSafeAsync(async ct =>
        {
            var input = new WorkshopSettingsInputDto(
                DefaultBottleGrams,
                DefaultConcentrationPercent,
                ShareStepPercent,
                MaxEssencesInBlend,
                SearchSpeed,
                ProposalVariety);

            var result = await _saveCommand.HandleAsync(new SaveWorkshopSettingsCommand(input), ct);
            if (!result.IsSuccess || result.Value is null)
            {
                Error = new PageError(
                    "ذخیره تنظیمات انجام نشد.",
                    result.Error?.Message ?? "مقادیر تنظیمات معتبر نیست.",
                    result.Error?.ActionHint ?? "مقادیر را بررسی کنید.");
                return;
            }

            ApplyDto(result.Value);
            _toast?.ShowSuccess("تنظیمات کارگاه ذخیره شد.");
        },
        errorWhat: "ذخیره تنظیمات کارگاه انجام نشد.",
        errorActionHint: "دوباره تلاش کنید.");
    }

    [RelayCommand]
    private async Task ResetToDefaultsAsync()
    {
        if (_resetCommand is null)
            return;

        if (_confirm is not null)
        {
            var ok = await _confirm.ConfirmMediumRiskAsync(
                "بازگشت به تنظیمات پیش‌فرض",
                "همه پیش‌فرض‌های شیشه، غلظت و سبک پیشنهاددهی به حالت کارخانه برمی‌گردد.");
            if (!ok)
                return;
        }

        await RunSafeAsync(async ct =>
        {
            var result = await _resetCommand.HandleAsync(new ResetWorkshopSettingsCommand(), ct);
            if (result.IsSuccess && result.Value is not null)
            {
                ApplyDto(result.Value);
                _toast?.ShowSuccess("تنظیمات به پیش‌فرض کارگاه بازگشت.");
            }
        },
        errorWhat: "بازگردانی تنظیمات انجام نشد.",
        errorActionHint: "دوباره تلاش کنید.");
    }

    partial void LoadDesignData();
}
