using System.Windows;
using Chabokyaar.UI.ViewModels.Inventory;
namespace Chabokyaar.UI.Views.Inventory;
public partial class TransferReversalWindow : Window
{
    public TransferReversalWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => { if (DataContext is TransferReversalViewModel vm) vm.Completed += () => DialogResult = true; };
        Closing += (_, args) => { if (DataContext is TransferReversalViewModel vm && (vm.IsBusy && !vm.Committed || vm.HasUnsavedChanges && MessageBox.Show("مقدار واردشده کنار گذاشته شود؟", "انصراف", MessageBoxButton.YesNo) != MessageBoxResult.Yes)) args.Cancel = true; };
    }
}
