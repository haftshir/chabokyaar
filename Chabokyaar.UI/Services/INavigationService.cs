namespace Chabokyaar.UI.Services;

/// <summary>
/// قرارداد ناوبری سراسری پوسته (Shell).
/// تمام متدها fire-and-forget هستند و پیاده‌سازی آن‌ها در MainViewModel به‌صورت async انجام می‌شود.
/// پیش از هر جابه‌جایی، اگر ViewModel فعلی پیاده‌ساز <see cref="IDirtyState"/> باشد
/// و <c>HasUnsavedChanges</c> برابر <c>true</c> باشد، دیالوگ محافظت از تغییرات (Forgiveness) نمایش داده می‌شود.
/// </summary>
public interface INavigationService
{
    void NavigateToHub();
    void NavigateToSettings();
    void NavigateToModule(string moduleKey);
    void NavigateToPage(string moduleKey, string pageKey, object? parameter = null);
    void GoBack();
}
