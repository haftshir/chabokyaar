using CommunityToolkit.Mvvm.ComponentModel;

namespace Chabokyaar.UI.ViewModels;

public partial class PlaceholderViewModel : ObservableObject
{
    public string Title   { get; init; } = "";
    public string Message { get; init; } = "این بخش در نسخه‌ی بعدی پیاده‌سازی می‌شود.";
}
