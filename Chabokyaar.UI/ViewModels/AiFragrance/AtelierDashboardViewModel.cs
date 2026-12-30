using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Chabokyaar.Application.Modules.AiFragrance.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.AiFragrance;

public sealed partial class AtelierDashboardViewModel : PageViewModelBase, INavigationAware
{
    private readonly IQueryHandler<GetAtelierDashboardQuery, AtelierDashboardDto>? _query;
    private readonly INavigationService? _navigation;

    [ObservableProperty] private decimal? readyEssenceCount;
    [ObservableProperty] private decimal? perfumesWithImageCount;
    [ObservableProperty] private decimal? savedFormulasCount;
    [ObservableProperty] private string shortageNoticeText = string.Empty;

    public AtelierDashboardViewModel()
    {
        if (DesignMode.IsInDesign)
            LoadDesignData();
    }

    public AtelierDashboardViewModel(
        IQueryHandler<GetAtelierDashboardQuery, AtelierDashboardDto> query,
        INavigationService navigation,
        IModuleEventBus events)
    {
        _query = query;
        _navigation = navigation;
        TrackSubscription(events.SubscribeDisposable<CustomerFormulasChanged>(evt => { _ = RefreshAsync(); }));
    }

    public Task OnNavigatedToAsync() => RefreshAsync();

    public Task OnNavigatedFromAsync() => Task.CompletedTask;

    [RelayCommand]
    public async Task RefreshAsync()
    {
        await RunSafeAsync(async ct =>
        {
            if (_query is null)
            {
                LoadDesignData();
                IsEmpty = false;
                return;
            }

            var dto = await _query.HandleAsync(new GetAtelierDashboardQuery(), ct);
            ReadyEssenceCount = dto.ReadyEssenceCount;
            PerfumesWithImageCount = dto.PerfumesWithImageCount;
            SavedFormulasCount = dto.SavedFormulasCount;
            ShortageNoticeText = dto.FormulasWithShortageCount > 0
                ? $"{PersianDigits.FormatNumber(dto.FormulasWithShortageCount)} فرمول مشتری دارای کسری اسانس است."
                : "همه فرمول‌های ذخیره‌شده آمادهٔ شارژ فوری هستند.";
            IsEmpty = dto.ReadyEssenceCount == 0 && dto.PerfumesWithImageCount == 0 && dto.SavedFormulasCount == 0;
        },
        errorWhat: "بارگذاری پیشخوان آتلیه عطر انجام نشد.",
        errorActionHint: "وضعیت سرویس داده‌ها را بررسی کرده و دوباره تلاش کنید.");
    }

    [RelayCommand]
    private Task StartSmartProposalAsync() =>
        _navigation is null ? Task.CompletedTask : _navigation.NavigateToAsync("ai-fragrance/wizard");

    [RelayCommand]
    private Task OpenShowcaseAsync() =>
        _navigation is null ? Task.CompletedTask : _navigation.NavigateToAsync("ai-fragrance/catalog");

    [RelayCommand]
    private Task OpenWorkbenchAsync() =>
        _navigation is null ? Task.CompletedTask : _navigation.NavigateToAsync("ai-fragrance/workbench");

    [RelayCommand]
    private Task OpenFormulasAsync() =>
        _navigation is null ? Task.CompletedTask : _navigation.NavigateToAsync("ai-fragrance/formulas");

    [RelayCommand]
    private Task OpenSettingsAsync() =>
        _navigation is null ? Task.CompletedTask : _navigation.NavigateToAsync("ai-fragrance/settings");

    partial void LoadDesignData();
}
