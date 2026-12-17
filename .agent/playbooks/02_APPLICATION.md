# پلی‌بوک مرحله ۲: لایهٔ Application و آداپتورهای InMemory (`02_APPLICATION.md`)

> **محدودهٔ اعمال:** پروژهٔ `Chabokyaar.Application`
> **نقش حیاتی این لایه در الگوریتم شما:** این لایه علاوه بر UseCaseها (`Commands` / `Queries`) و `DTO`ها، موظف است **پیاده‌سازی موقت در حافظه (`InMemory...Repository`)** را هم بسازد تا در مرحلهٔ ۳ (UI)، برنامه بدون نیاز به دیتابیس و Infrastructure کاملاً زنده اجرا شود و کاربر بتواند بارها UI و فیلدها را تست و تغییر دهد!

---

## ۱. مطالعهٔ پیش‌نیاز پیش از کدنویسی
1. `.agent/state/CURRENT.md`
2. `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` *(برای رعایت مرز مالکیت دامنه‌ها، هماهنگی از طریق پورت‌ها، ممنوعیت `NoOp` گمراه‌کننده و بررسی تصمیم‌های باز `ADR-01..04`)*
3. `.agent/blueprint/cores/Core.<Domain>.md` *(برای رعایت تصمیم‌های قفل‌شدهٔ هسته و یادداشت‌های مرزی `Cross-Core Touchpoints`)*
4. `.agent/blueprint/features/<active>/domain_rules.md`
5. `.agent/blueprint/features/<active>/views_spec.md` *(برای اینکه مطمئن شوی `DTO`ها، فیلترهای `Query` و فیلدهای `Command` دقیقاً تمام نیازهای صفحهٔ UI را پوشش می‌دهند و کسری قرارداد یا `Contract Gap` پیش نمی‌آید).*

---

## ۲. قوانین معماری در `Chabokyaar.Application`

1. **سازگاری ۱۰۰٪ با درز ارتباطی UI (`CQRS Seam`):**
   - لایهٔ `Chabokyaar.UI` فقط دو اینترفیس زیر را می‌شناسد:
     ```csharp
     Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken = default);
     Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
     ```
   - تمام Handlerها باید دقیقاً با الگوی `ICommandHandler<TCommand, TResult>` و `IQueryHandler<TQuery, TResult>` نوشته شوند و از `CancellationToken` پشتیبانی کنند.
2. **نام‌گذاری استاندارد برای رادار خودکار (`sync-app-contracts.py`):**
   - اسکریپت `.agent/scripts/sync-app-contracts.py` کلاس‌ها و رکوردهای شما را از روی پسوندشان تشخیص می‌دهد و در `.agent/context/application-contracts.md` فهرست می‌کند؛ بنابراین نام‌گذاری زیر **الزامی** است:
     - فرمان‌ها: پسوند `Command` (مثلاً `CreateOrderCommand`, `ArchiveItemCommand`) — ترجیحاً `public sealed record`
     - کوئری‌ها: پسوند `Query` (مثلاً `GetOrdersQuery`, `GetOrderByIdQuery`) — ترجیحاً `public sealed record`
     - خروجی‌ها و مدل‌های نمایش: پسوند `Dto`, `Result`, `Summary` یا `ReadModel` (مثلاً `OrderRowDto`, `TreasurySummaryDto`)
3. **هرگز Entityهای `Core.*` را مستقیم به UI برنگردان:**
   - خروجی تمام Queryها و Commandها باید `DTO`های تخت، سبک و تغییرناپذیر (`sealed record`) باشد.
   - تمام محاسبات تجاری موردنیاز صفحه (مثل جمع کل فاکتور، مالیات، مانده حساب، تعداد اقلام زیر آستانه) باید در Core/Application محاسبه شده و آماده داخل فیلدهای `DTO` قرار بگیرد تا ViewModel مجبور به محاسبهٔ تجاری نشود!
4. **پشتیبانی از جستجو و فیلتر در Queryها:**
   - اگر در `views_spec.md` صفحه دارای `SearchBox` یا چیپ‌های فیلتر است، پارامترهای `string? SearchTerm = null`، فیلتر وضعیت و صفحه‌بندی را از همان ابتدا در `TQuery` قرار بده.

---

## ۳. قانون الزامی ساخت `InMemory` Fake برای مرحله ۳ (UI Sandbox)

در پوشهٔ `Chabokyaar.Application/Modules/<Module>/Fakes/` برای هر پورت (`I...Repository`) یک کلاس `InMemory...Repository` بساز که:
1. به صورت **Singleton** در حافظه ثبت شود (با `ConcurrentDictionary` یا `lock` ساده) تا وقتی کاربر در صفحهٔ فرم یک رکورد جدید ثبت می‌کند و به صفحهٔ لیست برمیگردد، رکورد جدید واقعاً در جدول دیده شود!
2. در سازندهٔ خود دارای **۵ تا ۸ رکورد دادهٔ اولیهٔ واقع‌گرایانهٔ فارسی (`SeedData`)** متناسب با کسب‌وکار چابک‌یار باشد تا جداول، کارت‌های KPI و فیلترها از لحظهٔ اول قابل تست بصری باشند.
3. در فایل `Chabokyaar.Application/DependencyInjection.cs` دو متد واضح ارائه بده:
   - `AddChabokyaarApplication()` ← ثبت تمام CommandHandlerها و QueryHandlerها.
   - `AddChabokyaarInMemoryFakes()` ← ثبت تمام `InMemory...Repository`ها برای فاز ۳ (که در فاز ۴ با یک خط `AddChabokyaarInfrastructure()` جایگزین خواهد شد).

---

## ۴. دروازهٔ خروج از مرحله ۲ (Stage 2 Exit Checklist)

پیش از تغییر وضعیت `CURRENT.md` به `STAGE 3`:
- [ ] آیا تمام `Commands`, `Queries`, `DTOs`, `Ports` و `Handlers` ساخته شدند؟
- [ ] آیا کلاس `InMemory...Repository` با دیتای نمونهٔ فارسی ساخته و در `AddChabokyaarInMemoryFakes()` ثبت شد؟
- [ ] **اجرای اجباری رادار قراردادها:**
  ```bash
  python .agent/scripts/sync-app-contracts.py
  ```
  *(فایل `.agent/context/application-contracts.md` را چک کن تا مطمئن شوی همهٔ قراردادهای جدید در جدول استخراج شده‌اند).*
- [ ] آیا بیلد و تست‌های واحد `Chabokyaar.Application` با `0 Error, 0 Warning` پاس شدند؟
- [ ] `CURRENT.md` را به `STAGE 3: UI_VIEWS` تغییر بده و ۱ خط به `HISTORY.md` اضافه کن.
