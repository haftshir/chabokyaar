using System.Collections.ObjectModel;
using Chabokyaar.UI.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Chabokyaar.UI.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    public int PerfumeCount      { get; init; } = 186;
    public int PerfumeDelta      { get; init; } = 12;
    public long InventoryGrams   { get; init; } = 2480;
    public int InventoryBottles  { get; init; } = 49;
    public long FixatorGrams     { get; init; } = 1260;
    public int ChecksDueCount    { get; init; } = 3;
    public int NearestChequeDays { get; init; } = 5;

    public ObservableCollection<ReminderRow> Reminders { get; } = new()
    {
        new ReminderRow
        {
            Title = "بازبینی اقلام دارای موجودی زیر حد مجاز",
            Subtitle = "۳ ردیف نیازمند تصمیم‌گیری تأمین در این هفته",
            Severity = "warn",
            ActionLabel = "بررسی",
            IconKey = "warning"
        },
        new ReminderRow
        {
            Title = "سررسید تسویه حساب دوره‌ای",
            Subtitle = "۵ روز تا نزدیک‌ترین موعد تسویه باقی مانده است",
            Severity = "info",
            ActionLabel = "جزئیات",
            IconKey = "calendar"
        }
    };
}
