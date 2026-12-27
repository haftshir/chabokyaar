using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.Application.Modules.Inventory.Fakes;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Treasury.Ports;
using Core.Accounting.Services;
using Core.Catalog.ValueObjects;
using Core.Commerce.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.Application.UnitTests.Commerce;

public sealed class PurchaseAndReturnOrchestratorTests
{
    private static ServiceProvider CreateProvider(ICommerceAccountingPort? accountingOverride = null)
    {
        var services = new ServiceCollection();
        services.AddChabokyaarApplication();
        if (accountingOverride is not null)
            services.AddSingleton(accountingOverride);
        services.AddChabokyaarInMemoryFakes(new InMemoryInventoryOptions(RegisteredBusiness: true, CatalogAvailable: true));
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task BootstrapAndCatalogQueriesReturnWarehousesAndActiveItems()
    {
        await using var provider = CreateProvider();
        var bootstrapHandler = provider.GetRequiredService<IQueryHandler<GetPurchaseBootstrapQuery, PurchaseBootstrapDto>>();
        var bootstrap = await bootstrapHandler.HandleAsync(new GetPurchaseBootstrapQuery(), CancellationToken.None);

        Assert.NotEmpty(bootstrap.Warehouses);
        Assert.NotNull(bootstrap.DefaultPurchaseWarehouseId);
        Assert.NotEmpty(bootstrap.TreasuryAccounts);

        var catalogHandler = provider.GetRequiredService<IQueryHandler<SearchPurchaseCatalogQuery, IReadOnlyList<PurchaseCatalogItemDto>>>();
        var essences = await catalogHandler.HandleAsync(
            new SearchPurchaseCatalogQuery(CatalogItemKind.Essence, null),
            CancellationToken.None);

        Assert.NotEmpty(essences);
        Assert.All(essences, e => Assert.True(e.IsActive));
    }

    [Fact]
    public async Task QuickCreateCatalogItemAndFinalizePurchaseUpdatesCatalogInventoryAndTreasury()
    {
        await using var provider = CreateProvider();
        var createItemHandler = provider.GetRequiredService<ICommandHandler<QuickCreateCatalogItemForPurchaseCommand, SalesResult<PurchaseCatalogItemDto>>>();
        var created = await createItemHandler.HandleAsync(
            new QuickCreateCatalogItemForPurchaseCommand(
                CatalogItemKind.Other,
                "مام رول اکتیو ۵۰میل",
                "نیوآ",
                null,
                24m,
                850_000m,
                950_000m),
            CancellationToken.None);

        Assert.True(created.IsSuccess, created.Error?.Message);
        Assert.NotNull(created.Value);

        var bootstrapHandler = provider.GetRequiredService<IQueryHandler<GetPurchaseBootstrapQuery, PurchaseBootstrapDto>>();
        var bootstrap = await bootstrapHandler.HandleAsync(new GetPurchaseBootstrapQuery(), CancellationToken.None);
        var cashAccount = bootstrap.TreasuryAccounts.First();

        var supplierHandler = provider.GetRequiredService<IQueryHandler<SearchPurchaseSuppliersQuery, IReadOnlyList<PurchaseSupplierCardDto>>>();
        var supplier = (await supplierHandler.HandleAsync(new SearchPurchaseSuppliersQuery("پارس"), CancellationToken.None)).First();

        var finalizeHandler = provider.GetRequiredService<ICommandHandler<FinalizePurchaseInvoiceCommand, SalesResult<FinalizedPurchaseDto>>>();
        var result = await finalizeHandler.HandleAsync(
            new FinalizePurchaseInvoiceCommand(
                "P-1405-0201",
                new DateOnly(2026, 12, 27),
                supplier.PartyId,
                [
                    new PurchaseLineInputDto(
                        created.Value!.CatalogItemId,
                        created.Value.Title,
                        created.Value.UnitTitle,
                        null,
                        24m,
                        850_000m,
                        1_000_000m,
                        bootstrap.DefaultPurchaseWarehouseId)
                ],
                [
                    new PurchasePaymentLineDto(PurchasePaymentMethodKind.Cash, cashAccount.ResourceId, 20_400_000m)
                ]),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(20_400_000m, result.Value!.Summary.TotalPayableRials);
        Assert.Equal(0m, result.Value.Summary.CreditRemainingRials);

        var catalog = await provider.GetRequiredService<ICatalogRepository>().ReadAsync(CancellationToken.None);
        var updatedItem = catalog.Items.Single(i => i.Id == created.Value.CatalogItemId);
        Assert.Equal(1_000_000m, updatedItem.ReplacementPrice.Rials);
    }

    [Fact]
    public async Task FinalizePurchaseSupportsPayableChequeAndSurplusDebtPayment()
    {
        await using var provider = CreateProvider();
        var bootstrap = await provider.GetRequiredService<IQueryHandler<GetPurchaseBootstrapQuery, PurchaseBootstrapDto>>()
            .HandleAsync(new GetPurchaseBootstrapQuery(), CancellationToken.None);
        var cashAccount = bootstrap.TreasuryAccounts.First();

        var essences = await provider.GetRequiredService<IQueryHandler<SearchPurchaseCatalogQuery, IReadOnlyList<PurchaseCatalogItemDto>>>()
            .HandleAsync(new SearchPurchaseCatalogQuery(CatalogItemKind.Essence, null), CancellationToken.None);
        var essence = essences.First();

        // پخش عطر آریا بدهی قبلی ۱۲٬۰۰۰٬۰۰۰ ریال دارد
        var aria = (await provider.GetRequiredService<IQueryHandler<SearchPurchaseSuppliersQuery, IReadOnlyList<PurchaseSupplierCardDto>>>()
            .HandleAsync(new SearchPurchaseSuppliersQuery("آریا"), CancellationToken.None)).First();

        var finalizeHandler = provider.GetRequiredService<ICommandHandler<FinalizePurchaseInvoiceCommand, SalesResult<FinalizedPurchaseDto>>>();
        var result = await finalizeHandler.HandleAsync(
            new FinalizePurchaseInvoiceCommand(
                "P-1405-0202",
                new DateOnly(2026, 12, 27),
                aria.PartyId,
                [
                    new PurchaseLineInputDto(essence.CatalogItemId, essence.Title, essence.UnitTitle, essence.QualityGrade, 10m, 500_000m, null, bootstrap.DefaultPurchaseWarehouseId)
                ],
                [
                    new PurchasePaymentLineDto(PurchasePaymentMethodKind.Cash, cashAccount.ResourceId, 4_000_000m),
                    new PurchasePaymentLineDto(PurchasePaymentMethodKind.PayableCheque, null, 3_000_000m, "CHQ-998877", new DateOnly(2027, 1, 25))
                ]),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(5_000_000m, result.Value!.Summary.TotalPayableRials);
        Assert.Equal(2_000_000m, result.Value.Summary.ExcessDebtPaymentRials);
        Assert.Equal(10_000_000m, result.Value.Summary.NewSupplierDebtRials);
    }

    [Fact]
    public async Task FinalizePurchaseRollsBackAtomicallyWhenAccountingPortFails()
    {
        await using var provider = CreateProvider(new FailingAccountingPort());
        var bootstrap = await provider.GetRequiredService<IQueryHandler<GetPurchaseBootstrapQuery, PurchaseBootstrapDto>>()
            .HandleAsync(new GetPurchaseBootstrapQuery(), CancellationToken.None);
        var cashAccount = bootstrap.TreasuryAccounts.First();

        var essences = await provider.GetRequiredService<IQueryHandler<SearchPurchaseCatalogQuery, IReadOnlyList<PurchaseCatalogItemDto>>>()
            .HandleAsync(new SearchPurchaseCatalogQuery(CatalogItemKind.Essence, null), CancellationToken.None);
        var essence = essences.First();

        var aria = (await provider.GetRequiredService<IQueryHandler<SearchPurchaseSuppliersQuery, IReadOnlyList<PurchaseSupplierCardDto>>>()
            .HandleAsync(new SearchPurchaseSuppliersQuery("آریا"), CancellationToken.None)).First();

        var treasuryBefore = await provider.GetRequiredService<ITreasuryRepository>().ReadAsync(CancellationToken.None);
        var inventoryBefore = await provider.GetRequiredService<IInventoryRepository>().ReadAsync(CancellationToken.None);

        var finalizeHandler = provider.GetRequiredService<ICommandHandler<FinalizePurchaseInvoiceCommand, SalesResult<FinalizedPurchaseDto>>>();
        var result = await finalizeHandler.HandleAsync(
            new FinalizePurchaseInvoiceCommand(
                "P-1405-0203",
                new DateOnly(2026, 12, 27),
                aria.PartyId,
                [
                    new PurchaseLineInputDto(essence.CatalogItemId, essence.Title, essence.UnitTitle, essence.QualityGrade, 10m, 500_000m, 999_000m, bootstrap.DefaultPurchaseWarehouseId)
                ],
                [
                    new PurchasePaymentLineDto(PurchasePaymentMethodKind.Cash, cashAccount.ResourceId, 5_000_000m)
                ]),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("Accounting.PostingFailed", result.Error?.Code);

        var treasuryAfter = await provider.GetRequiredService<ITreasuryRepository>().ReadAsync(CancellationToken.None);
        var inventoryAfter = await provider.GetRequiredService<IInventoryRepository>().ReadAsync(CancellationToken.None);
        var ariaAfter = await provider.GetRequiredService<IPurchaseSupplierRepository>().FindByIdAsync(aria.PartyId, CancellationToken.None);

        Assert.Equal(treasuryBefore.Resources[cashAccount.ResourceId].BalanceRials, treasuryAfter.Resources[cashAccount.ResourceId].BalanceRials);
        Assert.Equal(inventoryBefore.Postings.Count, inventoryAfter.Postings.Count);
        Assert.Equal(aria.PreviousDebtRials, ariaAfter!.PreviousDebtRials);
    }

    [Fact]
    public async Task PartialReturnSalesConvertsBlendToShowcaseReadyProductWithProRata()
    {
        await using var provider = CreateProvider();

        // ثبت یک فروش جدید از طریق InvoiceStore یا استفاده از فروش نمونه
        var catalog = await provider.GetRequiredService<ICatalogRepository>().ReadAsync(CancellationToken.None);
        var initialItemCount = catalog.Items.Length;

        var invoiceStore = provider.GetRequiredService<ICommerceInvoiceStore>();
        var party = Core.Commerce.ValueObjects.InvoiceParty.Named(new Core.SharedKernel.Ids.PartyId(Guid.NewGuid()), "مریم احمدی");
        var sale = Invoice.DraftSale(party);
        var blendLine = sale.AddLine(new Core.Commerce.ValueObjects.CatalogItemId(catalog.Items[0].Id), "عطر دست‌ساز تست", "عدد", 1m, Core.SharedKernel.Money.FromRials(1_000_000m));
        sale.SelectTaxRate(new Core.Commerce.ValueObjects.InvoiceTaxRate(10m));
        sale.Confirm(DateTimeOffset.UtcNow, Core.SharedKernel.Money.Zero);
        sale.MarkDelivered(DateTimeOffset.UtcNow);

        await invoiceStore.SaveAsync(
            new StoredCommerceInvoice(
                sale,
                "F-1405-9001",
                new DateOnly(2026, 12, 27),
                false,
                new Dictionary<Guid, bool> { [blendLine.Id] = true },
                new Dictionary<Guid, decimal>()),
            CancellationToken.None);

        var detail = await provider.GetRequiredService<IQueryHandler<GetInvoiceForReturnQuery, SalesResult<ReturnInvoiceDetailDto>>>()
            .HandleAsync(new GetInvoiceForReturnQuery(sale.Id.Value), CancellationToken.None);

        Assert.True(detail.IsSuccess);
        Assert.True(detail.Value!.Lines.Single().IsFragranceBlend);

        var returnHandler = provider.GetRequiredService<ICommandHandler<RecordPartialReturnCommand, SalesResult<InvoiceReturnResultDto>>>();
        var returnResult = await returnHandler.HandleAsync(
            new RecordPartialReturnCommand(
                sale.Id.Value,
                [new ReturnLineInputDto(blendLine.Id, 1m, ReturnLineDisposition.ConvertToShowcaseReadyProduct, true)],
                ReturnSettlementMode.AdjustPartyBalance,
                0m),
            CancellationToken.None);

        Assert.True(returnResult.IsSuccess);
        Assert.Equal(1_100_000m, returnResult.Value!.TotalNetRefundRials);

        var catalogAfter = await provider.GetRequiredService<ICatalogRepository>().ReadAsync(CancellationToken.None);
        Assert.Equal(initialItemCount + 1, catalogAfter.Items.Length);
        Assert.Contains(catalogAfter.Items, i => i.Title.Contains("آمادهٔ ویترین"));
    }

    [Fact]
    public async Task FullReturnPurchaseAdjustsSupplierDebtAndRecordsStockReversal()
    {
        await using var provider = CreateProvider();
        var bootstrap = await provider.GetRequiredService<IQueryHandler<GetPurchaseBootstrapQuery, PurchaseBootstrapDto>>()
            .HandleAsync(new GetPurchaseBootstrapQuery(), CancellationToken.None);
        var essences = await provider.GetRequiredService<IQueryHandler<SearchPurchaseCatalogQuery, IReadOnlyList<PurchaseCatalogItemDto>>>()
            .HandleAsync(new SearchPurchaseCatalogQuery(CatalogItemKind.Essence, null), CancellationToken.None);
        var essence = essences.First();

        var aria = (await provider.GetRequiredService<IQueryHandler<SearchPurchaseSuppliersQuery, IReadOnlyList<PurchaseSupplierCardDto>>>()
            .HandleAsync(new SearchPurchaseSuppliersQuery("آریا"), CancellationToken.None)).First();

        var finalizeHandler = provider.GetRequiredService<ICommandHandler<FinalizePurchaseInvoiceCommand, SalesResult<FinalizedPurchaseDto>>>();
        var purchase = await finalizeHandler.HandleAsync(
            new FinalizePurchaseInvoiceCommand(
                "P-1405-0205",
                new DateOnly(2026, 12, 27),
                aria.PartyId,
                [new PurchaseLineInputDto(essence.CatalogItemId, essence.Title, essence.UnitTitle, essence.QualityGrade, 10m, 500_000m, null, bootstrap.DefaultPurchaseWarehouseId)],
                []), // تمام نسیه -> بدهی از ۱۲م به ۱۷م می‌رسد
            CancellationToken.None);

        Assert.True(purchase.IsSuccess);

        var detail = await provider.GetRequiredService<IQueryHandler<GetInvoiceForReturnQuery, SalesResult<ReturnInvoiceDetailDto>>>()
            .HandleAsync(new GetInvoiceForReturnQuery(purchase.Value!.InvoiceId), CancellationToken.None);
        var sourceLine = detail.Value!.Lines.Single();

        var fullReturnHandler = provider.GetRequiredService<ICommandHandler<RecordFullReturnCommand, SalesResult<InvoiceReturnResultDto>>>();
        var returnResult = await fullReturnHandler.HandleAsync(
            new RecordFullReturnCommand(
                purchase.Value.InvoiceId,
                [new ReturnLineInputDto(sourceLine.SourceLineId, 10m, ReturnLineDisposition.RestockToInventory)],
                ReturnSettlementMode.AdjustPartyBalance,
                0m),
            CancellationToken.None);

        Assert.True(returnResult.IsSuccess);
        Assert.Equal(5_000_000m, returnResult.Value!.TotalNetRefundRials);

        var ariaAfter = await provider.GetRequiredService<IPurchaseSupplierRepository>().FindByIdAsync(aria.PartyId, CancellationToken.None);
        Assert.Equal(12_000_000m, ariaAfter!.PreviousDebtRials);
    }

    private sealed class FailingAccountingPort : ICommerceAccountingPort
    {
        public Task<Guid> PostAutoEntryAsync(AutoPostingRequest request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("شبیه‌سازی خطای ثبت سند حسابداری");
    }
}
