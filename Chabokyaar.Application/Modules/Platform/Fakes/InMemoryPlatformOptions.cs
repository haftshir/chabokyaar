using System.Collections.Immutable;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Ports;
namespace Chabokyaar.Application.Modules.Platform.Fakes;
public sealed record InMemoryPlatformOptions
{
    public const string ExampleFragranceDatabasePath = @"C:\ChabokyaarDemo\fragrance.db";
    public bool RegisteredBusiness { get; init; }
    public bool RichDemoData { get; init; }
    public bool CatalogAvailable { get; init; } = true;
    public DependencyHealth PocketBaseHealth { get; init; } = DependencyHealth.Available;
    public ImmutableDictionary<string, DependencyHealth> FragranceDatabases { get; init; } =
        ImmutableDictionary.Create<string, DependencyHealth>(StringComparer.OrdinalIgnoreCase)
            .Add(AppConfiguration.DefaultFragranceDatabasePath, DependencyHealth.Available)
            .Add(ExampleFragranceDatabasePath, DependencyHealth.Available);
}
