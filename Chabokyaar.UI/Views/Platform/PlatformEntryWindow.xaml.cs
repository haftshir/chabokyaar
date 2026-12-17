using System.ComponentModel;
using System.Windows;
using Chabokyaar.UI.ViewModels.Platform;
using Microsoft.Win32;

namespace Chabokyaar.UI.Views.Platform;

public partial class PlatformEntryWindow : Window
{
    private readonly PlatformEntryViewModel _model;
    private bool _authenticated;

    public PlatformEntryWindow(PlatformEntryViewModel model)
    {
        _model = model;
        InitializeComponent();
        DataContext = model;
        Loaded += Start;
        _model.Authenticated += OnAuthenticated;
    }

    private async void Start(object sender, RoutedEventArgs args)
    {
        Loaded -= Start;
        await _model.StartAsync();
    }

    private void OnAuthenticated()
    {
        _authenticated = true;
        DialogResult = true;
    }

    private async void Continue(object sender, RoutedEventArgs args)
    {
        if (PinField.Field is not System.Windows.Controls.PasswordBox passwordBox) return;
        var pin = passwordBox.Password;
        passwordBox.Clear();
        await _model.ContinueAsync(pin);
    }

    private void BrowseDatabase(object sender, RoutedEventArgs args)
    {
        var picker = new OpenFileDialog { Filter = "پایگاه داده|*.db;*.sqlite;*.sqlite3|همهٔ فایل‌ها|*.*" };
        if (picker.ShowDialog(this) == true) _model.DatabasePath = picker.FileName;
    }

    private async void BrowseLogo(object sender, RoutedEventArgs args)
    {
        var picker = new OpenFileDialog { Filter = "تصویر|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico" };
        if (picker.ShowDialog(this) == true) await _model.SetLogoAsync(picker.FileName);
    }

    protected override void OnClosing(CancelEventArgs args)
    {
        if (!_authenticated && (_model.IsBusy || (_model.HasUnsavedChanges &&
            MessageBox.Show(this, _model.UnsavedChangesDescription, "خروج از ویزارد",
                MessageBoxButton.OKCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) != MessageBoxResult.OK)))
            args.Cancel = true;
        base.OnClosing(args);
    }

    protected override void OnClosed(EventArgs args)
    {
        _model.Authenticated -= OnAuthenticated;
        _model.Dispose();
        base.OnClosed(args);
    }
}
