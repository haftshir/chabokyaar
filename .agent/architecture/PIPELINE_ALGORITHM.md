# الگوریتم و ماشین وضعیت پیشبرد فیچرها (`PIPELINE_ALGORITHM.md`)

> **فلسفهٔ معماری چابک‌یار:** لایهٔ `UI` و تجربهٔ کاربری ممکن است بارها توسط کاربر بازبینی و تغییر کند و این تغییرات مستقیماً روی فیلدهای `DTO`، `Application` و گاهی قوانین `Core` اثر می‌گذارد. بنابراین ساخت `Infrastructure` (دیتابیس، جدول، Migration) پیش از تثبیت ۱۰۰ درصدی UI اتلاف وقت و عامل بدهی فنی است.

---

## ۱. نمودار ماشین وضعیت ۴ مرحله‌ای (The 4-Stage Pipeline)

هر فیچر (Vertical Slice) الزاماً از چپ به راست حرکت می‌کند و دارای یک **حلقهٔ تکرار چابک** بین مراحل ۱ تا ۳ است:

```text
[STAGE 0: Human Blueprint]
   توضیحات کاربر در:
   .agent/blueprint/features/<feat>/
   ├── domain_rules.md
   └── views_spec.md
          │
          ▼
[STAGE 1: Core.<Domain>] ◄─────────────────────────────┐
   ساخت Entities, ValueObjects, Domain Rules           │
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

### مرحله ۰: دریافت یا تکمیل Blueprint کاربر (`STAGE 0`)
- **ورودی:** صحبت‌ها، یادداشت‌ها یا اسکچ‌های کاربر.
- **وظیفه ایجنت (در نقش تحلیلگر/معمار):** اگر فایل‌های `domain_rules.md` یا `views_spec.md` برای فیچر فعال خالی یا ناقص هستند، حدس نزن! حداکثر ۳ تا ۵ سوال کلیدی و دقیق از کاربر بپرس و پاسخ‌ها را به شکل تمیز و ساختاریافته در آن دو فایل ذخیره کن.
- **شرط عبور:** وجود قوانین روشن دامنه در `domain_rules.md` و مشخص بودن صفحات/عملیات در `views_spec.md`.

### مرحله ۱: هستهٔ دامنه (`STAGE 1: Core.*`)
- **فایل‌های مجاز برای خواندن:** `CURRENT.md` + `01_CORE.md` + `blueprint/features/<feat>/domain_rules.md`. *(خواندن `views_spec.md` و فایل‌های XAML در این مرحله برای صرفه‌جویی در توکن ممنوع است!)*
- **فایل‌های مجاز برای نوشتن:** پروژهٔ `Core.<BoundedContext>` مربوطه و پروژهٔ تست `tests/Core.UnitTests`.
- **شرط عبور (Gate 1):** بیلد با `0 Error, 0 Warning` و پاس شدن ۱۰۰٪ تست‌های واحد قوانین دامنه (Invariants). آپدیت `CURRENT.md` به `STAGE 2`.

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
