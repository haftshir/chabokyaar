using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.Input;
using Core.Commerce.ValueObjects;

namespace Chabokyaar.UI.ViewModels.Commerce;

public sealed partial class PartialTransactionReturnViewModel : PageViewModelBase, INavigationAware<PartialTransactionReturnIntent>
{
    private readonly INavigationService? _navigation;

    public PartialTransactionReturnViewModel() => LoadDesignData();

    public PartialTransactionReturnViewModel(INavigationService navigation)
    {
        _navigation = navigation;
        Loaded = true;
    }

    public InvoiceId? InvoiceId { get; private set; }

    public Task ApplyNavigationIntentAsync(PartialTransactionReturnIntent intent)
    {
        InvoiceId = intent.InvoiceId;
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task BackAsync() => _navigation?.GoBackAsync() ?? Task.CompletedTask;

    partial void LoadDesignData();
}
