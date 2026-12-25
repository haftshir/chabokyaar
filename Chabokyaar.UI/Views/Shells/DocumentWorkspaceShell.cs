using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Chabokyaar.UI.Views.Components;
using Chabokyaar.UI.ViewModels.Base;

namespace Chabokyaar.UI.Views.Shells;

public class DocumentWorkspaceShell : PageShellBase
{
    static DocumentWorkspaceShell()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(DocumentWorkspaceShell), new FrameworkPropertyMetadata(typeof(DocumentWorkspaceShell)));
    }

    public static readonly DependencyProperty DocumentStatusTextProperty = DependencyProperty.Register(
        nameof(DocumentStatusText), typeof(string), typeof(DocumentWorkspaceShell));

    public string? DocumentStatusText
    {
        get => (string?)GetValue(DocumentStatusTextProperty);
        set => SetValue(DocumentStatusTextProperty, value);
    }

    public static readonly DependencyProperty DocumentStatusToneProperty = DependencyProperty.Register(
        nameof(DocumentStatusTone), typeof(BadgeTone), typeof(DocumentWorkspaceShell), new PropertyMetadata(BadgeTone.Neutral));

    public BadgeTone DocumentStatusTone
    {
        get => (BadgeTone)GetValue(DocumentStatusToneProperty);
        set => SetValue(DocumentStatusToneProperty, value);
    }

    public static readonly DependencyProperty DocumentStatusIconProperty = DependencyProperty.Register(
        nameof(DocumentStatusIcon), typeof(Geometry), typeof(DocumentWorkspaceShell));

    public Geometry? DocumentStatusIcon
    {
        get => (Geometry?)GetValue(DocumentStatusIconProperty);
        set => SetValue(DocumentStatusIconProperty, value);
    }

    public static readonly DependencyProperty DocumentHeaderContentProperty = DependencyProperty.Register(
        nameof(DocumentHeaderContent), typeof(UIElement), typeof(DocumentWorkspaceShell));

    public UIElement? DocumentHeaderContent
    {
        get => (UIElement?)GetValue(DocumentHeaderContentProperty);
        set => SetValue(DocumentHeaderContentProperty, value);
    }

    public static readonly DependencyProperty DocumentLinesContentProperty = DependencyProperty.Register(
        nameof(DocumentLinesContent), typeof(UIElement), typeof(DocumentWorkspaceShell));

    public UIElement? DocumentLinesContent
    {
        get => (UIElement?)GetValue(DocumentLinesContentProperty);
        set => SetValue(DocumentLinesContentProperty, value);
    }

    public static readonly DependencyProperty StickyFooterSummaryContentProperty = DependencyProperty.Register(
        nameof(StickyFooterSummaryContent), typeof(UIElement), typeof(DocumentWorkspaceShell));

    public UIElement? StickyFooterSummaryContent
    {
        get => (UIElement?)GetValue(StickyFooterSummaryContentProperty);
        set => SetValue(StickyFooterSummaryContentProperty, value);
    }

    public static readonly DependencyProperty SaveDraftTextProperty = DependencyProperty.Register(
        nameof(SaveDraftText), typeof(string), typeof(DocumentWorkspaceShell), new PropertyMetadata("ثبت موقت"));

    public string SaveDraftText
    {
        get => (string)GetValue(SaveDraftTextProperty);
        set => SetValue(SaveDraftTextProperty, value);
    }

    public static readonly DependencyProperty SaveDraftCommandProperty = DependencyProperty.Register(
        nameof(SaveDraftCommand), typeof(ICommand), typeof(DocumentWorkspaceShell));

    public ICommand? SaveDraftCommand
    {
        get => (ICommand?)GetValue(SaveDraftCommandProperty);
        set => SetValue(SaveDraftCommandProperty, value);
    }

    public static readonly DependencyProperty IsBusyProperty = DependencyProperty.Register(
        nameof(IsBusy), typeof(bool), typeof(DocumentWorkspaceShell), new PropertyMetadata(false));

    public bool IsBusy
    {
        get => (bool)GetValue(IsBusyProperty);
        set => SetValue(IsBusyProperty, value);
    }

    public static readonly DependencyProperty ErrorProperty = DependencyProperty.Register(
        nameof(Error), typeof(PageError), typeof(DocumentWorkspaceShell));

    public PageError? Error
    {
        get => (PageError?)GetValue(ErrorProperty);
        set => SetValue(ErrorProperty, value);
    }
}
