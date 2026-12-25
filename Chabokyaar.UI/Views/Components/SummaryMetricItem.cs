namespace Chabokyaar.UI.Views.Components;

public sealed record SummaryMetricItem(
    string Title,
    decimal? Value,
    string? Unit = null,
    string? Subtitle = null,
    string ValueFormat = "N0");
