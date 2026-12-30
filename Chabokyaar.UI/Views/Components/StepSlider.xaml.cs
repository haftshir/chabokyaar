using System.Windows;
using System.Windows.Controls;
using Chabokyaar.UI.Helpers;

namespace Chabokyaar.UI.Views.Components;

public partial class StepSlider : UserControl
{
    private bool _syncing;

    public StepSlider()
    {
        InitializeComponent();
        Loaded += (_, _) => SyncFromValue();
    }

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(int), typeof(StepSlider),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValuePropertyChanged));

    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
        nameof(Minimum), typeof(int), typeof(StepSlider), new PropertyMetadata(0));

    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
        nameof(Maximum), typeof(int), typeof(StepSlider), new PropertyMetadata(100));

    public static readonly DependencyProperty StepProperty = DependencyProperty.Register(
        nameof(Step), typeof(int), typeof(StepSlider), new PropertyMetadata(5));

    public static readonly DependencyProperty UnitProperty = DependencyProperty.Register(
        nameof(Unit), typeof(string), typeof(StepSlider), new PropertyMetadata("٪", OnValuePropertyChanged));

    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(
        nameof(IsReadOnly), typeof(bool), typeof(StepSlider), new PropertyMetadata(false, OnReadOnlyChanged));

    public int Value
    {
        get => (int)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public int Minimum
    {
        get => (int)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public int Maximum
    {
        get => (int)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public int Step
    {
        get => (int)GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    public string Unit
    {
        get => (string)GetValue(UnitProperty);
        set => SetValue(UnitProperty, value);
    }

    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    private static void OnValuePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((StepSlider)d).SyncFromValue();

    private static void OnReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (StepSlider)d;
        var enabled = !control.IsReadOnly;
        control.InnerSlider.IsEnabled = enabled;
        control.DecrementButton.IsEnabled = enabled;
        control.IncrementButton.IsEnabled = enabled;
    }

    private void SyncFromValue()
    {
        _syncing = true;
        try
        {
            var clamped = Math.Clamp(Value, Minimum, Maximum);
            InnerSlider.Value = clamped;
            ReadoutText.Text = $"{PersianDigits.FormatNumber(clamped)}{Unit}";
        }
        finally
        {
            _syncing = false;
        }
    }

    private void OnSliderValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_syncing)
            return;

        var step = Math.Max(1, Step);
        var snapped = (int)Math.Round(e.NewValue / step) * step;
        snapped = Math.Clamp(snapped, Minimum, Maximum);
        if (Value != snapped)
            Value = snapped;
        else
            ReadoutText.Text = $"{PersianDigits.FormatNumber(snapped)}{Unit}";
    }

    private void OnDecrementClick(object sender, RoutedEventArgs e)
    {
        var step = Math.Max(1, Step);
        Value = Math.Clamp(Value - step, Minimum, Maximum);
    }

    private void OnIncrementClick(object sender, RoutedEventArgs e)
    {
        var step = Math.Max(1, Step);
        Value = Math.Clamp(Value + step, Minimum, Maximum);
    }
}
