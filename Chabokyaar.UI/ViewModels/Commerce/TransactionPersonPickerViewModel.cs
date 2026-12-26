using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class TransactionPersonPickerViewModel : PageViewModelBase
{
    private readonly IQueryHandler<SearchTransactionPeopleQuery, IReadOnlyList<TransactionPersonCardDto>>? _query;
    private readonly Action<TransactionPersonCardDto>? _accept;
    private bool _initialized;

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private IReadOnlyList<TransactionPersonCardDto> people = [];

    public TransactionPersonPickerViewModel() => LoadDesignData();

    public TransactionPersonPickerViewModel(
        IQueryHandler<SearchTransactionPeopleQuery, IReadOnlyList<TransactionPersonCardDto>> query,
        Action<TransactionPersonCardDto> accept)
    {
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

        var text = SearchText;
        return RunSafeAsync(async cancellationToken =>
        {
            if (debounce)
                await Task.Delay(280, cancellationToken);

            var results = await _query.HandleAsync(new SearchTransactionPeopleQuery(text), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            People = results;
            IsEmpty = results.Count == 0;
        }, "جست‌وجوی اشخاص انجام نشد.", "دوباره تلاش کنید.", emptyIsLoaded: false);
    }

    [RelayCommand]
    private void SelectPerson(TransactionPersonCardDto? person)
    {
        if (person is not null && Loaded)
            _accept?.Invoke(person);
    }

    partial void LoadDesignData();
}
