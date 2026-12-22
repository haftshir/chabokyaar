using Chabokyaar.Application.Modules.Inventory.DTOs;

namespace Chabokyaar.Application.Modules.Inventory.Commands;

public sealed record SaveInitialStockCardCommand(Guid BatchId, InitialStockCardDto Card);
public sealed record RemoveInitialStockCardCommand(Guid BatchId, Guid CardId);
public sealed record CommitInitialStockBatchCommand(Guid BatchId);
