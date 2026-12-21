# نقشهٔ پیاده‌سازی فیچر — PLT-01 راه‌اندازی، ثبت‌نام اولیه و ورود

- محدوده و نتیجهٔ قابل مشاهده: Stage 1 هستهٔ Platform و Stage 2B Application شامل Bootstrap، onboarding چهارگامه، Login با PIN، Session حافظه‌ای و هماهنگی InMemory.
- وضعیت نقشه: `IN PROGRESS — Stage 4 contract-aligned UI`
- آخرین بررسی: 2026-12-21 — Stage 2B برای چندمنبع خزانه و کد یکتای انبار بازسازی و تست شد
- تصمیم‌ها و مشخصات مرتبط: `.agent/blueprint/cores/Core.Platform.md`، `domain_rules.md`، `application_workflows.md`

## مسیر اجرای سناریوها

| سناریو و نقطهٔ ورود | View → ViewModel | Command/Query → Handler | Core و قانون/عملیات | Port → Fake یا آداپتور | نتیجه و تست |
|---|---|---|---|---|---|
| تشخیص مسیر شروع | خارج از محدوده Stage 1 | `InitializePlatformCommandHandler` | `OnboardingState.GetStartupRequirement`؛ `PLT-R03` | `IAppConfigurationStore` و سرویس‌های سلامت InMemory | `PlatformWorkflowsTests.MissingDatabaseBlocksStartupUntilAValidPathIsSelected` |
| ساخت پروفایل کسب‌وکار | گام اول onboarding | `CompleteOnboardingCommandHandler` | `BusinessProfile.Create`؛ نام اجباری و تماس اختیاری | `IBusinessProfileRepository` و `IBusinessLogoStore` | `PlatformWorkflowsTests.OnboardingUsesFourStepsAndCreatesSessionOnDashboard` |
| تعریف انبار و منابع مالی | گام دوم و سوم onboarding | `CompleteOnboardingCommandHandler` | `Code` اجباری/یکتا؛ چند صندوق، بانک، POS و درگاه با اتصال به بانک | `IInventoryOnboardingPort`، `ITreasuryOnboardingPort`، `IAccountingOnboardingPort`؛ خزانه از `FinancialOnboardingWorkflows` استفاده می‌کند | `WarehouseCodesAreRequiredAndUnique` و `OnboardingAcceptsMultipleTreasuryResourcesAndLinksEachTerminalToItsBank` |
| ساخت مدیر و احراز هویت PIN | گام چهارم و Login | `SignInWithPinCommandHandler` | `User.CreateAdmin` و `AuthenticateWithPin`؛ قفل ۵ تلاش/۱ دقیقه | `IUserRepository`، `IPinHasher`، `ICurrentUserSession` | `PlatformWorkflowsTests.LoginPrefillsAdminUsernameConceptuallyButAllowsAnotherUsernameAndLocksPin` |

## فهرست فایل‌ها و نمادها

| لایه / نقش | مسیر فایل | نام دقیق نماد | کاربرد / مالک |
|---|---|---|---|
| Core | `Core.Platform/Entities/BusinessProfile.cs` | `BusinessProfile` | مالک پروفایل کسب‌وکار |
| Core | `Core.Platform/Entities/User.cs` | `User` | مالک هویت مدیر و قواعد PIN |
| Core | `Core.Platform/ValueObjects/OnboardingState.cs` | `OnboardingState` | وضعیت تکمیل راه‌اندازی |
| Core | `Core.Platform/ValueObjects/PinCode.cs` | `PinCode` | PIN چهار تا شش رقم و نرمال‌سازی ارقام |
| Core | `Core.Platform/ValueObjects/PinCredential.cs` | `PinCredential` | نگهداری هش PIN بدون وابستگی زیرساختی |
| Core | `Core.Platform/ValueObjects/PinAuthenticationResult.cs` | `PinAuthenticationResult` | نتیجهٔ معنایی احراز هویت |
| Tests | `tests/Core.UnitTests/Platform/` | تست‌های Platform | پوشش قوانین و حالت‌های خطا |
| Application | `Chabokyaar.Application/Modules/Platform/Commands/PlatformCommandHandlers.cs` | Handlerهای Bootstrap، onboarding و Login | اجرای workflow مصوب v0.3 |
| Application | `Chabokyaar.Application/Modules/Platform/Queries/PlatformQueryHandlers.cs` | Queryهای startup، Session و Dashboard | DTOهای تخت برای UI؛ `StartupStatusDto.DefaultUsername` برای prefill Login |
| Application | `Chabokyaar.Application/Modules/Platform/Fakes/` | آداپتورهای InMemory | تست UI Sandbox بدون Infrastructure |
| Application Tests | `tests/Chabokyaar.Application.UnitTests/Platform/PlatformWorkflowsTests.cs` | تست UseCaseهای PLT-01 | پوشش startup، onboarding، PIN و Session |

## Stage 4 UI delivery

- `Chabokyaar.UI/Views/Platform/PlatformBootstrapWindow.xaml` implements database selection using design-system resources.
- `Chabokyaar.UI/Views/Platform/PlatformLoginWindow.xaml` and `PlatformOnboardingWindow.xaml` keep Login and Onboarding as separate pages.
- `Chabokyaar.UI/ViewModels/Platform/PlatformBootstrapViewModel.cs` connects the views to Platform Application contracts and opens the existing shell after successful sign-in or onboarding.
- `Chabokyaar.UI/App.xaml.cs` registers the Application InMemory services and routes startup to the Platform bootstrap window when required.
- Validation: `dotnet build Chabokyaar.UI/Chabokyaar.UI.csproj --nologo` — 0 errors.
- Contract gap and unsupported capability report: `.agent/blueprint/features/platform-bootstrap/ui_delivery.md`.

## راستی‌آزمایی

- تست‌های مهم: `OnboardingTests`, `PinCodeTests`, `UserTests` در `tests/Core.UnitTests/Platform`.
- دستور بررسی: `dotnet build Chabokyaar.Application/Chabokyaar.Application.csproj --nologo` و `dotnet test tests/Chabokyaar.Application.UnitTests/Chabokyaar.Application.UnitTests.csproj --nologo`؛ نتیجه: `0 Error(s), 0 Warning(s)`, تعداد ۱۵ تست Application موفق. رادار قراردادها با `sync-app-contracts.py` اجرا شد و ۷۷ قرارداد استخراج کرد.
- محدودیت: UI در Stage 4 در حال تکمیل و بازبینی است؛ Infrastructure در انتظار UI Sign-Off باقی مانده است.
