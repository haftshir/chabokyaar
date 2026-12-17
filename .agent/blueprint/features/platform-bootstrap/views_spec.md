# قراردادهای نماهای راه‌اندازی و ورود Platform

فهرست امضاها در `.agent/context/application-contracts.md` است.

| نما | داده و رفتار | قرارداد |
|---|---|---|
| آغاز | وضعیت پایگاه مرجع و سرویس محلی؛ مسیر انتخابی، ویزارد یا ورود؛ در خطای سرویس امکان تلاش مجدد | `InitializePlatformCommand`، `GetStartupStatusQuery` |
| انتخاب فایل مرجع | انتخاب مسیر، نمایش خطای فایل، ادامه پس از تأیید و اجرای دوبارهٔ آماده‌سازی | `SelectFragranceDatabaseCommand` |
| گام کسب‌وکار | نام، آدرس، تلفن و لوگوی اختیاری | `BusinessProfileInputDto`، `LogoInputDto` |
| گام خزانه | نام حساب و کارت الزامی، شبا و شماره حساب اختیاری، امکان ردکردن | `TreasurySetupInputDto`، `BankAccountInputDto` |
| گام انبار | نام انبار یا ردکردن گام | `WarehouseSetupInputDto` |
| گام مدیر | نام کامل، نام کاربری و PIN؛ ارسال یک‌بارهٔ داده‌های ویزارد، نمایش گام خطادار و ادامه بدون اجرای دوبارهٔ گام‌های موفق | `AdminSetupInputDto`، `CompleteOnboardingCommand`، `OnboardingResult` |
| ورود | نام کاربری، PIN، خطا و زمان پایان قفل؛ حرکت به داشبورد پس از موفقیت | `SignInWithPinCommand` |
| پوسته و داشبورد | نشست فعلی و خروج؛ نام و لوگوی کسب‌وکار و بنر محصول اول در صورت شمار صفر | `GetCurrentSessionQuery`، `SignOutCommand`، `GetPlatformDashboardQuery` |

گزینهٔ `RegisteredBusiness = true` در `InMemoryPlatformOptions` سناریوی کسب‌وکار ثبت‌شده با کاربر نمونهٔ `admin` و PIN نمونهٔ `1234` را فراهم می‌کند. پیش‌فرض، سناریوی اجرای تازه است. برای آزمون انتخاب فایل، در گزینه‌های شبیه‌سازی، مسیر پیش‌فرض را حذف کنید و مسیر نمونه را نگه دارید. دادهٔ حسابداری در خروجی تکمیل ویزارد با `SampleOnly` مشخص می‌شود.
