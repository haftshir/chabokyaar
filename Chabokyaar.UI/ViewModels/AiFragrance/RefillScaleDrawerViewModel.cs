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

public sealed record RefillDrawerOutcome(CustomerFormulaRowDto? RefilledFormula, bool OpenInWorkbench, decimal BottleGrams, decimal ConcentrationPercent);

public sealed partial class RefillScaleDrawerViewModel : ObservableObject
{
    private readonly CustomerFormulaRowDto _formula;
    private readonly IQueryHandler<CalculateFormulaRefillPreviewQuery, AiFragranceResult<FormulaRefillPreviewDto>>? _previewQuery;
    private readonly ICommandHandler<RecordFormulaRefillCommand, AiFragranceResult<CustomerFormulaRowDto>>? _refillCommand;
    private readonly IConfirmationService? _confirm;
    private readonly Action<RefillDrawerOutcome>? _complete;

    [ObservableProperty] private decimal bottleGrams;
    [ObservableProperty] private decimal concentrationPercent;
    [ObservableProperty] private FormulaRefillPreviewDto? preview;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private PageError? error;

    public ObservableCollection<ChipOptionItem> BottlePresetChips { get; } = [];
    public ObservableCollection<ChipOptionItem> ConcentrationChips { get; } = [];

    public RefillScaleDrawerViewModel()
    {
        _formula = new CustomerFormulaRowDto(
            Guid.Empty, "امضای شب", null, "علی رضایی", "09123456789", false,
            30m, 60m, 18m, 12m, 950_000m, [], "عود ۶۰٪ · ترنج ۴۰٪", true, "آماده ساخت", [], 3, null, DateTimeOffset.Now, null);
        bottleGrams = 30m;
        concentrationPercent = 60m;
        InitChips();
    }

    public RefillScaleDrawerViewModel(
        CustomerFormulaRowDto formula,
        IQueryHandler<CalculateFormulaRefillPreviewQuery, AiFragranceResult<FormulaRefillPreviewDto>> previewQuery,
        ICommandHandler<RecordFormulaRefillCommand, AiFragranceResult<CustomerFormulaRowDto>> refillCommand,
        IConfirmationService confirm,
        Action<RefillDrawerOutcome> complete)
    {
        _formula = formula;
        _previewQuery = previewQuery;
        _refillCommand = refillCommand;
        _confirm = confirm;
        _complete = complete;

        bottleGrams = formula.DefaultBottleGrams;
        concentrationPercent = formula.DefaultConcentrationPercent;
        InitChips();
        _ = RefreshPreviewAsync();
    }

    public string FormulaTitle => _formula.Title;
    public string CustomerDisplay => _formula.CustomerDisplayName;

    public string TotalsSummaryText => Preview is null
        ? string.Empty
        : $"فیکساتور: {PersianDigits.FormatQuantity(Preview.FixativeGrams)} گرم | " +
          $"جمع شیشه: {PersianDigits.FormatQuantity(Preview.TotalBottleGrams)} گرم | " +
          $"مبلغ: {PersianDigits.FormatMoney(Preview.EstimatedPriceRials)} ریال";

    private void InitChips()
    {
        foreach (var size in new[] { 20m, 30m, 50m, 100m })
            BottlePresetChips.Add(new(size.ToString("0"), $"{PersianDigits.FormatQuantity(size)} گرم", size, size == BottleGrams));

        foreach (var conc in new[] { 20m, 40m, 60m, 80m, 100m })
            ConcentrationChips.Add(new(conc.ToString("0"), $"{PersianDigits.FormatQuantity(conc)}٪", conc, conc == ConcentrationPercent));
    }

    partial void OnBottleGramsChanged(decimal value)
    {
        foreach (var chip in BottlePresetChips)
            chip.IsSelected = chip.Tag is decimal d && d == value;
        _ = RefreshPreviewAsync();
    }

    partial void OnConcentrationPercentChanged(decimal value)
    {
        foreach (var chip in ConcentrationChips)
            chip.IsSelected = chip.Tag is decimal d && d == value;
        _ = RefreshPreviewAsync();
    }

    partial void OnPreviewChanged(FormulaRefillPreviewDto? value)
        => OnPropertyChanged(nameof(TotalsSummaryText));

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

    private async Task RefreshPreviewAsync()
    {
        if (_previewQuery is null || BottleGrams <= 0 || ConcentrationPercent <= 0)
            return;

        IsBusy = true;
        Error = null;
        try
        {
            var result = await _previewQuery.HandleAsync(
                new CalculateFormulaRefillPreviewQuery(_formula.FormulaId, BottleGrams, ConcentrationPercent),
                CancellationToken.None);
            if (!result.IsSuccess || result.Value is null)
            {
                Error = new PageError(
                    "محاسبه پیش‌نمایش شارژ انجام نشد.",
                    result.Error?.Message ?? "خطای نامشخص.",
                    result.Error?.ActionHint ?? "حجم و غلظت را بررسی کنید.");
                return;
            }
            Preview = result.Value;
        }
        catch (Exception ex)
        {
            Error = new PageError("محاسبه پیش‌نمایش شارژ انجام نشد.", ex.Message, "حجم و غلظت را بررسی کنید.");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RecordRefillAsync(CancellationToken ct)
    {
        if (_refillCommand is null || _complete is null)
            return;

        if (Preview is { AllInStock: false } && _confirm is not null)
        {
            var shortageText = string.Join("، ", Preview.ShortageItems);
            var confirmed = await _confirm.ConfirmMediumRiskAsync(
                "کسری موجودی اسانس",
                $"موجودی فعلی برای {shortageText} کافی نیست. آیا دستور شارژ همچنان ثبت شود؟");
            if (!confirmed)
                return;
        }

        IsBusy = true;
        Error = null;
        try
        {
            var result = await _refillCommand.HandleAsync(
                new RecordFormulaRefillCommand(_formula.FormulaId, BottleGrams, ConcentrationPercent), ct);
            if (!result.IsSuccess || result.Value is null)
            {
                Error = new PageError(
                    "ثبت دستور شارژ انجام نشد.",
                    result.Error?.Message ?? "خطا در ثبت شارژ مجدد.",
                    result.Error?.ActionHint ?? "مقادیر را بررسی کنید.");
                return;
            }

            _complete(new RefillDrawerOutcome(result.Value, OpenInWorkbench: false, BottleGrams, ConcentrationPercent));
        }
        catch (Exception ex)
        {
            Error = new PageError("ثبت دستور شارژ انجام نشد.", ex.Message, "دوباره تلاش کنید.");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void EditInWorkbench()
    {
        _complete?.Invoke(new RefillDrawerOutcome(null, OpenInWorkbench: true, BottleGrams, ConcentrationPercent));
    }
}
