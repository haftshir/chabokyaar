using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class SalesCustomerPickerViewModel : PageViewModelBase
{
    private readonly IQueryHandler<SearchSalesCustomersQuery, IReadOnlyList<SalesCustomerCardDto>>? _query;
    private readonly ICommandHandler<QuickCreateCustomerCommand, SalesResult<SalesCustomerCardDto>>? _quickCreate;
    private readonly Action<SalesCustomerCardDto>? _accept;
    private bool _initialized;

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private IReadOnlyList<SalesCustomerCardItem> customers = [];
    [ObservableProperty] private bool isQuickCreateOpen;
    [ObservableProperty] private string newFullName = "";
    [ObservableProperty] private string newPhoneNumber = "";
    [ObservableProperty] private bool showValidationErrors;
    [ObservableProperty] private string? nameError;
    [ObservableProperty] private string? createError;

    public SalesCustomerPickerViewModel() => LoadDesignData();

    public SalesCustomerPickerViewModel(
        IQueryHandler<SearchSalesCustomersQuery, IReadOnlyList<SalesCustomerCardDto>> query,
        ICommandHandler<QuickCreateCustomerCommand, SalesResult<SalesCustomerCardDto>> quickCreate,
        Action<SalesCustomerCardDto> accept)
    {
        _query = query;
        _quickCreate = quickCreate;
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

    partial void OnNewFullNameChanged(string value)
    {
        if (ShowValidationErrors)
            NameError = string.IsNullOrWhiteSpace(value) ? "نام مشتری الزامی است." : null;
    }

    [RelayCommand]
    private Task RetryAsync() => SearchAsync(debounce: false);

    private Task SearchAsync(bool debounce)
        => RunSafeAsync(async cancellationToken =>
        {
            if (debounce)
                await Task.Delay(250, cancellationToken);
            if (_query is null)
                return;

            var list = await _query.HandleAsync(new SearchSalesCustomersQuery(SearchText), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            Customers = list.Select(c => new SalesCustomerCardItem(c)).ToList();
            IsEmpty = Customers.Count == 0;
        }, "جست‌وجوی مشتریان انجام نشد.", "دوباره تلاش کنید.", emptyIsLoaded: false);

    [RelayCommand]
    private void SelectCustomer(SalesCustomerCardItem? item)
    {
        if (item is not null && Loaded)
            _accept?.Invoke(item.Dto);
    }

    [RelayCommand]
    private void ToggleQuickCreate()
    {
        IsQuickCreateOpen = !IsQuickCreateOpen;
        CreateError = null;
        ShowValidationErrors = false;
        NameError = null;
    }

    [RelayCommand]
    private async Task CreateCustomerAsync()
    {
        ShowValidationErrors = true;
        NameError = string.IsNullOrWhiteSpace(NewFullName) ? "نام مشتری الزامی است." : null;
        if (NameError is not null || _quickCreate is null)
            return;

        CreateError = null;
        var res = await _quickCreate.HandleAsync(
            new QuickCreateCustomerCommand(NewFullName.Trim(), string.IsNullOrWhiteSpace(NewPhoneNumber) ? null : NewPhoneNumber.Trim()),
            CancellationToken.None);

        if (!res.IsSuccess || res.Value is null)
        {
            CreateError = res.Error?.Message ?? "ثبت مشتری جدید انجام نشد.";
            return;
        }

        _accept?.Invoke(res.Value);
    }

    partial void LoadDesignData();
}

public sealed record SalesCustomerCardItem(SalesCustomerCardDto Dto)
{
    public string FullName => Dto.FullName;
    public string PhoneText => string.IsNullOrWhiteSpace(Dto.PhoneNumber) ? "بدون شماره" : Dto.PhoneNumber;
    public bool IsWalkIn => Dto.IsWalkIn;
    public string BalanceText => $"تراز: {SalesFormatting.FormatTomans(Dto.AccountBalanceRials)} تومان";
}
