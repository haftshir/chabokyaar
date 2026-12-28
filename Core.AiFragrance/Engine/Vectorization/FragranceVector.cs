using Core.AiFragrance.Domain;

namespace Core.AiFragrance.Engine.Vectorization;

public sealed class FragranceVector
{
    public Dictionary<int, double> Notes { get; } = new();
    public Dictionary<int, double> Accords { get; } = new();
    public HashSet<string> AccordSlugs { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> NoteSlugs { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<FragranceFamily> Families { get; } = new();
    public Dictionary<Occasion, double> OccasionAffinities { get; } = new();

    public double LongevityScore { get; set; }
    public double SillageScore { get; set; }
    public double WarmthScore { get; set; }
    public double SweetnessScore { get; set; }
    public double FreshnessScore { get; set; }
    public double WinterScore { get; set; }
    public double SpringScore { get; set; }
    public double SummerScore { get; set; }
    public double AutumnScore { get; set; }
    public double DayScore { get; set; }
    public double NightScore { get; set; }
    public double MasculinityScore { get; set; }
}
