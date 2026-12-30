using Chabokyaar.Application.Modules.AiFragrance.Ports;
using Chabokyaar.Application.Modules.Commerce.Ports;

namespace Chabokyaar.Application.Modules.AiFragrance.Fakes;

public sealed class InMemoryAiFragranceFormulaSyncBridge : IAiFragranceFormulaSyncPort
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, AiFormulaDefinition> _syncedFormulas = new();

    public Task SyncFormulaAsync(
        CustomerFormulaEntry formula,
        IReadOnlyList<ShopBulkEssenceEntry> essences,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var essenceById = essences.ToDictionary(e => e.EssencePerfumeId);

        var ingredients = new List<(Guid CatalogItemId, string Quality, decimal WeightPercent)>(formula.Parts.Count);
        foreach (var part in formula.Parts)
        {
            if (essenceById.TryGetValue(part.EssencePerfumeId, out var essence) && essence.CatalogItemId.HasValue)
            {
                ingredients.Add((essence.CatalogItemId.Value, "ممتاز", part.SharePercent));
            }
        }

        string description = string.IsNullOrWhiteSpace(formula.CustomerName)
            ? (formula.SellerNote ?? "فرمول ذخیره‌شده از آتلیه رایحه")
            : $"فرمول اختصاصی {formula.CustomerName.Trim()}";

        var definition = new AiFormulaDefinition(
            Id: formula.FormulaId,
            Title: formula.Title,
            Description: description,
            Ingredients: ingredients);

        lock (_gate)
        {
            _syncedFormulas[formula.FormulaId] = definition;
        }

        return Task.CompletedTask;
    }

    public IReadOnlyList<AiFormulaDefinition> GetSyncedDefinitions()
    {
        lock (_gate)
        {
            return _syncedFormulas.Values.ToList();
        }
    }
}
