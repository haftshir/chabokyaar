namespace Chabokyaar.Application.Modules.Catalog.Commands;

public sealed record SetCatalogItemActiveCommand(Guid ProductId, bool IsActive);
