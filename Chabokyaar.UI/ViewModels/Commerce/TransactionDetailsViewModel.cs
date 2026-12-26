using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.Input;
using Core.Commerce.ValueObjects;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class TransactionDetailsViewModel : PageViewModelBase, INavigationAware<TransactionDetailsIntent>
{
    private readonly INavigationService? _navigation;

    public TransactionDetailsViewModel() => LoadDesignData();

    public TransactionDetailsViewModel(INavigationService navigation)
    {
        _navigation = navigation;
        Loaded = true;
    }

    public InvoiceId? InvoiceId { get; private set; }

    public Task ApplyNavigationIntentAsync(TransactionDetailsIntent intent)
    {
        InvoiceId = intent.InvoiceId;
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task BackAsync() => _navigation?.GoBackAsync() ?? Task.CompletedTask;

    partial void LoadDesignData();
}
