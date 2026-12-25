using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Chabokyaar.UI.Views.Components;

[TemplatePart(Name = SearchPart, Type = typeof(TextBox))]
public sealed class SearchFilterBar : Control
{
    private const string SearchPart = "PART_Search";
    private TextBox? _editor;

    public static RoutedUICommand FocusSearchCommand { get; } =
        new("فوکوس جستجو", nameof(FocusSearchCommand), typeof(SearchFilterBar));

    public SearchFilterBar()
    {
        CommandBindings.Add(new CommandBinding(FocusSearchCommand, (_, _) => FocusSearch()));
        InputBindings.Add(new KeyBinding(FocusSearchCommand, Key.F, ModifierKeys.Control));
    }

    public static readonly DependencyProperty SearchTextProperty = DependencyProperty.Register(
        nameof(SearchText), typeof(string), typeof(SearchFilterBar), new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder), typeof(string), typeof(SearchFilterBar), new PropertyMetadata("جستجو…"));

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public static readonly DependencyProperty SearchCommandProperty = DependencyProperty.Register(
        nameof(SearchCommand), typeof(ICommand), typeof(SearchFilterBar));

    public ICommand? SearchCommand
    {
        get => (ICommand?)GetValue(SearchCommandProperty);
        set => SetValue(SearchCommandProperty, value);
    }

    public static readonly DependencyProperty FiltersProperty = DependencyProperty.Register(
        nameof(Filters), typeof(object), typeof(SearchFilterBar));

    public object? Filters
    {
        get => (object?)GetValue(FiltersProperty);
        set => SetValue(FiltersProperty, value);
    }

    public override void OnApplyTemplate()
    {
        if (_editor is not null)
            _editor.PreviewKeyDown -= OnEditorKeyDown;

        if (GetTemplateChild("PART_Clear") is Button previousClear)
            previousClear.Click -= OnClear;

        base.OnApplyTemplate();
        _editor = GetTemplateChild(SearchPart) as TextBox;
        if (_editor is not null)
            _editor.PreviewKeyDown += OnEditorKeyDown;

        if (GetTemplateChild("PART_Clear") is Button clear)
            clear.Click += OnClear;
    }

    public bool FocusSearch()
    {
        ApplyTemplate();
        return _editor?.Focus() == true;
    }

    private void OnClear(object sender, RoutedEventArgs args)
    {
        SetCurrentValue(SearchTextProperty, "");
        RunSearch();
        FocusSearch();
    }

    private void OnEditorKeyDown(object sender, KeyEventArgs args)
    {
        if (args.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
        {
            args.Handled = true;
            RunSearch();
        }
    }

    private void RunSearch()
    {
        if (SearchCommand?.CanExecute(null) == true)
            SearchCommand.Execute(null);
    }
}
