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
    public const int EditorNone = 0;
    public const int EditorWarehouse = 1;
    public const int EditorBank = 2;
    public const int EditorCashBox = 3;
    public const int EditorPos = 4;
    public const int EditorGateway = 5;

    [ObservableProperty] private string stage = "شروع";
    [ObservableProperty] private string databasePath = "";
    [ObservableProperty] private string username = "";
    [ObservableProperty] private string pin = "";
    [ObservableProperty] private string confirmPin = "";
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
    [ObservableProperty] private bool cashBoxesEnabled;
    [ObservableProperty] private bool banksEnabled;
    [ObservableProperty] private bool posEnabled;
    [ObservableProperty] private bool gatewaysEnabled;
    [ObservableProperty] private int generalWarehouseIndex;
    [ObservableProperty] private int purchaseWarehouseIndex;
    [ObservableProperty] private bool isEditorOpen;
    [ObservableProperty] private int editorMode;
    [ObservableProperty] private int editingIndex = -1;
    [ObservableProperty] private string editorTitle = "افزودن";
    [ObservableProperty] private string editorError = "";
    [ObservableProperty] private string editorName = "";
    [ObservableProperty] private string editorCode = "";
    [ObservableProperty] private string editorDescription = "";
    [ObservableProperty] private string editorBankName = "";
    [ObservableProperty] private string editorCardNumber = "";
    [ObservableProperty] private string editorAccountNumber = "";
    [ObservableProperty] private string editorIban = "";
    [ObservableProperty] private string editorTerminalNumber = "";
    [ObservableProperty] private string editorGatewayCode = "";
    [ObservableProperty] private int editorBankIndex;

    public ObservableCollection<string> Steps { get; } = ["کسب‌وکار", "انبارها", "منابع مالی", "حساب مدیر"];
    public bool Step1Active => OnboardingStep == 1;
    public bool Step2Active => OnboardingStep == 2;
    public bool Step3Active => OnboardingStep == 3;
    public bool Step4Active => OnboardingStep == 4;
    public ObservableCollection<WarehouseDraft> Warehouses { get; } = [new()];
    public ObservableCollection<BankDraft> Banks { get; } = [];
    public ObservableCollection<CashBoxDraft> CashBoxes { get; } = [];
    public ObservableCollection<PosDraft> PosTerminals { get; } = [];
    public ObservableCollection<GatewayDraft> Gateways { get; } = [];
    public ObservableCollection<string> UnsupportedCapabilities { get; } =
    [
        "انتخاب و ذخیره لوگوی کسب‌وکار در این View هنوز پیاده‌سازی نشده است.",
        "موجودی افتتاحیه و تاریخ افتتاح در قرارداد فعلی ورودی UI ندارند.",
        "مرور نهایی چهارکارتی و گزارش مستقل خطای هر ردیف هنوز به قرارداد UI متصل نشده است.",
        "ذخیره و بازیابی Draft هر مرحله به‌صورت مستقل هنوز در UI ارائه نشده و state آن در Application نگهداری می‌شود."
    ];
    public bool AllFinanceDisabled => !CashBoxesEnabled && !BanksEnabled && !PosEnabled && !GatewaysEnabled;
    partial void OnOnboardingStepChanged(int value)
    {
        OnPropertyChanged(nameof(Step1Active));
        OnPropertyChanged(nameof(Step2Active));
        OnPropertyChanged(nameof(Step3Active));
        OnPropertyChanged(nameof(Step4Active));
    }
    partial void OnCashBoxesEnabledChanged(bool value) => OnPropertyChanged(nameof(AllFinanceDisabled));
    partial void OnBanksEnabledChanged(bool value) => OnPropertyChanged(nameof(AllFinanceDisabled));
    partial void OnPosEnabledChanged(bool value) => OnPropertyChanged(nameof(AllFinanceDisabled));
    partial void OnGatewaysEnabledChanged(bool value) => OnPropertyChanged(nameof(AllFinanceDisabled));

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
        if (string.IsNullOrWhiteSpace(Pin) || Pin.Length is < 4 or > 6 || Pin.Any(c => !char.IsDigit(c))) { ErrorMessage = "PIN باید بین ۴ تا ۶ رقم باشد."; return; }
        if (!string.Equals(Pin, ConfirmPin, StringComparison.Ordinal)) { ErrorMessage = "PIN و تکرار PIN یکسان نیستند."; return; }
        await RunSafeAsync(async ct =>
        {
            var allFinanceDisabled = !CashBoxesEnabled && !BanksEnabled && !PosEnabled && !GatewaysEnabled;
            var treasury = new TreasurySetupInputDto(
                Skip: allFinanceDisabled,
                BankAccount: null,
                CashBoxes: CashBoxesEnabled ? CashBoxes.Where(x => !string.IsNullOrWhiteSpace(x.Title)).Select(x => new CashBoxInputDto(x.Title)).ToImmutableArray() : [],
                BankAccounts: BanksEnabled ? Banks.Where(x => !string.IsNullOrWhiteSpace(x.BankName) && !string.IsNullOrWhiteSpace(x.CardNumber)).Select(x => new Chabokyaar.Application.Modules.Treasury.DTOs.BankAccountInputDto(x.BankName, x.Title, x.CardNumber, x.AccountNumber, x.Iban)).ToImmutableArray() : [],
                PosTerminals: PosEnabled ? PosTerminals.Where(x => !string.IsNullOrWhiteSpace(x.Title)).Select(x => new PosTerminalInputDto(x.Title, x.TerminalNumber, x.BankIndex)).ToImmutableArray() : [],
                PaymentGateways: GatewaysEnabled ? Gateways.Where(x => !string.IsNullOrWhiteSpace(x.Title)).Select(x => new PaymentGatewayInputDto(x.Title, x.GatewayCode, x.BankIndex)).ToImmutableArray() : []);
            var validWarehouses = Warehouses.Where(x => !string.IsNullOrWhiteSpace(x.Name)).ToImmutableArray();
            var generalIndex = Math.Clamp(GeneralWarehouseIndex, 0, Math.Max(0, validWarehouses.Length - 1));
            var purchaseIndex = Math.Clamp(PurchaseWarehouseIndex, 0, Math.Max(0, validWarehouses.Length - 1));
            var result = await onboarding.HandleAsync(new CompleteOnboardingCommand(
                new BusinessProfileInputDto(BusinessName, Address, PhoneNumber),
                new WarehouseSetupInputDto(false, null, validWarehouses.Select(x => new Chabokyaar.Application.Modules.Inventory.DTOs.WarehouseInputDto(x.Name, x.Description, x.Code)).ToImmutableArray(), generalIndex, purchaseIndex),
                treasury,
                new AdminSetupInputDto(FullName, Username, Pin)), ct);
            if (result.Error is not null) throw new InvalidOperationException(result.Error.Message);
            OpenShell();
        }, "ثبت راه‌اندازی کامل نشد", "اطلاعات همین گام را اصلاح کنید");
    }

    [RelayCommand] private void BackStep() { if (OnboardingStep > 1) OnboardingStep--; }

    [RelayCommand] private void OpenWarehouseEditor() => OpenEditor(EditorWarehouse, "افزودن انبار");
    [RelayCommand] private void OpenBankEditor() => OpenEditor(EditorBank, "افزودن حساب بانکی");
    [RelayCommand] private void OpenCashBoxEditor() => OpenEditor(EditorCashBox, "افزودن صندوق");
    [RelayCommand] private void OpenPosEditor() => OpenEditor(EditorPos, "افزودن کارت‌خوان");
    [RelayCommand] private void OpenGatewayEditor() => OpenEditor(EditorGateway, "افزودن درگاه پرداخت");

    [RelayCommand] private void EditWarehouse(WarehouseDraft? item) => EditItem(EditorWarehouse, item, Warehouses, "ویرایش انبار");
    [RelayCommand] private void EditBank(BankDraft? item) => EditItem(EditorBank, item, Banks, "ویرایش حساب بانکی");
    [RelayCommand] private void EditCashBox(CashBoxDraft? item) => EditItem(EditorCashBox, item, CashBoxes, "ویرایش صندوق");
    [RelayCommand] private void EditPos(PosDraft? item) => EditItem(EditorPos, item, PosTerminals, "ویرایش کارت‌خوان");
    [RelayCommand] private void EditGateway(GatewayDraft? item) => EditItem(EditorGateway, item, Gateways, "ویرایش درگاه پرداخت");

    [RelayCommand] private void RemoveWarehouse(WarehouseDraft? item) { if (item is not null && Warehouses.Count > 1) Warehouses.Remove(item); NormalizeWarehouseDefaults(); }
    [RelayCommand] private void RemoveBank(BankDraft? item) { if (item is not null) Banks.Remove(item); }
    [RelayCommand] private void RemoveCashBox(CashBoxDraft? item) { if (item is not null) CashBoxes.Remove(item); }
    [RelayCommand] private void RemovePos(PosDraft? item) { if (item is not null) PosTerminals.Remove(item); }
    [RelayCommand] private void RemoveGateway(GatewayDraft? item) { if (item is not null) Gateways.Remove(item); }

    [RelayCommand] private void CancelEditor() { IsEditorOpen = false; EditorMode = EditorNone; EditorError = ""; }

    [RelayCommand]
    private void SaveEditor()
    {
        EditorError = "";
        if (EditorMode == EditorWarehouse && (string.IsNullOrWhiteSpace(EditorName) || string.IsNullOrWhiteSpace(EditorCode))) { EditorError = "نام و کد انبار اجباری است."; return; }
        if (EditorMode == EditorBank && (string.IsNullOrWhiteSpace(EditorBankName) || string.IsNullOrWhiteSpace(EditorCardNumber))) { EditorError = "نام بانک و شماره کارت اجباری است."; return; }
        if (EditorMode == EditorCashBox && string.IsNullOrWhiteSpace(EditorName)) { EditorError = "عنوان صندوق اجباری است."; return; }
        if (EditorMode == EditorPos && string.IsNullOrWhiteSpace(EditorName)) { EditorError = "عنوان کارت‌خوان اجباری است."; return; }
        if (EditorMode == EditorGateway && string.IsNullOrWhiteSpace(EditorName)) { EditorError = "عنوان درگاه اجباری است."; return; }
        switch (EditorMode)
        {
            case EditorWarehouse: Upsert(Warehouses, new WarehouseDraft { Name = EditorName, Code = EditorCode, Description = EditorDescription }); break;
            case EditorBank: Upsert(Banks, new BankDraft { BankName = EditorBankName, Title = EditorName, CardNumber = EditorCardNumber, AccountNumber = EditorAccountNumber, Iban = EditorIban }); break;
            case EditorCashBox: Upsert(CashBoxes, new CashBoxDraft { Title = EditorName }); break;
            case EditorPos: Upsert(PosTerminals, new PosDraft { Title = EditorName, TerminalNumber = EditorTerminalNumber, BankIndex = EditorBankIndex }); break;
            case EditorGateway: Upsert(Gateways, new GatewayDraft { Title = EditorName, GatewayCode = EditorGatewayCode, BankIndex = EditorBankIndex }); break;
        }
        CancelEditor();
    }

    private void OpenEditor(int mode, string title)
    {
        ResetEditor(); EditorMode = mode; EditorTitle = title; IsEditorOpen = true;
    }

    private void EditItem<T>(int mode, T? item, ObservableCollection<T> source, string title) where T : class
    {
        if (item is null) return;
        ResetEditor(); EditingIndex = source.IndexOf(item); EditorMode = mode; EditorTitle = title;
        switch (item)
        {
            case WarehouseDraft x: EditorName = x.Name; EditorCode = x.Code; EditorDescription = x.Description; break;
            case BankDraft x: EditorName = x.Title; EditorBankName = x.BankName; EditorCardNumber = x.CardNumber; EditorAccountNumber = x.AccountNumber; EditorIban = x.Iban; break;
            case CashBoxDraft x: EditorName = x.Title; break;
            case PosDraft x: EditorName = x.Title; EditorTerminalNumber = x.TerminalNumber; EditorBankIndex = x.BankIndex; break;
            case GatewayDraft x: EditorName = x.Title; EditorGatewayCode = x.GatewayCode; EditorBankIndex = x.BankIndex; break;
        }
        IsEditorOpen = true;
    }

    private void ResetEditor()
    {
        EditingIndex = -1; EditorError = ""; EditorName = EditorCode = EditorDescription = EditorBankName = EditorCardNumber = EditorAccountNumber = EditorIban = EditorTerminalNumber = EditorGatewayCode = ""; EditorBankIndex = 0;
    }

    private void Upsert<T>(ObservableCollection<T> source, T item)
    {
        if (EditingIndex >= 0 && EditingIndex < source.Count) source[EditingIndex] = item;
        else source.Add(item);
    }

    private void NormalizeWarehouseDefaults()
    {
        GeneralWarehouseIndex = Math.Clamp(GeneralWarehouseIndex, 0, Math.Max(0, Warehouses.Count - 1));
        PurchaseWarehouseIndex = Math.Clamp(PurchaseWarehouseIndex, 0, Math.Max(0, Warehouses.Count - 1));
    }

    private void OpenShell()
    {
        Completed = true;
        var window = WpfApp.Current.Windows.OfType<Window>().FirstOrDefault(w => w.DataContext == this);
        if (window is null) return;
        var main = new MainWindow { DataContext = shell };
        WpfApp.Current.MainWindow = main; window.Close(); main.Show();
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
public partial class CashBoxDraft : ObservableObject { [ObservableProperty] private string title = "صندوق اصلی"; }
public partial class PosDraft : ObservableObject
{
    [ObservableProperty] private string title = "کارت‌خوان فروشگاه";
    [ObservableProperty] private string terminalNumber = "";
    [ObservableProperty] private int bankIndex;
}
public partial class GatewayDraft : ObservableObject
{
    [ObservableProperty] private string title = "درگاه وب";
    [ObservableProperty] private string gatewayCode = "WEB-01";
    [ObservableProperty] private int bankIndex;
}
