# ماتریس وضعیت ماژول‌ها و فیچرها (`FEATURES.md`)

> **راهنمای نمادها:** `[ ]` شروع نشده | `[~]` در حال توسعه / بازبینی | `[x]` تکمیل و تست‌شده | `🔒` قفل تا تایید مرحلهٔ قبل
> **تأییدهای مستقل:** ۲B به `Application Workflow Approval`، ورود به ۴ به `UI UX Design Approval` و ورود به ۵ به `UI Sign-Off` همان فیچر و محدوده وابسته است. تأیید برنامهٔ اجرای ۴ و برنامه و تحویل ۵ در سند همان مرحله ثبت می‌شود. «پیش از تعریف ۲A» تأییدِ فرایند محسوب نمی‌شود؛ هر ورود بعدی به ۲B نیازمند تأیید ۲A است.

## ۱. وضعیت پروژه‌های Solution چابک‌یار

| نام پروژه (`.csproj`) | لایه معماری | نقش و محدوده دامنه | ارتباط با بخش سایدبار `Chabokyaar.UI` | وضعیت پروژه |
|---|---|---|---|---|
| `Chabokyaar.UI` | Presentation (WPF .NET 9) | پوستهٔ دسکتاپ، صفحات MVVM، سیستم طراحی فارسی | کل پوسته (`operations`, `resources`, `finance`, `analytics`, `assistant`) | `[x]` اسکلت آماده |
| `Core.SharedKernel` | Domain Base (Core) | کلاس‌های پایهٔ `Entity<TId>`, `AggregateRoot<TId>`, `IDomainEvent`, `DomainException` | مشترک بین ۵ هستهٔ `Core.*` | `[x]` اسکلت آماده |
| `Core.Platform` | Domain (Core) | پروفایل کسب‌وکار، مدیر، احراز هویت با PIN و وضعیت راه‌اندازی | راه‌اندازی و ورود | `[x]` Stage 1 پیاده و تست شد |
| `Core.AiFragrance` | Domain (Core) | دامنهٔ جدید هوشمندی عطر؛ جزئیات پس از Thought Intake تعیین می‌شود | در انتظار تعریف | `[~]` Thought Intake در حال انجام |
| `Core.Catalog` | Domain (Core) | پروفایل عطر، اقلام و دسته‌ها، واحدها، قیمت جایگزینی، کد/بارکد و فرمول ترکیب | `resources/catalog` | `[x]` Stage 1 پیاده و تست شد |
| `Core.Inventory` | Domain (Core) | انبارها، مانده، حرکات، انبارگردانی و بهای موزون | `resources/inventory-overview`, `resources/thresholds` | `[x]` محدودهٔ Stage 1 پیاده و تست شد |
| `Core.Commerce` | Domain (Core) | مشتریان/مخاطبان، سفارش‌های فروش و خرید، فاکتور، تخفیف و اقلام سفارش | `operations/orders`, `operations/customers` | `[x]` اسکلت آماده |
| `Core.Treasury` | Domain (Core) | خزانه، صندوق و حساب‌های بانکی، دریافت و پرداخت، چک‌ها، تعهدات و سررسیدها | `finance/treasury-overview`, `finance/commitments` | `[x]` اسکلت آماده |
| `Core.Accounting` | Domain (Core) | کدینگ حسابداری، اسناد روزنامه (دوطرفه تراز)، دفاتر کل/معین/تفصیلی و دوره مالی | `finance/journals`, `analytics/reports` | `[x]` اسکلت آماده |
| `Chabokyaar.Application` | Application (CQRS) | UseCaseها (`Commands`/`Queries`)، `DTO`ها، پورت‌ها (`IRepository`) و آداپتورهای `InMemory` | پل ارتباطی تمام ماژول‌ها با UI | `[x]` Application فیچر Platform پیش از تعریف ۲A/۲B تکمیل شد |
| `Chabokyaar.Infrastructure` | Infrastructure | پیاده‌سازی واقعی دیتابیس، فایل، کش، چاپ و سرویس‌های بیرونی | بدون ارتباط مستقیم با UI (فقط در Composition Root) | `🔒` اسکلت خالی (قفل تا تایید UI) |

---

## ۱.۵. وضعیت تصمیم‌نامه و صندوق افکار هسته‌ها (`Core Decision Ledgers — Stage 0 -> Stage 1 Gate`)

> **قانون قفل کدنویسی Core:** تا زمانی که تصمیم‌های باز (`[OPEN]`) یک هسته در فایل `.agent/blueprint/cores/Core.<Name>.md` با کاربر تعیین تکلیف و `[DECIDED]` نشده باشند، ایجنت در `Stage 1` موظف است ابتدا سوالات و تطبیق‌ها را از کاربر بپرسد و بعد کدنویسی آن `Core` را آغاز کند.

| هستهٔ دامنه | فایل تصمیم‌نامه و صندوق افکار | وضعیت تصمیم‌نامه (`Foundation Status`) | مجوز ورود به کدنویسی `Stage 1` |
|---|---|---|---|
| `Core.Platform` | `.agent/blueprint/cores/Core.Platform.md` | `[x]` `READY_FOR_CORE_CODING` (`PLT-D01..17`) | `[x]` Stage 1 تکمیل شد |
| `Core.AiFragrance` | `.agent/blueprint/cores/Core.AiFragrance.md` | `[~]` `THOUGHT_INTAKE_IN_PROGRESS` | `🔒` منوط به تکمیل Thought Intake و تصمیم‌های کاربر |
| `Core.SharedKernel` | `.agent/blueprint/cores/Core.SharedKernel.md` | `[~]` دارای تصمیم باز (`SHK-D01..02` / `ADR-02`) | `🔒` منوط به پرسش و تایید کاربر |
| `Core.Catalog` | `.agent/blueprint/cores/Core.Catalog.md` | `[x]` `READY_FOR_CORE_CODING`؛ `CAT-D01..11` بسته و محدوده مصوب | `[x]` Stage 1 تکمیل شد |
| `Core.Inventory` | `.agent/blueprint/cores/Core.Inventory.md` | `[x]` `READY_FOR_CORE_CODING` (`INV-D01..09`) | `[x]` محدودهٔ Stage 1 پیاده و تست شد |
| `Core.Commerce` | `.agent/blueprint/cores/Core.Commerce.md` | `[~]` آمادهٔ تخلیه افکار + تصمیم‌های پایه (`COM-D01..03`) | `🔒` منوط به پرسش و تایید کاربر |
| `Core.Treasury` | `.agent/blueprint/cores/Core.Treasury.md` | `[x]` `READY_FOR_CORE_CODING`؛ `TRS-D01..08` بسته شد | `[x]` مجاز برای Stage 1 |
| `Core.Accounting` | `.agent/blueprint/cores/Core.Accounting.md` | `[x]` `READY_FOR_CORE_CODING`؛ `ACC-D01..09` بسته شد | `[x]` مجاز برای Stage 1 |

---

## ۲. جدول پیگیری مراحل فیچرها (نقشهٔ دو موجی — رجوع به `SYSTEM_DOMAINS_MAP.md`)

> **جلسهٔ فعال:** Thought Intake برای `AIF-01` و `Core.AiFragrance`. `INV-01` با Application مصوب و پیاده‌شدهٔ `v0.4` موقتاً در Stage 3 کنار گذاشته شد؛ `PLT-01` برای بازسازی بعدی علامت‌گذاری شده است.

> **توجه معماری:** ترتیب موج‌ها و نحوهٔ یکپارچگی بین‌دامنه‌ای بر اساس پیشنهاد پایه در `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` تنظیم شده و تا تایید نهایی تصمیم‌های باز (`ADR-01` تا `ADR-04`) توسط معمار انسانی قابل بازچینی است.

### الف) موج اول (`Wave 1 — Walking Skeletons`: برش‌های پایه و مستقل هر دامنه)

> آخرین وضعیت: `ACC-01`، بخش Core در Stage 1 پیاده‌سازی و تست شده است؛ مراحل Application/UI/Infrastructure هنوز قفل هستند.

| کد فیچر | ماژول Core | عنوان فیچر | Blueprint کاربر | ۱. Core | ★ ۲A. Application Workflow Approval | ۲B. App + DTO | ★ ۳. UI UX Design Approval | ۴. UI + InMemory | ★ UI Sign-Off (تایید کاربر) | ۵. Infrastructure |
|---|---|---|---|---|---|---|---|---|---|---|
| `SHELL-00` | — | پوستهٔ پایه WPF، تم، ناوبری و کامپوننت‌ها | `[x]` | — | — | — | — (پوستهٔ موجود) | `[x]` | `[x]` | — |
| `PLT-01` | `Core.Platform` | راه‌اندازی، ثبت‌نام اولیه و ورود | `[x]` | `[x]` Stage 1 پیاده و تست شد | `[x]` `v0.3` تأیید و Stage 2B پیاده/تست شد؛ چندمنبع خزانه و کد یکتای انبار تکمیل شد | `[x]` `v1-draft` تأیید کاربر در ۲۰۲۶-۱۲-۲۱؛ محدودهٔ Stage 4 مشخص شد | `[ ]` | `[ ]` | `🔒` |
| `AIF-01` | `Core.AiFragrance` | دامنهٔ هوشمندی عطر (در حال تعریف) | `[~]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `CAT-01` | `Core.Catalog` | مدیریت کاتالوگ اقلام و واحدهای سنجش | `[x]` محدودهٔ Core مصوب | `[x]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `INV-01` | `Core.Inventory` | موجودی انبار، گردش کالا و بهای موزون | `[x]` Core | `[x]` | `[x]` v0.4 | `[x]` v0.4 | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `COM-01` | `Core.Commerce` *(ADR-01)* | مدیریت مشتریان و طرف‌حساب‌ها | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `TRS-01` | `Core.Treasury` | حساب‌های خزانه (صندوق/بانک)، دریافت و پرداخت پایه | `[x]` محدودهٔ Core مصوب | `[x]` | `[x]` `application_workflows.md` v0.1 تأیید شد | `[x]` Onboarding Application + InMemory پیاده و تست شد | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `COM-02` | `Core.Commerce` | ثبت و مدیریت سفارش / فاکتور فروش پایه | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `ACC-01` | `Core.Accounting` | کدینگ حساب‌ها، ثبت سند روزنامهٔ تراز و دفاتر پایه | `[x]` محدودهٔ Core مصوب | `[x]` | `[x]` `application_workflows.md` v0.1 تأیید شد | `[x]` Onboarding Application + InMemory پیاده و تست شد | `[ ]` | `[ ]` | `[ ]` | `🔒` |

> ممیزی Stage 1 در 2026-12-19 برای `Core.SharedKernel`، `Core.Treasury` و `Core.Accounting` موفق بود؛ Application/UI/Infrastructure برای `ACC-01` و `TRS-01` همچنان قفل هستند.

### ب) موج دوم (`Wave 2 — Deep Vertical Slices & Cross-Domain Workflows`: پس از تثبیت موج اول و تایید `ADR`ها)

| کد فیچر | ماژول‌های درگیر | عنوان فیچر / جریان بین‌دامنه‌ای | Blueprint کاربر | ۱. Core | ★ ۲A. Application Workflow Approval | ۲B. App + DTO | ★ ۳. UI UX Design Approval | ۴. UI + InMemory | ★ UI Sign-Off (تایید کاربر) | ۵. Infrastructure |
|---|---|---|---|---|---|---|---|---|---|---|
| `TRS-02` | `Core.Treasury` | چرخهٔ کامل چک‌ها، سررسیدها و تعهدات | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `INT-01` | `Commerce` + `Inventory` + `Treasury` | زنجیرهٔ قطعی‌سازی فاکتور ↔ رزرو/خروج انبار ↔ تسویه/تعهد (`ADR-04`) | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `INT-02` | همه دامنه‌ها ➔ `Core.Accounting` | صدور سند حسابداری از عملیات قطعی + گزارش‌های تحلیلی (`analytics`) | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
