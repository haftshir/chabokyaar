using System.Windows;
using System.Windows.Threading;
using Chabokyaar.UI.ViewModels.Commerce;
using Chabokyaar.UI.Views.Shells;

namespace Chabokyaar.UI.Views.Commerce;

public partial class TransactionPersonPickerView : ModalDrawerFormShell
{
    public TransactionPersonPickerView() => InitializeComponent();

    private async void OnSearchLoaded(object sender, RoutedEventArgs args)
    {
        if (sender is not FrameworkElement search || DataContext is not TransactionPersonPickerViewModel picker)
            return;

        _ = Dispatcher.InvokeAsync(() =>
        {
            if (search.IsVisible)
                search.Focus();
        }, DispatcherPriority.Input);

        await picker.InitializeAsync();
    }
}
