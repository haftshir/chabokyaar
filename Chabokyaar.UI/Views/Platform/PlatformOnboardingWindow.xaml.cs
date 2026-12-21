using System.Windows;
using System.Windows.Controls;
using Chabokyaar.UI.ViewModels.Platform;

namespace Chabokyaar.UI.Views;

public partial class PlatformOnboardingWindow : Window
{
    public PlatformOnboardingWindow() => InitializeComponent();
    private async void OnLoaded(object sender, RoutedEventArgs e) { if (DataContext is PlatformBootstrapViewModel vm) await vm.InitializeAsync(); }
    private void OnPinChanged(object sender, RoutedEventArgs e) { if (DataContext is PlatformBootstrapViewModel vm && sender is PasswordBox box) vm.Pin = box.Password; }
    private void OnConfirmPinChanged(object sender, RoutedEventArgs e) { if (DataContext is PlatformBootstrapViewModel vm && sender is PasswordBox box) vm.ConfirmPin = box.Password; }
}
