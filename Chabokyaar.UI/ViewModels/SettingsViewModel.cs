using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels;

public partial class SettingsViewModel : PageViewModelBase
{
    [ObservableProperty] private bool isDarkMode;
    [ObservableProperty] private double fontScale = 1.0;
    [ObservableProperty] private bool compactDensity;
    [ObservableProperty] private bool reduceMotion;

    private readonly IToastService? _toasts;
    private readonly IConfirmationService? _confirmation;

    public SettingsViewModel() : this(null, null) { }

    public SettingsViewModel(IToastService? toasts, IConfirmationService? confirmation)
    {
        _toasts = toasts;
        _confirmation = confirmation;
        Loaded = true;
        isDarkMode = ThemeService.CurrentMode == ThemeMode.Dark;
        fontScale = ThemeService.CurrentFontScale;
        compactDensity = ThemeService.CurrentDensity == DensityMode.Compact;
        reduceMotion = ThemeService.UserReducesMotion;
    }

    partial void OnIsDarkModeChanged(bool value)
        => ThemeService.ApplyMode(value ? ThemeMode.Dark : ThemeMode.Light);

    partial void OnFontScaleChanged(double value)
        => ThemeService.ApplyFontScale(value);

    partial void OnCompactDensityChanged(bool value)
        => ThemeService.ApplyDensity(value ? DensityMode.Compact : DensityMode.Comfortable);

    partial void OnReduceMotionChanged(bool value)
        => ThemeService.ApplyReducedMotion(value);

    [RelayCommand]
    private async Task ResetToDefaultsAsync()
    {
        if (_confirmation is not null && !await _confirmation.ConfirmMediumRiskAsync(
            "بازنشانی تنظیمات نمایش", "تم، اندازهٔ متن، تراکم و کاهش حرکت به پیش‌فرض برمی‌گردند.")) return;

        var previous = new ThemeSettings
        {
            Mode = ThemeService.CurrentMode, FontScale = FontScale,
            Density = CompactDensity ? DensityMode.Compact : DensityMode.Comfortable, ReduceMotion = ReduceMotion
        };
        IsDarkMode = false;
        FontScale = 1.0;
        CompactDensity = false;
        ReduceMotion = false;
        ThemeService.Apply(new ThemeSettings());
        _toasts?.ShowSuccess("تنظیمات نمایش بازنشانی شد.", () =>
        {
            IsDarkMode = previous.Mode == ThemeMode.Dark;
            FontScale = previous.FontScale;
            CompactDensity = previous.Density == DensityMode.Compact;
            ReduceMotion = previous.ReduceMotion;
            ThemeService.Apply(previous);
        });
    }
}
