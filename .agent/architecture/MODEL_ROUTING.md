# راهنمای انتخاب مدل و پرامپت‌های یک‌خطی در Codex (`MODEL_ROUTING.md`)

با معماری ۴ مرحله‌ای **Turbo Pipeline v2**، تعداد چت‌هایی که باید باز کنی به یک‌سوم کاهش پیدا کرده است.

---

## ۱. بهترین مدل برای هر مرحله در Codex

| مرحله | مدل پیشنهادی اصلی | مدل جایگزین سریع | چرا این مدل؟ |
|---|---|---|---|
| **Stage 0 & Stage 1:** تخلیه افکار و ساخت `Core.*` | **`Claude Opus`** / **`GPT Sol`** | **`Gemini Pro / Carbon`** | استخراج دقیق قوانین مالی/دامنه، تشخیص لبه‌های خطرناک کسب‌وکار و نوشتن Rich Domain Model خالص بدون باگ. |
| **Stage 2:** مشخصات یکپارچهٔ فیچر (`spec.md`: Workflow + UX + Mockup) | **`Claude Opus / Sonnet`** یا **`Gemini`** | **`GPT Sol`** | ترکیب هوشمندی محصولی، انتخاب الگوی درست UX (Modal/Drawer/Workspace) از `UX_DECISION_ENGINE.md` و طراحی موکاپ فارسی تمیز. |
| **Stage 3:** ساخت یکپارچهٔ فیچر (`Application` + `InMemory` + `WPF UI`) | **`Claude Sonnet`** یا **`GPT Terra / Sol`** | **`Fable`** / **`Gemini`** | کدنویسی هم‌زمان C# CQRS و XAML استاندارد RTL با سرعت بالا و رعایت توکن‌های `resources-catalog.md`. |
| **Stage 3 (اصلاحات ریز در حلقهٔ بازبینی UI):** | **`Claude Sonnet`** یا **`GPT Luna`** | **`DeepSeek Flash`** | اعمال سریع تغییرات فیلد، ستون جدول، DTO و استایل در یک نوبت با بیلد تک‌پروژه‌ای. |
| **Stage 4:** لایهٔ `Chabokyaar.Infrastructure` (دیتابیس واقعی) | **`Claude Sonnet`** یا **`GPT Terra`** | **`GPT Sol`** | پیاده‌سازی دقیق EF Core / SQLite / SQL Repositories و تراکنش‌های اتمیک از روی قراردادهای تثبیت‌شده. |

---

## ۲. پرامپت‌های آمادهٔ روزمره (کپی و پیست در Codex)

### الف) شروع یا ادامهٔ خودکار از روی وضعیت فعلی پروژه
> `طبق AGENTS.md فایل .agent/state/CURRENT.md را بخوان و مرحلهٔ فعال را طبق پلی‌بوک خودش پیش ببر.`

### ب) شروع یک فیچر جدید در Stage 2 (طراحی یکجای Workflow + UX + موکاپ)
> `می‌خواهیم فیچر [کد و نام فیچر، مثلاً COM-01 مدیریت طرف‌حساب‌ها] را شروع کنیم. طبق AGENTS.md و پلی‌بوک 02_FEATURE_SPEC.md و UX_DECISION_ENGINE.md، قوانین Core مربوطه و کدهای فعلی Solution را بررسی کن و سند یکپارچهٔ .agent/blueprint/features/[feat]/spec.md را همراه با بهترین الگوی UX، قراردادهای Application و موکاپ بصری آماده کن و اگر تصمیم تجاری بازی هست (حداکثر ۳ سوال) بپرس.`

### ج) فرمان ساخت یکپارچه پس از دیدن طرح Stage 2 (تأیید + ساخت کامل App و UI در یک حرکت!)
> `طرح spec.md تأیید است. تیک Spec Approval را در FEATURES.md بزن، وارد Stage 3 شو و طبق 03_UNIFIED_BUILD.md هر دو بخش Chabokyaar.Application (+ InMemory و تست‌ها) و Chabokyaar.UI را یکپارچه و کامل بساز و بیلد تمیز تحویل بده.`

### د) درخواست تغییر هنگام تست برنامهٔ زنده در Stage 3 (بدون قفل و برگشت!)
> `برنامه را اجرا کردم؛ در این فیچر این اصلاحات را می‌خواهم: [...]. طبق قوانین آزادی عمل Stage 3 در 03_UNIFIED_BUILD.md، هم Application/DTO/InMemory و هم UI/XAML را یکجا اصلاح کن، رادار قراردادها را همگام کن و بیلد تمیز تحویل بده.`

### هـ) تخلیه افکار جدید در هر لحظه (Stage 0)
> `طبق 00_THOUGHT_INTAKE.md در حالت [«فقط ثبت کن» / «ثبت کن و ازم بپرس»] این نکات را در .agent/blueprint/cores/Core.[Domain].md ثبت کن: [...]`
