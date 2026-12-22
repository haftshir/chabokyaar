using System.Collections.Immutable;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Catalog.Services;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Core.Catalog.Services;
using Core.Catalog.ValueObjects;
using Core.Inventory.Enums;
using Core.Inventory.Exceptions;
using Core.SharedKernel;

namespace Chabokyaar.Application.Modules.Inventory.Services;

public sealed class InitialStockWorkflows(IInitialStockDraftStore drafts, ICatalogInventoryTransaction transaction,
    IInventoryRepository inventory, IReferenceFragranceReader reference, TimeProvider clock) :
    ICommandHandler<SaveInitialStockCardCommand, InventoryResult<InitialStockDraftDto>>,
    ICommandHandler<RemoveInitialStockCardCommand, InitialStockDraftDto>,
    ICommandHandler<CommitInitialStockBatchCommand, InitialStockBatchResult>,
    IQueryHandler<GetInitialStockDraftQuery, InitialStockDraftDto?>,
    IQueryHandler<CheckInitialStockCardQuery, InventoryResult<IReadOnlyList<InitialStockDuplicateDto>>>,
    IQueryHandler<GetStoreInventoryProductsQuery, PagedResult<StoreInventoryProductDto>>
{
    public async Task<InventoryResult<InitialStockDraftDto>> HandleAsync(SaveInitialStockCardCommand command, CancellationToken cancellationToken = default)
    {
        try
        {
            var state = await inventory.ReadAsync(cancellationToken);
            if (state.InitialStockBatches.ContainsKey(command.BatchId)) throw Invalid("BATCH_COMMITTED", "بسته قبلاً ثبت شده است.");
            var details = await ReferenceAsync(command.Card, cancellationToken);
            ValidateCard(command.BatchId, command.Card);
            var catalog = state.Catalog;
            foreach (var variant in command.Card.Variants)
            {
                var (next, specification) = CatalogWorkflows.Resolve(catalog, command.Card.Profile, variant.Item, details);
                if (CatalogWorkflows.Equivalent(next, specification) is null)
                {
                    ValidateVariant(variant, specification.Unit, state);
                    var item = CatalogItemPolicy.Create(variant.Item.Title, variant.Item.CategoryId, CatalogWorkflows.Categories, specification,
                        Money.FromRials(variant.ReplacementPriceRials!.Value), next.Items, variant.Item.Barcode);
                    next = next with { Items = next.Items.Add(item) };
                }
                catalog = next;
            }
            var draft = await drafts.UpdateAsync(command.BatchId, previous =>
            {
                var cards = previous.Cards.Where(item => item.Id != command.Card.Id).Append(command.Card).ToImmutableArray();
                if (cards.Length > 20) throw Invalid("BATCH_LIMIT", "حداکثر ۲۰ کارت؛ بسته را ثبت کنید.");
                return previous with { Cards = cards };
            }, cancellationToken);
            return new(draft);
        }
        catch (DomainException error) { return new(null, new(error.Code, error.Message)); }
    }

    public Task<InitialStockDraftDto> HandleAsync(RemoveInitialStockCardCommand command, CancellationToken cancellationToken = default) =>
        drafts.UpdateAsync(command.BatchId, draft => draft with { Cards = draft.Cards.Where(card => card.Id != command.CardId).ToImmutableArray() }, cancellationToken);

    public Task<InitialStockDraftDto?> HandleAsync(GetInitialStockDraftQuery query, CancellationToken cancellationToken = default) => drafts.ReadAsync(query.BatchId, cancellationToken);

    public async Task<InventoryResult<IReadOnlyList<InitialStockDuplicateDto>>> HandleAsync(CheckInitialStockCardQuery query, CancellationToken cancellationToken = default)
    {
        try
        {
            var state = await inventory.ReadAsync(cancellationToken);
            var details = await ReferenceAsync(query.Card, cancellationToken);
            var duplicates = new List<InitialStockDuplicateDto>();
            foreach (var variant in query.Card.Variants)
            {
                var (resolved, specification) = CatalogWorkflows.Resolve(state.Catalog, query.Card.Profile, variant.Item, details);
                if (CatalogWorkflows.Equivalent(resolved, specification) is { } existing)
                    duplicates.Add(new(variant.Item.Id, existing.Id, existing.IsActive));
            }
            return new(duplicates.AsReadOnly());
        }
        catch (DomainException error) { return new(null, new(error.Code, error.Message)); }
    }

    public async Task<InitialStockBatchResult> HandleAsync(CommitInitialStockBatchCommand command, CancellationToken cancellationToken = default)
    {
        var snapshot = await inventory.ReadAsync(cancellationToken);
        if (snapshot.InitialStockBatches.TryGetValue(command.BatchId, out var completed))
        {
            await drafts.RemoveAsync(command.BatchId, cancellationToken);
            return completed;
        }
        var draft = await drafts.ReadAsync(command.BatchId, cancellationToken);
        if (draft is null || draft.Cards.IsDefaultOrEmpty)
        {
            snapshot = await inventory.ReadAsync(cancellationToken);
            return snapshot.InitialStockBatches.TryGetValue(command.BatchId, out var prior) ? prior : new(command.BatchId, [], new("INV.EMPTY_BATCH", "بسته خالی است."));
        }
        if (draft.SchemaVersion != 1 || draft.Cards.Length > 20) return new(command.BatchId, [], new("INV.INVALID_BATCH", "نسخه یا تعداد کارت‌های بسته معتبر نیست."));
        var references = new Dictionary<Guid, ReferenceFragranceDetailsDto?>();
        foreach (var card in draft.Cards) references[card.Id] = await ReferenceAsync(card, cancellationToken);
        Guid? cardId = null, variantId = null, warehouseId = null;
        InitialStockBatchResult result;
        try
        {
            result = await transaction.ExecuteAsync((catalog, state) =>
            {
                if (state.InitialStockBatches.TryGetValue(command.BatchId, out var prior)) return (catalog, state, prior);
                var ledger = new InventoryLedger(state);
                var postings = ImmutableArray.CreateBuilder<InventoryPosting>();
                var results = ImmutableArray.CreateBuilder<InitialStockItemResult>();
                var at = clock.GetUtcNow();
                foreach (var card in draft.Cards)
                {
                    cardId = card.Id; variantId = null; warehouseId = null;
                    ValidateCard(command.BatchId, card);
                    foreach (var variant in card.Variants)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        variantId = variant.Item.Id; warehouseId = null;
                        var (next, specification) = CatalogWorkflows.Resolve(catalog, card.Profile, variant.Item, references[card.Id]);
                        var existing = CatalogWorkflows.Equivalent(next, specification);
                        if (existing is not null)
                        {
                            results.Add(new(card.Id, variant.Item.Id, existing.Id, true, []));
                            continue;
                        }
                        ValidateVariant(variant, specification.Unit, state);
                        var item = CatalogItemPolicy.Create(variant.Item.Title, variant.Item.CategoryId, CatalogWorkflows.Categories, specification,
                            Money.FromRials(variant.ReplacementPriceRials!.Value), next.Items, variant.Item.Barcode);
                        catalog = next with { Items = next.Items.Add(item) };
                        var movements = ImmutableArray.CreateBuilder<Guid>();
                        foreach (var allocation in variant.Allocations)
                        {
                            warehouseId = allocation.WarehouseId;
                            var quantity = new CatalogQuantity(allocation.Quantity, specification.Unit).Amount;
                            var posting = new InventoryPosting(Guid.NewGuid(), specification.Unit == CatalogUnit.Counted ? StockUnit.Counted : StockUnit.Weighed,
                                StockOperation.Opening, new(item.Id, quantity, warehouseId, UnitCostTomans: variant.PurchasePriceRials!.Value / 10m), at);
                            ledger.Apply(posting);
                            postings.Add(posting);
                            movements.Add(posting.Id);
                        }
                        results.Add(new(card.Id, variant.Item.Id, item.Id, false, movements.ToImmutable()));
                    }
                }
                var batch = new InitialStockBatchResult(command.BatchId, results.ToImmutable());
                var documents = state.Documents;
                if (postings.Count > 0)
                {
                    var document = new StockDocumentDto(Guid.NewGuid(), StockOperation.Opening,
                        postings.Select(posting => posting.Line).ToImmutableArray(), postings.Select(posting => posting.Id).ToImmutableArray(), at);
                    documents = documents.Add(document.Id, document);
                }
                return (catalog, state with { Documents = documents, Postings = state.Postings.AddRange(postings),
                    InitialStockBatches = state.InitialStockBatches.Add(command.BatchId, batch) }, batch);
            }, cancellationToken);
        }
        catch (DomainException error) { return new(command.BatchId, [], new(error.Code, error.Message), cardId, variantId, warehouseId); }
        await drafts.RemoveAsync(command.BatchId, cancellationToken);
        return result;
    }

    public async Task<PagedResult<StoreInventoryProductDto>> HandleAsync(GetStoreInventoryProductsQuery query, CancellationToken cancellationToken = default)
    {
        var state = await inventory.ReadAsync(cancellationToken);
        var warehouseIds = query.WarehouseIds.IsDefault ? [] : query.WarehouseIds.Distinct().ToArray();
        foreach (var id in warehouseIds) WarehouseWorkflows.RequireWarehouse(state, id);
        var ledger = new InventoryLedger(state);
        return CatalogWorkflows.Page(CatalogWorkflows.Filter(state.Catalog, query.SearchTerm, query.CategoryId, query.Brand).Select(item =>
        {
            var core = ledger.GetLedger(item.Id, item.Unit == CatalogUnit.Counted ? StockUnit.Counted : StockUnit.Weighed);
            return new StoreInventoryProductDto(item, warehouseIds.Length == 0 ? core.TotalQuantity : warehouseIds.Sum(id => ledger.Quantity(core, id)), core.AverageUnitCost?.Rials);
        }), query.PageNumber, query.PageSize);
    }

    private Task<ReferenceFragranceDetailsDto?> ReferenceAsync(InitialStockCardDto card, CancellationToken token) =>
        card.Profile.ReferenceId is long id ? reference.DetailsAsync(id, token) : Task.FromResult<ReferenceFragranceDetailsDto?>(null);

    private static void ValidateCard(Guid batchId, InitialStockCardDto card)
    {
        if (batchId == Guid.Empty || card.Id == Guid.Empty || card.Variants.IsDefaultOrEmpty || card.Variants.Any(variant => variant.Item.Id == Guid.Empty)
            || card.Variants.Select(variant => variant.Item.Id).Distinct().Count() != card.Variants.Length)
            throw Invalid("INVALID_CARD", "شناسه و اقلام کارت معتبر نیستند.");
    }
    private static void ValidateVariant(InitialStockVariantDto variant, CatalogUnit unit, InventoryState state)
    {
        if (variant.PurchasePriceRials is null or < 0 || variant.ReplacementPriceRials is null or < 0)
            throw Invalid("PRICE_REQUIRED", "بهای خرید و قیمت جایگزینی معتبر لازم است.");
        if (variant.Allocations.IsDefaultOrEmpty) throw Invalid("OPENING_REQUIRED", "موجودی افتتاحیهٔ مثبت لازم است.");
        foreach (var allocation in variant.Allocations)
        {
            WarehouseWorkflows.RequireWarehouse(state, allocation.WarehouseId);
            if (new CatalogQuantity(allocation.Quantity, unit).Amount <= 0) throw Invalid("OPENING_REQUIRED", "مقدار افتتاحیه باید مثبت باشد.");
        }
    }
    private static InventoryDomainException Invalid(string code, string message) => new(message, $"INV.{code}");
}
