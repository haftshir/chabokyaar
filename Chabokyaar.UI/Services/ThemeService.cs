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

if (persist) Save(s);
Changed?.Invoke(null, EventArgs.Empty);
}

public static void ApplyMode(ThemeMode mode)
=> Apply(new ThemeSettings { Mode = mode, FontScale = CurrentFontScale, Density = CurrentDensity });

public static void ApplyDensity(DensityMode density)
=> Apply(new ThemeSettings { Mode = CurrentMode, FontScale = CurrentFontScale, Density = density });

public static void ApplyFontScale(double scale)
=> Apply(new ThemeSettings { Mode = CurrentMode, FontScale = ClampFont(scale), Density = CurrentDensity });

public static void ToggleTheme()
{
ThemeMode effective = CurrentMode == ThemeMode.System ? ResolveSystem() : CurrentMode;
ApplyMode(effective == ThemeMode.Dark ? ThemeMode.Light : ThemeMode.Dark);
}

private static void ApplyPalette(ThemeMode effective)
{
if (_app is null) return;

for (int i = _app.Resources.MergedDictionaries.Count - 1; i >= 0; i--)
{
var d = _app.Resources.MergedDictionaries[i];
if (d.Source is Uri u && u.OriginalString.Contains("Palette.", StringComparison.Ordinal))
{
_app.Resources.MergedDictionaries.RemoveAt(i);
}
}

string file = effective == ThemeMode.Dark ? "Palette.Dark.xaml" : "Palette.Light.xaml";
var palette = new ResourceDictionary
{
Source = new Uri(
"pack://application:,,,/Chabokyaar.UI;component/Resources/Tokens/" + file,
UriKind.Absolute)
};
_app.Resources.MergedDictionaries.Insert(0, palette);
}

private static void UpdateFontScaleResources(double scale)
{
if (_app is null) return;
scale = ClampFont(scale);

var sizes = new (string Key, double Base)[]
{
("Font.Size.Xs", 11),
("Font.Size.Sm", 12.5),
("Font.Size.Base", 14),
("Font.Size.Md", 15.5),
("Font.Size.Lg", 17.5),
("Font.Size.Xl", 22),
("Font.Size.Xxl", 28),
("Font.Size.Display", 34),
};
foreach (var (key, b) in sizes)
{
_app.Resources[key] = Math.Round(b * scale * 2) / 2;
}
}

private static void UpdateDensityResources(DensityMode density)
{
if (_app is null) return;

bool compact = density == DensityMode.Compact;
_app.Resources["Space.CardPadding"] = new Thickness(compact ? 12 : 16);
_app.Resources["Space.PagePadding"] = new Thickness(
compact ? 14 : 20, 0, compact ? 14 : 20, compact ? 24 : 32);
_app.Resources["Space.RowPadding"] = new Thickness(compact ? 9 : 12);
_app.Resources["Space.Stack"] = new Thickness(0, 0, 0, compact ? 8 : 12);
_app.Resources["Control.Height"] = compact ? 34.0 : 38.0;
_app.Resources["Control.Height.Sm"] = compact ? 26.0 : 28.0;
_app.Resources["Control.Height.Lg"] = compact ? 40.0 : 46.0;
_app.Resources["Control.Height.Input"] = compact ? 36.0 : 42.0;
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