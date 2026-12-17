using System.Collections.Immutable;
using System.IO;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Platform.Commands;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.Platform;

public sealed partial class PlatformEntryViewModel : PageViewModelBase, IDirtyState
{
    private readonly ICommandHandler<InitializePlatformCommand, InitializationResult>? _initialize;
    private readonly ICommandHandler<SelectFragranceDatabaseCommand, FragranceDatabaseSelectionResult>? _select;
    private readonly ICommandHandler<CompleteOnboardingCommand, OnboardingResult>? _complete;
    private readonly ICommandHandler<SignInWithPinCommand, SignInResult>? _signIn;
    private Func<Task>? _retry;
    private LogoInputDto? _logo;
    private string _onboardingPin = "";
    private OnboardingStep _firstEditable = OnboardingStep.BusinessProfile;

    public PlatformEntryViewModel() => LoadDesignData();

    public PlatformEntryViewModel(
        ICommandHandler<InitializePlatformCommand, InitializationResult> initialize,
        ICommandHandler<SelectFragranceDatabaseCommand, FragranceDatabaseSelectionResult> select,
        ICommandHandler<CompleteOnboardingCommand, OnboardingResult> complete,
        ICommandHandler<SignInWithPinCommand, SignInResult> signIn)
        => (_initialize, _select, _complete, _signIn) = (initialize, select, complete, signIn);

    public event Action? Authenticated;
    public string UnsavedChangesDescription => "ورودی‌های ذخیره‌نشدهٔ ویزارد از دست می‌روند.";
    public bool HasUnsavedChanges => !IsSignIn && (new[] { BusinessName, Address, Phone, BankName, CardNumber,
        Iban, AccountNumber, WarehouseName, FullName, Username, _onboardingPin }.Any(value => value.Length > 0)
        || _logo is not null || SkipTreasury || SkipWarehouse);

    [ObservableProperty] private StartupDestination? destination;
    [ObservableProperty] private OnboardingStep step;
    [ObservableProperty] private string databasePath = "";
    [ObservableProperty] private string databaseStatus = "بررسی نشده";
    [ObservableProperty] private string serviceStatus = "بررسی نشده";
    [ObservableProperty] private string businessName = "";
    [ObservableProperty] private string address = "";
    [ObservableProperty] private string phone = "";
    [ObservableProperty] private string logoName = "";
    [ObservableProperty] private bool skipTreasury;
    [ObservableProperty] private string bankName = "";
    [ObservableProperty] private string cardNumber = "";
    [ObservableProperty] private string iban = "";
    [ObservableProperty] private string accountNumber = "";
    [ObservableProperty] private bool skipWarehouse;
    [ObservableProperty] private string warehouseName = "";
    [ObservableProperty] private string fullName = "";
    [ObservableProperty] private string username = "";
    [ObservableProperty] private string? lockMessage;

    public bool IsDatabase => Destination == StartupDestination.SelectFragranceDatabase;
    public bool IsSignIn => Destination == StartupDestination.SignIn;
    public bool ShowBusiness => Destination == StartupDestination.Onboarding && Step == OnboardingStep.BusinessProfile;
    public bool ShowTreasury => Destination == StartupDestination.Onboarding && Step == OnboardingStep.Treasury;
    public bool ShowWarehouse => Destination == StartupDestination.Onboarding && Step == OnboardingStep.Warehouse;
    public bool ShowAdmin => Destination == StartupDestination.Onboarding && Step == OnboardingStep.Administrator;
    public bool ShowUsername => ShowAdmin || IsSignIn;
    public bool CanGoBack => Destination == StartupDestination.Onboarding && Index(Step) > Index(_firstEditable);
    public bool CanContinue => IsDatabase || IsSignIn || Destination == StartupDestination.Onboarding;
    public string Title => Destination switch
    {
        StartupDestination.SelectFragranceDatabase => "انتخاب پایگاه مرجع عطر",
        StartupDestination.SignIn => "ورود به چابک‌یار",
        StartupDestination.Onboarding => Step switch
        {
            OnboardingStep.BusinessProfile => "۱ از ۴ · کسب‌وکار",
            OnboardingStep.Treasury => "۲ از ۴ · خزانه",
            OnboardingStep.Warehouse => "۳ از ۴ · انبار",
            OnboardingStep.Administrator => "۴ از ۴ · مدیر",
            _ => "تکمیل ثبت‌نام"
        },
        _ => "راه‌اندازی چابک‌یار"
    };

    public string PrimaryLabel => IsDatabase ? "بررسی مسیر" : IsSignIn ? "ورود" :
        ShowBusiness || ShowTreasury || ShowWarehouse ? "ادامه" : "تکمیل ثبت‌نام";

    partial void OnDestinationChanged(StartupDestination? value) => RefreshStep();
    partial void OnStepChanged(OnboardingStep value) => RefreshStep();
    partial void LoadDesignData();

    private void RefreshStep()
    {
        foreach (var property in new[] { nameof(IsDatabase), nameof(IsSignIn), nameof(ShowBusiness), nameof(ShowTreasury),
            nameof(ShowWarehouse), nameof(ShowAdmin), nameof(ShowUsername), nameof(CanGoBack), nameof(CanContinue),
            nameof(Title), nameof(PrimaryLabel) })
            OnPropertyChanged(property);
    }

    private static readonly OnboardingStep[] VisibleSteps =
        [OnboardingStep.BusinessProfile, OnboardingStep.Treasury, OnboardingStep.Warehouse, OnboardingStep.Administrator];
    private static int Index(OnboardingStep value)
    {
        var index = Array.IndexOf(VisibleSteps, value);
        return index >= 0 ? index : VisibleSteps.Length;
    }

    public Task StartAsync() => RunAsync(StartCoreAsync);

    private async Task StartCoreAsync(CancellationToken token)
    {
        var result = await _initialize!.HandleAsync(new(), token);
        DatabaseStatus = HealthLabel(result.Startup.FragranceDatabaseHealth);
        ServiceStatus = HealthLabel(result.PocketBaseHealth);
        DatabasePath = result.Startup.FragranceDatabasePath;
        if (result.Error is { } error)
        {
            Destination = result.Startup.Destination == StartupDestination.SelectFragranceDatabase
                ? StartupDestination.SelectFragranceDatabase : null;
            SetError("راه‌اندازی کامل نشد.", error);
            return;
        }
        Step = result.Startup.NextOnboardingStep ?? OnboardingStep.BusinessProfile;
        Destination = result.Startup.Destination;
    }

    private static string HealthLabel(DependencyHealth health) => health switch
    {
        DependencyHealth.Available => "آماده",
        DependencyHealth.Missing => "پیدا نشد",
        DependencyHealth.Unavailable => "در دسترس نیست",
        _ => "بررسی نشده"
    };

    public Task ContinueAsync(string pin)
    {
        if (IsBusy) return Task.CompletedTask;
        if (IsDatabase) return RunAsync(SelectCoreAsync);
        if (IsSignIn) return RunAsync(token => SignInAsync(PersianDigits.ToEn(pin), token), remember: false);

        if (ShowAdmin && pin.Length > 0) _onboardingPin = PersianDigits.ToEn(pin);
        if (!_submitted && (ShowBusiness || ShowTreasury || ShowWarehouse))
        {
            Step = VisibleSteps[Index(Step) + 1];
            return Task.CompletedTask;
        }
        return RunAsync(CompleteAsync);
    }

    private bool _submitted;

    [RelayCommand]
    private void Back()
    {
        if (IsBusy || !CanGoBack) return;
        Error = null;
        Step = VisibleSteps[Index(Step) - 1];
    }

    [RelayCommand]
    private Task Retry() => IsBusy ? Task.CompletedTask : _retry?.Invoke() ?? Task.CompletedTask;

    private async Task SelectCoreAsync(CancellationToken token)
    {
        var result = await _select!.HandleAsync(new(DatabasePath), token);
        DatabaseStatus = HealthLabel(result.Startup.FragranceDatabaseHealth);
        if (result.Error is { } error) SetError("مسیر تأیید نشد.", error);
        else await StartCoreAsync(token);
    }

    private async Task CompleteAsync(CancellationToken token)
    {
        _submitted = true;
        var result = await _complete!.HandleAsync(new(
            new(BusinessName, Address, PersianDigits.ToEn(Phone)),
            new(SkipTreasury, new(BankName, PersianDigits.ToEn(CardNumber), PersianDigits.ToEn(Iban), PersianDigits.ToEn(AccountNumber))),
            new(SkipWarehouse, WarehouseName),
            new(FullName, Username, _onboardingPin), _logo), token);
        if (result.Session is not null)
        {
            _onboardingPin = "";
            Authenticated?.Invoke();
            return;
        }
        _firstEditable = Step = result.NextStep;
        RefreshStep();
        if (result.Error is { } error) SetError("ثبت‌نام در این گام متوقف شد.", error);
    }

    private async Task SignInAsync(string pin, CancellationToken token)
    {
        var result = await _signIn!.HandleAsync(new(Username, pin), token);
        LockMessage = result.LockedUntil is { } until
            ? "پایان قفل به وقت محلی: " + PersianDigits.ToFa(until.ToLocalTime().ToString("HH:mm:ss"))
            : null;
        if (result.Session is not null) Authenticated?.Invoke();
        else if (result.Error is { } error) SetError("ورود انجام نشد.", error);
    }

    public Task SetLogoAsync(string path) => RunAsync(async token =>
    {
        _logo = new(Path.GetFileName(path), ImmutableArray.CreateRange(await File.ReadAllBytesAsync(path, token)));
        LogoName = _logo.FileName;
    }, remember: false);

    [RelayCommand]
    private void RemoveLogo()
    {
        _logo = null;
        LogoName = "";
    }

    private Task RunAsync(Func<CancellationToken, Task> operation, bool remember = true)
    {
        _retry = remember ? () => RunAsync(operation) : null;
        OnPropertyChanged(nameof(CanRetry));
        return RunSafeAsync(operation, "عملیات کامل نشد.", "دوباره تلاش کنید.");
    }

    public bool CanRetry => _retry is not null;

    private void SetError(string what, AppError error) =>
        Error = new(what, error.Message, error.ActionHint ?? "اطلاعات را بررسی و دوباره تلاش کنید.");

    public override void Dispose()
    {
        _onboardingPin = "";
        base.Dispose();
    }
}
