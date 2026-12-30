using System.Windows;
using System.Windows.Controls;
using Chabokyaar.UI.Helpers;

namespace Chabokyaar.UI.Views.Components;

public partial class SensoryProgressBar : UserControl
{
    public SensoryProgressBar()
    {
        InitializeComponent();
        Loaded += (_, _) => UpdateVisuals();
    }

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(SensoryProgressBar), new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(SensoryProgressBar),
        new PropertyMetadata(0d, OnValueChanged));

    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
        nameof(Maximum), typeof(double), typeof(SensoryProgressBar),
        new PropertyMetadata(100d, OnValueChanged));

    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(
        nameof(Tone), typeof(BadgeTone), typeof(SensoryProgressBar),
        new PropertyMetadata(BadgeTone.Success, OnToneChanged));

    public static readonly DependencyProperty ShowPercentProperty = DependencyProperty.Register(
        nameof(ShowPercent), typeof(bool), typeof(SensoryProgressBar),
        new PropertyMetadata(true, OnValueChanged));

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public BadgeTone Tone
    {
        get => (BadgeTone)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    public bool ShowPercent
    {
        get => (bool)GetValue(ShowPercentProperty);
        set => SetValue(ShowPercentProperty, value);
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((SensoryProgressBar)d).UpdateVisuals();

    private static void OnToneChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((SensoryProgressBar)d).UpdateToneBrush();

    private void OnTrackSizeChanged(object sender, SizeChangedEventArgs e)
        => UpdateFillWidth();

    private void UpdateVisuals()
    {
        UpdateToneBrush();
        UpdateFillWidth();
        PercentLabel.Visibility = ShowPercent ? Visibility.Visible : Visibility.Collapsed;
        var ratio = Maximum > 0 ? Math.Clamp(Value / Maximum, 0d, 1d) : 0d;
        var percent = (int)Math.Round(ratio * 100d);
        PercentLabel.Text = $"{PersianDigits.FormatNumber(percent)}٪";
    }

    private void UpdateFillWidth()
    {
        var trackWidth = TrackBorder.ActualWidth;
        if (trackWidth <= 0)
            return;

        var ratio = Maximum > 0 ? Math.Clamp(Value / Maximum, 0d, 1d) : 0d;
        FillBar.Width = Math.Round(trackWidth * ratio, 1);
    }

    private void UpdateToneBrush()
    {
        var key = Tone switch
        {
            BadgeTone.Info => "Info",
            BadgeTone.Warning => "Warn",
            BadgeTone.Danger => "Danger",
            BadgeTone.Neutral => "Text2",
            _ => "Accent"
        };
        FillBar.SetResourceReference(Border.BackgroundProperty, key);
    }
}
