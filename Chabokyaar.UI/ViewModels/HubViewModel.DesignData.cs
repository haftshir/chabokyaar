namespace Chabokyaar.UI.ViewModels;

public partial class HubViewModel
{
    private void LoadMockData()
    {
        SalesTodayLabel = "۱۲٫۴";
        SalesTodayDeltaLabel = "+۱۲٪";
        IsSalesPositive = true;

        LowStockLabel = "۳";
        HasLowStock = true;

        TreasuryBalanceLabel = "۱٫۲۸";
        UpcomingChequesLabel = "۲";

        AttentionItems.Clear();
        AttentionItems.Add(new HubAttentionItem
        {
            Kind = "warn",
            Title = "۳ قلم به آستانهٔ سفارش مجدد رسیده‌اند",
            Subtitle = "بررسی و تأیید تأمین برای جلوگیری از توقف عملیات",
            ActionLabel = "مشاهده فهرست",
            OnAction = () => _nav?.NavigateToPage("resources", "thresholds")
        });
        AttentionItems.Add(new HubAttentionItem
        {
            Kind = "info",
            Title = "۲ سررسید مالی در ۵ روز آینده",
            Subtitle = "مجموع تعهدات پیش‌رو آمادهٔ تطبیق با موجودی خزانه است",
            ActionLabel = "بررسی سررسید",
            OnAction = () => _nav?.NavigateToPage("finance", "commitments")
        });

        RecentActivities.Clear();
        RecentActivities.Add(new HubActivityItem
        {
            AccentColor = "#1F8F5C",
            Message = "سفارش #۱۰۴۸ با موفقیت ثبت و تسویه شد",
            RelativeTime = "۱۰ دقیقه پیش"
        });
        RecentActivities.Add(new HubActivityItem
        {
            AccentColor = "#3EA874",
            Message = "به‌روزرسانی دورهٔ گزارش‌گیری هفتگی انجام شد",
            RelativeTime = "۱ ساعت پیش"
        });
        RecentActivities.Add(new HubActivityItem
        {
            AccentColor = "#B8862C",
            Message = "پیشنهاد بهینه‌سازی موجودی در دستیار هوشمند آماده شد",
            RelativeTime = "امروز، ۰۹:۳۰"
        });

        OnPropertyChanged(nameof(HasAttentionItems));
        OnPropertyChanged(nameof(HasRecentActivities));
    }
}
