using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Fakes;
using Chabokyaar.Application.Modules.Inventory.Ports;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.Application.Modules.Inventory.Services;
using Chabokyaar.Application.Modules.Treasury.Commands;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.Application.Modules.Treasury.Fakes;
using Chabokyaar.Application.Modules.Treasury.Ports;
using Chabokyaar.Application.Modules.Treasury.Queries;
using Chabokyaar.Application.Modules.Treasury.Services;
using Chabokyaar.Application.Modules.Accounting.Fakes;
using Chabokyaar.Application.Modules.Accounting.Ports;

namespace Chabokyaar.Application;

/// <summary>
/// نقطهٔ ثبت UseCaseها (CQRS Handlers) و آداپتورهای InMemory برای فاز ۳ (UI Sandbox).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddChabokyaarApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddTransient<WarehouseWorkflows>();
        services.AddTransient<StockWorkflows>();
        services.AddTransient<CountWorkflows>();
        services.AddTransient<InventoryReadService>();
        services.AddTransient<FinancialOnboardingWorkflows>();
        services.AddTransient<ICommandHandler<SetupWarehousesCommand, InventoryResult<WarehouseDefaultsDto>>, SetupWarehousesCommandHandler>();
        services.AddTransient<ICommandHandler<SaveWarehouseCommand, InventoryResult<WarehouseDto>>, SaveWarehouseCommandHandler>();
        services.AddTransient<ICommandHandler<SetWarehouseDefaultsCommand, InventoryResult<WarehouseDefaultsDto>>, SetWarehouseDefaultsCommandHandler>();
        services.AddTransient<ICommandHandler<SaveStockDraftCommand, InventoryResult<StockDocumentDto>>, SaveStockDraftCommandHandler>();
        services.AddTransient<ICommandHandler<PostStockDocumentCommand, InventoryResult<StockDocumentDto>>, PostStockDocumentCommandHandler>();
        services.AddTransient<ICommandHandler<StartCountCommand, InventoryResult<CountDocumentDto>>, StartCountCommandHandler>();
        services.AddTransient<ICommandHandler<SaveCountLineCommand, InventoryResult<CountDocumentDto>>, SaveCountLineCommandHandler>();
        services.AddTransient<ICommandHandler<PostCountCommand, InventoryResult<CountDocumentDto>>, PostCountCommandHandler>();
        services.AddTransient<IQueryHandler<GetWarehousesQuery, InventoryResult<IReadOnlyList<WarehouseDto>>>, GetWarehousesQueryHandler>();
        services.AddTransient<IQueryHandler<GetWarehouseDefaultsQuery, InventoryResult<WarehouseDefaultsDto>>, GetWarehouseDefaultsQueryHandler>();
        services.AddTransient<IQueryHandler<GetStockDocumentsQuery, InventoryResult<PagedResult<StockDocumentDto>>>, GetStockDocumentsQueryHandler>();
        services.AddTransient<IQueryHandler<GetCountDocumentsQuery, InventoryResult<PagedResult<CountDocumentDto>>>, GetCountDocumentsQueryHandler>();
        services.AddTransient<IQueryHandler<ReviewCountQuery, InventoryResult<PagedResult<CountReviewRowDto>>>, ReviewCountQueryHandler>();
        services.AddTransient<IQueryHandler<GetInventoryBalancesQuery, InventoryResult<PagedResult<InventoryBalanceDto>>>, GetInventoryBalancesQueryHandler>();
        services.AddTransient<IQueryHandler<GetStockMovementsQuery, InventoryResult<PagedResult<MovementDto>>>, GetStockMovementsQueryHandler>();
        services.AddTransient<IQueryHandler<GetReplacementReportQuery, InventoryResult<ReplacementReportDto>>, GetReplacementReportQueryHandler>();
        services.AddTransient<ICommandHandler<CompleteFinancialOnboardingCommand, FinancialOnboardingResult<FinancialOnboardingResultDto>>, CompleteFinancialOnboardingCommandHandler>();
        services.AddTransient<ICommandHandler<RegisterOpeningBalanceCommand, FinancialOnboardingResult<OpeningBalanceResultDto>>, RegisterOpeningBalanceCommandHandler>();
        services.AddTransient<IQueryHandler<GetFinancialOnboardingReadinessQuery, FinancialOnboardingResult<FinancialOnboardingReadinessDto>>, GetFinancialOnboardingReadinessQueryHandler>();
        return services;
    }

    public static IServiceCollection AddChabokyaarInMemoryFakes(this IServiceCollection services) =>
        AddChabokyaarInMemoryFakes(services, new InMemoryInventoryOptions());

    public static IServiceCollection AddChabokyaarInMemoryFakes(this IServiceCollection services, InMemoryInventoryOptions options)
    {
        services.TryAddSingleton(options);
        services.TryAddSingleton<IInventoryRepository, InMemoryInventoryRepository>();
        services.TryAddSingleton<IInventoryCatalogReader, InMemoryInventoryCatalogReader>();
        services.TryAddSingleton<IFinancialOnboardingRepository, InMemoryFinancialOnboardingRepository>();
        services.TryAddSingleton<IAccountingProvisioningPort, InMemoryAccountingProvisioningPort>();
        return services;
    }
}
