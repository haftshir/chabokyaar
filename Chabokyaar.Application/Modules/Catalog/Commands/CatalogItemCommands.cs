using System.Collections.Immutable;
using Chabokyaar.Application.Modules.Catalog.DTOs;

namespace Chabokyaar.Application.Modules.Catalog.Commands;

public sealed record SetCatalogItemActiveCommand(Guid ProductId, bool IsActive);
public sealed record SetGroupCatalogItemsActiveCommand(ImmutableArray<CatalogItemActiveInputDto> Lines);
