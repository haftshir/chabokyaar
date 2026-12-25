using System.Windows;
using System.Windows.Controls;

namespace Chabokyaar.UI.Views.Components;

public sealed class LoadingSkeletonView : Control
{
    public static readonly DependencyProperty IsBusyProperty = DependencyProperty.Register(
        nameof(IsBusy), typeof(bool), typeof(LoadingSkeletonView), new PropertyMetadata(true));

    public bool IsBusy
    {
        get => (bool)GetValue(IsBusyProperty);
        set => SetValue(IsBusyProperty, value);
    }

    public static readonly DependencyProperty LayoutProperty = DependencyProperty.Register(
        nameof(Layout), typeof(SkeletonLayout), typeof(LoadingSkeletonView), new PropertyMetadata(SkeletonLayout.Table));

    public SkeletonLayout Layout
    {
        get => (SkeletonLayout)GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }
}

public enum SkeletonLayout
{
    Table,
    Cards
}
