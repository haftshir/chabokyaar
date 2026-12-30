using CommunityToolkit.Mvvm.ComponentModel;

namespace Chabokyaar.UI.Views.Components;

public enum ChipSelectionMode
{
    Multiple = 0,
    Single = 1
}

public sealed partial class ChipOptionItem : ObservableObject
{
    public ChipOptionItem(string key, string label, object? tag = null, bool isSelected = false, string? subtitle = null)
    {
        Key = key;
        Label = label;
        Tag = tag;
        this.isSelected = isSelected;
        Subtitle = subtitle;
    }

    public string Key { get; }
    public string Label { get; }
    public string? Subtitle { get; }
    public object? Tag { get; }

    [ObservableProperty]
    private bool isSelected;
}

public sealed record TagChipItem(string Key, string Label, string? Category = null, object? Tag = null)
{
    public string DisplayText => string.IsNullOrWhiteSpace(Category) ? Label : $"{Category}: {Label}";
}
