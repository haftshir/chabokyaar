using Chabokyaar.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    [ObservableProperty] private bool isDarkMode;
    [ObservableProperty] private double fontScale = 1.0;
    [ObservableProperty] private bool compactDensity;

    public SettingsViewModel()
    {
        isDarkMode = ThemeService.CurrentMode == ThemeMode.Dark;
        fontScale = ThemeService.CurrentFontScale;
        compactDensity = ThemeService.CurrentDensity == DensityMode.Compact;
    }

    partial void OnIsDarkModeChanged(bool value)
        => ThemeService.ApplyMode(value ? ThemeMode.Dark : ThemeMode.Light);

    partial void OnFontScaleChanged(double value)
        => ThemeService.ApplyFontScale(value);

    partial void OnCompactDensityChanged(bool value)
        => ThemeService.ApplyDensity(value ? DensityMode.Compact : DensityMode.Comfortable);

    [RelayCommand]
    private void ResetToDefaults()
    {
        IsDarkMode = false;
        FontScale = 1.0;
        CompactDensity = false;
    }
}
