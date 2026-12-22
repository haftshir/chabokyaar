using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Catalog.Queries;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.Application.Modules.Platform.Ports;
using Core.Catalog.ValueObjects;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.Application.UnitTests.Inventory;

public sealed class InitialStockWorkflowTests
{
    [Fact]
    public async Task SharedCatalogDraftAndOpeningAreAtomicAndRetryDoesNotDuplicate()
    {
        using var services = new ServiceCollection().AddChabokyaarApplication().AddChabokyaarInMemoryFakes().BuildServiceProvider();
        var setup = await services.GetRequiredService<ICommandHandler<SetupWarehousesCommand, InventoryResult<WarehouseDefaultsDto>>>()
            .HandleAsync(new(Guid.NewGuid(), [new("اصلی", Code: "WH-001"), new("ویترین", Code: "WH-002")], 0, 1));
        Assert.Null(setup.Error);
        var warehouse = setup.Value!.GeneralId!.Value;
        var otherWarehouse = setup.Value.PurchaseId!.Value;
        var categories = await services.GetRequiredService<IQueryHandler<GetCatalogCategoriesQuery, IReadOnlyList<CatalogCategoryDto>>>().HandleAsync(new());
        var reference = await services.GetRequiredService<IQueryHandler<SearchReferenceFragrancesQuery, PagedResult<ReferenceFragranceDto>>>().HandleAsync(new(PageSize: 2));
        Assert.Equal(2, reference.Items.Count);
        Assert.True(reference.TotalCount > 2);
        var id = Guid.NewGuid();
        var profile = new CatalogProfileInputDto(reference.Items[0].Id, "", "");
        var perfume = new InitialStockVariantDto(new(Guid.NewGuid(), "ادکلن نمونه", categories.Single(item => item.Name == "ادکلن").Id,
            CatalogItemKind.Perfume, 50, PerfumeEdition.Original), 1000, 2000, [new(warehouse, 2), new(otherWarehouse, 3)]);
        var essence = new InitialStockVariantDto(new(Guid.NewGuid(), "اسانس نمونه", categories.Single(item => item.Name == "عطر گرمی").Id,
            CatalogItemKind.Essence, Quality: "ممتاز"), 100, 200, [new(warehouse, 2.1234m)]);
        var card = new InitialStockCardDto(Guid.NewGuid(), profile, [perfume, essence]);
        var save = services.GetRequiredService<ICommandHandler<SaveInitialStockCardCommand, InventoryResult<InitialStockDraftDto>>>();
        var commit = services.GetRequiredService<ICommandHandler<CommitInitialStockBatchCommand, InitialStockBatchResult>>();
        Assert.Null((await save.HandleAsync(new(id, card))).Error);
        Assert.Equal(0, await services.GetRequiredService<ICatalogProductCountReader>().CountAsync(default));
        Assert.Single((await services.GetRequiredService<IQueryHandler<GetInitialStockDraftQuery, InitialStockDraftDto?>>().HandleAsync(new(id)))!.Cards);
        var result = await commit.HandleAsync(new(id));
        Assert.Null(result.Error);
        Assert.Equal(2, result.Items.Length);
        Assert.Equal(result, await commit.HandleAsync(new(id)));
        Assert.Equal(2, await services.GetRequiredService<ICatalogProductCountReader>().CountAsync(default));
        var products = await services.GetRequiredService<IQueryHandler<GetStoreInventoryProductsQuery, PagedResult<StoreInventoryProductDto>>>().HandleAsync(new());
        Assert.Single(products.Items.Select(item => item.Item.ProfileId).Distinct());
        Assert.Contains(products.Items, item => item.Quantity == 5 && item.AverageUnitCostRials == 1000);
        Assert.Contains(products.Items, item => item.Quantity == 2.123m && item.AverageUnitCostRials == 100);
        var duplicate = await services.GetRequiredService<IQueryHandler<CheckInitialStockCardQuery, InventoryResult<IReadOnlyList<InitialStockDuplicateDto>>>>().HandleAsync(new(card));
        Assert.Equal(result.Items.Select(item => item.ItemId), duplicate.Value!.Select(item => item.ExistingItemId));
        var badId = Guid.NewGuid();
        var bottle = new InitialStockVariantDto(new(Guid.NewGuid(), "شیشه نمونه", categories.Single(item => item.Name == "شیشه").Id,
            CatalogItemKind.Bottle, 30), 100, 200, [new(warehouse, 2)]);
        var bad = bottle with { Item = bottle.Item with { Id = Guid.NewGuid(), VolumeMl = 50 }, Allocations = [new(Guid.NewGuid(), 1)] };
        var draftStore = services.GetRequiredService<IInitialStockDraftStore>();
        await draftStore.UpdateAsync(badId, draft => draft with { Cards = [new(Guid.NewGuid(), profile, [bottle, bad])] }, default);
        var rejected = await commit.HandleAsync(new(badId));
        Assert.NotNull(rejected.Error);
        Assert.Equal(2, await services.GetRequiredService<ICatalogProductCountReader>().CountAsync(default));
        Assert.NotNull(await draftStore.ReadAsync(badId, default));
        await draftStore.UpdateAsync(badId, draft => draft with { Cards = [new(Guid.NewGuid(), profile, [bottle])] }, default);
        Assert.Null((await commit.HandleAsync(new(badId))).Error);
        Assert.Equal(3, await services.GetRequiredService<ICatalogProductCountReader>().CountAsync(default));
    }

    [Fact]
    public async Task DraftLimitsCardsAndProductVolumesRemainIndependent()
    {
        using var services = new ServiceCollection().AddChabokyaarApplication().AddChabokyaarInMemoryFakes().BuildServiceProvider();
        var defaults = await services.GetRequiredService<ICommandHandler<SetupWarehousesCommand, InventoryResult<WarehouseDefaultsDto>>>()
            .HandleAsync(new(Guid.NewGuid(), [], Skip: true));
        Assert.Null(defaults.Error);
        var warehouse = defaults.Value!.GeneralId!.Value;
        var categories = await services.GetRequiredService<IQueryHandler<GetCatalogCategoriesQuery, IReadOnlyList<CatalogCategoryDto>>>().HandleAsync(new());
        var category = categories.Single(item => item.Name == "اسپری").Id;
        var profile = new CatalogProfileInputDto(null, "اسپری", "نمونه", "مدل یک");
        var first = new InitialStockVariantDto(new(Guid.NewGuid(), "اسپری ۱۵۰", category, CatalogItemKind.Other, 150), 100, 200, [new(warehouse, 2)]);
        var second = first with { Item = first.Item with { Id = Guid.NewGuid(), Title = "اسپری ۲۰۰", VolumeMl = 200 }, PurchasePriceRials = 300, ReplacementPriceRials = 400, Allocations = [new(warehouse, 5)] };
        var card = new InitialStockCardDto(Guid.NewGuid(), profile, [first, second]);
        var save = services.GetRequiredService<ICommandHandler<SaveInitialStockCardCommand, InventoryResult<InitialStockDraftDto>>>();
        var batchId = Guid.NewGuid();
        Assert.Null((await save.HandleAsync(new(batchId, card))).Error);
        for (int index = 1; index < 20; index++)
            Assert.Null((await save.HandleAsync(new(batchId, card with { Id = Guid.NewGuid(), Profile = profile with { Model = $"مدل {index + 1}" } }))).Error);
        Assert.Equal("INV.BATCH_LIMIT", (await save.HandleAsync(new(batchId, card with { Id = Guid.NewGuid() }))).Error?.Code);
        var draft = await services.GetRequiredService<IQueryHandler<GetInitialStockDraftQuery, InitialStockDraftDto?>>().HandleAsync(new(batchId));
        Assert.Equal(20, draft!.Cards.Length);
        var remove = services.GetRequiredService<ICommandHandler<RemoveInitialStockCardCommand, InitialStockDraftDto>>();
        foreach (var other in draft.Cards.Where(item => item.Id != card.Id)) await remove.HandleAsync(new(batchId, other.Id));
        Assert.Null((await services.GetRequiredService<ICommandHandler<CommitInitialStockBatchCommand, InitialStockBatchResult>>().HandleAsync(new(batchId))).Error);
        var result = await services.GetRequiredService<IQueryHandler<GetStoreInventoryProductsQuery, PagedResult<StoreInventoryProductDto>>>().HandleAsync(new());
        Assert.Single(result.Items.Select(item => item.Item.ProfileId).Distinct());
        Assert.Contains(result.Items, item => item.Quantity == 2 && item.Item.ReplacementPriceRials == 200);
        Assert.Contains(result.Items, item => item.Quantity == 5 && item.Item.ReplacementPriceRials == 400);
    }
}
