using System.ComponentModel;
using System.Windows;
using Chabokyaar.UI.ViewModels.Inventory;
using Chabokyaar.UI.Views.Components;

namespace Chabokyaar.UI.Views.Inventory;

public partial class StockOperationWindow : Window
{
    private bool _completed;
    public StockOperationWindow() => InitializeComponent();
    private async void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (DataContext is not StockOperationViewModel vm) return;
        vm.Completed += () => { _completed = true; DialogResult = true; };
        await vm.LoadAsync();
    }
    private void OnClosing(object? sender, CancelEventArgs args)
    {
        if (_completed || DataContext is not StockOperationViewModel vm) return;
        if (vm.IsBusy) { args.Cancel = true; return; }
        args.Cancel = new RiskConfirmDialog("انصراف", "از انصراف و خروج از فرم اطمینان دارید؟", null) { Owner = this }.ShowDialog() != true;
    }
    private async void OnSave(object sender, RoutedEventArgs args)
    {
        if (DataContext is not StockOperationViewModel vm || vm.IsBusy || !vm.Ready) return;
        if (vm.IsStatus && new RiskConfirmDialog("تأیید تغییر وضعیت", "وضعیت انتخاب‌شده ثبت می‌شود. مانده کالا حفظ خواهد شد.", null) { Owner = this }.ShowDialog() != true) return;
        await vm.SaveCommand.ExecuteAsync(null);
    }
}
