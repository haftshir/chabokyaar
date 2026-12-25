# پلی‌بوک مرحله ۳A: ساخت تمیز و اتمیک Application + InMemory + UnitTests (`03A_APPLICATION_BUILD.md`)

> 🛑 **قانون طلایی تفکیک نوبت (Anti-Compression Split Rule):**
> در این نوبت **فقط و فقط** روی `Chabokyaar.Application` و `tests/Chabokyaar.Application.UnitTests` تمرکز کن!
> **در این نوبت مطلقاً هیچ فایل XAML یا ViewModel در `Chabokyaar.UI` نساز!**
> چرا؟ چون ساختن هم‌زمان Application و UI در یک پیام باعث خستگی کانتکست و فشرده‌سازی کدها در خطوط یک‌خطی و غیراتمیک می‌شود. تمام بودجهٔ دقتت را در این نوبت صرف ساختن یک لایهٔ Application استاندارد، خوانا، چندفایله، اتمیک و ۱۰۰٪ تست‌شده کن.

> **پیش‌نیاز ورود:** فایل `.agent/blueprint/features/<feat>/spec.md` وضعیت `APPROVED` داشته باشد و ستون **`★ ۲. Spec Approval`** در `FEATURES.md` تیک `[x]` خورده باشد.

---

## ۱. مطالعهٔ هدفمند پیش از کدنویسی

1. `.agent/blueprint/features/<feat>/spec.md` (مرجع قراردادها، سناریوها و قوانین اتمیک‌بودن).
2. `.agent/blueprint/cores/Core.<Domain>.md` و `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` (`ADR-01..04`).
3. کدهای واقعی موجود در `Core.<Domain>/` و یک نمونهٔ استاندارد موجود در `Chabokyaar.Application/Modules/` (مانند `FinancialOnboardingWorkflows.cs`) تا دقیقاً با سبک تمیز، خوانا و Immutable پروژه هماهنگ بنویسی.

---

## ۲. قوانین غیرقابل‌مذاکرهٔ معماری در `Chabokyaar.Application`

1. **ممنوعیت مطلق فشرده‌سازی و God-Class یک‌خطی (`Zero Code Golfing`):**
   - هرگز ۸ تا Handler را در یک کلاس فشردهٔ یک‌خطی نچپان! کد باید با خطوط و تورفتگی استاندارد C#، متدهای اعتبارسنجی واضح و تفکیک تمیز فایل‌ها در `Chabokyaar.Application/Modules/<Module>/{Commands,Queries,DTOs,Ports,Services,Fakes}` نوشته شود.
   - Handlerها فقط هماهنگ‌کنندهٔ UseCase (`Orchestrator`) هستند: قوانین تجاری و تغییر وضعیت موجودیت‌ها **فقط از طریق متدهای Rich Domain در `Core.<Domain>`** انجام می‌شود؛ فرمول یا قانون دامنه را دستی داخل Handler بازنویسی نکن!
2. **اتمیک‌بودن واقعی و ایمنی Rollback (`ADR-04` — Immutable Snapshot Pattern):**
   - **خطای مرگبار ممنوع:** هرگز دیکشنری‌ها یا لیست‌های زندهٔ `InMemory` State را **قبل** از فراخوانی و موفقیت پورت‌های دیگر (مثل `AccountingPostingPort` یا `InventoryPort`) درجا (`in-place`) تغییر نده!
   - دقیقاً مثل الگوی `FinancialOnboardingWorkflows.cs`:
     1. ابتدا ورودی، طرف‌حساب/پورت‌های خواندنی و موجودیت‌های `Core.*` را اعتبارسنجی و محاسبه کن.
     2. پورت‌های بین‌دامنه‌ای لازم را صدا بزن و از موفقیتشان مطمئن شو.
     3. **فقط در انتهای مسیر موفق**، Snapshot/رکورد جدید را در State حافظه ثبت (`Commit`) کن تا در صورت هرگونه خطا یا Exception در میانهٔ راه، وضعیت قبلی ۱۰۰٪ دست‌نخورده بماند!
   - اگر هم در `Core` منبعی مثل `BankAccount` یا `CashBox` نیاز به زیرحساب معین (`ProvisionTreasurySubAccount`) یا سند افتتاحیه (`OpeningEntry`) دارد، دقیقاً طبق الگوی دامنه رعایت کن و `LedgerAccountId.New()` بی‌معنی نساز.
3. **سازگاری کامل با درز ارتباطی UI (`CQRS Seam`) و رادار قراردادها:**
   - پیاده‌سازی دقیق `ICommandHandler<TCommand, TResult>` و `IQueryHandler<TQuery, TResult>` با پشتیبانی واقعی از `CancellationToken`.
   - تمام Queryهای صفحه‌بندی‌شده یک `PageRequest` از فضای نام `Chabokyaar.Application.Common` می‌گیرند و از `PagedResult<TItem>` یا `PagedResult<TItem, TSummary>` همان لایه استفاده می‌کنند. فیلتر، مرتب‌سازی، شمارش و برش صفحه در Application انجام می‌شود؛ قرارداد موازی نساز. دامنهٔ تجمیع `Summary` را از spec بگیر و مستقل از برش صفحه اعمال کن.
   - نام‌گذاری استاندارد برای تشخیص خودکار توسط `sync-app-contracts.py`:
     - فرمان‌ها با پسوند `Command` (`public sealed record`)
     - کوئری‌ها با پسوند `Query` (`public sealed record`) — همراه با تمام پارامترهای فیلتر لازم برای صفحات مشخص‌شده در `spec.md` (مثلاً فیلتر بر اساس حساب/صندوق/کارتخوان/درگاه، نوع عملیات، بازهٔ تاریخ و `SearchTerm`)
     - خروجی‌ها با پسوند `Dto`, `Result`, `Summary` یا `ReadModel` (`public sealed record`)
4. **صفر محاسبهٔ تجاری در UI و صفر نشت Entity:**
   - هرگز Entityهای `Core.*` را مستقیم در خروجی Handler برنگردان.
   - تمام جمع‌ها، ماندهٔ لحظه‌ای هر حساب/صندوق، مانده پس از هر ردیف کاردکس (`BalanceAfterRials`) و شاخص‌های KPI داشبورد را **همین‌جا در Application** محاسبه و آماده درون `DTO` قرار بده.
   - هزینه، ارزش موجودی، مانده و جمع مقادیر مالی یا انبار باید آماده تحویل باشند؛ محاسبهٔ آن‌ها در XAML، Converter یا ViewModel ممنوع است.
5. **ممنوعیت `NoOp` فریبنده + ساخت `InMemory` غنی:**
   - آداپتور `InMemory...Repository` باید به صورت **Singleton** با قفل ایمن (`lock`) در `AddChabokyaarInMemoryFakes()` ثبت شود و دارای **۵ تا ۸ دادهٔ نمونهٔ فارسی واقع‌گرایانه (`SeedData`)** باشد.
   - تمام Handlerهای جدید در `AddChabokyaarApplication()` ثبت شوند.

---

## ۳. تست‌های اجباری و دروازهٔ خروج به Stage 3B

پیش از پایان این نوبت، تمام موارد زیر را به صورت **ترتیبی (Sequential — هرگز دو دستور `dotnet` را هم‌زمان/موازی اجرا نکن!)** انجام بده:

1. **نوشتن تست‌های واحد واقعی در `tests/Chabokyaar.Application.UnitTests`:**
   - تست مسیر موفق هر Command و Query (شامل فیلتر تفکیکی کاردکس برای هر حساب/صندوق/کارتخوان).
   - تست رد شدن عملیات نامعتبر دامنه (مثلاً پرداخت بیش از موجودی، شماره کارت نامعتبر، افتتاحیهٔ تکراری).
   - **تست اجباری Rollback اتمیک:** شبیه‌سازی شکست پورت همسایه (مثلاً پرتاب خطا در پورت حسابداری) و اثبات اینکه موجودی و لیست گردش خزانه در `InMemory` ذره‌ای تغییر نکرده است!
2. **اجرای تست و بررسی صفر خطا و صفر هشدار:**
   ```bash
   dotnet test tests/Chabokyaar.Application.UnitTests/Chabokyaar.Application.UnitTests.csproj -nologo
   ```
3. **همگام‌سازی اجباری رادار قراردادها:**
   ```bash
   PYTHONIOENCODING=utf-8 python .agent/scripts/sync-app-contracts.py
   ```
   *(چک کن که همهٔ قراردادهای جدید در `.agent/context/application-contracts.md` ثبت شده باشند).*
4. **ثبت وضعیت و پایان تمیز نوبت:**
   - در `.agent/state/FEATURES.md` ستون **`۳A. App + Tests`** را `[x]` کن.
   - وضعیت `.agent/state/CURRENT.md` را به **`Stage 3B — WPF UI Build`** تغییر بده.
   - خلاصهٔ قراردادهای ساخته‌شده و تعداد تست‌های سبز را به کاربر گزارش بده تا بلافاصله در پیام بعدی فرمان اجرای **Stage 3B (`03B_UI_BUILD.md`)** را بدهد.
