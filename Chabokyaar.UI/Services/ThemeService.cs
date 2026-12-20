using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using WpfApp = System.Windows.Application;

namespace Chabokyaar.UI.Services;

public enum ThemeMode { System, Light, Dark }
public enum DensityMode { Comfortable, Compact }

public sealed class ThemeSettings
{
public ThemeMode Mode { get; set; } = ThemeMode.Light;
public double FontScale { get; set; } = 1.0;
public DensityMode Density { get; set; } = DensityMode.Comfortable;
public bool ReduceMotion { get; set; }
}

public static class ThemeService
{
public const double FontScaleMin = 0.85;
public const double FontScaleMax = 2.40;
public const double FontScaleStep = 0.1;

private static WpfApp? _app;

public static ThemeMode CurrentMode { get; private set; } = ThemeMode.Light;
public static DensityMode CurrentDensity { get; private set; } = DensityMode.Comfortable;
public static double CurrentFontScale { get; private set; } = 1.0;
public static bool UserReducesMotion { get; private set; }
public static bool ReducedMotion => UserReducesMotion || !SystemParameters.ClientAreaAnimation;
public static Duration FadeDuration => new(TimeSpan.FromMilliseconds(ReducedMotion ? 0 : 120));

private static readonly string SettingsPath = Path.Combine(
Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
"Chabokyaar.UI", "theme.json");

public static event EventHandler? Changed;

public static void Initialize(WpfApp app)
{
_app = app;
Apply(Load(), false);
}

public static void Apply(ThemeSettings s, bool persist = true)
{
if (_app is null) return;

if (!_app.Dispatcher.CheckAccess())
{
_app.Dispatcher.Invoke(() => Apply(s, persist));
return;
}

s.FontScale = ClampFont(s.FontScale);

ThemeMode effective = s.Mode == ThemeMode.System ? ResolveSystem() : s.Mode;

ApplyPalette(effective);
UpdateFontScaleResources(s.FontScale);
UpdateDensityResources(s.Density);

CurrentMode = s.Mode;
CurrentDensity = s.Density;
CurrentFontScale = s.FontScale;
UserReducesMotion = s.ReduceMotion;

if (persist) Save(s);
Changed?.Invoke(null, EventArgs.Empty);
}

public static void ApplyMode(ThemeMode mode)
=> Apply(new ThemeSettings { Mode = mode, FontScale = CurrentFontScale, Density = CurrentDensity, ReduceMotion = UserReducesMotion });

public static void ApplyDensity(DensityMode density)
=> Apply(new ThemeSettings { Mode = CurrentMode, FontScale = CurrentFontScale, Density = density, ReduceMotion = UserReducesMotion });

public static void ApplyFontScale(double scale)
=> Apply(new ThemeSettings { Mode = CurrentMode, FontScale = ClampFont(scale), Density = CurrentDensity, ReduceMotion = UserReducesMotion });

public static void ApplyReducedMotion(bool reduceMotion)
=> Apply(new ThemeSettings { Mode = CurrentMode, FontScale = CurrentFontScale, Density = CurrentDensity, ReduceMotion = reduceMotion });

public static void ToggleTheme()
{
ThemeMode effective = CurrentMode == ThemeMode.System ? ResolveSystem() : CurrentMode;
ApplyMode(effective == ThemeMode.Dark ? ThemeMode.Light : ThemeMode.Dark);
}

private static void ApplyPalette(ThemeMode effective)
{
if (_app is null) return;

        var designSystem = _app.Resources.MergedDictionaries.FirstOrDefault(dictionary =>
            IsDesignSystem(dictionary.Source));
        if (designSystem is null)
            return;
string file = effective == ThemeMode.Dark ? "Palette.Dark.xaml" : "Palette.Light.xaml";
        var nextPalette = new ResourceDictionary
{
Source = new Uri(
                "pack://application:,,,/Chabokyaar.UI;component/Resources/Tokens/" + file,
UriKind.Absolute)
};
        var currentPalette = designSystem.MergedDictionaries.FirstOrDefault(dictionary =>
            dictionary.Source?.OriginalString.Contains("Palette.", StringComparison.OrdinalIgnoreCase) == true);
        if (currentPalette is null)
        {
            designSystem.MergedDictionaries.Insert(0, nextPalette);
            return;
        }

        currentPalette.Clear();
        foreach (var key in nextPalette.Keys)
            currentPalette[key] = nextPalette[key];
}

    private static bool IsDesignSystem(Uri? source) =>
        source?.OriginalString.EndsWith("DesignSystem.xaml", StringComparison.OrdinalIgnoreCase) == true;

private static void UpdateFontScaleResources(double scale)
{
if (_app is null) return;
scale = ClampFont(scale);

var sizes = new (string Key, double Base)[]
{
("Font.Size.Xs", 12),
("Font.Size.Sm", 12.5),
("Font.Size.Base", 14),
("Font.Size.Md", 15.5),
("Font.Size.Lg", 18),
("Font.Size.Xl", 22),
("Font.Size.Xxl", 28),
("Font.Size.Display", 34),
};
foreach (var (key, b) in sizes)
{
_app.Resources[key] = Math.Max(12, Math.Round(b * scale * 2) / 2);
}
}

private static void UpdateDensityResources(DensityMode density)
{
if (_app is null) return;

bool compact = density == DensityMode.Compact;
_app.Resources["Space.CardPadding"] = new Thickness(compact ? 12 : 16);
_app.Resources["Space.PagePadding"] = new Thickness(
compact ? 16 : 24, 8, compact ? 16 : 24, compact ? 24 : 28);
_app.Resources["Space.RowPadding"] = new Thickness(12, compact ? 8 : 12, 12, compact ? 8 : 12);
_app.Resources["Space.Stack"] = new Thickness(0, 0, 0, compact ? 8 : 12);
_app.Resources["Control.Height"] = compact ? 40.0 : 44.0;
_app.Resources["Control.Height.Sm"] = compact ? 32.0 : 36.0;
_app.Resources["Control.Height.Lg"] = 44.0;
_app.Resources["Control.Height.Input"] = compact ? 40.0 : 44.0;
}

public static double ClampFont(double s)
=> Math.Clamp(Math.Round(s / FontScaleStep) * FontScaleStep, FontScaleMin, FontScaleMax);

private static ThemeMode ResolveSystem()
{
try
{
using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
"Software/Microsoft/Windows/CurrentVersion/Themes/Personalize");
if (key?.GetValue("AppsUseLightTheme") is int v)
{
return v == 0 ? ThemeMode.Dark : ThemeMode.Light;
}
}
catch
{
// ignore — fallback to Light
}
return ThemeMode.Light;
}

private static ThemeSettings Load()
{
try
{
if (!File.Exists(SettingsPath)) return new ThemeSettings();
var s = JsonSerializer.Deserialize<ThemeSettings>(File.ReadAllText(SettingsPath),
new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } });
if (s is null) return new ThemeSettings();
s.FontScale = ClampFont(s.FontScale);
return s;
}
catch
{
return new ThemeSettings();
}
}

private static void Save(ThemeSettings s)
{
try
{
string? dir = Path.GetDirectoryName(SettingsPath);
if (dir is not null) Directory.CreateDirectory(dir);
File.WriteAllText(SettingsPath, JsonSerializer.Serialize(s,
new JsonSerializerOptions
{
WriteIndented = true,
Converters = { new JsonStringEnumConverter() }
}));
}
catch
{
// ignore — theme preference isn't critical
}
}
}
