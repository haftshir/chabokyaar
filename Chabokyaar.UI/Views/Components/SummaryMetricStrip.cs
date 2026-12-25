using System.Windows;
using System.Windows.Controls;
using System.Collections;

namespace Chabokyaar.UI.Views.Components;

public sealed class SummaryMetricStrip : Control
{
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable), typeof(SummaryMetricStrip));

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }
}
