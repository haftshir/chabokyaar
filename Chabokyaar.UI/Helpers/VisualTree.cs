using System.Windows;
using System.Windows.Media;

namespace Chabokyaar.UI.Helpers;

/// <summary>
/// Helper های عمومی برای پیمایش Visual Tree.
/// جایگزین کپی‌های محلی در View های مختلف.
/// </summary>
public static class VisualTree
{
    /// <summary>اولین والد (یا خود) از نوع T را برمی‌گرداند.</summary>
    public static T? FindVisualAncestor<T>(this DependencyObject? child) where T : DependencyObject
    {
        var current = child;
        while (current is not null)
        {
            if (current is T typed) return typed;
            current = GetParent(current);
        }
        return null;
    }

    /// <summary>اولین فرزند (به‌صورت عمق-اول) از نوع T را برمی‌گرداند.</summary>
    public static T? FindVisualChild<T>(this DependencyObject? parent) where T : DependencyObject
    {
        if (parent is null) return null;
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (int i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T typed) return typed;
            var nested = FindVisualChild<T>(child);
            if (nested is not null) return nested;
        }
        return null;
    }

    private static DependencyObject? GetParent(DependencyObject current)
    {
        if (current is Visual || current is System.Windows.Media.Media3D.Visual3D)
            return VisualTreeHelper.GetParent(current);
        return LogicalTreeHelper.GetParent(current);
    }
}
