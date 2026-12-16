using System.Windows;
using System.Windows.Input;
using Chabokyaar.UI.ViewModels;

namespace Chabokyaar.UI;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private async void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;

        // Ctrl+K یا F2 → باز کردن پالت فرمان و جستجوی سریع
        if ((e.Key == Key.K && Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) || e.Key == Key.F2)
        {
            vm.ToggleCommandPaletteCommand.Execute(null);
            e.Handled = true;
            return;
        }

        // Alt+Left (یا Alt+Right در RTL) → بازگشت به صفحهٔ قبل
        if (e.Key == Key.Back && Keyboard.Modifiers.HasFlag(ModifierKeys.Alt))
        {
            e.Handled = true;
            await vm.GoBackAsync();
            return;
        }

        // Esc → بستن اورلی‌ها (اولویت با Command Palette و سپس دیالوگ تغییرات ذخیره‌نشده)
        if (e.Key == Key.Escape)
        {
            if (vm.IsCommandPaletteOpen)
            {
                vm.CloseCommandPalette();
                e.Handled = true;
                return;
            }

            if (vm.PendingUnsavedChanges is { } dialog)
            {
                dialog.CancelCommand.Execute(null);
                e.Handled = true;
            }
        }
    }

    private void OnBrandLogoClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.NavigateToHub();
    }

    private void OnSearchHintClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.OpenCommandPalette();
    }
}
