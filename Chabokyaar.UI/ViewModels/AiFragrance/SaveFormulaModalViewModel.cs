using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.AiFragrance.Commands;
using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.AiFragrance;

public sealed partial class SaveFormulaModalViewModel : ObservableObject, IDirtyState
{
    private readonly Guid? _formulaId;
    private readonly decimal _bottleGrams;
    private readonly decimal _concentrationPercent;
    private readonly IReadOnlyList<FormulaPartInputDto> _parts;
    private readonly ICommandHandler<SaveCustomerFormulaCommand, AiFragranceResult<CustomerFormulaRowDto>>? _saveCommand;
    private readonly Action<CustomerFormulaRowDto>? _complete;

    [ObservableProperty] private string title = string.Empty;
    [ObservableProperty] private string? titleError;
    [ObservableProperty] private bool showValidationErrors;
    [ObservableProperty] private string customerName = string.Empty;
    [ObservableProperty] private string customerPhone = string.Empty;
    [ObservableProperty] private string sellerNote = string.Empty;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private PageError? error;

    public SaveFormulaModalViewModel()
    {
        _parts = [];
        SummaryText = "شیشه ۳۰ گرم · غلظت ۶۰٪ (۱۸ گرم اسانس + ۱۲ گرم فیکساتور)";
    }

    public SaveFormulaModalViewModel(
        string initialTitle,
        decimal bottleGrams,
        decimal concentrationPercent,
        decimal totalEssenceGrams,
        decimal fixativeGrams,
        IReadOnlyList<FormulaPartInputDto> parts,
        ICommandHandler<SaveCustomerFormulaCommand, AiFragranceResult<CustomerFormulaRowDto>> saveCommand,
        Action<CustomerFormulaRowDto> complete,
        Guid? formulaId = null)
    {
        _formulaId = formulaId;
        _bottleGrams = bottleGrams;
        _concentrationPercent = concentrationPercent;
        _parts = parts;
        _saveCommand = saveCommand;
        _complete = complete;

        title = initialTitle;
        SummaryText =
            $"شیشه {PersianDigits.FormatQuantity(bottleGrams)} گرم · غلظت {PersianDigits.FormatQuantity(concentrationPercent)}٪ " +
            $"({PersianDigits.FormatQuantity(totalEssenceGrams)} گرم اسانس + {PersianDigits.FormatQuantity(fixativeGrams)} گرم فیکساتور)";
        ValidateTitle();
    }

    public string SummaryText { get; }

    public bool HasUnsavedChanges => !string.IsNullOrWhiteSpace(Title) || !string.IsNullOrWhiteSpace(CustomerName) || !string.IsNullOrWhiteSpace(SellerNote);

    public string UnsavedChangesDescription => "اطلاعات فرم ثبت فرمول ذخیره نشده است.";

    partial void OnTitleChanged(string value) => ValidateTitle();

    private void ValidateTitle()
    {
        TitleError = string.IsNullOrWhiteSpace(Title) ? "عنوان فرمول را وارد کنید." : null;
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken ct)
    {
        ShowValidationErrors = true;
        ValidateTitle();
        if (TitleError is not null || _saveCommand is null || _complete is null)
            return;

        IsBusy = true;
        Error = null;
        try
        {
            var command = new SaveCustomerFormulaCommand(
                FormulaId: _formulaId,
                Title: Title.Trim(),
                CustomerPartyId: null,
                CustomerName: string.IsNullOrWhiteSpace(CustomerName) ? null : CustomerName.Trim(),
                CustomerPhone: string.IsNullOrWhiteSpace(CustomerPhone) ? null : CustomerPhone.Trim(),
                DefaultBottleGrams: _bottleGrams,
                DefaultConcentrationPercent: _concentrationPercent,
                Parts: _parts,
                SellerNote: string.IsNullOrWhiteSpace(SellerNote) ? null : SellerNote.Trim());

            var result = await _saveCommand.HandleAsync(command, ct);
            if (!result.IsSuccess || result.Value is null)
            {
                Error = new PageError(
                    "ثبت فرمول انجام نشد.",
                    result.Error?.Message ?? "خطای نامشخص هنگام ذخیره فرمول.",
                    result.Error?.ActionHint ?? "مقادیر فرم و درصد اسانس‌ها را بررسی کنید.");
                return;
            }

            _complete(result.Value);
        }
        catch (Exception ex)
        {
            Error = new PageError("ثبت فرمول انجام نشد.", ex.Message, "دوباره تلاش کنید.");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
