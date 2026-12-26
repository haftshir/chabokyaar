using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Ports;

namespace Chabokyaar.Application.Modules.Commerce.Queries;

public sealed class GetSalesBootstrapQueryHandler(
    IInventoryRepository inventoryRepository,
    ICommerceSettingsReader settingsReader,
    ITaxRateRepository taxRates,
    ITreasuryRepository treasuryRepository,
    ISalesCustomerRepository customers,
    TimeProvider timeProvider)
    : IQueryHandler<GetSalesBootstrapQuery, SalesResult<SalesBootstrapDto>>
{
    public async Task<SalesResult<SalesBootstrapDto>> HandleAsync(
        GetSalesBootstrapQuery query,
        CancellationToken cancellationToken)
    {
        var inventory = await inventoryRepository.ReadAsync(cancellationToken);
        var settings = await settingsReader.ReadAsync(cancellationToken);
        var warehouseId = Services.SalesPricingHelper.ResolveSaleWarehouseId(inventory, settings);
        if (warehouseId == Guid.Empty)
            return SalesResult<SalesBootstrapDto>.Failure("Commerce.NoWarehouse", "انبار پیش‌فرض فروش تعریف نشده است.");

        var warehouseName = inventory.Warehouses[warehouseId].Name;
        var rates = await taxRates.GetAllAsync(cancellationToken);
        var treasury = await treasuryRepository.ReadAsync(cancellationToken);

        var pos = treasury.Resources.Values.FirstOrDefault(r => r.IsActive && r.Kind == TreasuryResourceKind.PosTerminal && r.IsDefault)
            ?? treasury.Resources.Values.FirstOrDefault(r => r.IsActive && r.Kind == TreasuryResourceKind.PosTerminal);
        var cash = treasury.Resources.Values.FirstOrDefault(r => r.IsActive && r.Kind == TreasuryResourceKind.CashBox && r.IsDefault)
            ?? treasury.Resources.Values.FirstOrDefault(r => r.IsActive && r.Kind == TreasuryResourceKind.CashBox);
        var bank = treasury.Resources.Values.FirstOrDefault(r => r.IsActive && r.Kind == TreasuryResourceKind.BankAccount);

        IReadOnlyList<SalesPaymentChannelDto> channels =
        [
            new(SalesPaymentMethodKind.Pos, "کارتخوان", pos?.Id, pos?.Title, pos is not null, pos is null ? "کارتخوان فعالی ثبت نشده است." : null),
            new(SalesPaymentMethodKind.Cash, "نقد", cash?.Id, cash?.Title, cash is not null, cash is null ? "صندوق فعالی ثبت نشده است." : null),
            new(SalesPaymentMethodKind.CardToCard, "کارت به کارت", bank?.Id, bank?.Title, bank is not null, bank is null ? "حساب بانکی فعالی ثبت نشده است." : null),
            new(SalesPaymentMethodKind.Transfer, "حواله", bank?.Id, bank?.Title, bank is not null, bank is null ? "حساب بانکی فعالی ثبت نشده است." : null),
            new(SalesPaymentMethodKind.Cheque, "چک", null, null, false, "این قابلیت در دست اقدام است.")
        ];

        var allCustomers = await customers.SearchAsync(null, 50, cancellationToken);
        var walkIn = allCustomers.FirstOrDefault(c => c.IsWalkIn)
            ?? new SalesCustomerCardDto(Guid.NewGuid(), "مشتری رهگذر", null, 0m, true);

        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var nextNumber = $"F-{today.Year}-{Random.Shared.Next(1000, 9999)}";

        return SalesResult<SalesBootstrapDto>.Success(new SalesBootstrapDto(
            nextNumber,
            today,
            warehouseId,
            warehouseName,
            settings.DefaultProfitMarginPercent,
            rates,
            channels,
            walkIn));
    }
}
