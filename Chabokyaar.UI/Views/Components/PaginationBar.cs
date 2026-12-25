using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Chabokyaar.UI.Views.Components;

[TemplatePart(Name = PageSizePart, Type = typeof(ComboBox))]
public sealed class PaginationBar : Control
{
    private const string PageSizePart = "PART_PageSize";
    private static readonly IReadOnlyList<int> DefaultSizes = Array.AsReadOnly(new[] { 10, 25, 50, 100 });
    private ComboBox? _pageSizePicker;

    public static readonly DependencyProperty PageNumberProperty = DependencyProperty.Register(
        nameof(PageNumber), typeof(int), typeof(PaginationBar), new PropertyMetadata(1));

    public int PageNumber
    {
        get => (int)GetValue(PageNumberProperty);
        set => SetValue(PageNumberProperty, value);
    }

    public static readonly DependencyProperty PageSizeProperty = DependencyProperty.Register(
        nameof(PageSize), typeof(int), typeof(PaginationBar), new PropertyMetadata(25));

    public int PageSize
    {
        get => (int)GetValue(PageSizeProperty);
        set => SetValue(PageSizeProperty, value);
    }

    public static readonly DependencyProperty TotalCountProperty = DependencyProperty.Register(
        nameof(TotalCount), typeof(int), typeof(PaginationBar), new PropertyMetadata(0));

    public int TotalCount
    {
        get => (int)GetValue(TotalCountProperty);
        set => SetValue(TotalCountProperty, value);
    }

    public static readonly DependencyProperty TotalPagesProperty = DependencyProperty.Register(
        nameof(TotalPages), typeof(int), typeof(PaginationBar), new PropertyMetadata(0));

    public int TotalPages
    {
        get => (int)GetValue(TotalPagesProperty);
        set => SetValue(TotalPagesProperty, value);
    }

    public static readonly DependencyProperty IsBusyProperty = DependencyProperty.Register(
        nameof(IsBusy), typeof(bool), typeof(PaginationBar), new PropertyMetadata(false));

    public bool IsBusy
    {
        get => (bool)GetValue(IsBusyProperty);
        set => SetValue(IsBusyProperty, value);
    }

    public static readonly DependencyProperty PageSizesProperty = DependencyProperty.Register(
        nameof(PageSizes), typeof(IReadOnlyList<int>), typeof(PaginationBar), new PropertyMetadata(DefaultSizes));

    public IReadOnlyList<int> PageSizes
    {
        get => (IReadOnlyList<int>)GetValue(PageSizesProperty);
        set => SetValue(PageSizesProperty, value);
    }

    public static readonly DependencyProperty FirstPageCommandProperty = DependencyProperty.Register(
        nameof(FirstPageCommand), typeof(ICommand), typeof(PaginationBar));

    public ICommand? FirstPageCommand
    {
        get => (ICommand?)GetValue(FirstPageCommandProperty);
        set => SetValue(FirstPageCommandProperty, value);
    }

    public static readonly DependencyProperty PreviousPageCommandProperty = DependencyProperty.Register(
        nameof(PreviousPageCommand), typeof(ICommand), typeof(PaginationBar));

    public ICommand? PreviousPageCommand
    {
        get => (ICommand?)GetValue(PreviousPageCommandProperty);
        set => SetValue(PreviousPageCommandProperty, value);
    }

    public static readonly DependencyProperty NextPageCommandProperty = DependencyProperty.Register(
        nameof(NextPageCommand), typeof(ICommand), typeof(PaginationBar));

    public ICommand? NextPageCommand
    {
        get => (ICommand?)GetValue(NextPageCommandProperty);
        set => SetValue(NextPageCommandProperty, value);
    }

    public static readonly DependencyProperty LastPageCommandProperty = DependencyProperty.Register(
        nameof(LastPageCommand), typeof(ICommand), typeof(PaginationBar));

    public ICommand? LastPageCommand
    {
        get => (ICommand?)GetValue(LastPageCommandProperty);
        set => SetValue(LastPageCommandProperty, value);
    }

    public static readonly DependencyProperty ChangePageSizeCommandProperty = DependencyProperty.Register(
        nameof(ChangePageSizeCommand), typeof(ICommand), typeof(PaginationBar));

    public ICommand? ChangePageSizeCommand
    {
        get => (ICommand?)GetValue(ChangePageSizeCommandProperty);
        set => SetValue(ChangePageSizeCommandProperty, value);
    }

    public override void OnApplyTemplate()
    {
        if (_pageSizePicker is not null)
            _pageSizePicker.SelectionChanged -= OnPageSizeSelected;

        base.OnApplyTemplate();
        _pageSizePicker = GetTemplateChild(PageSizePart) as ComboBox;
        if (_pageSizePicker is not null)
            _pageSizePicker.SelectionChanged += OnPageSizeSelected;
    }

    private void OnPageSizeSelected(object sender, SelectionChangedEventArgs args)
    {
        if (!ReferenceEquals(args.Source, _pageSizePicker) ||
            _pageSizePicker.SelectedItem is not int size || size == PageSize)
            return;

        if (ChangePageSizeCommand?.CanExecute(size) == true)
            ChangePageSizeCommand.Execute(size);
    }
}
