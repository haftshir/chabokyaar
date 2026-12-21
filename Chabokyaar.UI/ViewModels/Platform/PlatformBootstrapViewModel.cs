using System.Collections.ObjectModel;
using System.Collections.Immutable;
using System.Windows;
using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.Platform.Commands;
using Chabokyaar.Application.Modules.Platform.DTOs;
using Chabokyaar.Application.Modules.Platform.Queries;
using Chabokyaar.Application.Modules.Treasury.DTOs;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WpfApp = System.Windows.Application;

namespace Chabokyaar.UI.ViewModels.Platform;

public partial class PlatformBootstrapViewModel(
    IQueryHandler<GetStartupStatusQuery, StartupStatusDto> startup,
    ICommandHandler<SelectFragranceDatabaseCommand, FragranceDatabaseSelectionResult> selectDatabase,
    ICommandHandler<SignInWithPinCommand, SignInResult> signIn,
    ICommandHandler<CompleteOnboardingCommand, OnboardingResult> onboarding,
    MainViewModel shell) : PageViewModelBase
{
    [ObservableProperty] private string stage = "شروع";
    [ObservableProperty] private string databasePath = "";
    [ObservableProperty] private string username = "";
    [ObservableProperty] private string pin = "";
    [ObservableProperty] private string fullName = "";
    [ObservableProperty] private string businessName = "";
    [ObservableProperty] private string phoneNumber = "";
    [ObservableProperty] private string address = "";
    [ObservableProperty] private string errorMessage = "";
    [ObservableProperty] private bool showDatabasePicker;
    [ObservableProperty] private bool showLogin;
    [ObservableProperty] private bool showOnboarding;
    [ObservableProperty] private int onboardingStep = 1;
    [ObservableProperty] private bool completed;
    [ObservableProperty] private bool cashBoxesEnabled = true;
    [ObservableProperty] private bool banksEnabled;
    [ObservableProperty] private bool posEnabled;
    [ObservableProperty] private bool gatewaysEnabled;

    public ObservableCollection<string> Steps { get; } = ["کسب‌وکار", "انبارها", "منابع مالی", "حساب مدیر"];
    public ObservableCollection<WarehouseDraft> Warehouses { get; } = [new()];
    public ObservableCollection<BankDraft> Banks { get; } = [];
    public ObservableCollection<CashBoxDraft> CashBoxes { get; } = [new()];
    public ObservableCollection<PosDraft> PosTerminals { get; } = [];
    public ObservableCollection<GatewayDraft> Gateways { get; } = [];
    public ObservableCollection<string> UnsupportedCapabilities { get; } =
    [
        "انتخاب و ذخیرهٔ لوگوی کسب‌وکار در این View هنوز پیاده‌سازی نشده است.",
        "موجودی افتتاحیه و تاریخ افتتاح در این View هنوز ورودی ندارند.",
        "نمای مرور نهایی چهار کارت و گزارش جزئی خطا هنوز به قرارداد UI متصل نشده است."
    ];

    public async Task InitializeAsync()
    {
        await RunSafeAsync(async ct =>
        {
            var status = await startup.HandleAsync(new GetStartupStatusQuery(), ct);
            DatabasePath = status.FragranceDatabasePath;
            Username = status.DefaultUsername ?? "admin";
            ShowDatabasePicker = status.Destination == StartupDestination.SelectFragranceDatabase;
            ShowLogin = status.Destination == StartupDestination.SignIn;
            ShowOnboarding = status.Destination == StartupDestination.Onboarding;
            Stage = ShowDatabasePicker ? "انتخاب پایگاه داده" : ShowLogin ? "ورود امن" : "راه‌اندازی اولیه";
        }, "وضعیت شروع خوانده نشد", "دوباره تلاش کنید");
    }

    [RelayCommand]
    private async Task ChooseDatabaseAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "پایگاه داده عطر|*.db|همه فایل‌ها|*.*", CheckFileExists = true };
        if (dialog.ShowDialog() != true) return;
        await RunSafeAsync(async ct =>
        {
            var result = await selectDatabase.HandleAsync(new SelectFragranceDatabaseCommand(dialog.FileName), ct);
            if (result.Error is not null) throw new InvalidOperationException(result.Error.Message);
            DatabasePath = dialog.FileName;
            await InitializeAsync();
        }, "فایل مرجع معتبر نیست", "فایل دیگری انتخاب کنید");
    }

    [RelayCommand]
    private async Task SignInAsync()
    {
        await RunSafeAsync(async ct =>
        {
            var result = await signIn.HandleAsync(new SignInWithPinCommand(Username, Pin), ct);
            if (result.Error is not null) throw new InvalidOperationException(result.Error.Message);
            OpenShell();
        }, "ورود انجام نشد", "نام کاربری و PIN را بررسی کنید");
    }

    [RelayCommand]
    private async Task ContinueOnboardingAsync()
    {
        ErrorMessage = "";
        if (OnboardingStep < 4) { OnboardingStep++; return; }
        await RunSafeAsync(async ct =>
        {
            var treasury = new TreasurySetupInputDto(
                Skip: !CashBoxesEnabled && !BanksEnabled && !PosEnabled && !GatewaysEnabled,
                BankAccount: null,
                CashBoxes: CashBoxesEnabled ? CashBoxes.Where(x => !string.IsNullOrWhiteSpace(x.Title)).Select(x => new CashBoxInputDto(x.Title)).ToImmutableArray() : [],
                BankAccounts: BanksEnabled ? Banks.Where(x => !string.IsNullOrWhiteSpace(x.BankName) && !string.IsNullOrWhiteSpace(x.CardNumber)).Select(x => new Chabokyaar.Application.Modules.Treasury.DTOs.BankAccountInputDto(x.BankName, x.Title, x.CardNumber, x.AccountNumber, x.Iban)).ToImmutableArray() : [],
                PosTerminals: PosEnabled ? PosTerminals.Where(x => !string.IsNullOrWhiteSpace(x.Title)).Select(x => new PosTerminalInputDto(x.Title, x.TerminalNumber, x.BankIndex)).ToImmutableArray() : [],
                PaymentGateways: GatewaysEnabled ? Gateways.Where(x => !string.IsNullOrWhiteSpace(x.Title)).Select(x => new PaymentGatewayInputDto(x.Title, x.GatewayCode, x.BankIndex)).ToImmutableArray() : []);
            var result = await onboarding.HandleAsync(new CompleteOnboardingCommand(
                new BusinessProfileInputDto(BusinessName, Address, PhoneNumber),
                new WarehouseSetupInputDto(false, null, Warehouses.Where(x => !string.IsNullOrWhiteSpace(x.Name)).Select(x => new Chabokyaar.Application.Modules.Inventory.DTOs.WarehouseInputDto(x.Name, x.Description, x.Code)).ToImmutableArray(), 0, Math.Min(1, Warehouses.Count - 1)),
                treasury,
                new AdminSetupInputDto(FullName, Username, Pin)), ct);
            if (result.Error is not null) throw new InvalidOperationException(result.Error.Message);
            OpenShell();
        }, "ثبت راه‌اندازی کامل نشد", "اطلاعات همین گام را اصلاح کنید");
    }

    [RelayCommand] private void BackStep() { if (OnboardingStep > 1) OnboardingStep--; }
    [RelayCommand] private void AddWarehouse() => Warehouses.Add(new());
    [RelayCommand] private void RemoveWarehouse(WarehouseDraft? item) { if (item is not null && Warehouses.Count > 1) Warehouses.Remove(item); }
    [RelayCommand] private void AddBank() => Banks.Add(new());
    [RelayCommand] private void RemoveBank(BankDraft? item) { if (item is not null) Banks.Remove(item); }
    [RelayCommand] private void AddCashBox() => CashBoxes.Add(new());
    [RelayCommand] private void RemoveCashBox(CashBoxDraft? item) { if (item is not null && CashBoxes.Count > 1) CashBoxes.Remove(item); }
    [RelayCommand] private void AddPos() => PosTerminals.Add(new());
    [RelayCommand] private void RemovePos(PosDraft? item) { if (item is not null) PosTerminals.Remove(item); }
    [RelayCommand] private void AddGateway() => Gateways.Add(new());
    [RelayCommand] private void RemoveGateway(GatewayDraft? item) { if (item is not null) Gateways.Remove(item); }

    private void OpenShell()
    {
        Completed = true;
        var window = WpfApp.Current.Windows.OfType<Window>().FirstOrDefault(w => w.DataContext == this);
        if (window is null) return;
        var main = new MainWindow { DataContext = shell };
        WpfApp.Current.MainWindow = main;
        window.Close();
        main.Show();
    }
}

public partial class WarehouseDraft : ObservableObject
{
    [ObservableProperty] private string name = "انبار مرکزی";
    [ObservableProperty] private string code = "MAIN";
    [ObservableProperty] private string description = "";
}
public partial class BankDraft : ObservableObject
{
    [ObservableProperty] private string bankName = "";
    [ObservableProperty] private string title = "حساب اصلی";
    [ObservableProperty] private string cardNumber = "";
    [ObservableProperty] private string accountNumber = "";
    [ObservableProperty] private string iban = "";
}
public partial class CashBoxDraft : ObservableObject
{
    [ObservableProperty] private string title = "صندوق اصلی";
}
public partial class PosDraft : ObservableObject
{
    [ObservableProperty] private string title = "کارتخوان فروشگاه";
    [ObservableProperty] private string terminalNumber = "";
    [ObservableProperty] private int bankIndex;
}
public partial class GatewayDraft : ObservableObject
{
    [ObservableProperty] private string title = "درگاه وب";
    [ObservableProperty] private string gatewayCode = "WEB-01";
    [ObservableProperty] private int bankIndex;
}
