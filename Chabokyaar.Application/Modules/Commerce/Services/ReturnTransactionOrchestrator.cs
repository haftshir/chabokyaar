using System.Collections.Immutable;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Catalog.Services;
using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Ports;
using Core.Accounting.Enums;
using Core.Accounting.Services;
using Core.Catalog.Entities;
using Core.Catalog.Services;
using Core.Catalog.ValueObjects;
using Core.Commerce.Entities;
using Core.Commerce.Exceptions;
using Core.Inventory.Enums;
using Core.SharedKernel;
using Core.SharedKernel.Ids;

namespace Chabokyaar.Application.Modules.Commerce.Services;

public sealed class ReturnTransactionOrchestrator(
    ICatalogInventoryTransaction catalogInventoryTransaction,
    IInventoryRepository inventoryRepository,
    ITreasuryRepository treasuryRepository,
    ICommerceSettingsReader settingsReader,
    ISalesCustomerRepository customers,
    IPurchaseSupplierRepository suppliers,
    ICommerceAccountingPort accountingPort,
    ICommerceInvoiceStore invoiceStore,
    TimeProvider timeProvider)
{
    public Task<SalesResult<InvoiceReturnResultDto>> RecordPartialReturnAsync(
        RecordPartialReturnCommand command,
        CancellationToken cancellationToken) =>
        ExecuteReturnAsync(
            command.SourceInvoiceId,
            ReturnScope.Partial,
            command.Lines,
            command.SettlementMode,
            command.CashOrBankRefundedRials,
            command.RefundTreasuryResourceId,
            cancellationToken);

    public Task<SalesResult<InvoiceReturnResultDto>> RecordFullReturnAsync(
        RecordFullReturnCommand command,
        CancellationToken cancellationToken) =>
        ExecuteReturnAsync(
            command.SourceInvoiceId,
            ReturnScope.Full,
            command.Lines,
            command.SettlementMode,
            command.CashOrBankRefundedRials,
            command.RefundTreasuryResourceId,
            cancellationToken);

    private async Task<SalesResult<InvoiceReturnResultDto>> ExecuteReturnAsync(
        Guid sourceInvoiceId,
        ReturnScope scope,
        IReadOnlyList<ReturnLineInputDto> lineInputs,
        ReturnSettlementMode settlementMode,
        decimal cashOrBankRefundedRials,
        Guid? refundTreasuryResourceId,
        CancellationToken cancellationToken)
    {
        var stored = await invoiceStore.FindByIdAsync(sourceInvoiceId, cancellationToken);
        if (stored is null)
            return SalesResult<InvoiceReturnResultDto>.Failure("Commerce.InvoiceNotFound", "فاکتور مبدأ یافت نشد.");

        var invoice = stored.Invoice;

        // کنترل باقی‌ماندهٔ قابل مرجوع برای هر ردیف در مرجوعی‌های پیاپی
        foreach (var req in lineInputs)
        {
            var prev = stored.ReturnedQuantitiesByLine.GetValueOrDefault(req.SourceLineId);
            var sourceLine = invoice.Lines.FirstOrDefault(l => l.Id == req.SourceLineId);
            if (sourceLine is not null && prev + req.ReturnedQuantity > sourceLine.Quantity)
            {
                return SalesResult<InvoiceReturnResultDto>.Failure(
                    "Commerce.ReturnQuantityExceeded",
                    $"مقدار مرجوعی برای «{sourceLine.ItemTitleSnapshot}» از باقی‌ماندهٔ قابل برگشت بیشتر است.");
            }
        }

        if (settlementMode == ReturnSettlementMode.ChequeReversalOrOffset && !stored.HasUnclearedCheque && scope == ReturnScope.Full)
        {
            return SalesResult<InvoiceReturnResultDto>.Failure(
                "Commerce.NoUnclearedCheque",
                "برای این فاکتور چک پاس‌نشده‌ای جهت استرداد/ابطال ثبت نشده است.");
        }

        var now = timeProvider.GetUtcNow();
        var requests = lineInputs
            .Select(l => new ReturnLineRequest(
                l.SourceLineId,
                l.ReturnedQuantity,
                l.Disposition,
                l.IsFragranceBlend || stored.FragranceBlendLineFlags.GetValueOrDefault(l.SourceLineId)))
            .ToList();

        InvoiceReturn returnDoc;
        try
        {
            returnDoc = InvoiceReturn.Create(
                invoice,
                scope,
                requests,
                settlementMode,
                Money.FromRials(cashOrBankRefundedRials),
                now);
        }
        catch (CommerceDomainException ex)
        {
            return SalesResult<InvoiceReturnResultDto>.Failure("Commerce.ReturnRejected", ex.Message);
        }

        var treasury = await treasuryRepository.ReadAsync(cancellationToken);
        var inventory = await inventoryRepository.ReadAsync(cancellationToken);
        var settings = await settingsReader.ReadAsync(cancellationToken);

        var targetWarehouseId = invoice.Kind == InvoiceKind.Sale
            ? SalesPricingHelper.ResolveSaleWarehouseId(inventory, settings)
            : (settings.DefaultPurchaseWarehouseId ?? inventory.Defaults.PurchaseId ?? Guid.Empty);

        if (targetWarehouseId == Guid.Empty)
            return SalesResult<InvoiceReturnResultDto>.Failure("Inventory.NoWarehouse", "انبار پیش‌فرض برای ثبت مرجوعی مشخص نیست.");

        TreasuryResourceSnapshot? refundResource = null;
        if (returnDoc.CashOrBankRefunded.Rials > 0m)
        {
            refundResource = refundTreasuryResourceId is { } resId
                ? treasury.Resources.GetValueOrDefault(resId)
                : treasury.Resources.Values.FirstOrDefault(r => r.IsActive && r.IsDefault)
                  ?? treasury.Resources.Values.FirstOrDefault(r => r.IsActive);

            if (refundResource is null || !refundResource.IsActive)
                return SalesResult<InvoiceReturnResultDto>.Failure("Treasury.InvalidResource", "منبع مالی معتبری برای استرداد وجه یافت نشد.");
        }

        // ۱. صدور سند حسابداری پیش از Commit هرگونه وضعیت InMemory (ADR-04)
        Guid journalId;
        try
        {
            var accountingLines = BuildReturnAccountingLines(invoice, returnDoc, refundResource);
            var postingRequest = new AutoPostingRequest(
                DateOnly.FromDateTime(now.UtcDateTime),
                $"سند مرجوعی {(scope == ReturnScope.Full ? "کامل" : "جزئی")} فاکتور {stored.InvoiceNumber}",
                accountingLines,
                returnDoc.Id.Value);

            journalId = await accountingPort.PostAutoEntryAsync(postingRequest, cancellationToken);
        }
        catch (Exception ex)
        {
            return SalesResult<InvoiceReturnResultDto>.Failure("Accounting.PostingFailed", $"ثبت سند حسابداری مرجوعی با خطا مواجه شد: {ex.Message}");
        }

        // ۲. ثبت تراکنش خزانه در صورت استرداد نقدی/بانکی
        var treasuryEntryIds = new List<Guid>();
        if (refundResource is not null && returnDoc.CashOrBankRefunded.Rials > 0m)
        {
            var amount = returnDoc.CashOrBankRefunded.Rials;
            var isSalesReturn = invoice.Kind == InvoiceKind.Sale;
            var updatedResource = refundResource with
            {
                BalanceRials = isSalesReturn
                    ? refundResource.BalanceRials - amount
                    : refundResource.BalanceRials + amount,
                HasOperationalHistory = true
            };

            var entryId = Guid.NewGuid();
            treasuryEntryIds.Add(entryId);
            var ledgerEntry = new TreasuryLedgerEntrySnapshot(
                entryId,
                isSalesReturn ? TreasuryEntryKind.Payment : TreasuryEntryKind.Receipt,
                isSalesReturn ? refundResource.Id : null,
                isSalesReturn ? null : refundResource.Id,
                invoice.Party.Id.Value,
                amount,
                returnDoc.Id.Value,
                now,
                null,
                updatedResource.BalanceRials,
                journalId,
                false,
                null,
                $"تسویه مرجوعی فاکتور {stored.InvoiceNumber}");

            var nextTreasuryState = treasury with
            {
                Resources = treasury.Resources.SetItem(refundResource.Id, updatedResource),
                LedgerEntries = treasury.LedgerEntries.Add(ledgerEntry)
            };

            var committed = await treasuryRepository.TryCommitAsync(treasury.Version, nextTreasuryState, cancellationToken);
            if (!committed)
                return SalesResult<InvoiceReturnResultDto>.Failure("Treasury.ConcurrencyConflict", "به‌روزرسانی خزانه به دلیل تداخل هم‌زمانی انجام نشد.");
        }

        // ۳. به‌روزرسانی اتمیک کاتالوگ (قلم آمادهٔ ویترین بدون AI) و انبار (برگشت، کسر خرید یا ضایعات)
        var movementIds = new List<Guid>();
        await catalogInventoryTransaction.ExecuteAsync((catState, invState) =>
        {
            var updatedItems = catState.Items;
            var updatedProducts = catState.Products;
            var newPostings = new List<InventoryPosting>();
            var docLines = new List<StockLineInputDto>();
            var docMovementIds = new List<Guid>();

            foreach (var rLine in returnDoc.Lines)
            {
                Guid targetCatalogId = rLine.CatalogItemId.Value;
                var stockUnit = rLine.UnitTitleSnapshot == "گرم" ? StockUnit.Weighed : StockUnit.Counted;

                if (invoice.Kind == InvoiceKind.Sale && rLine.Disposition == ReturnLineDisposition.ConvertToShowcaseReadyProduct)
                {
                    // تبدیل عطر ترکیبی مرجوعی به قلم آمادهٔ ویترین (بدون حضور در چرخهٔ هوش مصنوعی)
                    var readyTitle = $"{rLine.ItemTitleSnapshot} (آمادهٔ ویترین)";
                    var existingReady = updatedItems.FirstOrDefault(i => i.IsActive && i.Title == readyTitle);
                    if (existingReady is null)
                    {
                        var profile = ProductProfile.Create(readyTitle, "دست‌ساز ویترین", "مرجوعی");
                        updatedProducts = updatedProducts.Add(profile);
                        var spec = CatalogItemSpecification.ProductVariant(profile.Id, null, packageType: "ویترین");
                        var readyCategory = new Guid(1, 0, 0, 0xCA, 0x7A, 0x10, 0xC0, 0, 0, 0, 1);
                        var unitPrice = rLine.ReturnedQuantity > 0m
                            ? Money.FromRials(Math.Round(rLine.NetRefundAmount.Rials / rLine.ReturnedQuantity, 0, MidpointRounding.AwayFromZero))
                            : Money.Zero;

                        existingReady = CatalogItemPolicy.Create(
                            readyTitle,
                            readyCategory,
                            CatalogWorkflows.Categories,
                            spec,
                            unitPrice,
                            updatedItems);
                        updatedItems = updatedItems.Add(existingReady);
                    }

                    targetCatalogId = existingReady.Id;
                    stockUnit = StockUnit.Counted;
                }

                var operation = rLine.Disposition == ReturnLineDisposition.RecordAsWaste
                    ? StockOperation.Loss
                    : invoice.Kind == InvoiceKind.Sale
                        ? StockOperation.Purchase
                        : StockOperation.Sale;

                var lineInput = new StockLineInputDto(
                    targetCatalogId,
                    rLine.ReturnedQuantity,
                    targetWarehouseId,
                    LossReason: rLine.Disposition == ReturnLineDisposition.RecordAsWaste ? StockLossReason.Waste : null,
                    Description: $"مرجوعی {stored.InvoiceNumber}");

                var posting = new InventoryPosting(Guid.NewGuid(), stockUnit, operation, lineInput, now);
                newPostings.Add(posting);
                docLines.Add(lineInput);
                docMovementIds.Add(posting.Id);
                movementIds.Add(posting.Id);
            }

            var returnStockDoc = new StockDocumentDto(
                Guid.NewGuid(),
                StockOperation.Reverse,
                [.. docLines],
                [.. docMovementIds],
                now);

            return (
                catState with { Items = updatedItems, Products = updatedProducts },
                invState with
                {
                    Postings = invState.Postings.AddRange(newPostings),
                    Documents = invState.Documents.Add(returnStockDoc.Id, returnStockDoc)
                },
                true);
        }, cancellationToken);

        // ۴. تعدیل وضعیت فاکتور مبدأ و تراز طرف‌حساب
        if (scope == ReturnScope.Full)
            invoice.RecordFullReturn(returnDoc.Id);
        else
            invoice.RecordPartialReturn(returnDoc.Id);

        await invoiceStore.RecordReturnAsync(sourceInvoiceId, returnDoc, cancellationToken);

        if (returnDoc.BalanceAdjustmentAmount.Rials > 0m && !invoice.Party.IsWalkIn)
        {
            if (invoice.Kind == InvoiceKind.Sale)
                await customers.UpdateBalanceAsync(invoice.Party.Id.Value, returnDoc.BalanceAdjustmentAmount.Rials, cancellationToken);
            else
                await suppliers.UpdateDebtAsync(invoice.Party.Id.Value, -returnDoc.BalanceAdjustmentAmount.Rials, cancellationToken);
        }

        return SalesResult<InvoiceReturnResultDto>.Success(new InvoiceReturnResultDto(
            returnDoc.Id.Value,
            sourceInvoiceId,
            scope,
            returnDoc.TotalNetRefund.Rials,
            returnDoc.CashOrBankRefunded.Rials,
            returnDoc.BalanceAdjustmentAmount.Rials,
            returnDoc.SettlementMode,
            movementIds,
            treasuryEntryIds,
            journalId,
            now));
    }

    private static IReadOnlyList<AutoPostingLine> BuildReturnAccountingLines(
        Invoice sourceInvoice,
        InvoiceReturn returnDoc,
        TreasuryResourceSnapshot? refundResource)
    {
        var defaults = AccountingDefaults.Create();
        var lines = new List<AutoPostingLine>();
        var total = returnDoc.TotalNetRefund.Rials;

        if (sourceInvoice.Kind == InvoiceKind.Sale)
        {
            if (total > 0m)
            {
                lines.Add(new AutoPostingLine(
                    defaults.Accounts[SystemAccountKind.SalesReturn].Id,
                    DebitRials: total,
                    CreditRials: 0m,
                    ReferenceDocumentId: returnDoc.Id.Value));
            }

            if (returnDoc.CashOrBankRefunded.Rials > 0m && refundResource is not null)
            {
                lines.Add(new AutoPostingLine(
                    new LedgerAccountId(refundResource.LedgerAccountId),
                    DebitRials: 0m,
                    CreditRials: returnDoc.CashOrBankRefunded.Rials,
                    ReferenceDocumentId: returnDoc.Id.Value));
            }

            if (returnDoc.BalanceAdjustmentAmount.Rials > 0m)
            {
                lines.Add(new AutoPostingLine(
                    defaults.Accounts[SystemAccountKind.AccountsReceivable].Id,
                    DebitRials: 0m,
                    CreditRials: returnDoc.BalanceAdjustmentAmount.Rials,
                    PartyId: sourceInvoice.Party.Id,
                    ReferenceDocumentId: returnDoc.Id.Value));
            }
        }
        else
        {
            if (returnDoc.CashOrBankRefunded.Rials > 0m && refundResource is not null)
            {
                lines.Add(new AutoPostingLine(
                    new LedgerAccountId(refundResource.LedgerAccountId),
                    DebitRials: returnDoc.CashOrBankRefunded.Rials,
                    CreditRials: 0m,
                    ReferenceDocumentId: returnDoc.Id.Value));
            }

            if (returnDoc.BalanceAdjustmentAmount.Rials > 0m)
            {
                lines.Add(new AutoPostingLine(
                    defaults.Accounts[SystemAccountKind.AccountsPayable].Id,
                    DebitRials: returnDoc.BalanceAdjustmentAmount.Rials,
                    CreditRials: 0m,
                    PartyId: sourceInvoice.Party.Id,
                    ReferenceDocumentId: returnDoc.Id.Value));
            }

            if (total > 0m)
            {
                lines.Add(new AutoPostingLine(
                    defaults.Accounts[SystemAccountKind.Inventory].Id,
                    DebitRials: 0m,
                    CreditRials: total,
                    ReferenceDocumentId: returnDoc.Id.Value));
            }
        }

        return lines;
    }
}
