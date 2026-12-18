# نقشهٔ ساختار Solution و محل قرارگیری ماژول‌ها (`SOLUTION_MAP.md`)

این سند نقشهٔ دقیق ریپازیتوری **چابک‌یار (Chabokyaar)**، محل قرارگیری هر پروژه در `Chabokyaar.slnx`، فضای نام‌ها (`Namespace`) و مرز سخت‌گیرانهٔ ارجاع بین پروژه‌ها (`ProjectReference`) را مشخص می‌کند.

---

## ۱. درخت کلی ریپازیتوری و پروژه‌های `.NET 9`

```text
Chabokyaar/
├── Chabokyaar.slnx                    # فایل Solution اصلی (.NET 9 XML Solution)
├── AGENTS.md                          # روتر هوشمند Codex (نقطه ورود همه ایجنت‌ها)
│
├── .agent/                            # مغز معماری، وضعیت پروژه و خواسته‌های کاربر
│   ├── state/                         # CURRENT.md, FEATURES.md, HISTORY.md
│   ├── blueprint/                     # 00_DOMAIN_VISION.md, SYSTEM_DOMAINS_MAP.md, پوشهٔ cores/Core.*.md و پوشهٔ features/
│   ├── architecture/                  # نقشه Solution، الگوریتم پیشبرد، روال تصمیم‌ها و روتینگ مدل‌ها
│   ├── playbooks/                     # پلی‌بوک تخلیه افکار و مراحل 01..05 (طراحی 02A و ساخت 02B)
│   ├── profile/                       # کاتالوگ خودکار منابع XAML (resources-catalog.md)
│   ├── context/                       # رادار خودکار قراردادهای CQRS (application-contracts.md)
│   └── scripts/                       # اسکریپت‌های همگام‌ساز کاتالوگ XAML و قراردادهای App
│
├── Core.SharedKernel/                 # (اختیاری/پایه) Entity<TId>, ValueObject, Money, JalaliDate, Result, DomainEvent
├── Core.Catalog/                      # هستهٔ دامنهٔ کاتالوگ اقلام، کالاها، واحدها و قیمت پایه
├── Core.Inventory/                    # هستهٔ دامنهٔ انبار، موجودی، حواله‌ها و آستانه‌های هشدار
├── Core.Commerce/                     # هستهٔ دامنهٔ مشتریان، سفارشات خرید/فروش، فاکتور و تخفیفات
├── Core.Platform/                     # هستهٔ دامنه تنظیمات نرم افزار ، اطلاعات کاربران و Authentication 
├── Core.Treasury/                     # هستهٔ دامنهٔ خزانه، صندوق، بانک، دریافت/پرداخت، چک و تعهدات
├── Core.Accounting/                   # هستهٔ دامنهٔ حسابداری، کدینگ حساب، اسناد روزنامه و دفاتر
│
├── Chabokyaar.Application/            # لایهٔ UseCaseها (CQRS)، DTOها، اینترفیس‌ها (Ports) و Fakes حافظه (InMemory)
├── Chabokyaar.UI/                     # پوستهٔ دسکتاپ WPF (.NET 9 - net9.0-windows)
├── Chabokyaar.Infrastructure/         # پیاده‌سازی واقعی دیتابیس، ORM، فایل و سرویس‌های بیرونی (فاز ۵ نهایی)
│
└── tests/                             # تست‌های واحد دامنه، Application و تست معماری
    ├── Core.UnitTests/
    └── Chabokyaar.Application.UnitTests/
```

> **نکتهٔ پیکربندی Composition Root (نقطهٔ اتصال DI):**
> تا زمانی که در فازهای ۱ تا ۴ هستیم، `Chabokyaar.UI` فقط از آداپتورهای `InMemory` درون `Chabokyaar.Application` (یا یک متد Extension مثل `services.AddApplicationInMemory()`) تغذیه می‌شود. در فاز ۵ که `Chabokyaar.Infrastructure` ساخته شد، یا یک پروژهٔ سبک راه‌انداز (`Chabokyaar.Bootstrapper` / `Host`) هر سه را سیم‌کشی می‌کند و یا تنها در نقطهٔ `App.xaml.cs` ثبت DI انجام می‌شود، به شرطی که هیچ ViewModel یا کلاسی در `Chabokyaar.UI` اجازهٔ `using Chabokyaar.Infrastructure...` نداشته باشد.

---

## ۲. ماتریس مجاز وابستگی بین پروژه‌ها (`ProjectReference Matrix`)

هرگونه تخطی از جدول زیر شکست معماری محسوب می‌شود:

| پروژه مبدأ (از) | پروژه‌های مجاز برای Reference (به) | پکیج‌های NuGet مجاز | ممنوعیت‌های مطلق |
|---|---|---|---|
| `Core.Catalog` | هیچ (یا فقط `Core.SharedKernel`) | **صفر پکیج خارجی** (Pure C# / `net9.0`) | عدم وابستگی به سایر `Core.*`ها، EF Core، JSON یا UI |
| `Core.Inventory` | هیچ (یا فقط `Core.SharedKernel`) | **صفر پکیج خارجی** (`net9.0`) | ارتباط با `Catalog` فقط از طریق شناسهٔ مقدار (`ItemId`) |
| `Core.Commerce` | هیچ (یا فقط `Core.SharedKernel`) | **صفر پکیج خارجی** (`net9.0`) | ارتباط با `Catalog`/`Inventory`/`Treasury` فقط با Value ID |
| `Core.Treasury` | هیچ (یا فقط `Core.SharedKernel`) | **صفر پکیج خارجی** (`net9.0`) | بدون وابستگی به دیتابیس یا UI |
| `Core.Accounting` | هیچ (یا فقط `Core.SharedKernel`) | **صفر پکیج خارجی** (`net9.0`) | تراز بودن سند دوطرفه باید درون خود Aggregate تضمین شود |
| `Chabokyaar.Application` | تمام پروژه‌های `Core.*` | فقط کتابخانه‌های سبک مثل `Microsoft.Extensions.DependencyInjection.Abstractions` | ممنوعیت ارجاع به `WPF`، `EF Core`، `Dapper`، `SQLite/Npgsql` |
| `Chabokyaar.UI` | `Chabokyaar.Application` (فقط قراردادها/Abstractions) | `CommunityToolkit.Mvvm`، `Microsoft.Extensions.DependencyInjection` | ممنوعیت مطلق ارجاع مستقیم به موجودیت‌های غنی `Core.*` در XAML و ممنوعیت پکیج دیتابیس |
| `Chabokyaar.Infrastructure` | `Chabokyaar.Application` و `Core.*` | EF Core / Dapper / SQLite / فایل / چاپ و غیره | **ممنوعیت ساخت تا پیش از تایید نهایی UI (`UI Sign-Off`)** |

---

## ۳. ساختار درونی هر لایه (محل دقیق قرارگیری فایل‌ها)

### الف) ساختار درونی هر پروژهٔ `Core.<BoundedContext>` (مثلاً `Core.Treasury`)
```text
Core.Treasury/
├── Entities/              # Aggregate Roots و موجودیت‌های درونی (مثلاً CashAccount.cs, Cheque.cs)
├── ValueObjects/          # مقادیر تغییرناپذیر (مثلاً Money.cs, IbanNumber.cs, ChequeSerial.cs)
├── Enums/                 # شمارش‌های دامنه (مثلاً ChequeStatus.cs)
├── Events/                # رخدادهای دامنه (مثلاً ChequeClearedDomainEvent.cs)
├── Exceptions/            # خطاهای اختصاصی دامنه با پیام شفاف فارسی/کد خطا
└── Services/              # فقط Domain Serviceهای خالص (در صورتی که منطق بین دو Aggregate باشد)
```

### ب) ساختار درونی `Chabokyaar.Application` (تفکیک بر اساس ماژول دامنه)
```text
Chabokyaar.Application/
├── Abstractions/          # قراردادهای پایه CQRS (هم‌امضا یا مشترک با UI):
│                          # ICommandHandler<TCommand, TResult>, IQueryHandler<TQuery, TResult>, IUnitOfWork
├── Common/                # Result<T>, PagedResult<T>, AppError
├── Modules/
│   ├── Catalog/
│   │   ├── Commands/      # مثلاً CreateCatalogItemCommand.cs + Handler
│   │   ├── Queries/       # مثلاً GetCatalogItemsQuery.cs + Handler
│   │   ├── DTOs/          # مثلاً CatalogItemRowDto.cs, CatalogItemDetailDto.cs
│   │   ├── Ports/         # مثلاً ICatalogItemRepository.cs
│   │   └── Fakes/         # ★ InMemoryCatalogItemRepository.cs (همراه با Seed Data فارسی برای تست UI در فاز ۴!)
│   ├── Inventory/         # (همین ۵ زیرپوشه: Commands, Queries, DTOs, Ports, Fakes)
│   ├── Commerce/
│   ├── Treasury/
│   └── Accounting/
└── DependencyInjection.cs # دارای متد AddChabokyaarApplication() و AddApplicationInMemoryFakes()
```
> **نکتهٔ کلیدی هماهنگی `IQueryHandler` / `ICommandHandler` با `Chabokyaar.UI`:**
> در حال حاضر `Chabokyaar.UI/Abstractions/Handlers.cs` دو اینترفیس `IQueryHandler<in TQuery, TResult>` و `ICommandHandler<in TCommand, TResult>` را دارد. به محض اضافه شدن `Chabokyaar.Application` به Solution، یا این دو اینترفیس در یک فضای نام قرارداد مشترک قرار می‌گیرند و `Chabokyaar.UI` از آن استفاده می‌کند، و یا یک Adapter جنریک ۲ خطی در DI آن‌ها را به هم پل می‌زند تا هیچ کدی در UI نشکند.

### ج) ساختار درونی `Chabokyaar.UI` (نگاشت ۵ ماژول سایدبار به ۵ هستهٔ Core)
در `Chabokyaar.UI` طبق محدودیت شناختی میلر در `PageRegistry.cs`، **حداکثر ۵ ماژول سایدبار** وجود دارد که صفحات ۵ دامنهٔ Core به شکل زیر در زیرپوشه‌های منظم آن‌ها قرار می‌گیرند:

| کلید ماژول در `Chabokyaar.UI` | عنوان فارسی در سایدبار | نگاشت به دامنه‌های `Core.*` | مسیر ViewModelها و Viewها در `Chabokyaar.UI` | کلاس ثبت ماژول (`IUIModule`) |
|---|---|---|---|---|
| `operations` | عملیات و سفارش‌ها | `Core.Commerce` | `ViewModels/Operations/*` و `Views/Operations/*` | `Modules/Operations/OperationsModule.cs` |
| `resources` | منابع و موجودی | `Core.Catalog` + `Core.Inventory` | `ViewModels/Resources/*` و `Views/Resources/*` | `Modules/Resources/ResourcesModule.cs` |
| `finance` | مالی و تسویه | `Core.Treasury` + `Core.Accounting` | `ViewModels/Finance/*` و `Views/Finance/*` | `Modules/Finance/FinanceModule.cs` |
| `analytics` | پایش و گزارش‌ها | Read-Models ترکیبی همه دامنه‌ها | `ViewModels/Analytics/*` و `Views/Analytics/*` | `Modules/Analytics/AnalyticsModule.cs` |
| `assistant` | دستیار هوشمند | پیشنهادها و اتوماسیون روی دامنه‌ها | `ViewModels/Assistant/*` و `Views/Assistant/*` | `Modules/Assistant/AssistantModule.cs` |

*(علاوه بر این ۵ مورد، دو ماژول پنهان از سایدبار یعنی `hub` برای پیشخوان خانه و `system` برای تنظیمات در `BuiltInModules.cs` وجود دارند).*

### د) ساختار درونی `Chabokyaar.Infrastructure` (فقط در فاز ۵ پس از تایید نهایی UI)
```text
Chabokyaar.Infrastructure/
├── Persistence/
│   ├── Context/           # DbContext یا ConnectionFactory
│   ├── Configurations/    # نگاشت جداول (Entity Configurations) بدون آلوده کردن کلاس‌های Core به Attribute
│   ├── Models/            # (در صورت نیاز) Persistence Models + Mappers به Domain Entities
│   ├── Repositories/      # پیاده‌سازی واقعی ICatalogItemRepository, ITreasuryRepository و غیره
│   └── Migrations/
├── Services/              # چاپگر، خروجی Excel/PDF، بکاپ، تاریخ/ساعت سیستم
└── DependencyInjection.cs # AddChabokyaarInfrastructure() -> جایگزینی Fakes با Repositories واقعی
```
