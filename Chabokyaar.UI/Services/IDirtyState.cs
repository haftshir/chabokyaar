namespace Chabokyaar.UI.Services;

/// <summary>
/// تشخیص تغییرات ذخیره‌نشده در یک ViewModel.
/// NavigationService قبل از هر ناوبری این را چک می‌کند.
/// </summary>
public interface IDirtyState
{
    /// <summary>آیا داده‌ی ذخیره‌نشده‌ای دارد؟</summary>
    bool HasUnsavedChanges { get; }

    /// <summary>توضیح کوتاه برای نمایش در دیالوگ.</summary>
    string UnsavedChangesDescription { get; }
}

/// <summary>
/// قابلیت ذخیره/دور ریختن تغییرات. برای صفحه‌هایی که IDirtyState هستند.
/// </summary>
public interface IDraftable : IDirtyState
{
    /// <summary>ذخیره‌ی دائمی. اگر موفق نبود، ErrorMessage ست می‌شود.</summary>
    Task<SaveOutcome> SaveAsync();

    /// <summary>دور ریختن تغییرات + پاک کردن draft.</summary>
    void DiscardChanges();
}

/// <summary>نتیجه‌ی ذخیره.</summary>
public sealed class SaveOutcome
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }

    public static SaveOutcome Ok() => new() { Success = true };
    public static SaveOutcome Fail(string message) => new() { Success = false, ErrorMessage = message };
}

/// <summary>نتیجه‌ی دیالوگ Save-Check.</summary>
public enum UnsavedChangesResult
{
    Save,
    Discard,
    Cancel
}
