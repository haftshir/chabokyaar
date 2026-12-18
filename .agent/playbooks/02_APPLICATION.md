# پلی‌بوک مرحلهٔ ۲B: ساخت Application و آداپتورهای InMemory

> **محدودهٔ اعمال:** پروژهٔ `Chabokyaar.Application`
> **دروازه:** پیش از کدنویسی، نسخه و دامنهٔ مصوب `application_workflows.md` و تیک `Application Workflow Approval` در `FEATURES.md` را بررسی کن. اگر قرارداد موردنیاز رفتار مصوب را عوض می‌کند، به Stage 2A برگرد.
> این لایه UseCaseها، DTOها و آداپتورهای حافظه را آماده می‌کند تا پس از تأیید طرح در Stage 3، برنامه در Stage 4 بدون دیتابیس قابل آزمون باشد.

---

## ۱. مطالعهٔ پیش‌نیاز پیش از کدنویسی
1. `.agent/state/CURRENT.md`
2. `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` *(برای رعایت مرز مالکیت دامنه‌ها، هماهنگی از طریق پورت‌ها، ممنوعیت `NoOp` گمراه‌کننده و بررسی تصمیم‌های باز `ADR-01..04`)*
3. `.agent/blueprint/cores/Core.<Domain>.md` *(برای رعایت تصمیم‌های قفل‌شدهٔ هسته و یادداشت‌های مرزی `Cross-Core Touchpoints`)*
4. `.agent/blueprint/features/<active>/domain_rules.md`
5. `.agent/blueprint/features/<active>/views_spec.md` *(برای اینکه مطمئن شوی `DTO`ها، فیلترهای `Query` و فیلدهای `Command` دقیقاً تمام نیازهای صفحهٔ UI را پوشش می‌دهند و کسری قرارداد یا `Contract Gap` پیش نمی‌آید).*
6. `.agent/blueprint/features/<active>/application_workflows.md` *(نسخهٔ مصوب: مبنای رفتار Handlerها و سناریوهای تست).*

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

## ۳. قانون الزامی ساخت `InMemory` Fake برای مرحله ۴ (UI Sandbox)

در پوشهٔ `Chabokyaar.Application/Modules/<Module>/Fakes/` برای هر پورت (`I...Repository`) یک کلاس `InMemory...Repository` بساز که:
1. به صورت **Singleton** در حافظه ثبت شود (با `ConcurrentDictionary` یا `lock` ساده) تا وقتی کاربر در صفحهٔ فرم یک رکورد جدید ثبت می‌کند و به صفحهٔ لیست برمیگردد، رکورد جدید واقعاً در جدول دیده شود!
2. در سازندهٔ خود دارای **۵ تا ۸ رکورد دادهٔ اولیهٔ واقع‌گرایانهٔ فارسی (`SeedData`)** متناسب با کسب‌وکار چابک‌یار باشد تا جداول، کارت‌های KPI و فیلترها از لحظهٔ اول قابل تست بصری باشند.
3. در فایل `Chabokyaar.Application/DependencyInjection.cs` دو متد واضح ارائه بده:
   - `AddChabokyaarApplication()` ← ثبت تمام CommandHandlerها و QueryHandlerها.
   - `AddChabokyaarInMemoryFakes()` ← ثبت آداپتورهای حافظه برای Stage 4؛ جایگزینی با زیرساخت واقعی در Stage 5.

---

## ۴. دروازهٔ خروج از مرحلهٔ ۲B

پیش از تغییر وضعیت `CURRENT.md` به `STAGE 3`:
- [ ] آیا تمام `Commands`, `Queries`, `DTOs`, `Ports` و `Handlers` ساخته شدند؟
- [ ] آیا سناریوهای پذیرش ۲A با تست‌های UseCase پوشش داده شده‌اند؟
- [ ] آیا کلاس `InMemory...Repository` با دیتای نمونهٔ فارسی ساخته و در `AddChabokyaarInMemoryFakes()` ثبت شد؟
- [ ] **اجرای اجباری رادار قراردادها:**
  ```bash
  python .agent/scripts/sync-app-contracts.py
  ```
  *(فایل `.agent/context/application-contracts.md` را چک کن تا مطمئن شوی همهٔ قراردادهای جدید در جدول استخراج شده‌اند).*
- [ ] آیا بیلد و تست‌های واحد `Chabokyaar.Application` با `0 Error, 0 Warning` پاس شدند؟
- [ ] برای هر سناریو، Command/Query، Handler، DTO/Result، پورت، Fake، ثبت DI و تست‌های مرتبط را با مسیر و نام دقیق در `feature_map.md` ثبت کن.
- [ ] ستون Stage 2B را در `FEATURES.md` تکمیل کن، `CURRENT.md` را به `Stage 3 — UI UX Creation` تغییر بده و ۱ خط به `HISTORY.md` اضافه کن.
