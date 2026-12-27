using System.Collections.Immutable;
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

public sealed class PurchaseTransactionOrchestrator(
    ICatalogRepository catalogRepository,
    ICatalogInventoryTransaction catalogInventoryTransaction,
    IInventoryRepository inventoryRepository,
    ITreasuryRepository treasuryRepository,
    ICommerceSettingsReader settingsReader,
    IPurchaseSupplierRepository suppliers,
    ICommerceAccountingPort accountingPort,
    ICommerceInvoiceStore invoiceStore,
    TimeProvider timeProvider)
{
    public async Task<SalesResult<FinalizedPurchaseDto>> FinalizePurchaseAsync(
        FinalizePurchaseInvoiceCommand command,
        CancellationToken cancellationToken)
    {
        if (command.Lines.Count == 0)
            return SalesResult<FinalizedPurchaseDto>.Failure("Commerce.EmptyInvoice", "فاکتور خرید بدون ردیف قابل ثبت نهایی نیست.");

        var supplier = await suppliers.FindByIdAsync(command.SupplierPartyId, cancellationToken);
        if (supplier is null)
            return SalesResult<FinalizedPurchaseDto>.Failure("Commerce.SupplierNotFound", "تأمین‌کنندهٔ انتخاب‌شده یافت نشد.");

        var catalog = await catalogRepository.ReadAsync(cancellationToken);
        var inventory = await inventoryRepository.ReadAsync(cancellationToken);
        var treasury = await treasuryRepository.ReadAsync(cancellationToken);
        var settings = await settingsReader.ReadAsync(cancellationToken);

        var defaultPurchaseWarehouseId = settings.DefaultPurchaseWarehouseId
            ?? inventory.Defaults.PurchaseId
            ?? inventory.Warehouses.Values.FirstOrDefault(w => w.IsActive && w.Code != SalesPricingHelper.CustomerVirtualWarehouseCode)?.Id
            ?? Guid.Empty;

        if (defaultPurchaseWarehouseId == Guid.Empty)
            return SalesResult<FinalizedPurchaseDto>.Failure("Commerce.NoPurchaseWarehouse", "انبار پیش‌فرض خرید مشخص نیست.");

        // ۱. اعتبارسنجی اقلام و ساخت فاکتور خرید دامنه (بدون حاشیه سود، بدون مالیات، بدون تخفیف)
        Invoice invoice;
        var resolvedLines = new List<(PurchaseLineInputDto Input, Guid WarehouseId, Core.Catalog.Entities.CatalogItem Item)>();
        try
        {
            var party = InvoiceParty.Named(new PartyId(supplier.PartyId), supplier.FullName);
            invoice = Invoice.DraftPurchase(party);

            foreach (var line in command.Lines)
            {
                var catalogItem = catalog.Items.FirstOrDefault(i => i.Id == line.CatalogItemId && i.IsActive);
                if (catalogItem is null)
                    return SalesResult<FinalizedPurchaseDto>.Failure("Catalog.ItemNotFound", $"قلم «{line.Title}» در کاتالوگ فعال یافت نشد.");

                var targetWarehouseId = line.DestinationWarehouseId ?? defaultPurchaseWarehouseId;
                if (!inventory.Warehouses.TryGetValue(targetWarehouseId, out var wh) || !wh.IsActive)
                    return SalesResult<FinalizedPurchaseDto>.Failure("Inventory.InvalidWarehouse", "انبار مقصد انتخاب‌شده معتبر یا فعال نیست.");

                Money? replacementPrice = line.OptionalReplacementPriceRials is > 0m
                    ? Money.FromRials(line.OptionalReplacementPriceRials.Value)
                    : null;

                invoice.AddPurchaseLine(
                    new CatalogItemId(line.CatalogItemId),
                    line.Title,
                    line.UnitTitle,
                    line.Quantity,
                    Money.FromRials(line.UnitPurchasePriceRials),
                    replacementPrice);

                resolvedLines.Add((line, targetWarehouseId, catalogItem));
            }
        }
        catch (CommerceDomainException ex)
        {
            return SalesResult<FinalizedPurchaseDto>.Failure("Commerce.DomainRule", ex.Message);
        }

        // ۲. بررسی روش‌های پرداخت (شامل چک پرداختنی فعال) و تسویه خرید
        var activePayments = command.Payments.Where(p => p.AmountRials > 0m).ToList();
        var cashOrBankPayments = activePayments.Where(p => p.Kind != PurchasePaymentMethodKind.PayableCheque).ToList();
        var chequePayments = activePayments.Where(p => p.Kind == PurchasePaymentMethodKind.PayableCheque).ToList();

        var resolvedTreasuryPayments = new List<(TreasuryResourceSnapshot Resource, decimal AmountRials)>();
        foreach (var payment in cashOrBankPayments)
        {
            if (payment.ResourceId is not { } resId || !treasury.Resources.TryGetValue(resId, out var resource) || !resource.IsActive)
                return SalesResult<FinalizedPurchaseDto>.Failure("Treasury.InvalidResource", "منبع مالی انتخاب‌شده برای پرداخت وجه معتبر یا فعال نیست.");

            resolvedTreasuryPayments.Add((resource, payment.AmountRials));
        }

        foreach (var cheque in chequePayments)
        {
            if (string.IsNullOrWhiteSpace(cheque.ChequeNumber) || cheque.ChequeDueDate is null)
                return SalesResult<FinalizedPurchaseDto>.Failure("Treasury.InvalidCheque", "برای پرداخت با چک پرداختنی، شماره چک و تاریخ سررسید الزامی است.");
        }

        var cashOrBankPaidRials = cashOrBankPayments.Sum(p => p.AmountRials);
        var payableChequeRials = chequePayments.Sum(p => p.AmountRials);
        var now = timeProvider.GetUtcNow();

        PurchaseSettlement settlement;
        try
        {
            var prevDebt = Math.Max(0m, supplier.PreviousDebtRials);
            settlement = new PurchaseSettlement(
                invoice.TotalPayable,
                Money.FromRials(cashOrBankPaidRials),
                Money.FromRials(payableChequeRials),
                Money.FromRials(prevDebt),
                command.AllowAdvancePrepayment);

            invoice.ConfirmPurchase(now, settlement);
            invoice.MarkDelivered(now);
        }
        catch (CommerceDomainException ex)
        {
            return SalesResult<FinalizedPurchaseDto>.Failure("Commerce.SettlementRejected", ex.Message);
        }

        // ۳. صدور سند حسابداری پیش از Commit هرگونه وضعیت در InMemory (ADR-04)
        Guid journalId;
        try
        {
            var accountingLines = BuildAccountingLines(invoice, settlement, resolvedTreasuryPayments);
            var postingRequest = new AutoPostingRequest(
                command.InvoiceDate,
                $"ثبت قطعی فاکتور خرید {command.InvoiceNumber} ({supplier.FullName})",
                accountingLines,
                invoice.Id.Value);

            journalId = await accountingPort.PostAutoEntryAsync(postingRequest, cancellationToken);
        }
        catch (Exception ex)
        {
            return SalesResult<FinalizedPurchaseDto>.Failure("Accounting.PostingFailed", $"ثبت سند حسابداری خرید با خطا مواجه شد: {ex.Message}");
        }

        // ۴. به‌روزرسانی خزانه (Commit همزمان با بررسی نسخه)
        var nextResources = treasury.Resources;
        var nextEntries = treasury.LedgerEntries.ToList();
        var treasuryEntryIds = new List<Guid>();

        foreach (var (resource, amount) in resolvedTreasuryPayments)
        {
            var updatedResource = resource with
            {
                BalanceRials = resource.BalanceRials - amount,
                HasOperationalHistory = true
            };
            nextResources = nextResources.SetItem(resource.Id, updatedResource);

            var entryId = Guid.NewGuid();
            treasuryEntryIds.Add(entryId);
            nextEntries.Add(new TreasuryLedgerEntrySnapshot(
                entryId,
                TreasuryEntryKind.Payment,
                resource.Id,
                null,
                supplier.PartyId,
                amount,
                invoice.Id.Value,
                now,
                null,
                updatedResource.BalanceRials,
                journalId,
                false,
                null,
                $"پرداخت بابت فاکتور خرید {command.InvoiceNumber}"));
        }

        var nextTreasuryState = treasury with
        {
            Resources = nextResources,
            LedgerEntries = [.. nextEntries]
        };

        var treasuryCommitted = await treasuryRepository.TryCommitAsync(treasury.Version, nextTreasuryState, cancellationToken);
        if (!treasuryCommitted)
            return SalesResult<FinalizedPurchaseDto>.Failure("Treasury.ConcurrencyConflict", "به‌روزرسانی خزانه به دلیل تداخل هم‌زمانی انجام نشد.");

        // ۵. به‌روزرسانی اتمیک کاتالوگ (قیمت جایگزینی اختیاری) و انبار (ورود کالا)
        var movementIds = new List<Guid>();
        await catalogInventoryTransaction.ExecuteAsync((catState, invState) =>
        {
            var updatedItems = catState.Items;
            var newPostings = new List<InventoryPosting>();
            var docLines = new List<StockLineInputDto>();
            var docMovementIds = new List<Guid>();

            foreach (var (input, warehouseId, catalogItem) in resolvedLines)
            {
                if (input.OptionalReplacementPriceRials is > 0m)
                {
                    var idx = updatedItems.IndexOf(catalogItem);
                    if (idx >= 0)
                    {
                        catalogItem.ChangeReplacementPrice(Money.FromRials(input.OptionalReplacementPriceRials.Value), now);
                        updatedItems = updatedItems.SetItem(idx, catalogItem);
                    }
                }

                var stockUnit = catalogItem.Unit == CatalogUnit.Counted ? StockUnit.Counted : StockUnit.Weighed;
                var lineInput = new StockLineInputDto(
                    catalogItem.Id,
                    input.Quantity,
                    warehouseId,
                    UnitCostTomans: input.UnitPurchasePriceRials / 10m,
                    Description: $"خرید {command.InvoiceNumber}");

                var posting = new InventoryPosting(Guid.NewGuid(), stockUnit, StockOperation.Purchase, lineInput, now);
                newPostings.Add(posting);
                docLines.Add(lineInput);
                docMovementIds.Add(posting.Id);
                movementIds.Add(posting.Id);
            }

            var purchaseDoc = new StockDocumentDto(
                Guid.NewGuid(),
                StockOperation.Purchase,
                [.. docLines],
                [.. docMovementIds],
                now);

            var nextCat = catState with { Items = updatedItems };
            var nextInv = invState with
            {
                Postings = invState.Postings.AddRange(newPostings),
                Documents = invState.Documents.Add(purchaseDoc.Id, purchaseDoc)
            };

            return (nextCat, nextInv, true);
        }, cancellationToken);

        // ۶. به‌روزرسانی بدهی تأمین‌کننده و ذخیره سند در InvoiceStore
        var debtDelta = settlement.CreditRemaining.Rials - settlement.ExcessDebtPayment.Rials;
        if (debtDelta != 0m)
            await suppliers.UpdateDebtAsync(supplier.PartyId, debtDelta, cancellationToken);

        var blendFlags = invoice.Lines.ToDictionary(l => l.Id, _ => false);
        await invoiceStore.SaveAsync(
            new StoredCommerceInvoice(
                invoice,
                command.InvoiceNumber,
                command.InvoiceDate,
                HasUnclearedCheque: payableChequeRials > 0m,
                blendFlags,
                new Dictionary<Guid, decimal>()),
            cancellationToken);

        var summary = new PurchaseInvoiceSummaryDto(
            settlement.TotalPayable.Rials,
            settlement.CashOrBankPaid.Rials,
            settlement.PayableChequeAmount.Rials,
            settlement.CreditRemaining.Rials,
            settlement.ExcessDebtPayment.Rials,
            supplier.PreviousDebtRials + debtDelta);

        return SalesResult<FinalizedPurchaseDto>.Success(new FinalizedPurchaseDto(
            invoice.Id.Value,
            command.InvoiceNumber,
            supplier.FullName,
            summary,
            movementIds,
            treasuryEntryIds,
            journalId,
            now));
    }

    private static IReadOnlyList<AutoPostingLine> BuildAccountingLines(
        Invoice invoice,
        PurchaseSettlement settlement,
        IReadOnlyList<(TreasuryResourceSnapshot Resource, decimal AmountRials)> cashOrBankPayments)
    {
        var defaults = AccountingDefaults.Create();
        var lines = new List<AutoPostingLine>();

        if (invoice.TotalPayable.Rials > 0m)
        {
            lines.Add(new AutoPostingLine(
                defaults.Accounts[SystemAccountKind.Inventory].Id,
                DebitRials: invoice.TotalPayable.Rials,
                CreditRials: 0m,
                ReferenceDocumentId: invoice.Id.Value));
        }

        if (settlement.ExcessDebtPayment.Rials > 0m)
        {
            lines.Add(new AutoPostingLine(
                defaults.Accounts[SystemAccountKind.AccountsPayable].Id,
                DebitRials: settlement.ExcessDebtPayment.Rials,
                CreditRials: 0m,
                PartyId: invoice.Party.Id,
                ReferenceDocumentId: invoice.Id.Value));
        }

        foreach (var (resource, amount) in cashOrBankPayments)
        {
            lines.Add(new AutoPostingLine(
                new LedgerAccountId(resource.LedgerAccountId),
                DebitRials: 0m,
                CreditRials: amount,
                ReferenceDocumentId: invoice.Id.Value));
        }

        if (settlement.TotalSupplierLiability.Rials > 0m)
        {
            lines.Add(new AutoPostingLine(
                defaults.Accounts[SystemAccountKind.AccountsPayable].Id,
                DebitRials: 0m,
                CreditRials: settlement.TotalSupplierLiability.Rials,
                PartyId: invoice.Party.Id,
                ReferenceDocumentId: invoice.Id.Value));
        }

        return lines;
    }
}
