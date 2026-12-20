# نقشهٔ پیاده‌سازی فیچر — PLT-01 راه‌اندازی، ثبت‌نام اولیه و ورود

- محدوده و نتیجهٔ قابل مشاهده: برش Stage 1 هستهٔ Platform شامل پروفایل کسب‌وکار، کاربر مدیر، PIN و تشخیص مسیر شروع.
- وضعیت نقشه: `IN PROGRESS`
- آخرین بررسی: 2026-12-21 — build و تست Core موفق
- تصمیم‌ها و مشخصات مرتبط: `.agent/blueprint/cores/Core.Platform.md`، `domain_rules.md`، `application_workflows.md`

## مسیر اجرای سناریوها

| سناریو و نقطهٔ ورود | View → ViewModel | Command/Query → Handler | Core و قانون/عملیات | Port → Fake یا آداپتور | نتیجه و تست |
|---|---|---|---|---|---|
| تشخیص مسیر شروع | خارج از محدوده Stage 1 | در Stage 2A/2B | `OnboardingState.GetStartupRequirement`؛ `PLT-R03` | در Stage 2 | `OnboardingTests.DeterminesStartupRequirement` |
| ساخت پروفایل کسب‌وکار | خارج از محدوده Stage 1 | در Stage 2A/2B | `BusinessProfile.Create`؛ نام اجباری و تماس اختیاری | در Stage 2 | `OnboardingTests.BusinessProfile*` |
| ساخت مدیر و احراز هویت PIN | خارج از محدوده Stage 1 | در Stage 2A/2B | `User.CreateAdmin` و `AuthenticateWithPin`؛ `PLT-R01` و قفل ۵ تلاش/۱ دقیقه | هش و Session در Application | `UserTests.*` و `PinCodeTests.*` |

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

## راستی‌آزمایی

- تست‌های مهم: `OnboardingTests`, `PinCodeTests`, `UserTests` در `tests/Core.UnitTests/Platform`.
- دستور بررسی: `dotnet build Chabokyaar.slnx --nologo` و `dotnet test tests/Core.UnitTests/Core.UnitTests.csproj --no-build --nologo`؛ نتیجه: `0 Error(s), 0 Warning(s)`, تعداد ۵۰ تست موفق.
- محدودیت: Application orchestration، UI و Infrastructure عمداً در Stageهای بعدی باقی مانده‌اند.
