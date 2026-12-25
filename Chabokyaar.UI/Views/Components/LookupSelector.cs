using System.Collections;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Chabokyaar.UI.Helpers;

namespace Chabokyaar.UI.Views.Components;

[TemplatePart(Name = SearchPart, Type = typeof(TextBox))]
[TemplatePart(Name = ChoicesPart, Type = typeof(ComboBox))]
public sealed class LookupSelector : Control
{
    private const string SearchPart = "PART_Search";
    private const string ChoicesPart = "PART_Choices";
    private readonly CollectionViewSource _viewSource = new();
    private TextBox? _editor;
    private ComboBox? _choices;

    public LookupSelector()
    {
        _viewSource.Filter += FilterItem;
    }

    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable), typeof(LookupSelector), new PropertyMetadata(null, OnItemsSourceChanged));

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(
        nameof(SelectedItem), typeof(object), typeof(LookupSelector), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public object? SelectedItem
    {
        get => (object?)GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public static readonly DependencyProperty DisplayMemberPathProperty = DependencyProperty.Register(
        nameof(DisplayMemberPath), typeof(string), typeof(LookupSelector), new PropertyMetadata("", OnFilterChanged));

    public string DisplayMemberPath
    {
        get => (string)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    public static readonly DependencyProperty SearchTextProperty = DependencyProperty.Register(
        nameof(SearchText), typeof(string), typeof(LookupSelector), new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnFilterChanged));

    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder), typeof(string), typeof(LookupSelector), new PropertyMetadata("جستجو در گزینه‌ها…"));

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public static readonly DependencyProperty QuickCreateCommandProperty = DependencyProperty.Register(
        nameof(QuickCreateCommand), typeof(ICommand), typeof(LookupSelector));

    public ICommand? QuickCreateCommand
    {
        get => (ICommand?)GetValue(QuickCreateCommandProperty);
        set => SetValue(QuickCreateCommandProperty, value);
    }

    public static readonly DependencyProperty QuickCreateTextProperty = DependencyProperty.Register(
        nameof(QuickCreateText), typeof(string), typeof(LookupSelector), new PropertyMetadata("+ تعریف سریع"));

    public string QuickCreateText
    {
        get => (string)GetValue(QuickCreateTextProperty);
        set => SetValue(QuickCreateTextProperty, value);
    }

    private static readonly DependencyPropertyKey FilteredItemsPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(FilteredItems), typeof(ICollectionView), typeof(LookupSelector), new PropertyMetadata(null));

    public static readonly DependencyProperty FilteredItemsProperty = FilteredItemsPropertyKey.DependencyProperty;
    public ICollectionView? FilteredItems => (ICollectionView?)GetValue(FilteredItemsProperty);

    public override void OnApplyTemplate()
    {
        if (_editor is not null)
            _editor.PreviewKeyDown -= OnSearchKeyDown;

        base.OnApplyTemplate();

        _editor = GetTemplateChild(SearchPart) as TextBox;
        _choices = GetTemplateChild(ChoicesPart) as ComboBox;
        if (_editor is not null)
            _editor.PreviewKeyDown += OnSearchKeyDown;
    }

    private static void OnItemsSourceChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var selector = (LookupSelector)owner;
        selector._viewSource.Source = args.NewValue is ICollectionView view ? view.SourceCollection : args.NewValue;
        selector.SetValue(FilteredItemsPropertyKey, selector._viewSource.View);
    }

    private static void OnFilterChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
        => ((LookupSelector)owner).FilteredItems?.Refresh();

    private void FilterItem(object sender, FilterEventArgs args)
    {
        if (ReferenceEquals(args.Item, SelectedItem) || string.IsNullOrWhiteSpace(SearchText))
        {
            args.Accepted = true;
            return;
        }

        object? displayValue = args.Item;
        if (!string.IsNullOrWhiteSpace(DisplayMemberPath))
        {
            foreach (var segment in DisplayMemberPath.Split('.'))
            {
                if (displayValue is null)
                    break;

                displayValue = TypeDescriptor.GetProperties(displayValue).Find(segment, false)?.GetValue(displayValue);
            }
        }

        var text = NormalizeSearch(displayValue?.ToString() ?? "");
        args.Accepted = text.Contains(NormalizeSearch(SearchText.Trim()), StringComparison.CurrentCultureIgnoreCase);
    }

    private static string NormalizeSearch(string text)
        => PersianDigits.ToFa(text.Replace('ي', 'ی').Replace('ك', 'ک'));

    private void OnSearchKeyDown(object sender, KeyEventArgs args)
    {
        if (_choices is null || args.Key is not (Key.Enter or Key.Down) ||
            Keyboard.Modifiers != ModifierKeys.None)
            return;

        args.Handled = true;
        _choices.Focus();
        _choices.IsDropDownOpen = true;
    }
}
