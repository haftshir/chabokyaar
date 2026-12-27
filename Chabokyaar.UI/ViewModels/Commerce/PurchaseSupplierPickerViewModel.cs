using System.Collections.ObjectModel;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class PurchaseSupplierPickerViewModel : PageViewModelBase
{
    private readonly IQueryHandler<SearchPurchaseSuppliersQuery, IReadOnlyList<PurchaseSupplierCardDto>>? _search;
    private readonly ICommandHandler<QuickCreateSupplierCommand, SalesResult<PurchaseSupplierCardDto>>? _create;
    private readonly Action<PurchaseSupplierCardDto>? _accept;

    private List<PurchaseSupplierCardDto> _allSuppliers = [];
    private bool _initialized;

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private bool isQuickCreateOpen;
    [ObservableProperty] private string newFullName = "";
    [ObservableProperty] private string newPhoneNumber = "";
    [ObservableProperty] private string? createError;
    [ObservableProperty] private bool showValidationErrors;

    public ObservableCollection<PurchaseSupplierCardItem> Suppliers { get; } = [];

    public PurchaseSupplierPickerViewModel() => LoadDesignData();

    [ActivatorUtilitiesConstructor]
    public PurchaseSupplierPickerViewModel(
        IQueryHandler<SearchPurchaseSuppliersQuery, IReadOnlyList<PurchaseSupplierCardDto>> search,
        ICommandHandler<QuickCreateSupplierCommand, SalesResult<PurchaseSupplierCardDto>> create,
        Action<PurchaseSupplierCardDto> accept)
    {
        _search = search;
        _create = create;
        _accept = accept;
    }

    public new bool IsEmpty => !IsBusy && !HasError && Suppliers.Count == 0;
    public string? NameError => string.IsNullOrWhiteSpace(NewFullName) ? "نام تأمین‌کننده الزامی است." : null;
    public string? PhoneError => string.IsNullOrWhiteSpace(NewPhoneNumber) ? "شماره تماس تأمین‌کننده الزامی است." : null;

    public Task InitializeAsync()
    {
        if (_initialized || _search is null)
            return Task.CompletedTask;

        _initialized = true;
        return LoadAsync();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();
    partial void OnNewFullNameChanged(string value) => OnPropertyChanged(nameof(NameError));
    partial void OnNewPhoneNumberChanged(string value) => OnPropertyChanged(nameof(PhoneError));

    [RelayCommand]
    private void ToggleQuickCreate()
    {
        IsQuickCreateOpen = !IsQuickCreateOpen;
        CreateError = null;
        ShowValidationErrors = false;
    }

    [RelayCommand]
    private Task RetryAsync() => LoadAsync();

    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async ct =>
    {
        if (_search is null)
            return;

        var list = await _search.HandleAsync(new SearchPurchaseSuppliersQuery(""), ct);
        _allSuppliers = list.ToList();
        ApplyFilter();
    }, "خطا در بارگذاری تأمین‌کنندگان", "دوباره تلاش کنید.", "فهرست تأمین‌کنندگان دریافت نشد.");

    private void ApplyFilter()
    {
        var query = SearchText.Trim();
        var filtered = string.IsNullOrWhiteSpace(query)
            ? _allSuppliers
            : _allSuppliers.Where(s =>
                s.FullName.Contains(query, StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrWhiteSpace(s.PhoneNumber) && s.PhoneNumber.Contains(query, StringComparison.OrdinalIgnoreCase))).ToList();

        Suppliers.Clear();
        foreach (var item in filtered)
            Suppliers.Add(new PurchaseSupplierCardItem(item));

        OnPropertyChanged(nameof(IsEmpty));
    }

    [RelayCommand]
    private void SelectSupplier(PurchaseSupplierCardItem? item)
    {
        if (item is not null)
            _accept?.Invoke(item.Dto);
    }

    [RelayCommand]
    private async Task CreateSupplierAsync()
    {
        if (!IsQuickCreateOpen)
        {
            IsQuickCreateOpen = true;
            return;
        }

        ShowValidationErrors = true;
        if (string.IsNullOrWhiteSpace(NewFullName) || string.IsNullOrWhiteSpace(NewPhoneNumber))
        {
            CreateError = "نام و شماره تماس تأمین‌کننده الزامی است.";
            return;
        }

        if (_create is null || _accept is null)
            return;

        IsBusy = true;
        CreateError = null;
        try
        {
            var res = await _create.HandleAsync(new QuickCreateSupplierCommand(NewFullName.Trim(), NewPhoneNumber.Trim()), CancellationToken.None);
            if (!res.IsSuccess || res.Value is null)
            {
                CreateError = res.Error?.Message ?? "ثبت تأمین‌کننده ناموفق بود.";
                return;
            }

            _accept(res.Value);
        }
        finally
        {
            IsBusy = false;
        }
    }
}

public sealed class PurchaseSupplierCardItem(PurchaseSupplierCardDto dto)
{
    public PurchaseSupplierCardDto Dto { get; } = dto;
    public string FullName => Dto.FullName;
    public string PhoneText => string.IsNullOrWhiteSpace(Dto.PhoneNumber) ? "بدون شماره تماس" : Dto.PhoneNumber;
    public string BalanceText => Dto.PreviousDebtRials switch
    {
        > 0m => $"بدهی قبلی: {SalesFormatting.FormatTomansWithUnit(Dto.PreviousDebtRials)}",
        < 0m => $"بستانکاری: {SalesFormatting.FormatTomansWithUnit(-Dto.PreviousDebtRials)}",
        _ => "تراز صفر"
    };
}
