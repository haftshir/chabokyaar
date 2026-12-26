using System.Collections.Immutable;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Ports;
using Core.Accounting.Enums;
using Core.Accounting.Services;
using Core.Catalog.ValueObjects;
using Core.Commerce.Entities;
using Core.Commerce.Exceptions;
using Core.Commerce.ValueObjects;
using Core.Inventory.Enums;
using Core.SharedKernel;
using Core.SharedKernel.Ids;

namespace Chabokyaar.Application.Modules.Commerce.Services;

public sealed class CommerceTransactionOrchestrator(
    ICatalogRepository catalogRepository,
    IInventoryRepository inventoryRepository,
    ITreasuryRepository treasuryRepository,
    ICommerceSettingsReader settingsReader,
    ITaxRateRepository taxRates,
    ISalesCustomerRepository customers,
    ICommerceAccountingPort accountingPort,
    TimeProvider timeProvider) : ICommerceTransactionOrchestrator
{
    public async Task<SalesResult<FinalizedSaleDto>> FinalizeSaleAsync(
        FinalizeSalesInvoiceCommand command,
        CancellationToken cancellationToken)
    {
        if (command.Lines.Count == 0)
            return SalesResult<FinalizedSaleDto>.Failure("Commerce.EmptyInvoice", "فاکتور بدون ردیف قابل ثبت نهایی نیست.");

        var customer = await customers.FindByIdAsync(command.CustomerPartyId, cancellationToken);
        if (customer is null)
            return SalesResult<FinalizedSaleDto>.Failure("Commerce.CustomerNotFound", "مشتری انتخاب‌شده یافت نشد.");

        var taxOption = await taxRates.FindByIdAsync(command.TaxRateId, cancellationToken);
        if (taxOption is null)
            return SalesResult<FinalizedSaleDto>.Failure("Commerce.TaxRateNotFound", "نرخ مالیات انتخاب‌شده معتبر نیست.");

        var catalog = await catalogRepository.ReadAsync(cancellationToken);
        var inventory = await inventoryRepository.ReadAsync(cancellationToken);
        var treasury = await treasuryRepository.ReadAsync(cancellationToken);
        var settings = await settingsReader.ReadAsync(cancellationToken);

        var saleWarehouseId = SalesPricingHelper.ResolveSaleWarehouseId(inventory, settings);
        if (saleWarehouseId == Guid.Empty)
            return SalesResult<FinalizedSaleDto>.Failure("Commerce.NoSaleWarehouse", "انبار پیش‌فرض فروش مشخص نیست.");

        // ۱. ساخت Invoice دامنه و بررسی قوانین Core.Commerce
        Invoice invoice;
        try
        {
            var partyId = new PartyId(customer.PartyId);
            var party = customer.IsWalkIn
                ? InvoiceParty.WalkIn(partyId)
                : InvoiceParty.Named(partyId, customer.FullName);

            invoice = Invoice.DraftSale(party);
            foreach (var line in command.Lines)
            {
                invoice.AddLine(
                    new CatalogItemId(line.CatalogItemId),
                    line.Title,
                    line.UnitTitle,
                    line.Quantity,
                    Money.FromRials(line.UnitPriceRials));
            }

            invoice.SelectTaxRate(new InvoiceTaxRate(taxOption.Percentage));
            if (command.DiscountFixedRials is > 0m)
                invoice.SetDiscount(Discount.Fixed(Money.FromRials(command.DiscountFixedRials.Value)));
            else if (command.DiscountPercent is > 0m)
                invoice.SetDiscount(Discount.Percent(command.DiscountPercent.Value));
        }
        catch (CommerceDomainException ex)
        {
            return SalesResult<FinalizedSaleDto>.Failure("Commerce.DomainRule", ex.Message);
        }

        // ۲. محاسبه پرداخت‌ها و نسیه
        var totalPayableRials = invoice.TotalPayable.Rials;
        var activePayments = command.Payments.Where(p => p.AmountRials > 0m).ToList();
        if (activePayments.Any(p => p.Kind == SalesPaymentMethodKind.Cheque))
            return SalesResult<FinalizedSaleDto>.Failure("Commerce.ChequeDisabled", "پرداخت چکی در حال حاضر غیرفعال و در دست اقدام است.");

        var paidRials = activePayments.Sum(p => p.AmountRials);
        if (paidRials > totalPayableRials)
            return SalesResult<FinalizedSaleDto>.Failure("Commerce.Overpayment", "مجموع پرداختی‌ها نمی‌تواند از مبلغ قابل پرداخت بیشتر باشد.");

        var creditRials = totalPayableRials - paidRials;
        var now = timeProvider.GetUtcNow();
        try
        {
            invoice.Confirm(now, Money.FromRials(creditRials));
        }
        catch (CommerceDomainException ex)
        {
            return SalesResult<FinalizedSaleDto>.Failure("Commerce.ConfirmRejected", ex.Message);
        }

        // ۳. استخراج مصرف‌های انبار (اقلام، اسانس‌ها، شیشه، فیکساتور) و کنترل موجودی
        var stockConsumptions = new List<(Guid ProductId, decimal Quantity, string Description)>();
        var fixativeItem = catalog.Items.FirstOrDefault(i => i.IsActive && i.Specification.Kind == CatalogItemKind.Fixative);

        foreach (var line in command.Lines)
        {
            if (line.Kind is SalesLineKind.PerfumeSingle or SalesLineKind.PerfumeCustomBlend)
            {
                if (line.BlendIngredients is { Count: > 0 })
                {
                    foreach (var ing in line.BlendIngredients)
                        stockConsumptions.Add((ing.CatalogItemId, ing.Grams * line.Quantity, $"فروش {command.InvoiceNumber} — اسانس"));
                }
                else
                {
                    stockConsumptions.Add((line.CatalogItemId, line.Quantity, $"فروش {command.InvoiceNumber}"));
                }

                if (line.BottleCatalogItemId is { } bottleId && line.BottleCount > 0m)
                    stockConsumptions.Add((bottleId, line.BottleCount, $"فروش {command.InvoiceNumber} — شیشه"));

                if (line.FixativeMl > 0m)
                {
                    if (fixativeItem is null)
                        return SalesResult<FinalizedSaleDto>.Failure("Inventory.MissingFixative", "قلم فیکساتور در کاتالوگ یافت نشد.");
                    stockConsumptions.Add((fixativeItem.Id, line.FixativeMl, $"فروش {command.InvoiceNumber} — محلول ادکلن‌ساز"));
                }
            }
            else
            {
                stockConsumptions.Add((line.CatalogItemId, line.Quantity, $"فروش {command.InvoiceNumber}"));
            }
        }

        var groupedNeeds = stockConsumptions
            .GroupBy(c => c.ProductId)
            .Select(g => (ProductId: g.Key, TotalQty: g.Sum(x => x.Quantity), Description: g.First().Description))
            .ToList();

        decimal totalCogsRials = 0m;
        foreach (var need in groupedNeeds)
        {
            var item = catalog.Items.FirstOrDefault(i => i.Id == need.ProductId);
            if (item is null)
                return SalesResult<FinalizedSaleDto>.Failure("Inventory.ItemNotFound", "یکی از اقلام در کاتالوگ موجود نیست.");

            var available = SalesPricingHelper.GetAvailableStock(inventory, saleWarehouseId, need.ProductId);
            if (available < need.TotalQty)
                return SalesResult<FinalizedSaleDto>.Failure(
                    "Inventory.InsufficientStock",
                    $"موجودی «{item.Title}» در انبار فروش کافی نیست (نیاز: {need.TotalQty:0.##}، موجود: {available:0.##}).");

            var avgCost = SalesPricingHelper.GetWeightedAverageCostRials(inventory, need.ProductId, item.ReplacementPrice.Rials);
            totalCogsRials += Math.Round(avgCost * need.TotalQty, 0, MidpointRounding.AwayFromZero);
        }

        // ۴. اعتبارسنجی منابع خزانه پیش از هرگونه تغییر
        var resolvedPayments = new List<(TreasuryResourceSnapshot Resource, decimal AmountRials)>();
        foreach (var payment in activePayments)
        {
            if (payment.ResourceId is not { } resId || !treasury.Resources.TryGetValue(resId, out var resource) || !resource.IsActive)
                return SalesResult<FinalizedSaleDto>.Failure("Treasury.InvalidResource", "منبع مالی انتخاب‌شده برای دریافت وجه معتبر یا فعال نیست.");

            resolvedPayments.Add((resource, payment.AmountRials));
        }

        // ۵. صدور سند حسابداری (پورت همسایه) پیش از Commit وضعیت‌های InMemory
        Guid journalId;
        try
        {
            var accountingLines = BuildAccountingLines(invoice, resolvedPayments, totalCogsRials);
            var postingRequest = new AutoPostingRequest(
                command.InvoiceDate,
                $"ثبت قطعی فاکتور فروش {command.InvoiceNumber} ({customer.FullName})",
                accountingLines,
                invoice.Id.Value);

            journalId = await accountingPort.PostAutoEntryAsync(postingRequest, cancellationToken);
        }
        catch (Exception ex)
        {
            return SalesResult<FinalizedSaleDto>.Failure("Accounting.PostingFailed", $"ثبت سند حسابداری با خطا مواجه شد: {ex.Message}");
        }

        // ۶. آماده‌سازی اسنپ‌شات انبار (انتقال به انبار مجازی مشتری) و خزانه
        var virtualWarehouse = inventory.Warehouses.Values.FirstOrDefault(w => w.Code == SalesPricingHelper.CustomerVirtualWarehouseCode)
            ?? new WarehouseDto(Guid.NewGuid(), SalesPricingHelper.CustomerVirtualWarehouseCode,
                SalesPricingHelper.CustomerVirtualWarehouseName, "انبار مجازی مقصد فروش", false, true);

        var movementIds = new List<Guid>();
        var inventoryLines = new List<StockLineInputDto>();
        var newPostings = new List<InventoryPosting>();
        foreach (var need in groupedNeeds)
        {
            var item = catalog.Items.First(i => i.Id == need.ProductId);
            var unit = item.Unit == CatalogUnit.Counted ? StockUnit.Counted : StockUnit.Weighed;
            var lineInput = new StockLineInputDto(need.ProductId, need.TotalQty, saleWarehouseId, virtualWarehouse.Id, Description: need.Description);
            var posting = new InventoryPosting(Guid.NewGuid(), unit, StockOperation.Transfer, lineInput, now);
            movementIds.Add(posting.Id);
            inventoryLines.Add(lineInput);
            newPostings.Add(posting);
        }

        var transferDoc = new StockDocumentDto(
            Guid.NewGuid(),
            StockOperation.Transfer,
            [.. inventoryLines],
            [.. movementIds],
            now);

        var nextResources = treasury.Resources;
        var nextEntries = treasury.LedgerEntries.ToList();
        var treasuryEntryIds = new List<Guid>();

        foreach (var (resource, amount) in resolvedPayments)
        {
            var updatedResource = resource with
            {
                BalanceRials = resource.BalanceRials + amount,
                HasOperationalHistory = true
            };
            nextResources = nextResources.SetItem(resource.Id, updatedResource);

            var entryId = Guid.NewGuid();
            treasuryEntryIds.Add(entryId);
            nextEntries.Add(new TreasuryLedgerEntrySnapshot(
                entryId,
                TreasuryEntryKind.Receipt,
                null,
                resource.Id,
                customer.PartyId,
                amount,
                invoice.Id.Value,
                now,
                null,
                updatedResource.BalanceRials,
                journalId,
                false,
                null,
                $"دریافت بابت فاکتور فروش {command.InvoiceNumber}"));
        }

        var nextTreasuryState = treasury with
        {
            Resources = nextResources,
            LedgerEntries = [.. nextEntries]
        };

        var treasuryCommitted = await treasuryRepository.TryCommitAsync(treasury.Version, nextTreasuryState, cancellationToken);
        if (!treasuryCommitted)
            return SalesResult<FinalizedSaleDto>.Failure("Treasury.ConcurrencyConflict", "به‌روزرسانی خزانه به دلیل تداخل هم‌زمانی انجام نشد.");

        await inventoryRepository.WriteAsync(state =>
        {
            var warehouses = state.Warehouses.ContainsKey(virtualWarehouse.Id)
                ? state.Warehouses
                : state.Warehouses.Add(virtualWarehouse.Id, virtualWarehouse);
            var updatedState = state with
            {
                Warehouses = warehouses,
                Postings = state.Postings.AddRange(newPostings),
                Documents = state.Documents.Add(transferDoc.Id, transferDoc)
            };
            return (updatedState, true);
        }, cancellationToken);

        if (creditRials > 0m && !customer.IsWalkIn)
            await customers.UpdateBalanceAsync(customer.PartyId, -creditRials, cancellationToken);

        var summary = new SalesInvoiceSummaryDto(
            invoice.Subtotal.Rials,
            invoice.TaxRate.Percentage,
            invoice.TaxAmount.Rials,
            invoice.DiscountAmount.Rials,
            invoice.TotalPayable.Rials,
            paidRials,
            creditRials);

        return SalesResult<FinalizedSaleDto>.Success(new FinalizedSaleDto(
            invoice.Id.Value,
            command.InvoiceNumber,
            customer.FullName,
            summary,
            [.. movementIds],
            [.. treasuryEntryIds],
            journalId,
            now));
    }

    private static IReadOnlyList<AutoPostingLine> BuildAccountingLines(
        Invoice invoice,
        IReadOnlyList<(TreasuryResourceSnapshot Resource, decimal AmountRials)> payments,
        decimal cogsRials)
    {
        var defaults = AccountingDefaults.Create();
        var lines = new List<AutoPostingLine>();

        foreach (var (resource, amount) in payments)
        {
            lines.Add(new AutoPostingLine(
                new LedgerAccountId(resource.LedgerAccountId),
                DebitRials: amount,
                CreditRials: 0m,
                ReferenceDocumentId: invoice.Id.Value));
        }

        if (invoice.CreditAtConfirmation.Rials > 0m)
        {
            lines.Add(new AutoPostingLine(
                defaults.Accounts[SystemAccountKind.AccountsReceivable].Id,
                DebitRials: invoice.CreditAtConfirmation.Rials,
                CreditRials: 0m,
                PartyId: invoice.Party.Id,
                ReferenceDocumentId: invoice.Id.Value));
        }

        if (invoice.DiscountAmount.Rials > 0m)
        {
            lines.Add(new AutoPostingLine(
                defaults.Accounts[SystemAccountKind.SalesDiscount].Id,
                DebitRials: invoice.DiscountAmount.Rials,
                CreditRials: 0m,
                ReferenceDocumentId: invoice.Id.Value));
        }

        var grossCredit = invoice.Subtotal.Rials + invoice.TaxAmount.Rials;
        if (grossCredit > 0m)
        {
            lines.Add(new AutoPostingLine(
                defaults.Accounts[SystemAccountKind.SalesRevenue].Id,
                DebitRials: 0m,
                CreditRials: grossCredit,
                ReferenceDocumentId: invoice.Id.Value));
        }

        if (cogsRials > 0m)
        {
            lines.Add(new AutoPostingLine(
                defaults.Accounts[SystemAccountKind.CostOfGoodsSold].Id,
                DebitRials: cogsRials,
                CreditRials: 0m,
                ReferenceDocumentId: invoice.Id.Value));

            lines.Add(new AutoPostingLine(
                defaults.Accounts[SystemAccountKind.Inventory].Id,
                DebitRials: 0m,
                CreditRials: cogsRials,
                ReferenceDocumentId: invoice.Id.Value));
        }

        return lines;
    }
}

public sealed class FinalizeSalesInvoiceCommandHandler(ICommerceTransactionOrchestrator orchestrator)
    : ICommandHandler<FinalizeSalesInvoiceCommand, SalesResult<FinalizedSaleDto>>
{
    public Task<SalesResult<FinalizedSaleDto>> HandleAsync(
        FinalizeSalesInvoiceCommand command,
        CancellationToken cancellationToken) =>
        orchestrator.FinalizeSaleAsync(command, cancellationToken);
}

public sealed class SaveSalesDraftCommandHandler(
    ISalesDraftRepository drafts,
    ISalesCustomerRepository customers,
    TimeProvider timeProvider)
    : ICommandHandler<SaveSalesDraftCommand, SalesResult<SalesDraftDto>>
{
    public async Task<SalesResult<SalesDraftDto>> HandleAsync(
        SaveSalesDraftCommand command,
        CancellationToken cancellationToken)
    {
        var customer = await customers.FindByIdAsync(command.CustomerPartyId, cancellationToken);
        if (customer is null)
            return SalesResult<SalesDraftDto>.Failure("Commerce.CustomerNotFound", "مشتری انتخاب‌شده یافت نشد.");

        var draft = new SalesDraftDto(
            command.DraftId ?? Guid.NewGuid(),
            command.InvoiceNumber,
            command.InvoiceDate,
            customer.PartyId,
            customer.FullName,
            [.. command.Lines],
            command.TaxRateId,
            command.DiscountFixedRials,
            command.DiscountPercent,
            timeProvider.GetUtcNow());

        await drafts.SaveAsync(draft, cancellationToken);
        return SalesResult<SalesDraftDto>.Success(draft);
    }
}
