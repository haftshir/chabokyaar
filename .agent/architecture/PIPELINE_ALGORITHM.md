# الگوریتم و ماشین وضعیت پیشبرد فیچرها (`PIPELINE_ALGORITHM.md`)

> **فلسفهٔ معماری چابک‌یار:** لایهٔ `UI` و تجربهٔ کاربری ممکن است بارها توسط کاربر بازبینی و تغییر کند و این تغییرات مستقیماً روی فیلدهای `DTO`، `Application` و گاهی قوانین `Core` اثر می‌گذارد. بنابراین ساخت `Infrastructure` (دیتابیس، جدول، Migration) پیش از تثبیت ۱۰۰ درصدی UI اتلاف وقت و عامل بدهی فنی است.
> **راهبرد دو موجی (رجوع به `.agent/blueprint/SYSTEM_DOMAINS_MAP.md`):** در **موج اول (Walking Skeletons)**، برش پایه و مستقل هر دامنه از مراحل ۰ تا ۳ عبور می‌کند تا کل اسکلت سیستم در UI دیده شود (بدون ساخت `NoOp` گمراه‌کننده برای دامنه‌های همسایه). در **موج دوم (Deep Vertical Slices)**، زنجیره‌های یکپارچگی بین‌دامنه‌ای در `Chabokyaar.Application` تکمیل می‌شوند و تنها پس از `UI Sign-Off` هر فیچر وارد مرحلهٔ ۴ (`Infrastructure`) می‌شویم.

---

## ۱. نمودار ماشین وضعیت ۴ مرحله‌ای (The 4-Stage Pipeline)

هر فیچر (Vertical Slice) الزاماً از چپ به راست حرکت می‌کند و دارای یک **حلقهٔ تکرار چابک** بین مراحل ۱ تا ۳ است:

```text
[STAGE 0-A: Core Thought Intake & Decision Ledger]  (هر زمان که ایده/دغدغه جدیدی به ذهن کاربر برسد)
   پلی‌بوک: .agent/playbooks/00_THOUGHT_INTAKE.md
   ├── حالت ۱ («فقط ثبت کن») ───────> پردازش و ذخیره در .agent/blueprint/cores/Core.<Domain>.md
   └── حالت ۲ («ثبت کن و ازم بپرس») ─> ذخیره در Core.<Domain>.md + پرسش فوری تصمیم‌های باز در چت
          │
          ▼
   🛑 [PRE-CODING CORE RECONCILIATION & Q&A GATE] 🛑
   خواندن تمام موارد Core.<Domain>.md + تحلیل اثر بر مدل دامنه + پرسش تمام موارد [OPEN] از کاربر
   (توقف کدنویسی تا تایید نهایی کاربر و قفل شدن تصمیم‌ها به وضعیت [DECIDED])
          │
          ▼
[STAGE 0-B: Feature Blueprint]  (پس از تثبیت پایهٔ Core یا هنگام افزودن فیچرهای جدید روی آن Core)
   .agent/blueprint/features/<feat>/ (domain_rules.md + views_spec.md)
          │
          ▼
[STAGE 1: Core.<Domain>] ◄─────────────────────────────┐
   ساخت/توسعه Entities, ValueObjects, Domain Rules      │
   بر اساس Core.<Domain>.md + domain_rules.md           │
   + Unit Tests (بدون هیچ پکیج خارجی)                  │
          │                                            │
          ▼                                            │ (در صورت نیاز به تغییر منطق/فیلد
[STAGE 2: Chabokyaar.Application] ◄────────────────────┤  پس از تست بصری UI توسط کاربر)
   ساخت Commands, Queries, DTOs, Ports                 │
   + ★ InMemoryFakeRepository (با دیتای واقعی فارسی)   │
   + اجرای اسکریپت sync-app-contracts.py               │
          │                                            │
          ▼                                            │
[STAGE 3: Chabokyaar.UI (Connected to InMemory)] ──────┘
   ساخت ViewModels, Views (.xaml), DesignData, IUIModule
   اجرای واقعی برنامه و تعامل زنده کاربر با فرم‌ها و جداول!
          │
          ▼
   🛑 [HUMAN UI SIGN-OFF GATE] 🛑
   آیا کاربر صراحتاً اعلام کرد: «این فیچر نهایی و تایید است»؟
     ├── خیر ──> برگشت به Stage 3 (یا 2 یا 1) و اعمال اصلاحات فوری بدون دردسر دیتابیس
     └── بله ──> ثبت `[x]` در ستون UI Sign-Off فایل FEATURES.md
                    │
                    ▼
[STAGE 4: Chabokyaar.Infrastructure]
   پیاده‌سازی واقعی Repositoryها، جداول دیتابیس، کوئری‌های بهینه و تست یکپارچگی
   (جایگزینی یک‌خطی InMemory با Infrastructure در DI بدون تغییر حتی ۱ خط در UI یا Core!)
```

---

## ۲. قوانین اجرایی هر مرحله و شرایط عبور از دروازه (Exit Gates)

### مرحله ۰: تخلیه افکار هسته‌ها (`STAGE 0-A`) و بلوپرینت فیچرها (`STAGE 0-B`)
1. **سطح کلان هسته (`STAGE 0-A` — فایل‌های مجزای `.agent/blueprint/cores/Core.<Domain>.md`):**
   - طبق پلی‌بوک `.agent/playbooks/00_THOUGHT_INTAKE.md`، کاربر می‌تواند در هر چت آزادانه ملاحظات و خواسته‌هایش دربارهٔ یک هسته (مثلاً ۱۵ نکته دربارهٔ `Core.Inventory` یا `Core.Catalog`) را بیان کند.
   - ایجنت بر اساس انتخاب کاربر در یکی از دو حالت عمل می‌کند: **حالت ۱ («فقط ثبت کن»)** که بدون قطع رشتهٔ افکار کاربر، نکات را به قوانین قطعی (`R##`)، تصمیم‌های باز (`D##` با وضعیت `[OPEN]`) و فیچرهای آینده (`F##`) تبدیل و در فایل همان Core ذخیره می‌کند؛ یا **حالت ۲ («ثبت کن و ازم بپرس»)** که ابتدا ثبت می‌کند و همان لحظه سوالات تصمیم‌گیری را در چت می‌پرسد.
2. **سطح برش فیچر (`STAGE 0-B` — پوشهٔ `.agent/blueprint/features/<feat>/`):**
   - برای هر فیچر/صفحهٔ مشخص که قرار است ساخته شود، قوانین خاص آن برش در `domain_rules.md` و مشخصات صفحه و عملیات در `views_spec.md` (با حداکثر ۳ تا ۵ سوال دقیق در صورت ابهام) تنظیم می‌شود.

### مرحله ۱: هستهٔ دامنه (`STAGE 1: Core.*`)
- **فایل‌های مجاز برای خواندن:** `CURRENT.md` + `01_CORE.md` + `SYSTEM_DOMAINS_MAP.md` + **`blueprint/cores/Core.<Domain>.md`** (+ `Core.SharedKernel.md` در صورت نیاز) + `blueprint/features/<feat>/domain_rules.md`. *(خواندن `views_spec.md` و فایل‌های XAML در این مرحله برای صرفه‌جویی در توکن ممنوع است!)*
- **🛑 دروازهٔ اجباری پیش از کدنویسی:** پیش از نوشتن کد، ایجنت **موظف** است تمام موارد داخل `cores/Core.<Domain>.md` را بخواند، تأثیرشان را تطبیق دهد، دربارهٔ تمام تصمیم‌های `[OPEN]` از کاربر سوال بپرسد و پس از تایید نهایی کاربر و تبدیل آن‌ها به `[DECIDED]`، کدنویسی `Core` را انجام دهد. *(اگر در آینده افکار جدیدی به `Core.<Domain>.md` اضافه شود، در نوبت بعدی Stage 1 ایجنت فقط تفاضل تغییرات جدید را با کد موجود تطبیق داده و با تایید کاربر هسته را ارتقا می‌دهد).*
- **فایل‌های مجاز برای نوشتن:** فایل تصمیم‌نامهٔ `cores/Core.<Domain>.md` (برای قفل کردن تصمیمات و تیک زدن قوانین پیاده‌سازی‌شده)، پروژهٔ `Core.<BoundedContext>` مربوطه و پروژهٔ تست `tests/Core.UnitTests`.
- **شرط عبور (Gate 1):** صفر بودن تصمیم باز مسدودکننده در `Core.<Domain>.md` + بیلد با `0 Error, 0 Warning` و پاس شدن ۱۰۰٪ تست‌های واحد قوانین دامنه (Invariants). آپدیت `CURRENT.md` به `STAGE 2` (یا آمادگی برای تعریف فیچر روی این Core).

### مرحله ۲: کاربرد، قراردادها و حافظهٔ موقت (`STAGE 2: Chabokyaar.Application`)
- **فایل‌های مجاز برای خواندن:** `CURRENT.md` + `02_APPLICATION.md` + `domain_rules.md` + `views_spec.md` (فقط برای اطمینان از اینکه DTOها تمام فیلدهای موردنیاز نمایش صفحه را پوشش می‌دهند).
- **خروجی الزامی:**
  1. اینترفیس پورت‌ها (`I...Repository`).
  2. قراردادهای `Command`، `Query`، `DTO` و `Handler`های مربوطه.
  3. **کلاس `InMemory...Repository` در پوشهٔ `Fakes/`** با ۵ تا ۱۰ رکورد دادهٔ اولیهٔ واقع‌گرایانهٔ فارسی (Seed Data) تا وقتی مرحله ۳ اجرا شد، کاربر واقعاً بتواند آیتم جدید ثبت کند، ویرایش کند، حذف کند، جستجو کند و نتیجه را زنده در برنامه ببیند!
  4. اجرای دستور `python .agent/scripts/sync-app-contracts.py` برای به‌روزرسانی رادار قراردادها.
- **شرط عبور (Gate 2):** بیلد تمیز `Chabokyaar.Application` + پاس شدن تست‌های UseCase + به‌روز شدن `.agent/context/application-contracts.md`. آپدیت `CURRENT.md` به `STAGE 3`.

### مرحله ۳: رابط کاربری و چرخهٔ تکرار با کاربر (`STAGE 3: Chabokyaar.UI`)
- **فایل‌های مجاز برای خواندن:** `CURRENT.md` + `03_UI_VIEWS.md` + `.agent/profile/resources-catalog.md` + `.agent/context/application-contracts.md` + `views_spec.md`. *(خواندن کدهای درونی `Core.*` یا `Resources/*.xaml` ممنوع است!)*
- **خروجی الزامی:**
  1. ساخت `ViewModel` (ارث‌بری از `PageViewModelBase`) + فایل `*.DesignData.cs`.
  2. ساخت `View` (`.xaml`) با رعایت کامل بلوپرینت نوروساینس، تایپوگرافی `14px`، اعداد فارسی `Text.TabularNumber` و ۴ وضعیت نما (`Loading, Empty, Error, Loaded`).
  3. ثبت صفحه در `IUIModule` مربوطه (و جایگزینی `Placeholder` متناظر در `BuiltInModules.cs`) + اتصال Handlerها به نسخهٔ `InMemory` لایهٔ Application.
- **پروتکل تغییر در حلقهٔ بازخورد (Iteration Protocol):**
  - وقتی کاربر پس از دیدن UI تغییر خواست:
    1. ابتدا خواستهٔ جدید کاربر را در `views_spec.md` (و اگر منطقی بود در `domain_rules.md`) ثبت/اصلاح کن تا مستندات همیشه به‌روز بماند.
    2. اگر تغییر فقط ظاهری/چیدمانی است ➔ فقط در `Chabokyaar.UI` اعمال کن.
    3. اگر تغییر نیاز به فیلد جدید در جدول/فرم یا محاسبهٔ جدید دارد ➔ **هرگز فرمول تجاری در ViewModel ننویس!** به عقب برگرد (`Core` -> `Application DTO & InMemory` -> `sync-app-contracts.py` -> `UI`) و همه را تمیز اصلاح کن.
- **شرط عبور (Gate 3 — قفل انسانی):** کاربر باید برنامه را ببیند و صراحتاً بگوید تایید است (`Sign-Off`).

### مرحله ۴: زیرساخت نهایی (`STAGE 4: Chabokyaar.Infrastructure`)
- **پیش‌نیاز مطلق:** تیک خوردن `[x]` در ستون `UI Sign-Off` جدول `.agent/state/FEATURES.md`.
- **فایل‌های مجاز برای خواندن:** `CURRENT.md` + `04_INFRASTRUCTURE.md` + اینترفیس‌های پوشهٔ `Ports/` در `Chabokyaar.Application` و موجودیت‌های `Core.*`.
- **خروجی الزامی:** ساخت جداول/مدل‌های دیتابیس، پیاده‌سازی Repositoryهای واقعی، نوشتن Integration Test و جایگزین کردن ثبت DI از `InMemory` به `Infrastructure`.

---

## ۳. قانون طلایی مدیریت توکن بین مراحل (Session Hygiene)

در پایان هر مرحله (پس از آپدیت `CURRENT.md` و اضافه کردن ۱ خط به `HISTORY.md`):
- به کاربر پیشنهاد بده در Codex یک **سشن جدید (New Chat / `/clear`)** باز کند و فقط بنویسد:
  > `ادامه بده طبق CURRENT.md` (یا `Continue from CURRENT.md`)
- به این ترتیب ۳۰,۰۰۰ توکن مکالمهٔ مرحلهٔ قبل دور ریخته می‌شود و مدل جدید در کمتر از ۵۰۰ توکن مرحلهٔ بعدی را با تمرکز ۱۰۰٪ آغاز می‌کند!
