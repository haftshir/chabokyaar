using System.Collections;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Chabokyaar.UI.Views.Components;

public partial class RemovableTagInput : UserControl
{
    public RemovableTagInput()
    {
        InitializeComponent();
    }

    public static readonly DependencyProperty TagsProperty = DependencyProperty.Register(
        nameof(Tags), typeof(IEnumerable), typeof(RemovableTagInput));

    public static readonly DependencyProperty SuggestionsProperty = DependencyProperty.Register(
        nameof(Suggestions), typeof(IEnumerable), typeof(RemovableTagInput),
        new PropertyMetadata(null, OnSuggestionsOrInputChanged));

    public static readonly DependencyProperty InputTextProperty = DependencyProperty.Register(
        nameof(InputText), typeof(string), typeof(RemovableTagInput),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSuggestionsOrInputChanged));

    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder), typeof(string), typeof(RemovableTagInput),
        new PropertyMetadata("تایپ کنید و Enter بزنید..."));

    public static readonly DependencyProperty AddTagCommandProperty = DependencyProperty.Register(
        nameof(AddTagCommand), typeof(ICommand), typeof(RemovableTagInput));

    public static readonly DependencyProperty RemoveTagCommandProperty = DependencyProperty.Register(
        nameof(RemoveTagCommand), typeof(ICommand), typeof(RemovableTagInput));

    public IEnumerable? Tags
    {
        get => (IEnumerable?)GetValue(TagsProperty);
        set => SetValue(TagsProperty, value);
    }

    public IEnumerable? Suggestions
    {
        get => (IEnumerable?)GetValue(SuggestionsProperty);
        set => SetValue(SuggestionsProperty, value);
    }

    public string InputText
    {
        get => (string)GetValue(InputTextProperty);
        set => SetValue(InputTextProperty, value);
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public ICommand? AddTagCommand
    {
        get => (ICommand?)GetValue(AddTagCommandProperty);
        set => SetValue(AddTagCommandProperty, value);
    }

    public ICommand? RemoveTagCommand
    {
        get => (ICommand?)GetValue(RemoveTagCommandProperty);
        set => SetValue(RemoveTagCommandProperty, value);
    }

    public ObservableCollection<TagChipItem> FilteredSuggestions { get; } = new();

    private static void OnSuggestionsOrInputChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((RemovableTagInput)d).RefreshSuggestions();

    private void RefreshSuggestions()
    {
        FilteredSuggestions.Clear();
        var query = (InputText ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(query) || Suggestions is null)
        {
            SuggestionsList.Visibility = Visibility.Collapsed;
            return;
        }

        var count = 0;
        foreach (var obj in Suggestions)
        {
            if (obj is TagChipItem item &&
                (item.Label.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                 item.DisplayText.Contains(query, StringComparison.OrdinalIgnoreCase)))
            {
                FilteredSuggestions.Add(item);
                count++;
                if (count >= 8)
                    break;
            }
        }

        SuggestionsList.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnInputPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;
        object? payload = FilteredSuggestions.Count > 0 ? FilteredSuggestions[0] : InputText?.Trim();
        if (payload is string s && string.IsNullOrWhiteSpace(s))
            return;

        if (AddTagCommand?.CanExecute(payload) == true)
        {
            AddTagCommand.Execute(payload);
            InputText = string.Empty;
        }
    }

    private void OnSuggestionClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: TagChipItem item })
            return;

        if (AddTagCommand?.CanExecute(item) == true)
        {
            AddTagCommand.Execute(item);
            InputText = string.Empty;
        }
    }

    private void OnRemoveTagClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: TagChipItem item })
            return;

        if (RemoveTagCommand?.CanExecute(item) == true)
            RemoveTagCommand.Execute(item);
    }
}
