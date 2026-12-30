using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Chabokyaar.UI.Views.Components;

public partial class MultiSelectChipGroup : UserControl
{
    public MultiSelectChipGroup()
    {
        InitializeComponent();
    }

    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable), typeof(MultiSelectChipGroup));

    public static readonly DependencyProperty SelectionModeProperty = DependencyProperty.Register(
        nameof(SelectionMode), typeof(ChipSelectionMode), typeof(MultiSelectChipGroup),
        new PropertyMetadata(ChipSelectionMode.Multiple));

    public static readonly DependencyProperty SelectionChangedCommandProperty = DependencyProperty.Register(
        nameof(SelectionChangedCommand), typeof(ICommand), typeof(MultiSelectChipGroup));

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public ChipSelectionMode SelectionMode
    {
        get => (ChipSelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    public ICommand? SelectionChangedCommand
    {
        get => (ICommand?)GetValue(SelectionChangedCommandProperty);
        set => SetValue(SelectionChangedCommandProperty, value);
    }

    private void OnChipClick(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton button || button.Tag is not ChipOptionItem clicked)
            return;

        if (SelectionMode == ChipSelectionMode.Single && ItemsSource is not null)
        {
            foreach (var obj in ItemsSource)
            {
                if (obj is ChipOptionItem item && !ReferenceEquals(item, clicked))
                    item.IsSelected = false;
            }
            clicked.IsSelected = true;
        }

        if (SelectionChangedCommand?.CanExecute(clicked) == true)
            SelectionChangedCommand.Execute(clicked);
    }
}
