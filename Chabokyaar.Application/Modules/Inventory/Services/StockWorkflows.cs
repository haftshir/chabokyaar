using System.Collections.Immutable;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Core.Inventory.Exceptions;

namespace Chabokyaar.Application.Modules.Inventory.Services;

public sealed class StockWorkflows(IInventoryRepository repository, IInventoryCatalogReader catalog, TimeProvider clock)
{
    public Task<InventoryResult<StockDocumentDto>> SaveAsync(SaveStockDraftCommand command, CancellationToken token) =>
        repository.WriteAsync(state => WarehouseWorkflows.Write(state, () =>
        {
            if (command.DocumentId == Guid.Empty || !Enum.IsDefined(command.Operation))
                throw new InventoryDomainException("شناسه یا نوع سند معتبر نیست.", "INV.INVALID_DOCUMENT");
            if (state.Documents.TryGetValue(command.DocumentId, out var previous) && previous.PostedAt is not null)
                throw new InventoryDomainException("سند قطعی قابل تغییر نیست.", "INV.ALREADY_POSTED");
            var draft = new StockDocumentDto(command.DocumentId, command.Operation,
                command.Lines.IsDefault ? [] : command.Lines, [], null);
            return (state with { Documents = state.Documents.SetItem(draft.Id, draft) }, draft);
        }), token);

    public async Task<InventoryResult<StockDocumentDto>> PostAsync(PostStockDocumentCommand command, CancellationToken token)
    {
        var snapshot = await repository.ReadAsync(token);
        if (snapshot.Documents.TryGetValue(command.DocumentId, out var posted) && posted.PostedAt is not null)
            return new(posted);
        var products = await catalog.ReadAsync(token);
        return await repository.WriteAsync(state =>
        {
            int? lineNumber = null;
            var (next, result) = WarehouseWorkflows.Write(state, () =>
            {
                if (!state.Documents.TryGetValue(command.DocumentId, out var draft))
                    throw new InventoryDomainException("سند پیدا نشد.", "INV.DOCUMENT_NOT_FOUND");
                if (draft.PostedAt is not null)
                    return (state, draft);
                if (draft.Lines.IsDefaultOrEmpty)
                    throw new InventoryDomainException("سند حداقل یک ردیف لازم دارد.", "INV.EMPTY_DOCUMENT");
                if (draft.Operation != StockOperation.Reverse)
                    RequireCatalog(products);
                var ledger = new InventoryLedger(state);
                var postings = ImmutableArray.CreateBuilder<InventoryPosting>();
                var at = clock.GetUtcNow();

                for (var index = 0; index < draft.Lines.Length; index++)
                {
                    token.ThrowIfCancellationRequested();
                    lineNumber = index + 1;
                    var line = draft.Lines[index];
                    StockLineInputDto resolved = draft.Operation == StockOperation.Purchase
                        ? line with { WarehouseId = line.WarehouseId ?? state.Defaults.PurchaseId } : line;
                    var unit = draft.Operation == StockOperation.Reverse
                        ? state.Postings.FirstOrDefault(posting => posting.Id == line.OriginalMovementId &&
                            posting.Line.ProductId == line.ProductId)?.Unit
                          ?? throw new InventoryDomainException("حرکت اصلی این کالا پیدا نشد.", "INV.MOVEMENT_NOT_FOUND")
                        : RequireItem(products, line.ProductId).Unit;
                    if (draft.Operation == StockOperation.Sale && !(state.Catalog.Items.FirstOrDefault(item => item.Id == line.ProductId)?.IsActive
                        ?? RequireItem(products, line.ProductId).IsActive))
                        throw new InventoryDomainException("قلم غیرفعال قابل فروش نیست.", "CATALOG_ITEM_ARCHIVED");
                    if (draft.Operation is StockOperation.Transfer or StockOperation.Loss && unit == Core.Inventory.Enums.StockUnit.Weighed)
                        resolved = resolved with { Quantity = decimal.Round(resolved.Quantity, 3, MidpointRounding.AwayFromZero) };
                    var posting = new InventoryPosting(Guid.NewGuid(), unit, draft.Operation, resolved, at);
                    ledger.Apply(posting);
                    postings.Add(posting);
                }

                var document = draft with
                {
                    PostedAt = at, MovementIds = postings.Select(posting => posting.Id).ToImmutableArray(),
                    Lines = postings.Select(posting => posting.Line).ToImmutableArray()
                };
                return (state with
                {
                    Postings = state.Postings.AddRange(postings),
                    Documents = state.Documents.SetItem(document.Id, document)
                }, document);
            });
            return (next, result.Error is null ? result : result with { Line = lineNumber });
        }, token);
    }

    internal static void RequireCatalog(InventoryItemsResult products)
    {
        if (!products.Available)
            throw new InventoryDomainException("اطلاعات کاتالوگ در دسترس نیست.", "INV.CATALOG_UNAVAILABLE");
    }

    internal static InventoryItemDto RequireItem(InventoryItemsResult products, Guid id)
    {
        RequireCatalog(products);
        return products.Items.FirstOrDefault(item => item.Id == id) ??
            throw new InventoryDomainException("کالا در کاتالوگ پیدا نشد.", "INV.PRODUCT_NOT_FOUND");
    }
}
