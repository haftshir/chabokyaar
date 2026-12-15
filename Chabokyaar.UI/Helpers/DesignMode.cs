using System.ComponentModel;
using System.Diagnostics;
using System.Windows;

namespace Chabokyaar.UI.Helpers;

/// <summary>
/// تشخیص حالت Designer در WPF.
/// سه لایهٔ تشخیص: LicenseManager، نام process، و DesignerProperties.
/// </summary>
public static class DesignMode
{
public static bool IsInDesign
{
get
{
// ۱. VS Designer معمولاً این را true می‌کند
if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
{
return true;
}

// ۲. process host — devenv.exe (VS) یا XDesProc.exe (designer host)
try
{
string name = Process.GetCurrentProcess().ProcessName;
if (string.Equals(name, "devenv", StringComparison.OrdinalIgnoreCase) ||
string.Equals(name, "XDesProc", StringComparison.OrdinalIgnoreCase))
{
return true;
}
}
catch
{
// process access denied — نادیده بگیر
}

// ۳. framework check (سخت‌گیرانه — معمولاً false حتی در designer)
return DesignerProperties.GetIsInDesignMode(new DependencyObject());
}
}
}