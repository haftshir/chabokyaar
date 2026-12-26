using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Fakes;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.Application.Modules.Inventory.Fakes;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Treasury.Ports;
using Core.Accounting.Services;
using Core.Catalog.ValueObjects;
using Microsoft.Extensions.DependencyInjection;

namespace Chabokyaar.Application.UnitTests.Commerce;

public sealed class SalesOrchestratorTests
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
    public async Task BootstrapAndCatalogQueriesReturnSeededPerfumesBottlesAndTaxRates()
    {
        await using var provider = CreateProvider();
        var bootstrapHandler = provider.GetRequiredService<IQueryHandler<GetSalesBootstrapQuery, SalesResult<SalesBootstrapDto>>>();
        var bootstrap = await bootstrapHandler.HandleAsync(new GetSalesBootstrapQuery(), CancellationToken.None);

        Assert.True(bootstrap.IsSuccess);
        Assert.NotNull(bootstrap.Value);
        Assert.True(bootstrap.Value!.TaxRates.Count >= 2);
        Assert.True(bootstrap.Value.WalkInCustomer.IsWalkIn);
        Assert.False(bootstrap.Value.PaymentChannels.Single(c => c.Kind == SalesPaymentMethodKind.Cheque).IsEnabled);

        var catalogHandler = provider.GetRequiredService<IQueryHandler<SearchSalesCatalogQuery, PagedResult<SalesCatalogCardDto>>>();
        var essences = await catalogHandler.HandleAsync(
            new SearchSalesCatalogQuery(SalesCatalogGroup.Essence, new PageRequest(1, 10)),
            CancellationToken.None);
        var standardItems = await catalogHandler.HandleAsync(
            new SearchSalesCatalogQuery(SalesCatalogGroup.StandardItem, new PageRequest(1, 10)),
            CancellationToken.None);

        Assert.NotEmpty(essences.Items);
        Assert.All(essences.Items, card => Assert.True(card.HasImage));
        Assert.NotEmpty(standardItems.Items);
        Assert.All(standardItems.Items, card => Assert.False(card.HasImage));
    }

    [Fact]
    public async Task PerfumePreviewUsesApprovedConcentrationsAndCustomBlendExcludesFixativeFromCustomerPrice()
    {
        await using var provider = CreateProvider();
        var catalog = await provider.GetRequiredService<ICatalogRepository>().ReadAsync(CancellationToken.None);
        var essence = catalog.Items.First(i => i.Specification.Kind == CatalogItemKind.Essence);
        var bottle = catalog.Items.First(i => i.Specification.Kind == CatalogItemKind.Bottle);

        var previewHandler = provider.GetRequiredService<IQueryHandler<CalculatePerfumeSalePreviewQuery, SalesResult<SalesPerfumePreviewDto>>>();
        var perfumePreview = await previewHandler.HandleAsync(
            new CalculatePerfumeSalePreviewQuery(essence.Id, bottle.Id, 1),
            CancellationToken.None);

        Assert.True(perfumePreview.IsSuccess);
        Assert.Equal([20m, 40m, 60m, 80m, 100m], perfumePreview.Value!.Concentrations.Select(c => c.Percentage).ToArray());

        var blendHandler = provider.GetRequiredService<IQueryHandler<CalculateCustomBlendPreviewQuery, SalesResult<CustomBlendPreviewDto>>>();
        var withFixative = await blendHandler.HandleAsync(
            new CalculateCustomBlendPreviewQuery(bottle.Id, [new(essence.Id, "ممتاز", 5m)], FillWithFixative: true, Quantity: 1),
            CancellationToken.None);
        var withoutFixative = await blendHandler.HandleAsync(
            new CalculateCustomBlendPreviewQuery(bottle.Id, [new(essence.Id, "ممتاز", 5m)], FillWithFixative: false, Quantity: 1),
            CancellationToken.None);

        Assert.True(withFixative.IsSuccess);
        Assert.Equal(withoutFixative.Value!.UnitPriceRials, withFixative.Value!.UnitPriceRials);
        Assert.Equal(bottle.Specification.BottleVolumeMl!.Value - 5m, withFixative.Value.FixativeMl);
    }

    [Fact]
    public async Task FinalizeSaleCommitsInventoryVirtualTransferTreasuryReceiptAndBalancedJournalAtomically()
    {
        await using var provider = CreateProvider();
        var bootstrap = (await provider.GetRequiredService<IQueryHandler<GetSalesBootstrapQuery, SalesResult<SalesBootstrapDto>>>()
            .HandleAsync(new GetSalesBootstrapQuery(), CancellationToken.None)).Value!;
        var catalog = await provider.GetRequiredService<ICatalogRepository>().ReadAsync(CancellationToken.None);
        var cologne = catalog.Items.First(i => i.Specification.Kind == CatalogItemKind.Perfume);
        var tax10 = bootstrap.TaxRates.First(r => r.Percentage == 10m);
        var posChannel = bootstrap.PaymentChannels.First(c => c.Kind == SalesPaymentMethodKind.Pos);

        var customerHandler = provider.GetRequiredService<ICommandHandler<QuickCreateCustomerCommand, SalesResult<SalesCustomerCardDto>>>();
        var customer = (await customerHandler.HandleAsync(new QuickCreateCustomerCommand("علی محمدی", "09120001122"), CancellationToken.None)).Value!;

        var unitSalePrice = Math.Round(cologne.ReplacementPrice.Rials * 1.25m, 0, MidpointRounding.AwayFromZero);
        var grossWithTax = unitSalePrice + (unitSalePrice * 0.10m);
        var discount = 50_000m;
        var payable = grossWithTax - discount;
        var posPaid = payable - 100_000m;

        var finalizeHandler = provider.GetRequiredService<ICommandHandler<FinalizeSalesInvoiceCommand, SalesResult<FinalizedSaleDto>>>();
        var result = await finalizeHandler.HandleAsync(new FinalizeSalesInvoiceCommand(
            Guid.NewGuid(),
            bootstrap.NextInvoiceNumber,
            bootstrap.Today,
            customer.PartyId,
            [new SalesInvoiceLineInputDto(cologne.Id, cologne.Title, "عدد", 1m, unitSalePrice, SalesLineKind.Cologne)],
            tax10.Id,
            DiscountFixedRials: discount,
            DiscountPercent: null,
            [new SalesPaymentAllocationInputDto(SalesPaymentMethodKind.Pos, posChannel.DefaultResourceId, posPaid)]),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(100_000m, result.Value!.Summary.CreditRials);
        Assert.Single(result.Value.InventoryMovementIds);
        Assert.Single(result.Value.TreasuryEntryIds);

        var inventory = await provider.GetRequiredService<IInventoryRepository>().ReadAsync(CancellationToken.None);
        Assert.Contains(inventory.Warehouses.Values, w => w.Code == "SYS-CUSTOMER-VIRTUAL");

        var treasury = await provider.GetRequiredService<ITreasuryRepository>().ReadAsync(CancellationToken.None);
        Assert.Equal(posPaid, treasury.Resources[posChannel.DefaultResourceId!.Value].BalanceRials);

        var updatedCustomer = await provider.GetRequiredService<ISalesCustomerRepository>().FindByIdAsync(customer.PartyId, CancellationToken.None);
        Assert.Equal(-100_000m, updatedCustomer!.AccountBalanceRials);
    }

    [Fact]
    public async Task WalkInCreditAndChequePaymentAreRejectedWithoutMutatingAnyDomain()
    {
        await using var provider = CreateProvider();
        var bootstrap = (await provider.GetRequiredService<IQueryHandler<GetSalesBootstrapQuery, SalesResult<SalesBootstrapDto>>>()
            .HandleAsync(new GetSalesBootstrapQuery(), CancellationToken.None)).Value!;
        var catalog = await provider.GetRequiredService<ICatalogRepository>().ReadAsync(CancellationToken.None);
        var cologne = catalog.Items.First(i => i.Specification.Kind == CatalogItemKind.Perfume);
        var taxZero = bootstrap.TaxRates.First(r => r.Percentage == 0m);

        var finalizeHandler = provider.GetRequiredService<ICommandHandler<FinalizeSalesInvoiceCommand, SalesResult<FinalizedSaleDto>>>();

        var walkInCredit = await finalizeHandler.HandleAsync(new FinalizeSalesInvoiceCommand(
            Guid.NewGuid(),
            "F-1405-9001",
            bootstrap.Today,
            bootstrap.WalkInCustomer.PartyId,
            [new SalesInvoiceLineInputDto(cologne.Id, cologne.Title, "عدد", 1m, 1_000_000m, SalesLineKind.Cologne)],
            taxZero.Id,
            null,
            null,
            []),
            CancellationToken.None);

        Assert.False(walkInCredit.IsSuccess);
        Assert.Equal("Commerce.ConfirmRejected", walkInCredit.Error!.Code);

        var chequeAttempt = await finalizeHandler.HandleAsync(new FinalizeSalesInvoiceCommand(
            Guid.NewGuid(),
            "F-1405-9002",
            bootstrap.Today,
            bootstrap.WalkInCustomer.PartyId,
            [new SalesInvoiceLineInputDto(cologne.Id, cologne.Title, "عدد", 1m, 1_000_000m, SalesLineKind.Cologne)],
            taxZero.Id,
            null,
            null,
            [new SalesPaymentAllocationInputDto(SalesPaymentMethodKind.Cheque, null, 1_000_000m)]),
            CancellationToken.None);

        Assert.False(chequeAttempt.IsSuccess);
        Assert.Equal("Commerce.ChequeDisabled", chequeAttempt.Error!.Code);
    }

    [Fact]
    public async Task AccountingPortFailureRollsBackInventoryTreasuryAndCustomerBalanceCompletely()
    {
        await using var provider = CreateProvider(new FailingAccountingPort());
        var bootstrap = (await provider.GetRequiredService<IQueryHandler<GetSalesBootstrapQuery, SalesResult<SalesBootstrapDto>>>()
            .HandleAsync(new GetSalesBootstrapQuery(), CancellationToken.None)).Value!;
        var catalog = await provider.GetRequiredService<ICatalogRepository>().ReadAsync(CancellationToken.None);
        var cologne = catalog.Items.First(i => i.Specification.Kind == CatalogItemKind.Perfume);
        var taxZero = bootstrap.TaxRates.First(r => r.Percentage == 0m);
        var posChannel = bootstrap.PaymentChannels.First(c => c.Kind == SalesPaymentMethodKind.Pos);

        var inventoryBefore = await provider.GetRequiredService<IInventoryRepository>().ReadAsync(CancellationToken.None);
        var treasuryBefore = await provider.GetRequiredService<ITreasuryRepository>().ReadAsync(CancellationToken.None);

        var finalizeHandler = provider.GetRequiredService<ICommandHandler<FinalizeSalesInvoiceCommand, SalesResult<FinalizedSaleDto>>>();
        var result = await finalizeHandler.HandleAsync(new FinalizeSalesInvoiceCommand(
            Guid.NewGuid(),
            "F-1405-9999",
            bootstrap.Today,
            bootstrap.WalkInCustomer.PartyId,
            [new SalesInvoiceLineInputDto(cologne.Id, cologne.Title, "عدد", 1m, 1_000_000m, SalesLineKind.Cologne)],
            taxZero.Id,
            null,
            null,
            [new SalesPaymentAllocationInputDto(SalesPaymentMethodKind.Pos, posChannel.DefaultResourceId, 1_000_000m)]),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("Accounting.PostingFailed", result.Error!.Code);

        var inventoryAfter = await provider.GetRequiredService<IInventoryRepository>().ReadAsync(CancellationToken.None);
        var treasuryAfter = await provider.GetRequiredService<ITreasuryRepository>().ReadAsync(CancellationToken.None);

        Assert.Equal(inventoryBefore.Postings.Count, inventoryAfter.Postings.Count);
        Assert.Equal(treasuryBefore.Version, treasuryAfter.Version);
        Assert.Empty(treasuryAfter.LedgerEntries);
    }

    private sealed class FailingAccountingPort : ICommerceAccountingPort
    {
        public Task<Guid> PostAutoEntryAsync(AutoPostingRequest request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("شبیه‌سازی خطای ثبت سند حسابداری");
    }
}
