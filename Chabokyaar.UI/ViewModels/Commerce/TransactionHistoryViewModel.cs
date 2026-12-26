using System.Globalization;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.Commerce.Entities;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class TransactionHistoryViewModel : PagedPageViewModelBase<TransactionHistoryRow>
{
    private readonly IQueryHandler<GetTransactionHistoryQuery, PagedResult<TransactionHistoryRowDto>>? _history;
    private readonly IQueryHandler<SearchTransactionPeopleQuery, IReadOnlyList<TransactionPersonCardDto>>? _people;
    private readonly IInteractionService? _interactions;
    private readonly INavigationService? _navigation;
    private bool _clearingFilters;

    [ObservableProperty] private DateTime? fromDate;
    [ObservableProperty] private DateTime? toDate;
    [ObservableProperty] private InvoiceKind? kindFilter;
    [ObservableProperty] private InvoiceStatus? statusFilter;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PersonFilterLabel), nameof(HasPersonFilter))]
    private TransactionPersonCardDto? selectedPerson;

    [ObservableProperty] private string pageNumberInput = "۱";
    [ObservableProperty] private string? pageNumberError;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidDateRange))]
    private string? dateRangeError;

    public TransactionHistoryViewModel() => LoadDesignData();

    public TransactionHistoryViewModel(
        IQueryHandler<GetTransactionHistoryQuery, PagedResult<TransactionHistoryRowDto>> history,
        IQueryHandler<SearchTransactionPeopleQuery, IReadOnlyList<TransactionPersonCardDto>> people,
        IInteractionService interactions,
        INavigationService navigation)
    {
        _history = history;
        _people = people;
        _interactions = interactions;
        _navigation = navigation;
    }

    public IReadOnlyList<TransactionFilterOption<InvoiceKind>> KindOptions { get; } =
        [new(null, "همه"), new(InvoiceKind.Purchase, "خرید"), new(InvoiceKind.Sale, "فروش")];

    public IReadOnlyList<TransactionFilterOption<InvoiceStatus>> StatusOptions { get; } =
    [
        new(null, "همه"),
        .. Enum.GetValues<InvoiceStatus>().Select(status =>
            new TransactionFilterOption<InvoiceStatus>(status, TransactionHistoryRow.StatusLabel(status)))
    ];

    public IReadOnlyList<int> HistoryPageSizes { get; } = [5, 10, 25, 50, 100];
    public string PersonFilterLabel => SelectedPerson?.DisplayName ?? "انتخاب شخص…";
    public bool HasPersonFilter => SelectedPerson is not null;
    public bool HasValidDateRange => DateRangeError is null;

    protected override async Task<PagedResult<TransactionHistoryRow>> FetchPageAsync(
        PageRequest request, CancellationToken cancellationToken)
    {
        if (_history is null)
            return CreateDesignPage(request);

        var result = await _history.HandleAsync(new GetTransactionHistoryQuery(
            request, ToDateOnly(FromDate), ToDateOnly(ToDate), KindFilter, SelectedPerson?.PersonId, StatusFilter),
            cancellationToken);

        return new PagedResult<TransactionHistoryRow>(
            result.Items.Select(row => new TransactionHistoryRow(row)).ToArray(),
            result.TotalCount, result.PageNumber, result.PageSize);
    }

    protected override void ApplySummary(PagedResult<TransactionHistoryRow> result)
    {
        PageNumberInput = PersianDigits.FormatNumber(result.PageNumber);
        PageNumberError = null;
    }

    partial void OnFromDateChanged(DateTime? value) => OnFiltersChanged();
    partial void OnToDateChanged(DateTime? value) => OnFiltersChanged();
    partial void OnKindFilterChanged(InvoiceKind? value) => OnFiltersChanged();
    partial void OnStatusFilterChanged(InvoiceStatus? value) => OnFiltersChanged();
    partial void OnSelectedPersonChanged(TransactionPersonCardDto? value) => OnFiltersChanged();
    partial void OnPageNumberInputChanged(string value) => PageNumberError = null;

    private void OnFiltersChanged()
    {
        if (!_clearingFilters && _history is not null)
            _ = ApplyFiltersAsync();
    }

    private Task ApplyFiltersAsync()
    {
        DateRangeError = FromDate > ToDate ? "تاریخ پایان باید برابر یا بعد از تاریخ شروع باشد." : null;
        PageNumberError = null;
        return HasValidDateRange ? LoadPageNumberAsync(1) : Task.CompletedTask;
    }

    [RelayCommand]
    private Task ClearFiltersAsync()
    {
        _clearingFilters = true;
        try
        {
            FromDate = null;
            ToDate = null;
            KindFilter = null;
            StatusFilter = null;
            SelectedPerson = null;
        }
        finally
        {
            _clearingFilters = false;
        }

        return ApplyFiltersAsync();
    }

    [RelayCommand]
    private void ClearPerson() => SelectedPerson = null;

    [RelayCommand]
    private async Task SelectPersonAsync()
    {
        if (_interactions is null || _people is null)
            return;

        TransactionPersonPickerViewModel? picker = null;
        try
        {
            var result = await _interactions.ShowModalAsync<TransactionPersonPickerViewModel, TransactionPersonCardDto>(
                "انتخاب شخص",
                confirm => picker = new TransactionPersonPickerViewModel(_people, confirm),
                InteractionContentLayout.FormShell);

            if (result.IsAccepted && result.Value is { } person)
                SelectedPerson = person;
        }
        finally
        {
            picker?.Dispose();
        }
    }

    [RelayCommand]
    private async Task JumpToPageAsync()
    {
        if (IsBusy || !HasValidDateRange)
            return;

        var text = PersianDigits.ToEn(PageNumberInput.Trim());
        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ||
            number < 1 || number > Math.Max(1, TotalPages))
        {
            PageNumberError = $"شمارهٔ صفحه باید بین ۱ و {PersianDigits.FormatNumber(Math.Max(1, TotalPages))} باشد.";
            return;
        }

        if (number != PageNumber)
            await LoadPageNumberAsync(number);
        else
            PageNumberInput = PersianDigits.FormatNumber(PageNumber);
    }

    [RelayCommand]
    private async Task OpenDetailsAsync(TransactionHistoryRow? row)
    {
        if (row is not null && _navigation is not null)
            await _navigation.NavigateToAsync(CommerceRoutes.Details, new TransactionDetailsIntent(row.Source.InvoiceId));
    }

    [RelayCommand]
    private async Task OpenPartialReturnAsync(TransactionHistoryRow? row)
    {
        if (row is not null && _navigation is not null)
            await _navigation.NavigateToAsync(CommerceRoutes.PartialReturn, new PartialTransactionReturnIntent(row.Source.InvoiceId));
    }

    private static DateOnly? ToDateOnly(DateTime? date) => date is { } value ? DateOnly.FromDateTime(value) : null;

    partial void LoadDesignData();
}
