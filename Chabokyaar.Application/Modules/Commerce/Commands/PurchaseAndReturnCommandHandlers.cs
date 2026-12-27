using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Catalog.Services;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Chabokyaar.Application.Modules.Commerce.Services;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Core.Catalog.Entities;
using Core.Catalog.Exceptions;
using Core.Catalog.Services;
using Core.Catalog.ValueObjects;
using Core.SharedKernel;

namespace Chabokyaar.Application.Modules.Commerce.Commands;

public sealed class SavePurchaseDraftCommandHandler(
    IPurchaseDraftRepository drafts,
    IPurchaseSupplierRepository suppliers,
    TimeProvider timeProvider)
    : ICommandHandler<SavePurchaseDraftCommand, SalesResult<PurchaseDraftDto>>
{
    public async Task<SalesResult<PurchaseDraftDto>> HandleAsync(
        SavePurchaseDraftCommand command,
        CancellationToken cancellationToken)
    {
        string? supplierName = null;
        if (command.SupplierPartyId is { } supplierId)
        {
            var supplier = await suppliers.FindByIdAsync(supplierId, cancellationToken);
            if (supplier is null)
                return SalesResult<PurchaseDraftDto>.Failure("Commerce.SupplierNotFound", "تأمین‌کنندهٔ انتخاب‌شده یافت نشد.");
            supplierName = supplier.FullName;
        }

        var draft = new PurchaseDraftDto(
            command.DraftId ?? Guid.NewGuid(),
            command.InvoiceNumber,
            command.InvoiceDate,
            command.SupplierPartyId,
            supplierName,
            [.. command.Lines],
            timeProvider.GetUtcNow());

        await drafts.SaveAsync(draft, cancellationToken);
        return SalesResult<PurchaseDraftDto>.Success(draft);
    }
}

public sealed class QuickCreateSupplierCommandHandler(
    IPurchaseSupplierRepository suppliers)
    : ICommandHandler<QuickCreateSupplierCommand, SalesResult<PurchaseSupplierCardDto>>
{
    public async Task<SalesResult<PurchaseSupplierCardDto>> HandleAsync(
        QuickCreateSupplierCommand command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.FullName))
            return SalesResult<PurchaseSupplierCardDto>.Failure("Commerce.SupplierNameRequired", "نام تأمین‌کننده الزامی است.");

        if (string.IsNullOrWhiteSpace(command.PhoneNumber))
            return SalesResult<PurchaseSupplierCardDto>.Failure("Commerce.SupplierPhoneRequired", "شماره تماس تأمین‌کننده الزامی است.");

        var created = await suppliers.AddAsync(command.FullName, command.PhoneNumber, cancellationToken);
        return SalesResult<PurchaseSupplierCardDto>.Success(created);
    }
}

public sealed class QuickCreateCatalogItemForPurchaseCommandHandler(
    ICatalogInventoryTransaction catalogInventoryTransaction)
    : ICommandHandler<QuickCreateCatalogItemForPurchaseCommand, SalesResult<PurchaseCatalogItemDto>>
{
    public async Task<SalesResult<PurchaseCatalogItemDto>> HandleAsync(
        QuickCreateCatalogItemForPurchaseCommand command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Name))
            return SalesResult<PurchaseCatalogItemDto>.Failure("Catalog.NameRequired", "نام کالا در ساخت سریع الزامی است.");

        if (string.IsNullOrWhiteSpace(command.BrandName))
            return SalesResult<PurchaseCatalogItemDto>.Failure("Catalog.BrandRequired", "نام برند در ساخت سریع الزامی است.");

        if (command.InitialQuantity <= 0m)
            return SalesResult<PurchaseCatalogItemDto>.Failure("Commerce.InvalidQuantity", "مقدار ورودی اولیه باید بزرگ‌تر از صفر باشد.");

        if (command.UnitPurchasePriceRials <= 0m)
            return SalesResult<PurchaseCatalogItemDto>.Failure("Commerce.InvalidPrice", "قیمت واحد خرید باید بزرگ‌تر از صفر باشد.");

        try
        {
            var createdDto = await catalogInventoryTransaction.ExecuteAsync((catState, invState) =>
            {
                var nextCat = catState;
                CatalogItemSpecification spec;
                Guid categoryId;

                var categories = CatalogWorkflows.Categories;
                switch (command.CategoryKind)
                {
                    case CatalogItemKind.Essence:
                        var fragrance = FragranceProfile.CreateManual(command.Name.Trim(), command.BrandName.Trim());
                        nextCat = nextCat with { Fragrances = nextCat.Fragrances.Add(fragrance) };
                        spec = CatalogItemSpecification.Essence(fragrance.Id, command.QualityGrade?.Trim() ?? "A+");
                        categoryId = DefaultCategoryId(2);
                        break;

                    case CatalogItemKind.Perfume:
                        var perfumeProfile = FragranceProfile.CreateManual(command.Name.Trim(), command.BrandName.Trim());
                        nextCat = nextCat with { Fragrances = nextCat.Fragrances.Add(perfumeProfile) };
                        var perfumeEdition = command.Edition ?? PerfumeEdition.Company;
                        var perfumeVolume = command.VolumeMl is > 0m ? command.VolumeMl.Value : 100m;
                        spec = CatalogItemSpecification.Perfume(perfumeProfile.Id, perfumeEdition, perfumeVolume);
                        categoryId = DefaultCategoryId(1);
                        break;

                    case CatalogItemKind.Bottle:
                        var bottleVolume = command.VolumeMl is > 0m ? command.VolumeMl.Value : 50m;
                        spec = CatalogItemSpecification.Bottle(bottleVolume);
                        categoryId = DefaultCategoryId(4);
                        break;

                    default:
                        var product = ProductProfile.Create(command.Name.Trim(), command.BrandName.Trim(), command.Name.Trim());
                        nextCat = nextCat with { Products = nextCat.Products.Add(product) };
                        spec = CatalogItemSpecification.ProductVariant(product.Id, null);
                        categoryId = DefaultCategoryId(8);
                        break;
                }

                var replacementPrice = Money.FromRials(command.OptionalReplacementPriceRials ?? command.UnitPurchasePriceRials);
                var title = command.CategoryKind switch
                {
                    CatalogItemKind.Essence when !string.IsNullOrWhiteSpace(command.QualityGrade) =>
                        $"{command.Name.Trim()} ({command.QualityGrade.Trim()})",
                    CatalogItemKind.Perfume when command.VolumeMl is > 0m =>
                        $"{command.Name.Trim()} ({((command.Edition ?? PerfumeEdition.Company) == PerfumeEdition.Original ? "اورجینال" : "شرکتی")} {command.VolumeMl.Value:0.##} میل)",
                    CatalogItemKind.Bottle when command.VolumeMl is > 0m =>
                        $"{command.Name.Trim()} ({command.VolumeMl.Value:0.##} میل)",
                    _ => command.Name.Trim()
                };

                var item = CatalogItemPolicy.Create(
                    title,
                    categoryId,
                    categories,
                    spec,
                    replacementPrice,
                    nextCat.Items,
                    command.Barcode);

                nextCat = nextCat with { Items = nextCat.Items.Add(item) };

                var dto = new PurchaseCatalogItemDto(
                    item.Id,
                    item.Title,
                    command.BrandName.Trim(),
                    spec.Kind,
                    item.Unit == CatalogUnit.Counted ? "عدد" : "گرم",
                    spec.EssenceQuality,
                    0m,
                    item.ReplacementPrice.Rials,
                    item.IsActive);

                return (nextCat, invState, dto);
            }, cancellationToken);

            return SalesResult<PurchaseCatalogItemDto>.Success(createdDto);
        }
        catch (CatalogDomainException ex)
        {
            return SalesResult<PurchaseCatalogItemDto>.Failure("Catalog.DomainRule", ex.Message);
        }
    }

    private static Guid DefaultCategoryId(int id) => new(id, 0, 0, 0xCA, 0x7A, 0x10, 0xC0, 0, 0, 0, 1);
}

public sealed class FinalizePurchaseInvoiceCommandHandler(PurchaseTransactionOrchestrator orchestrator)
    : ICommandHandler<FinalizePurchaseInvoiceCommand, SalesResult<FinalizedPurchaseDto>>
{
    public Task<SalesResult<FinalizedPurchaseDto>> HandleAsync(
        FinalizePurchaseInvoiceCommand command,
        CancellationToken cancellationToken) =>
        orchestrator.FinalizePurchaseAsync(command, cancellationToken);
}

public sealed class RecordPartialReturnCommandHandler(ReturnTransactionOrchestrator orchestrator)
    : ICommandHandler<RecordPartialReturnCommand, SalesResult<InvoiceReturnResultDto>>
{
    public Task<SalesResult<InvoiceReturnResultDto>> HandleAsync(
        RecordPartialReturnCommand command,
        CancellationToken cancellationToken) =>
        orchestrator.RecordPartialReturnAsync(command, cancellationToken);
}

public sealed class RecordFullReturnCommandHandler(ReturnTransactionOrchestrator orchestrator)
    : ICommandHandler<RecordFullReturnCommand, SalesResult<InvoiceReturnResultDto>>
{
    public Task<SalesResult<InvoiceReturnResultDto>> HandleAsync(
        RecordFullReturnCommand command,
        CancellationToken cancellationToken) =>
        orchestrator.RecordFullReturnAsync(command, cancellationToken);
}
