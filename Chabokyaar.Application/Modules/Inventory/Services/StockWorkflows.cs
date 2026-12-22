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
            if (previous?.IsTransferReversal == true)
                throw new InventoryDomainException("از مسیر سند معکوس انتقال استفاده کنید.", "INV.TRANSFER_REVERSAL_REQUIRED");
            var draft = new StockDocumentDto(command.DocumentId, command.Operation,
                command.Lines.IsDefault ? [] : command.Lines, [], null);
            return (state with { Documents = state.Documents.SetItem(draft.Id, draft) }, draft);
        }), token);

    public Task<InventoryResult<StockDocumentDto>> SaveTransferReversalAsync(SaveTransferReversalDraftCommand command, CancellationToken token) =>
        repository.WriteAsync(state => WarehouseWorkflows.Write(state, () =>
        {
            if (command.DocumentId == Guid.Empty)
                throw new InventoryDomainException("شناسه سند معتبر نیست.", "INV.INVALID_DOCUMENT");
            if (state.Documents.TryGetValue(command.DocumentId, out var previous) &&
                (previous.PostedAt is not null || !previous.IsTransferReversal))
                throw new InventoryDomainException("شناسه سند قابل استفاده نیست.", "INV.INVALID_DOCUMENT");
            var original = RequireTransfer(state, command.OriginalMovementId, command.Quantity);
            var line = new StockLineInputDto(original.Line.ProductId, command.Quantity,
                original.Line.DestinationId, original.Line.WarehouseId, OriginalMovementId: original.Id);
            var draft = new StockDocumentDto(command.DocumentId, StockOperation.Reverse, [line], [], null, true);
            return (state with { Documents = state.Documents.SetItem(draft.Id, draft) }, draft);
        }), token);

    public Task<InventoryResult<StockDocumentDto>> PostTransferReversalAsync(PostTransferReversalCommand command, CancellationToken token) =>
        PostAsync(new(command.DocumentId), token, true);

    private static InventoryPosting RequireTransfer(InventoryState state, Guid id, decimal quantity)
    {
        var original = state.Postings.FirstOrDefault(posting => posting.Id == id && !posting.IsCount &&
            posting.Operation == StockOperation.Transfer && posting.Line.OriginalMovementId is null)
            ?? throw new InventoryDomainException("فقط حرکت اصلی انتقال قابل برگشت است.", "INV.TRANSFER_REVERSAL_REQUIRED");
        var reversed = state.Postings.Where(posting => posting.Operation == StockOperation.Reverse &&
            posting.Line.OriginalMovementId == id).Sum(posting => posting.Line.Quantity);
        if (quantity <= 0 || quantity > original.Line.Quantity - reversed ||
            (original.Unit == Core.Inventory.Enums.StockUnit.Counted ? quantity != decimal.Truncate(quantity) : quantity != decimal.Round(quantity, 3)))
            throw new InventoryDomainException("مقدار برگشت معتبر نیست.", "INV.INVALID_REVERSAL_QUANTITY");
        return original;
    }

    public async Task<InventoryResult<StockDocumentDto>> PostAsync(PostStockDocumentCommand command, CancellationToken token, bool transferOnly = false)
    {
        var snapshot = await repository.ReadAsync(token);
        if (snapshot.Documents.TryGetValue(command.DocumentId, out var posted) && posted.PostedAt is not null &&
            (!transferOnly || posted.IsTransferReversal))
            return new(posted);
        var products = await catalog.ReadAsync(token);
        return await repository.WriteAsync(state =>
        {
            int? lineNumber = null;
            var (next, result) = WarehouseWorkflows.Write(state, () =>
            {
                if (!state.Documents.TryGetValue(command.DocumentId, out var draft))
                    throw new InventoryDomainException("سند پیدا نشد.", "INV.DOCUMENT_NOT_FOUND");
                if (transferOnly && !draft.IsTransferReversal)
                    throw new InventoryDomainException("سند معکوس انتقال لازم است.", "INV.TRANSFER_REVERSAL_REQUIRED");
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
                    if (draft.IsTransferReversal)
                        RequireTransfer(state, line.OriginalMovementId ?? Guid.Empty, line.Quantity);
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
