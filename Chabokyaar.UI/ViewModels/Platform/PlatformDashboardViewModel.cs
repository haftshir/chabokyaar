using System.IO;
using System.Windows.Media.Imaging;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Platform.Commands;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Platform;

internal sealed record PlatformSignedOut;

public sealed partial class PlatformDashboardViewModel : PageViewModelBase
{
    private readonly IQueryHandler<GetCurrentSessionQuery, CurrentSessionDto?>? _session;
    private readonly IQueryHandler<GetPlatformDashboardQuery, PlatformDashboardDto>? _dashboard;
    private readonly ICommandHandler<SignOutCommand, SignOutResult>? _signOut;
    private readonly IModuleEventBus? _events;

    public PlatformDashboardViewModel() => LoadDesignData();

    public PlatformDashboardViewModel(IQueryHandler<GetCurrentSessionQuery, CurrentSessionDto?> session,
        IQueryHandler<GetPlatformDashboardQuery, PlatformDashboardDto> dashboard,
        ICommandHandler<SignOutCommand, SignOutResult> signOut, IModuleEventBus events)
        => (_session, _dashboard, _signOut, _events) = (session, dashboard, signOut, events);

    [ObservableProperty] private string? businessName;
    [ObservableProperty] private string? userFullName;
    [ObservableProperty] private BitmapSource? logo;
    [ObservableProperty] private string? productCount;
    [ObservableProperty] private bool showFirstProductBanner;

    partial void LoadDesignData();

    [RelayCommand]
    private Task Load() => _dashboard is null || IsBusy ? Task.CompletedTask : RunSafeAsync(async token =>
    {
        var session = await _session!.HandleAsync(new(), token);
        if (session is null)
        {
            IsEmpty = true;
            return;
        }

        UserFullName = session.FullName;
        var result = await _dashboard.HandleAsync(new(), token);
        if (result.Error is { } error)
        {
            Error = new("داشبورد بارگیری نشد.", error.Message, error.ActionHint ?? "دوباره تلاش کنید.");
            return;
        }

        BusinessName = result.BusinessName;
        Logo = DecodeLogo(result.Logo);
        ProductCount = result.ProductCount is int count ? PersianDigits.FormatNumber(count) : "نامشخص";
        ShowFirstProductBanner = result.ShowFirstProductBanner;
    }, "داشبورد بارگیری نشد.", "دوباره تلاش کنید.");

    [RelayCommand]
    private Task SignOut() => IsBusy ? Task.CompletedTask : RunSafeAsync(async token =>
    {
        var result = await _signOut!.HandleAsync(new(), token);
        if (result.IsSignedOut) _events!.Publish(new PlatformSignedOut());
        else Error = new("خروج انجام نشد.", "نشست هنوز فعال است.", "دوباره خروج را انتخاب کنید.");
    }, "خروج انجام نشد.", "دوباره خروج را انتخاب کنید.");

    private static BitmapSource? DecodeLogo(BusinessLogoDto? logo)
    {
        if (logo is null) return null;
        try
        {
            using var stream = new MemoryStream(logo.Content.ToArray());
            var image = new BitmapImage();
            image.BeginInit();
            image.StreamSource = stream;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = 128;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception error) when (error is FormatException or IOException or NotSupportedException)
        {
            return null;
        }
    }
}
