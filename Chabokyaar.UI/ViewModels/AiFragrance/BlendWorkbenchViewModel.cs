using System.Collections.ObjectModel;
using System.ComponentModel;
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

public sealed partial class WorkbenchLineItem : ObservableObject
{
    public WorkbenchLineItem(int essencePerfumeId, string essenceTitleFa, string brandName, int sharePercent, decimal availableGrams)
    {
        EssencePerfumeId = essencePerfumeId;
        EssenceTitleFa = essenceTitleFa;
        BrandName = brandName;
        this.sharePercent = sharePercent;
        AvailableGrams = availableGrams;
    }

    public int EssencePerfumeId { get; }
    public string EssenceTitleFa { get; }
    public string BrandName { get; }
    public decimal AvailableGrams { get; }

    [ObservableProperty] private int sharePercent;
    [ObservableProperty] private decimal grams;
    [ObservableProperty] private bool hasSufficientStock = true;
}

public sealed partial class BlendWorkbenchViewModel : PageViewModelBase, INavigationAware<WorkbenchBlendIntent>, IDirtyState
{
    private readonly IQueryHandler<GetWorkbenchBootstrapQuery, WorkbenchBootstrapDto>? _bootstrapQuery;
    private readonly IQueryHandler<AnalyzeManualBlendQuery, AiFragranceResult<ManualBlendAnalysisDto>>? _analyzeQuery;
    private readonly IQueryHandler<NormalizeWorkbenchSharesQuery, IReadOnlyList<int>>? _normalizeQuery;
    private readonly ICommandHandler<SaveCustomerFormulaCommand, AiFragranceResult<CustomerFormulaRowDto>>? _saveCommand;
    private readonly INavigationService? _navigation;
    private readonly IInteractionService? _interactions;
    private readonly IToastService? _toast;
    private readonly IModuleEventBus? _events;

    private IReadOnlyList<WorkbenchSeedPart>? _pendingParts;
    private Guid? _editingFormulaId;
    private bool _isDirty;
    private bool _suppressAnalysis;

    [ObservableProperty] private decimal bottleGrams = 30m;
    [ObservableProperty] private decimal concentrationPercent = 60m;
    [ObservableProperty] private int shareStepPercent = 5;
    [ObservableProperty] private int maxEssencesInBlend = 4;
    [ObservableProperty] private ShopEssenceOptionDto? selectedEssenceToAdd;
    [ObservableProperty] private ManualBlendAnalysisDto? analysis;
    [ObservableProperty] private bool isBalanced = true;
    [ObservableProperty] private string? balanceWarningFa;
    [ObservableProperty] private string topNotesText = "—";
    [ObservableProperty] private string heartNotesText = "—";
    [ObservableProperty] private string baseNotesText = "—";

    public ObservableCollection<WorkbenchLineItem> Lines { get; } = [];
    public ObservableCollection<ShopEssenceOptionDto> AvailableEssences { get; } = [];
    public ObservableCollection<ChipOptionItem> ConcentrationChips { get; } = [];
    public ObservableCollection<SummaryMetricItem> FooterMetrics { get; } = [];

    public BlendWorkbenchViewModel()
    {
        if (DesignMode.IsInDesign)
            LoadDesignData();
    }

    public BlendWorkbenchViewModel(
        IQueryHandler<GetWorkbenchBootstrapQuery, WorkbenchBootstrapDto> bootstrapQuery,
        IQueryHandler<AnalyzeManualBlendQuery, AiFragranceResult<ManualBlendAnalysisDto>> analyzeQuery,
        IQueryHandler<NormalizeWorkbenchSharesQuery, IReadOnlyList<int>> normalizeQuery,
        ICommandHandler<SaveCustomerFormulaCommand, AiFragranceResult<CustomerFormulaRowDto>> saveCommand,
        INavigationService navigation,
        IInteractionService interactions,
        IToastService toast,
        IModuleEventBus events)
    {
        _bootstrapQuery = bootstrapQuery;
        _analyzeQuery = analyzeQuery;
        _normalizeQuery = normalizeQuery;
        _saveCommand = saveCommand;
        _navigation = navigation;
        _interactions = interactions;
        _toast = toast;
        _events = events;
    }

    public bool HasUnsavedChanges => _isDirty;
    public string UnsavedChangesDescription => "تغییرات ترکیب در میز ترازو هنوز در دفترچه ثبت نشده است.";

    public Task ApplyNavigationIntentAsync(WorkbenchBlendIntent intent)
    {
        _pendingParts = intent.InitialParts;
        _editingFormulaId = intent.EditingFormulaId;
        if (intent.BottleGrams.HasValue && intent.BottleGrams.Value > 0)
            BottleGrams = intent.BottleGrams.Value;
        if (intent.ConcentrationPercent.HasValue && intent.ConcentrationPercent.Value > 0)
            ConcentrationPercent = intent.ConcentrationPercent.Value;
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

            var dto = await _bootstrapQuery.HandleAsync(new GetWorkbenchBootstrapQuery(), ct);
            _suppressAnalysis = true;
            try
            {
                ShareStepPercent = dto.Settings.ShareStepPercent;
                MaxEssencesInBlend = dto.Settings.MaxEssencesInBlend;
                if (_pendingParts is null)
                {
                    BottleGrams = dto.Settings.DefaultBottleGrams;
                    ConcentrationPercent = dto.Settings.DefaultConcentrationPercent;
                }

                ConcentrationChips.Clear();
                foreach (var conc in new[] { 20m, 40m, 60m, 80m, 100m })
                    ConcentrationChips.Add(new(conc.ToString("0"), $"{PersianDigits.FormatQuantity(conc)}٪", conc, conc == ConcentrationPercent));

                AvailableEssences.Clear();
                foreach (var ess in dto.AvailableEssences)
                    AvailableEssences.Add(ess);

                ClearLines();
                if (_pendingParts is { Count: > 0 })
                {
                    foreach (var part in _pendingParts)
                    {
                        var ess = AvailableEssences.FirstOrDefault(e => e.EssencePerfumeId == part.EssencePerfumeId);
                        if (ess is not null)
                            AddLineInternal(ess, part.SharePercent);
                    }
                    _pendingParts = null;
                }
                else if (AvailableEssences.Count >= 2)
                {
                    AddLineInternal(AvailableEssences[0], 60);
                    AddLineInternal(AvailableEssences[1], 40);
                }

                _isDirty = false;
            }
            finally
            {
                _suppressAnalysis = false;
            }

            await AnalyzeNowAsync();
        },
        errorWhat: "بارگذاری میز ترازو انجام نشد.",
        errorActionHint: "لطفاً دوباره تلاش کنید.");
    }

    private void ClearLines()
    {
        foreach (var line in Lines)
            line.PropertyChanged -= OnLinePropertyChanged;
        Lines.Clear();
    }

    private void AddLineInternal(ShopEssenceOptionDto essence, int sharePercent)
    {
        var item = new WorkbenchLineItem(essence.EssencePerfumeId, essence.TitleFa, essence.BrandName, sharePercent, essence.AvailableGrams);
        item.PropertyChanged += OnLinePropertyChanged;
        Lines.Add(item);
    }

    private void OnLinePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WorkbenchLineItem.SharePercent) && !_suppressAnalysis)
        {
            _isDirty = true;
            _ = AnalyzeNowAsync();
        }
    }

    partial void OnBottleGramsChanged(decimal value)
    {
        if (!_suppressAnalysis && value > 0)
        {
            _isDirty = true;
            _ = AnalyzeNowAsync();
        }
    }

    partial void OnConcentrationPercentChanged(decimal value)
    {
        foreach (var chip in ConcentrationChips)
            chip.IsSelected = chip.Tag is decimal d && d == value;

        if (!_suppressAnalysis && value > 0)
        {
            _isDirty = true;
            _ = AnalyzeNowAsync();
        }
    }

    [RelayCommand]
    private void SelectConcentration(ChipOptionItem? chip)
    {
        if (chip?.Tag is decimal conc)
            ConcentrationPercent = conc;
    }

    [RelayCommand]
    private void AddSelectedEssence()
    {
        if (SelectedEssenceToAdd is null)
            return;

        if (Lines.Any(l => l.EssencePerfumeId == SelectedEssenceToAdd.EssencePerfumeId))
        {
            _toast?.Show("این اسانس قبلاً به ترکیب اضافه شده است.", "info");
            return;
        }

        if (Lines.Count >= MaxEssencesInBlend)
        {
            _toast?.Show($"حداکثر {PersianDigits.FormatNumber(MaxEssencesInBlend)} اسانس در هر ترکیب مجاز است.", "info");
            return;
        }

        AddLineInternal(SelectedEssenceToAdd, 20);
        SelectedEssenceToAdd = null;
        _isDirty = true;
        _ = AnalyzeNowAsync();
    }

    [RelayCommand]
    private void RemoveLine(WorkbenchLineItem? line)
    {
        if (line is null)
            return;

        line.PropertyChanged -= OnLinePropertyChanged;
        Lines.Remove(line);
        _isDirty = true;
        _ = AnalyzeNowAsync();
    }

    [RelayCommand]
    private async Task AutoBalanceAsync()
    {
        if (_normalizeQuery is null || Lines.Count == 0)
            return;

        var normalized = await _normalizeQuery.HandleAsync(
            new NormalizeWorkbenchSharesQuery(Lines.Select(l => l.SharePercent).ToList(), ShareStepPercent),
            CancellationToken.None);

        _suppressAnalysis = true;
        try
        {
            for (var i = 0; i < Lines.Count && i < normalized.Count; i++)
                Lines[i].SharePercent = normalized[i];
            _isDirty = true;
        }
        finally
        {
            _suppressAnalysis = false;
        }

        await AnalyzeNowAsync();
    }

    private async Task AnalyzeNowAsync()
    {
        if (_analyzeQuery is null || Lines.Count == 0 || BottleGrams <= 0 || ConcentrationPercent <= 0)
            return;

        try
        {
            var req = new AnalyzeManualBlendRequestDto(
                Lines.Select(l => new WorkbenchPartInputDto(l.EssencePerfumeId, l.SharePercent)).ToList(),
                BottleGrams,
                ConcentrationPercent);

            var wrapped = await _analyzeQuery.HandleAsync(new AnalyzeManualBlendQuery(req), CancellationToken.None);
            if (!wrapped.IsSuccess || wrapped.Value is null)
            {
                BalanceWarningFa = wrapped.Error?.Message;
                return;
            }
            var dto = wrapped.Value;
            Analysis = dto;
            IsBalanced = dto.IsBalanced;
            BalanceWarningFa = dto.BalanceWarningFa;

            foreach (var calc in dto.Lines)
            {
                var line = Lines.FirstOrDefault(l => l.EssencePerfumeId == calc.EssencePerfumeId);
                if (line is not null)
                {
                    line.Grams = calc.Grams;
                    line.HasSufficientStock = calc.HasSufficientStock;
                }
            }

            TopNotesText = dto.Notes.TopNotesFa.Count > 0 ? string.Join("، ", dto.Notes.TopNotesFa) : "—";
            HeartNotesText = dto.Notes.HeartNotesFa.Count > 0 ? string.Join("، ", dto.Notes.HeartNotesFa) : "—";
            BaseNotesText = dto.Notes.BaseNotesFa.Count > 0 ? string.Join("، ", dto.Notes.BaseNotesFa) : "—";

            FooterMetrics.Clear();
            FooterMetrics.Add(new("جمع درصد", dto.TotalPercent, "٪"));
            FooterMetrics.Add(new("وزن اسانس", dto.TotalEssenceGrams, "گرم", ValueFormat: "N2"));
            FooterMetrics.Add(new("فیکساتور", dto.FixativeGrams, "گرم", ValueFormat: "N2"));
            FooterMetrics.Add(new("مبلغ تخمینی", dto.EstimatedPriceRials, "ریال"));
        }
        catch (Exception ex)
        {
            Error = new PageError("تحلیل ترکیب انجام نشد.", ex.Message, "مقادیر ترازو را بررسی کنید.");
        }
    }

    [RelayCommand]
    private async Task SaveFormulaAsync()
    {
        if (Analysis is null || _interactions is null || _saveCommand is null)
            return;

        if (!Analysis.IsBalanced)
        {
            _toast?.Show("جمع درصدها باید دقیقاً ۱۰۰٪ باشد. از دکمه «تراز خودکار ۱۰۰٪» استفاده کنید.", "info");
            return;
        }

        if (Lines.Count < 2)
        {
            _toast?.Show("حداقل ۲ اسانس برای ثبت فرمول لازم است.", "info");
            return;
        }

        var parts = Lines.Select(l => new FormulaPartInputDto(l.EssencePerfumeId, l.SharePercent)).ToList();
        var defaultTitle = string.Join(" و ", Lines.Take(2).Select(l => l.EssenceTitleFa.Replace("اسانس ", string.Empty)));

        var result = await _interactions.ShowModalAsync<SaveFormulaModalViewModel, CustomerFormulaRowDto>(
            "ثبت فرمول در دفترچه",
            done => new SaveFormulaModalViewModel(
                initialTitle: defaultTitle,
                bottleGrams: Analysis.BottleGrams,
                concentrationPercent: Analysis.ConcentrationPercent,
                totalEssenceGrams: Analysis.TotalEssenceGrams,
                fixativeGrams: Analysis.FixativeGrams,
                parts: parts,
                saveCommand: _saveCommand,
                complete: done,
                formulaId: _editingFormulaId),
            InteractionContentLayout.FormShell);

        if (result.IsAccepted && result.Value is not null)
        {
            _isDirty = false;
            _events?.Publish(new CustomerFormulasChanged());
            _toast?.ShowSuccess($"فرمول «{result.Value.Title}» ذخیره شد.");
        }
    }

    [RelayCommand]
    private Task BackAsync() => _navigation is null ? Task.CompletedTask : _navigation.GoBackAsync();

    partial void LoadDesignData();
}
