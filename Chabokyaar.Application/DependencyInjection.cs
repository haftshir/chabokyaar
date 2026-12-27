using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Catalog.Commands;
using Chabokyaar.Application.Modules.Catalog.Fakes;
using Chabokyaar.Application.Modules.Catalog.Ports;
using Chabokyaar.Application.Modules.Catalog.Queries;
using Chabokyaar.Application.Modules.Commerce.Commands;
using Chabokyaar.Application.Modules.Commerce.DTOs;
using Chabokyaar.Application.Modules.Commerce.Fakes;
using Chabokyaar.Application.Modules.Commerce.Ports;
using Chabokyaar.Application.Modules.Commerce.Queries;
using Chabokyaar.Application.Modules.Commerce.Services;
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
using Chabokyaar.Application.Modules.Platform.Commands;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Fakes;
using Chabokyaar.Application.Modules.Platform.Ports;
using Chabokyaar.Application.Modules.Platform.Queries;
using Chabokyaar.Application.Modules.Platform.Services;

namespace Chabokyaar.Application;

/// <summary>
/// نقطهٔ ثبت UseCaseها (CQRS Handlers) و آداپتورهای InMemory برای فاز ۳ (UI Sandbox).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddChabokyaarApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddTransient<IQueryHandler<SearchReferenceFragrancesQuery, PagedResult<ReferenceFragranceDto>>, CatalogQueryHandlers>();
        services.AddTransient<IQueryHandler<GetReferenceFragranceDetailsQuery, ReferenceFragranceDetailsDto?>, CatalogQueryHandlers>();
        services.AddTransient<IQueryHandler<GetCatalogImageQuery, byte[]?>, CatalogQueryHandlers>();
        services.AddTransient<IQueryHandler<GetCatalogCategoriesQuery, IReadOnlyList<CatalogCategoryDto>>, CatalogQueryHandlers>();
        services.AddTransient<IQueryHandler<GetStoreCatalogItemsQuery, PagedResult<CatalogItemDto>>, CatalogQueryHandlers>();
        services.AddTransient<IQueryHandler<GetTransactionHistoryQuery, PagedResult<TransactionHistoryRowDto>>, GetTransactionHistoryQueryHandler>();
        services.AddTransient<IQueryHandler<SearchTransactionPeopleQuery, IReadOnlyList<TransactionPersonCardDto>>, SearchTransactionPeopleQueryHandler>();
        services.AddTransient<ICommerceTransactionOrchestrator, CommerceTransactionOrchestrator>();
        services.AddTransient<IQueryHandler<GetSalesBootstrapQuery, SalesResult<SalesBootstrapDto>>, GetSalesBootstrapQueryHandler>();
        services.AddTransient<IQueryHandler<SearchSalesCatalogQuery, PagedResult<SalesCatalogCardDto>>, SearchSalesCatalogQueryHandler>();
        services.AddTransient<IQueryHandler<GetSalesBottlesQuery, IReadOnlyList<SalesBottleOptionDto>>, GetSalesBottlesQueryHandler>();
        services.AddTransient<IQueryHandler<CalculatePerfumeSalePreviewQuery, SalesResult<SalesPerfumePreviewDto>>, CalculatePerfumeSalePreviewQueryHandler>();
        services.AddTransient<IQueryHandler<CalculateCustomBlendPreviewQuery, SalesResult<CustomBlendPreviewDto>>, CalculateCustomBlendPreviewQueryHandler>();
        services.AddTransient<IQueryHandler<SearchAiFormulasQuery, IReadOnlyList<AiFormulaDto>>, SearchAiFormulasQueryHandler>();
        services.AddTransient<IQueryHandler<SearchSalesCustomersQuery, IReadOnlyList<SalesCustomerCardDto>>, SearchSalesCustomersQueryHandler>();
        services.AddTransient<ICommandHandler<QuickCreateCustomerCommand, SalesResult<SalesCustomerCardDto>>, QuickCreateCustomerCommandHandler>();
        services.AddTransient<ICommandHandler<SaveSalesDraftCommand, SalesResult<SalesDraftDto>>, SaveSalesDraftCommandHandler>();
        services.AddTransient<ICommandHandler<FinalizeSalesInvoiceCommand, SalesResult<FinalizedSaleDto>>, FinalizeSalesInvoiceCommandHandler>();
        services.AddTransient<PurchaseTransactionOrchestrator>();
        services.AddTransient<ReturnTransactionOrchestrator>();
        services.AddTransient<IQueryHandler<GetPurchaseBootstrapQuery, PurchaseBootstrapDto>, GetPurchaseBootstrapQueryHandler>();
        services.AddTransient<IQueryHandler<SearchPurchaseCatalogQuery, IReadOnlyList<PurchaseCatalogItemDto>>, SearchPurchaseCatalogQueryHandler>();
        services.AddTransient<IQueryHandler<SearchPurchaseSuppliersQuery, IReadOnlyList<PurchaseSupplierCardDto>>, SearchPurchaseSuppliersQueryHandler>();
        services.AddTransient<IQueryHandler<GetInvoiceForReturnQuery, SalesResult<ReturnInvoiceDetailDto>>, GetInvoiceForReturnQueryHandler>();
        services.AddTransient<ICommandHandler<SavePurchaseDraftCommand, SalesResult<PurchaseDraftDto>>, SavePurchaseDraftCommandHandler>();
        services.AddTransient<ICommandHandler<QuickCreateSupplierCommand, SalesResult<PurchaseSupplierCardDto>>, QuickCreateSupplierCommandHandler>();
        services.AddTransient<ICommandHandler<QuickCreateCatalogItemForPurchaseCommand, SalesResult<PurchaseCatalogItemDto>>, QuickCreateCatalogItemForPurchaseCommandHandler>();
        services.AddTransient<ICommandHandler<FinalizePurchaseInvoiceCommand, SalesResult<FinalizedPurchaseDto>>, FinalizePurchaseInvoiceCommandHandler>();
        services.AddTransient<ICommandHandler<RecordPartialReturnCommand, SalesResult<InvoiceReturnResultDto>>, RecordPartialReturnCommandHandler>();
        services.AddTransient<ICommandHandler<RecordFullReturnCommand, SalesResult<InvoiceReturnResultDto>>, RecordFullReturnCommandHandler>();
        services.AddTransient<ICommandHandler<SaveInitialStockCardCommand, InventoryResult<InitialStockDraftDto>>, InitialStockWorkflows>();
        services.AddTransient<ICommandHandler<RemoveInitialStockCardCommand, InitialStockDraftDto>, InitialStockWorkflows>();
        services.AddTransient<ICommandHandler<CommitInitialStockBatchCommand, InitialStockBatchResult>, InitialStockWorkflows>();
        services.AddTransient<IQueryHandler<GetInitialStockDraftQuery, InitialStockDraftDto?>, InitialStockWorkflows>();
        services.AddTransient<IQueryHandler<CheckInitialStockCardQuery, InventoryResult<IReadOnlyList<InitialStockDuplicateDto>>>, InitialStockWorkflows>();
        services.AddTransient<IQueryHandler<GetStoreInventoryProductsQuery, PagedResult<StoreInventoryProductDto>>, InitialStockWorkflows>();
        services.AddTransient<ICommandHandler<SaveGroupTransferDraftCommand, InventoryResult<StockDocumentDto>>, StockAlertWorkflows>();
        services.AddTransient<ICommandHandler<SetStockThresholdCommand, InventoryResult<StockThresholdDto>>, StockAlertWorkflows>();
        services.AddTransient<ICommandHandler<SetGroupStockThresholdCommand, InventoryResult<IReadOnlyList<StockThresholdDto>>>, StockAlertWorkflows>();
        services.AddTransient<ICommandHandler<SetCategoryStockThresholdDefaultCommand, InventoryResult<CategoryStockThresholdDefaultDto>>, StockAlertWorkflows>();
        services.AddTransient<ICommandHandler<SetCatalogItemActiveCommand, InventoryResult<CatalogItemDto>>, StockAlertWorkflows>();
        services.AddTransient<ICommandHandler<SetGroupCatalogItemsActiveCommand, InventoryResult<IReadOnlyList<CatalogItemDto>>>, StockAlertWorkflows>();
        services.AddTransient<IQueryHandler<GetStockThresholdQuery, InventoryResult<StockThresholdDto>>, StockAlertWorkflows>();
        services.AddTransient<IQueryHandler<GetInventoryAlertSummaryQuery, InventoryResult<InventoryAlertSummaryDto>>, StockAlertWorkflows>();
        services.AddTransient<IQueryHandler<GetInventoryAlertProductsQuery, InventoryResult<PagedResult<InventoryAlertProductDto>>>, StockAlertWorkflows>();
        services.AddTransient<WarehouseWorkflows>();
        services.AddTransient<StockWorkflows>();
        services.AddTransient<ICommandHandler<SaveTransferReversalDraftCommand, InventoryResult<StockDocumentDto>>, SaveTransferReversalDraftCommandHandler>();
        services.AddTransient<ICommandHandler<PostTransferReversalCommand, InventoryResult<StockDocumentDto>>, PostTransferReversalCommandHandler>();
        services.AddTransient<CountWorkflows>();
        services.AddTransient<InventoryReadService>();
        services.AddTransient<FinancialOnboardingWorkflows>();
        services.AddTransient<TreasuryOperationsWorkflow>();
        services.AddTransient<ICommandHandler<SetupWarehousesCommand, InventoryResult<WarehouseDefaultsDto>>, SetupWarehousesCommandHandler>();
        services.AddTransient<ICommandHandler<SaveWarehouseCommand, InventoryResult<WarehouseDto>>, SaveWarehouseCommandHandler>();
        services.AddTransient<ICommandHandler<SetWarehouseDefaultsCommand, InventoryResult<WarehouseDefaultsDto>>, SetWarehouseDefaultsCommandHandler>();
        services.AddTransient<ICommandHandler<SaveStockDraftCommand, InventoryResult<StockDocumentDto>>, SaveStockDraftCommandHandler>();
        services.AddTransient<ICommandHandler<PostStockDocumentCommand, InventoryResult<StockDocumentDto>>, PostStockDocumentCommandHandler>();
        services.AddTransient<ICommandHandler<StartCountCommand, InventoryResult<CountDocumentDto>>, StartCountCommandHandler>();
        services.AddTransient<ICommandHandler<SaveCountLineCommand, InventoryResult<CountDocumentDto>>, SaveCountLineCommandHandler>();
        services.AddTransient<ICommandHandler<PostCountCommand, InventoryResult<CountDocumentDto>>, PostCountCommandHandler>();
        services.AddTransient<ICommandHandler<FillUncountedPageCommand, InventoryResult<CountDocumentDto>>, FillUncountedPageCommandHandler>();
        services.AddTransient<IQueryHandler<GetWarehousesQuery, InventoryResult<IReadOnlyList<WarehouseDto>>>, GetWarehousesQueryHandler>();
        services.AddTransient<IQueryHandler<GetWarehouseDefaultsQuery, InventoryResult<WarehouseDefaultsDto>>, GetWarehouseDefaultsQueryHandler>();
        services.AddTransient<IQueryHandler<GetStockDocumentsQuery, InventoryResult<PagedResult<StockDocumentDto>>>, GetStockDocumentsQueryHandler>();
        services.AddTransient<IQueryHandler<GetCountDocumentsQuery, InventoryResult<PagedResult<CountDocumentDto>>>, GetCountDocumentsQueryHandler>();
        services.AddTransient<IQueryHandler<ReviewCountQuery, InventoryResult<PagedResult<CountReviewRowDto>>>, ReviewCountQueryHandler>();
        services.AddTransient<IQueryHandler<GetCountSummaryQuery, InventoryResult<CountSummaryDto>>, GetCountSummaryQueryHandler>();
        services.AddTransient<IQueryHandler<GetInventoryBalancesQuery, InventoryResult<PagedResult<InventoryBalanceDto>>>, GetInventoryBalancesQueryHandler>();
        services.AddTransient<IQueryHandler<GetStockMovementsQuery, InventoryResult<PagedResult<MovementDto>>>, GetStockMovementsQueryHandler>();
        services.AddTransient<IQueryHandler<GetReplacementReportQuery, InventoryResult<ReplacementReportDto>>, GetReplacementReportQueryHandler>();
        services.AddTransient<ICommandHandler<CompleteFinancialOnboardingCommand, FinancialOnboardingResult<FinancialOnboardingResultDto>>, CompleteFinancialOnboardingCommandHandler>();
        services.AddTransient<ICommandHandler<RegisterOpeningBalanceCommand, FinancialOnboardingResult<OpeningBalanceResultDto>>, RegisterOpeningBalanceCommandHandler>();
        services.AddTransient<IQueryHandler<GetFinancialOnboardingReadinessQuery, FinancialOnboardingResult<FinancialOnboardingReadinessDto>>, GetFinancialOnboardingReadinessQueryHandler>();
        services.AddTransient<ICommandHandler<SaveCashBoxCommand, TreasuryResult<TreasuryResourceDto>>, SaveCashBoxCommandHandler>();
        services.AddTransient<ICommandHandler<SaveBankAccountCommand, TreasuryResult<TreasuryResourceDto>>, SaveBankAccountCommandHandler>();
        services.AddTransient<ICommandHandler<SavePosTerminalCommand, TreasuryResult<TreasuryResourceDto>>, SavePosTerminalCommandHandler>();
        services.AddTransient<ICommandHandler<SavePaymentGatewayCommand, TreasuryResult<TreasuryResourceDto>>, SavePaymentGatewayCommandHandler>();
        services.AddTransient<ICommandHandler<SetTreasuryResourceActiveCommand, TreasuryResult<TreasuryResourceDto>>, SetTreasuryResourceActiveCommandHandler>();
        services.AddTransient<ICommandHandler<CreateTreasuryTransferCommand, TreasuryResult<TreasuryLedgerRowDto>>, CreateTreasuryTransferCommandHandler>();
        services.AddTransient<ICommandHandler<CreateTreasuryReceiptCommand, TreasuryResult<TreasuryLedgerRowDto>>, CreateTreasuryReceiptCommandHandler>();
        services.AddTransient<ICommandHandler<CreateTreasuryPaymentCommand, TreasuryResult<TreasuryLedgerRowDto>>, CreateTreasuryPaymentCommandHandler>();
        services.AddTransient<ICommandHandler<ReverseTreasuryDocumentCommand, TreasuryResult<TreasuryLedgerRowDto>>, ReverseTreasuryDocumentCommandHandler>();
        services.AddTransient<IQueryHandler<GetTreasuryDashboardQuery, TreasuryResult<TreasuryDashboardDto>>, TreasuryQueryHandlers>();
        services.AddTransient<IQueryHandler<GetTreasuryAccountsQuery, TreasuryResult<PagedResult<TreasuryResourceDto>>>, TreasuryQueryHandlers>();
        services.AddTransient<IQueryHandler<GetTreasuryLedgerQuery, TreasuryResult<PagedResult<TreasuryLedgerRowDto>>>, TreasuryQueryHandlers>();
        services.AddTransient<IQueryHandler<GetTreasuryEntryDetailsQuery, TreasuryResult<TreasuryEntryDetailsDto>>, TreasuryQueryHandlers>();
        services.AddTransient<IQueryHandler<GetTreasuryTransferHistoryQuery, TreasuryResult<PagedResult<TreasuryTransferRowDto>>>, TreasuryQueryHandlers>();
        services.AddTransient<IQueryHandler<GetTreasuryReceiptsPaymentsQuery, TreasuryResult<PagedResult<TreasuryReceiptPaymentRowDto>>>, TreasuryQueryHandlers>();
        services.AddTransient<IQueryHandler<GetTreasuryPartiesQuery, TreasuryResult<IReadOnlyList<TreasuryPartyDto>>>, TreasuryQueryHandlers>();
        services.AddSingleton<PlatformWorkflowGate>();
        services.AddTransient<StartupService>();
        services.AddTransient<ICommandHandler<InitializePlatformCommand, InitializationResult>, InitializePlatformCommandHandler>();
        services.AddTransient<ICommandHandler<SelectFragranceDatabaseCommand, FragranceDatabaseSelectionResult>, SelectFragranceDatabaseCommandHandler>();
        services.AddTransient<ICommandHandler<CompleteOnboardingCommand, OnboardingResult>, CompleteOnboardingCommandHandler>();
        services.AddTransient<ICommandHandler<SignInWithPinCommand, SignInResult>, SignInWithPinCommandHandler>();
        services.AddTransient<ICommandHandler<SignOutCommand, SignOutResult>, SignOutCommandHandler>();
        services.AddTransient<IQueryHandler<GetStartupStatusQuery, StartupStatusDto>, GetStartupStatusQueryHandler>();
        services.AddTransient<IQueryHandler<GetCurrentSessionQuery, CurrentSessionDto?>, GetCurrentSessionQueryHandler>();
        services.AddTransient<IQueryHandler<GetPlatformDashboardQuery, PlatformDashboardDto>, GetPlatformDashboardQueryHandler>();
        return services;
    }

    public static IServiceCollection AddChabokyaarInMemoryFakes(this IServiceCollection services) =>
        AddChabokyaarInMemoryFakes(services, new InMemoryPlatformOptions());

    public static IServiceCollection AddChabokyaarInMemoryFakes(this IServiceCollection services, InMemoryPlatformOptions platformOptions)
    {
        services.TryAddSingleton(platformOptions);
        return AddChabokyaarInMemoryFakes(services, new InMemoryInventoryOptions(platformOptions.RegisteredBusiness, platformOptions.CatalogAvailable, platformOptions.RichDemoData));
    }

    public static IServiceCollection AddChabokyaarInMemoryFakes(this IServiceCollection services, InMemoryInventoryOptions options)
    {
        services.TryAddSingleton(options);
        services.TryAddSingleton<IInventoryRepository, InMemoryInventoryRepository>();
        services.TryAddSingleton<InMemoryCatalogRepository>();
        services.TryAddSingleton<ICatalogRepository>(provider => provider.GetRequiredService<InMemoryCatalogRepository>());
        services.TryAddSingleton<ICatalogInventoryTransaction>(provider => provider.GetRequiredService<InMemoryCatalogRepository>());
        services.TryAddSingleton<IReferenceFragranceReader, InMemoryReferenceFragranceReader>();
        services.TryAddSingleton<ICatalogImageReader, InMemoryReferenceFragranceReader>();
        services.TryAddSingleton<ITransactionHistoryReadRepository, InMemoryTransactionHistoryReadRepository>();
        services.TryAddSingleton<ICommerceSettingsReader, InMemoryCommerceSettingsReader>();
        services.TryAddSingleton<ITaxRateRepository, InMemoryTaxRateRepository>();
        services.TryAddSingleton<ISalesCustomerRepository, InMemorySalesCustomerRepository>();
        services.TryAddSingleton<IAiFormulaCatalogReader, InMemoryAiFormulaCatalogReader>();
        services.TryAddSingleton<ISalesDraftRepository, InMemorySalesDraftRepository>();
        services.TryAddSingleton<ICommerceAccountingPort, InMemoryCommerceAccountingPort>();
        services.TryAddSingleton<IPurchaseSupplierRepository, InMemoryPurchaseSupplierRepository>();
        services.TryAddSingleton<IPurchaseDraftRepository, InMemoryPurchaseDraftRepository>();
        services.TryAddSingleton<ICommerceInvoiceStore, InMemoryCommerceInvoiceStore>();
        services.TryAddSingleton<IInitialStockDraftStore, InMemoryInitialStockDraftStore>();
        services.TryAddSingleton<CatalogInventoryReader>();
        services.TryAddSingleton<IInventoryCatalogReader>(provider => provider.GetRequiredService<CatalogInventoryReader>());
        services.TryAddSingleton<IFinancialOnboardingRepository, InMemoryFinancialOnboardingRepository>();
        services.TryAddSingleton<ITreasuryRepository, InMemoryTreasuryRepository>();
        services.TryAddSingleton<ITreasuryAccountingPort, InMemoryTreasuryAccountingPort>();
        services.TryAddSingleton<ITreasuryPartyPort, InMemoryTreasuryPartyPort>();
        services.TryAddSingleton<IAccountingProvisioningPort, InMemoryAccountingProvisioningPort>();
        services.TryAddSingleton(new InMemoryPlatformOptions { RegisteredBusiness = options.RegisteredBusiness, CatalogAvailable = options.CatalogAvailable });
        services.TryAddSingleton<IAppConfigurationStore, InMemoryAppConfigurationStore>();
        services.TryAddSingleton<IBootstrapState, InMemoryBootstrapState>();
        services.TryAddSingleton<IPerfumeDatabaseHealthService, InMemoryPerfumeDatabaseHealthService>();
        services.TryAddSingleton<IPocketBaseHealthService, InMemoryPocketBaseHealthService>();
        services.TryAddSingleton<IBusinessProfileRepository, InMemoryBusinessProfileRepository>();
        services.TryAddSingleton<IBusinessLogoStore, InMemoryBusinessLogoStore>();
        services.TryAddSingleton<IPinHasher, InMemoryPinHasher>();
        services.TryAddSingleton<IUserRepository, InMemoryUserRepository>();
        services.TryAddSingleton<ICurrentUserSession, InMemoryCurrentUserSession>();
        services.TryAddSingleton<ITreasuryOnboardingPort, InMemoryTreasuryOnboarding>();
        services.TryAddSingleton<IInventoryOnboardingPort, InMemoryInventoryOnboarding>();
        services.TryAddSingleton<IAccountingOnboardingPort, InMemoryAccountingOnboarding>();
        services.TryAddSingleton<ICatalogProductCountReader>(provider => provider.GetRequiredService<CatalogInventoryReader>());
        return services;
    }
}
