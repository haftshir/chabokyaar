using CommunityToolkit.Mvvm.ComponentModel;

namespace Chabokyaar.UI.Models;

/// <summary>مرحلهٔ فرم چندمرحله‌ای (طبق اصل «یک سؤال در هر لحظه» در بلوپرینت طراحی).</summary>
public partial class StepItem : ObservableObject
{
    public string Number { get; init; } = "";
    public string Title { get; init; } = "";

    [ObservableProperty] private bool isActive;
    [ObservableProperty] private bool isCompleted;
}

/// <summary>ردیف یادآور یا هشدار عملیاتی در داشبورد. IconKey: warning | calendar | info</summary>
public partial class ReminderRow : ObservableObject
{
    public string Title { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public string Severity { get; init; } = "warn"; // warn | danger | info
    public string ActionLabel { get; init; } = "";
    public string IconKey { get; init; } = "calendar";
}
