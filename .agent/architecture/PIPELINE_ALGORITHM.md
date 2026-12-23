# الگوریتم پایپلاین ۴ مرحله‌ای توربو (`PIPELINE_ALGORITHM.md`)

> **فلسفهٔ معماری Turbo v2 چابک‌یار:**
> ۱. **تلفیق طراحی (Workflow + UX):** کاربر نباید جداگانه به منطق خشک بک‌اند و جداگانه به فرم UI فکر کند؛ هر دو یک تجربهٔ واحدند و در **یک سند سبک (`spec.md`) با یک تأیید واحد** بسته می‌شوند.
> ۲. **تلفیق ساخت (Application + InMemory + UI):** قفل کردن لایهٔ `Application` هنگام ساخت و تست `UI` عامل اتلاف وقت و دور ریختن امکانات است. در Stage 3 هر دو لایه یکپارچه ساخته و در حلقهٔ بازخورد کاربر بدون بروکراسی با هم اصلاح می‌شوند.
> ۳. **تأخیر هوشمندانهٔ دیتابیس (`Infrastructure Last`):** تا وقتی UI و قراردادها با دادهٔ `InMemory` به تأیید نهایی (`UI Sign-Off`) نرسیده‌اند، ساخت جدول و Migration دیتابیس ممنوع است.

---

## ۱. ماشین وضعیت ۴ مرحله‌ای و ۳ دروازهٔ تصمیم (`State Machine`)

```text
[STAGE 0: Thought Intake] (اختیاری — هر زمان ایده یا دغدغهٔ دامنه داری)
   پلی‌بوک: 00_THOUGHT_INTAKE.md ➔ ثبت در .agent/blueprint/cores/Core.<Domain>.md
          │
          ▼
[STAGE 1: Domain & Core]
   پلی‌بوک: 01_CORE.md
   ★ دروازهٔ ۱ (Core Decisions): بستن تصمیم‌های [OPEN] مرتبط با فیچر در Core.<Domain>.md
   خروجی: ساخت یا تکمیل فقط کلاس‌های لازم در Core.<Domain> + پاس شدن Core.UnitTests
          │
          ▼
[STAGE 2: Unified Feature Spec (Workflow + Contracts + Proactive UX + Mockup)]
   پلی‌بوک: 02_FEATURE_SPEC.md + UX_DECISION_ENGINE.md
   خروجی: یک فایل یکپارچه .agent/blueprint/features/<feat>/spec.md (بدون کدنویسی محصول)
   ★ دروازهٔ ۲ (Single Spec Approval): یک تأیید صریح کاربر برای کل سناریو، قرارداد و طرح UI
          │
          ▼
[STAGE 3: Unified Feature Build (Application + InMemory + WPF UI)]  ◄───┐ (حلقهٔ اصلاح سریع
   پلی‌بوک: 03_UNIFIED_BUILD.md                                         │  هم‌زمان App + UI
   خروجی: Commands/Queries/DTOs/Handlers + InMemory Fakes +             │  بدون برگشت به Stage 2!)
          Application.UnitTests + WPF Views/ViewModels + ثبت ماژول      │
          │                                                             │
          ├── بازبینی اجرای زندهٔ Desktop توسط کاربر با دادهٔ InMemory ──┘
          ▼
   ★ دروازهٔ ۳ (UI Sign-Off): تأیید رضایت کاربر از نسخهٔ اجرایی در FEATURES.md
          │
          ▼
[STAGE 4: Real Infrastructure] (فقط پس از UI Sign-Off و به درخواست کاربر)
   پلی‌بوک: 04_INFRASTRUCTURE.md
   خروجی: Persistence واقعی در Chabokyaar.Infrastructure + تست یکپارچگی (بدون تغییر Core و UI)
```

---

## ۲. جدول مرز اختیارات ایجنت در حلقهٔ ساخت و بازخورد (Stage 3 Autonomy Matrix)

وقتی در **Stage 3** مشغول ساخت فیچر هستی یا کاربر برنامه را دیده و اصلاحیه می‌خواهد:

| نوع نیاز یا تغییر کشف‌شده در Stage 3 | اقدام مجاز ایجنت (بدون قفل شدن!) | آیا نیاز به توقف و اخذ تأیید مجدد مرحلهٔ قبل دارد؟ |
|---|---|---|
| **اصلاح بصری، چیدمان، تبدیل فرم به Modal/Drawer، بهبود UX، اعتبارسنجی ورودی، صفحه‌کلید و فوکوس** | اجرای مستقیم در `Chabokyaar.UI` + ثبت خلاصهٔ یک‌خطی در انتهای `spec.md` | **خیر** — مستقیم بساز و بیلد کن. |
| **کمبود فیلد در `DTO`، نیاز به فیلتر/مرتب‌سازی جدید در `Query`، نیاز به یک `Command`/پورت کمکی یا اصلاح `InMemory` Seed** | اجرای مستقیم و هم‌زمان در `Chabokyaar.Application` + اجرای `sync-app-contracts.py` + اتصال به `Chabokyaar.UI` | **خیر** — هیچ `Contract Gap` مسدودکننده‌ای نداریم؛ خودت هر دو لایه را اصلاح کن! |
| **اضافه کردن متد کمکی یا پراپرتی ساده به `Core.*` که هیچ قانون مصوب کسب‌وکار را نقض نمی‌کند** | افزودن متد با تست واحد در `Core.*` و ادامهٔ ساخت در Stage 3 | **خیر** — مشروط به عدم تغییر قوانین `[DECIDED]`. |
| **تغییر قانون بنیادی کسب‌وکار (`Core Invariant`)، تغییر فرمول مالی مصوب، یا شکستن مرز مالکیت بین دو دامنه (`SYSTEM_DOMAINS_MAP.md`)** | توقف تغییر آن قانون خاص، توضیح کوتاه پیامد در چت (حداکثر ۲ گزینه) و گرفتن تأیید کاربر، سپس آپدیت `Core.<Domain>.md` و ادامه | **بله** — قوانین دامنه و مالی بدون اجازهٔ معمار انسانی عوض نمی‌شوند. |

---

## ۳. قوانین سرعت، بیلد هدفمند و اجرای موازی (`Velocity & Parallelism Rules`)

1. **ممنوعیت بیلدهای تکراری بی‌مورد:**
   - هرگز بعد از ویرایش هر تک‌فایل `dotnet build` کل Solution را نزن!
   - همهٔ فایل‌های مرتبط یک گام را یکجا ویرایش کن، سپس:
     - در تغییرات Core: فقط `dotnet test tests/Core.UnitTests/Core.UnitTests.csproj`
     - در تغییرات Application: فقط `dotnet test tests/Chabokyaar.Application.UnitTests/Chabokyaar.Application.UnitTests.csproj`
     - در تغییرات UI: فقط `dotnet build Chabokyaar.UI/Chabokyaar.UI.csproj -nologo`
   - فقط در **نقطهٔ تجمیع پایانی نوبت** (قبل از تحویل به کاربر)، از پاس شدن تست‌های مرتبط و بیلد تمیز (`0 Error, 0 Warning`) مطمئن شو.
2. **اجرای موازی در چت‌های جداگانه (`Parallel Workstreams`):**
   - کاربر می‌تواند هم‌زمان دو فیچر از **دو دامنهٔ مستقل** (مثلاً `TRS-01` در خزانه و `COM-01` در مشتریان) را در دو نشست پیش ببرد، به شرط آنکه:
     - فایل‌های مشترک (`DependencyInjection.cs`, `BuiltInModules.cs`, `CURRENT.md`, `FEATURES.md`) را در لحظهٔ ادغام با دقت بخواند و تغییرات نشست دیگر را بازنویسی (Overwrite) نکند (`Non-Destructive Edit`).
3. **حذف کامل بوروکراسی اسناد چندگانه:**
   - در سیستم جدید فقط **۲ سطح سند طراحی** داریم:
     1. تصمیم‌نامهٔ هر هسته: `.agent/blueprint/cores/Core.<Domain>.md` (دائمی برای کل عمر دامنه)
     2. شناسنامهٔ یکپارچهٔ هر فیچر: `.agent/blueprint/features/<feat>/spec.md` (سبک، یکپارچه، شامل Workflow + قرارداد + طرح UX و تصمیم‌ها)
   - ساخت فایل‌های قدیمی `application_workflows.md`، `ui_ux_design.md`، `ui_delivery.md`، `domain_rules.md`، `views_spec.md` و `feature_map.md` **منسوخ و ممنوع** است.
