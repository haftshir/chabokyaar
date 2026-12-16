# قوانین معماری تمیز و مرز لایه‌ها (`clean-architecture.md`)

> **دامنهٔ اعتبار:** این سند بخشی از موتور عمومی (`.agent/engine/`) است و در تمام پروژه‌های ماژولار دسکتاپ/سازمانی اعمال می‌شود. هیچ ایجنتی مجاز به نقض مرزهای تعریف‌شده در این سند نیست.

---

## ۱. جهت وابستگی‌ها (Dependency Rule)

جهت وابستگی همیشه به سمت داخل (هستهٔ کسب‌وکار) است:

```text
[Domain]  <──  [Application (CQRS Use-Cases & DTOs)]  <──  [UI (Presentation Shell & Modules)]
                       ▲
                       └──  [Infrastructure (Persistence, API, PocketBase, IO)]
```

### خطوط قرمز مطلق برای لایهٔ `UI`
1. **صفر وابستگی به `Infrastructure`:** پروژهٔ `UI` هرگز نباید به پروژه‌های زیرساختی (`*.Infrastructure`, `*.Persistence`) یا پکیج‌های دیتابیس/شبکه (`EntityFrameworkCore`, `Dapper`, `PocketBase`, `Npgsql`, `HttpClient` خام برای API تجاری) ارجاع دهد.
2. **صفر منطق تجاری (Zero Business Logic) در `ViewModel` و `Code-Behind`:**
   - محاسبهٔ مالیات، تخفیف، مانده‌حساب، قوانین اعتبارسنجی چندفیلدی دامنه، یا تولید کد رهگیری تجاری در `ViewModel` ممنوع است.
   - مسئولیت `ViewModel` صرفاً **ارکستراسیون وضعیت نمایش** (`IsBusy`, `IsEmpty`, `ErrorState`, `DirtyState`)، تبدیل ورودی کاربر به `Command`/`Query` و نمایش `DTO` خروجی است.
   - فایل‌های `.xaml.cs` (Code-Behind) فقط مجاز به مدیریت رویدادهای خالص View (مثل فوکوس کیبورد، میان‌برهای پنجره یا انیمیشن محلی کنترل) هستند.

---

## ۲. درز ارتباطی CQRS (`CQRS Seam`)

ارتباط `UI` با لایهٔ `Application` **منحصراً** از طریق دو قرارداد سبک انجام می‌شود:

- `IQueryHandler<TQuery, TResult>` — برای خواندن داده (بدون تغییر وضعیت سیستم؛ Idempotent).
- `ICommandHandler<TCommand, TResult>` — برای تغییر وضعیت سیستم (ثبت، ویرایش، حذف، تغییر مرحله).

### قوانین استفاده از Handlerها در UI
1. **تزریق صریح در سازندهٔ ViewModel:** به جای تزریق سرویس‌های بزرگ (Fat Services با ۲۰ متد)، فقط Handlerهای موردنیاز همان صفحه را در سازندهٔ ViewModel تزریق کن (حداکثر ۴ تا ۵ وابستگی در هر ViewModel؛ اگر بیشتر شد، صفحه بیش از یک مسئولیت گرفته و باید شکسته شود).
2. **پشتیبانی از `CancellationToken`:** تمام فراخوانی‌های `HandleAsync` باید `CancellationToken` دریافت کنند تا هنگام خروج کاربر از صفحه (`Dispose` شدن ViewModel) یا تایپ مجدد در جستجو (`Debouncer`)، درخواست قبلی فوراً لغو شود.
3. **استقلال اسکلت اولیه (Standalone Buildability):** زمانی که پروژهٔ `Application` هنوز به Solution متصل نشده یا یک فیچر بک‌اند هنوز پیاده‌سازی نشده است، لایهٔ `UI` باید با قراردادهای `Abstractions` و دادهٔ نمونهٔ زمان طراحی (`*.DesignData.cs` / Stub Handler) با **۰ خطا** بیلد و اجرا شود.

---

## ۳. مالکیت پوشه‌ها در توسعهٔ موازی ایجنت‌ها (Multi-Agent Ownership)

برای جلوگیری از تداخل (Merge Conflict) و خرابی ناخواسته هنگام کار هم‌زمان چند ایجنت (مثلاً ایجنت بک‌اند و ایجنت UI):

| مسیر پوشه | سطح دسترسی ایجنتِ UI | قانون عملیاتی |
|---|---|---|
| `Chabokyaar.UI/` | **Read / Write** | مالک اصلی؛ موظف به رعایت `resources-catalog.md` و `wpf-shell-guide.md` |
| `Chabokyaar.Application/` | **Read-Only (فقط خواندنی)** | خواندن قراردادها از طریق `.agent/context/application-contracts.md`؛ تغییر کد این پوشه بدون دستور صریح کاربر ممنوع است |
| `Chabokyaar.Domain/` | **No Direct Coupling** | ترجیحاً از `DTO`های لایهٔ Application استفاده شود؛ مدل‌های غنی Domain مستقیماً به XAML بایند نشوند |
| `Chabokyaar.Infrastructure/` | **Forbidden (ممنوع)** | ایجنتِ UI حتی نباید به کلاس‌های درونی این لایه وابسته شود |

### پروتکل برخورد با کسری قرارداد (`Contract Gap Protocol`)
اگر هنگام ساخت یک صفحه متوجه شدی فیلدی، فیلتر جستجویی یا Commandای در `Application` وجود ندارد:
1. **تخلف نکن:** نه منطق محاسبه را در ViewModel بنویس و نه سرخود لایهٔ Application را تغییر بده.
2. **UI را متوقف نکن:** مدل نمایشی صفحه را تکمیل کن و مقدار پیش‌فرض/نمونه را در فایل `*.DesignData.cs` قرار بده تا صفحه کاملاً قابل رندر و تست باشد.
3. **گزارش ساختاریافته بده:** در خروجی خود بخش `Contract Gap` را مطابق قالب `.agent/profile/application-bridge.md` بنویس تا تسک دقیق برای ایجنت Application ثبت شود.

---

## ۴. ماژولاریته و اصل باز-بسته (Open/Closed Shell)

پوستهٔ مرکزی (`MainWindow`, `MainViewModel`, `App.xaml`) باید نسبت به افزودن ماژول‌های جدید **بسته برای ویرایش و باز برای توسعه** باشد:
- هر ماژول دامنه (مانند انبار، خزانه‌داری، فروش، مشتریان) در زیرپوشهٔ مستقل خودش (`ViewModels/<Module>/`, `Views/<Module>/`) تعریف می‌شود.
- ثبت صفحات، آیکون سایدبار، آیتم‌های `Ctrl+K` و نگاشت View↔ViewModel از طریق پیاده‌سازی یک کلاس `IUIModule` و ثبت در `IPageRegistry` انجام می‌شود — بدون نیاز به افزودن متدهای هاردکد (`NavigateToXyz`) در `MainViewModel`.
- ارتباط بین دو ماژول مستقل هرگز با ارجاع مستقیم یک ViewModel به ViewModel دیگر انجام نمی‌شود؛ فقط از طریق ناوبری کلیدمحور (`INavigationService`) یا پیام‌های تایپ‌شده در `IModuleEventBus` (با لغو اشتراک خودکار `IDisposable`).
