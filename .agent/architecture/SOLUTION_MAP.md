# نقشهٔ ساختار Solution و محل پروژه‌ها

این نقشه ساختار موجود را از طرح‌های آینده جدا می‌کند. مرجع وضعیت مراحل `.agent/state/FEATURES.md` و مرجع مرزهای دامنه `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` است.

## ساختار موجود

```text
Chabokyaar/
├── Chabokyaar.slnx
├── AGENTS.md
├── .agent/
│   ├── architecture/        # نقشهٔ راهکار، فرایند و تصمیم‌های مرحله
│   ├── blueprint/           # نقشهٔ دامنه‌ها، تصمیم‌نامه‌های Core و اسناد فیچرها
│   ├── context/             # رادار قراردادهای Application
│   ├── playbooks/           # دستورالعمل مراحل 0 تا 5
│   ├── profile/             # کاتالوگ منابع UI
│   ├── scripts/             # ابزارهای همگام‌سازی مستندات
│   └── state/               # CURRENT، FEATURES و HISTORY
├── Core.SharedKernel/       # DomainPrimitives.cs، Money.cs و Ids.cs
├── Core.Platform/           # راه‌اندازی، هویت و تنظیمات
├── Core.AiFragrance/        # پروژهٔ دامنه؛ Thought Intake در جریان است
├── Core.Catalog/            # دامنهٔ کاتالوگ
├── Core.Inventory/          # دامنهٔ انبار
├── Core.Commerce/           # اسکلت دامنهٔ بازرگانی
├── Core.Treasury/           # دامنهٔ خزانه
├── Core.Accounting/         # دامنهٔ حسابداری
├── Chabokyaar.Application/  # قراردادها، workflowها، پورت‌ها و آداپتورهای InMemory
├── Chabokyaar.UI/           # برنامهٔ WPF و پوسته
├── Chabokyaar.Infrastructure/ # اسکلت Infrastructure
└── tests/
    ├── Core.UnitTests/
    └── Chabokyaar.Application.UnitTests/
```

همهٔ پروژه‌های اصلی و `tests/Chabokyaar.Application.UnitTests` در `Chabokyaar.slnx` ثبت شده‌اند. پروژهٔ `tests/Core.UnitTests` در دیسک موجود است، اما در Solution ثبت نشده است؛ برای اجرای آن باید مسیر پروژه صریحاً مشخص شود. `tmp/` فضای موقت است و جزئی از Solution نیست.

## وابستگی‌های واقعی و حدود معماری

| پروژه | ارجاع‌های مستقیم فعلی | مرز مجاز |
|---|---|---|
| `Core.SharedKernel`، `Core.AiFragrance` | هیچ | بدون NuGet خارجی یا وابستگی به Core دیگر |
| `Core.Platform`، `Core.Catalog`، `Core.Inventory`، `Core.Commerce`، `Core.Treasury`، `Core.Accounting` | فقط `Core.SharedKernel` | بدون NuGet خارجی یا ارجاع به Core دیگر |
| `Chabokyaar.Application` | `Core.SharedKernel` و شش Core به‌جز `Core.AiFragrance` | بدون ارجاع به UI یا Infrastructure؛ پکیج فعلی `Microsoft.Extensions.DependencyInjection.Abstractions` |
| `Chabokyaar.UI` | `Chabokyaar.Application` | بدون ارجاع مستقیم به Infrastructure یا پکیج دیتابیس؛ WPF با `CommunityToolkit.Mvvm` و `Microsoft.Extensions.DependencyInjection` |
| `Chabokyaar.Infrastructure` | Application، SharedKernel و Catalog، Inventory، Commerce، Treasury، Accounting | اسکلت موجود است؛ اجرای Infrastructure هر فیچر پس از UI Sign-Off و تأیید برنامهٔ Stage 5 انجام می‌شود |

پروژه‌های Core، Application و Infrastructure هدف `net9.0` دارند؛ UI هدف `net9.0-windows` دارد. پروژه‌های تست نیز `net9.0` هستند.

## ساختار Application

`Chabokyaar.Application/Abstractions/Handlers.cs` قراردادهای CQRS و `IUnitOfWork` را تعریف می‌کند؛ `Common/Results.cs` انواع نتیجه را نگه می‌دارد. پوشه‌های واقعی `Modules/` عبارت‌اند از:

| ماژول | ساختار موجود |
|---|---|
| `Platform` | `Commands`, `Queries`, `DTOs`, `Ports`, `Fakes`, `Services` |
| `Inventory` | `Commands`, `Queries`, `DTOs`, `Ports`, `Fakes`, `Services` |
| `Treasury` | `Commands`, `Queries`, `DTOs`, `Ports`, `Fakes`, `Services` |
| `Accounting` | `Ports`, `Fakes` برای provisioning در Onboarding |

ماژول‌های Application برای Catalog، Commerce و AiFragrance فعلاً در این مسیر وجود ندارند. ثبت خدمات در `Chabokyaar.Application/DependencyInjection.cs` انجام می‌شود. اینترفیس‌های همنام در `Chabokyaar.UI/Abstractions/Handlers.cs` از قراردادهای Application ارث می‌برند؛ وجود آن‌ها به معنی وجود آداپتور مستقل نیست.

## ساختار UI و Composition Root

پوسته در `Chabokyaar.UI` قرار دارد. `Modules/BuiltInModules.cs` ثبت ماژول‌ها و صفحات پوسته را انجام می‌دهد؛ نماها و ViewModelها در ریشهٔ `Views/` و `ViewModels/` و زیرپوشه‌های `Components/`، `Base/` و `Platform/` مرتبط قرار دارند. وضعیت هر صفحه باید در ثبت پوسته بررسی شود.

در `App.xaml.cs` سرویس‌های Application و InMemory ثبت و پنجره‌های Bootstrap، Login یا Onboarding بر اساس وضعیت شروع انتخاب می‌شوند. سقف مجاز پنج ماژول نمایان سایدبار است؛ در ثبت فعلی فقط `hub` و `system` وجود دارند و هر دو از سایدبار پنهان‌اند. منابع XAML در `Resources/` قرار دارند و کاتالوگ آن‌ها در `.agent/profile/resources-catalog.md` است.

## Infrastructure و مراحل بعد

`Chabokyaar.Infrastructure/` اکنون شامل فایل پروژه و `DependencyInjection.cs` است؛ ساختار persistence، repository و migration پیشنهادی، ساختار موجود محسوب نمی‌شود. روش Composition Root برای اتصال آتی Infrastructure باید ضمن رعایت ممنوعیت ارجاع UI به Infrastructure در برنامهٔ مصوب Stage 5 تعیین شود.
