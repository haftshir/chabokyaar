using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Chabokyaar.UI.ViewModels;

namespace Chabokyaar.UI.Views;

public partial class CommandPaletteView : UserControl
{
    public CommandPaletteView()
    {
        InitializeComponent();
        Loaded += (_, _) => SearchBox?.Focus();
    }

    private void OnOverlayMouseDown(object sender, MouseButtonEventArgs e)
    {
        // کلیک بیرون دیالوگ = بستن
        if (DataContext is CommandPaletteViewModel vm)
            vm.OnCloseRequested?.Invoke();
    }

    private void OnDialogMouseDown(object sender, MouseButtonEventArgs e)
    {
        // جلوگیری از بسته شدن وقتی داخل دیالوگ کلیک می‌شود
        e.Handled = true;
    }

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not CommandPaletteViewModel vm) return;

        if (e.Key == Key.Down)
        {
            if (vm.SelectedIndex < vm.Results.Count - 1) vm.SelectedIndex++;
            e.Handled = true;
        }
        else if (e.Key == Key.Up)
        {
            if (vm.SelectedIndex > 0) vm.SelectedIndex--;
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            _ = vm.ExecuteSelectedCommand.ExecuteAsync(null);
            e.Handled = true;
        }
    }

    private void OnResultMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not CommandPaletteViewModel vm) return;
        
        // اگر روی یک آیتم کلیک شده باشد
        if (vm.SelectedIndex >= 0 && vm.SelectedIndex < vm.Results.Count)
        {
            _ = vm.ExecuteSelectedCommand.ExecuteAsync(null);
        }
    }
}
