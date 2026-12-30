using System.Collections.ObjectModel;
using System.ComponentModel;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.AiFragrance.Commands;
using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Chabokyaar.Application.Modules.AiFragrance.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using Chabokyaar.UI.Views.Components;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.AiFragrance;

public sealed partial class CustomerFormulasViewModel : PagedPageViewModelBase<CustomerFormulaRowDto, CustomerFormulasSummaryDto>
{
    private readonly IQueryHandler<GetCustomerFormulasQuery, PagedResult<CustomerFormulaRowDto, CustomerFormulasSummaryDto>>? _query;
    private readonly IQueryHandler<CalculateFormulaRefillPreviewQuery, AiFragranceResult<FormulaRefillPreviewDto>>? _refillPreviewQuery;
    private readonly ICommandHandler<RecordFormulaRefillCommand, AiFragranceResult<CustomerFormulaRowDto>>? _refillCommand;
    private readonly INavigationService? _navigation;
    private readonly IInteractionService? _interactions;
    private readonly IToastService? _toast;
    private readonly IModuleEventBus? _events;

    public ObservableCollection<ChipOptionItem> StockFilterChips { get; } = [];

    public CustomerFormulasViewModel()
    {
        InitStockFilters();
        if (DesignMode.IsInDesign)
            LoadDesignData();
    }

    public CustomerFormulasViewModel(
        IQueryHandler<GetCustomerFormulasQuery, PagedResult<CustomerFormulaRowDto, CustomerFormulasSummaryDto>> query,
        IQueryHandler<CalculateFormulaRefillPreviewQuery, AiFragranceResult<FormulaRefillPreviewDto>> refillPreviewQuery,
        ICommandHandler<RecordFormulaRefillCommand, AiFragranceResult<CustomerFormulaRowDto>> refillCommand,
        INavigationService navigation,
        IInteractionService interactions,
        IToastService toast,
        IModuleEventBus events)
    {
        _query = query;
        _refillPreviewQuery = refillPreviewQuery;
        _refillCommand = refillCommand;
        _navigation = navigation;
        _interactions = interactions;
        _toast = toast;
        _events = events;

        InitStockFilters();
        SubscribeSmartRefresh<CustomerFormulasChanged>(events);
    }

    public IReadOnlyList<SummaryMetricItem> Metrics => Summary is { } s
        ?
        [
            new("کل فرمول‌ها", s.TotalFormulasCount, "فرمول"),
            new("آماده شارژ فوری", s.ReadyToRefillCount, "فرمول"),
            new("دارای کسری اسانس", s.ShortageCount, "فرمول")
        ]
        : [];

    private void InitStockFilters()
    {
        StockFilterChips.Clear();
        StockFilterChips.Add(new("All", "همه", FormulaStockFilter.All, true));
        StockFilterChips.Add(new("Ready", "آماده شارژ", FormulaStockFilter.ReadyToRefill));
        StockFilterChips.Add(new("Shortage", "دارای کسری", FormulaStockFilter.HasShortage));
    }

    protected override Task<PagedResult<CustomerFormulaRowDto, CustomerFormulasSummaryDto>> FetchPageWithSummaryAsync(
        PageRequest request, CancellationToken cancellationToken)
    {
        if (_query is null)
            return Task.FromResult(new PagedResult<CustomerFormulaRowDto, CustomerFormulasSummaryDto>(
                [], 0, 1, 25, new CustomerFormulasSummaryDto(0, 0, 0)));

        var filter = StockFilterChips.FirstOrDefault(c => c.IsSelected)?.Tag is FormulaStockFilter f
            ? f
            : FormulaStockFilter.All;

        return _query.HandleAsync(new GetCustomerFormulasQuery(request, filter), cancellationToken);
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs args)
    {
        base.OnPropertyChanged(args);
        if (args.PropertyName == nameof(Summary))
            OnPropertyChanged(nameof(Metrics));
    }

    [RelayCommand]
    private void SelectStockFilter(ChipOptionItem? chip) => _ = RefreshAsync();

    [RelayCommand]
    private Task CreateNewFormulaAsync() =>
        _navigation is null ? Task.CompletedTask : _navigation.NavigateToAsync("ai-fragrance/workbench");

    [RelayCommand]
    private async Task OpenRefillDrawerAsync(CustomerFormulaRowDto? row)
    {
        if (row is null || _interactions is null || _refillPreviewQuery is null || _refillCommand is null)
            return;

        var result = await _interactions.ShowDrawerAsync<RefillScaleDrawerViewModel, RefillDrawerOutcome>(
            $"شارژ مجدد شیشه — {row.Title}",
            done => new RefillScaleDrawerViewModel(row, _refillPreviewQuery, _refillCommand, _interactions, done),
            InteractionContentLayout.FormShell);

        if (!result.IsAccepted || result.Value is null)
            return;

        if (result.Value.OpenInWorkbench && _navigation is not null)
        {
            var parts = row.Parts.Select(p => new WorkbenchSeedPart(p.EssencePerfumeId, p.SharePercent)).ToList();
            await _navigation.NavigateToAsync(
                "ai-fragrance/workbench",
                new WorkbenchBlendIntent(parts, result.Value.BottleGrams, result.Value.ConcentrationPercent, row.FormulaId));
            return;
        }

        if (result.Value.RefilledFormula is not null)
        {
            _events?.Publish(new CustomerFormulasChanged());
            _toast?.ShowSuccess($"دستور شارژ «{result.Value.RefilledFormula.Title}» ثبت شد.");
        }
    }

    partial void LoadDesignData();
}
