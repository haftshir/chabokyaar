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
| `Core.Treasury` | Domain (Core) | خزانه، صندوق و حساب‌های بانکی، دریافت و پرداخت، چک‌ها، تعهدات و سررسیدها | `finance/treasury-overview`, `finance/commitments` | `[x]` محدودهٔ Stage 1 پیاده و تست شد |
| `Core.Accounting` | Domain (Core) | کدینگ حسابداری، اسناد روزنامه (دوطرفه تراز)، دفاتر کل/معین/تفصیلی و دوره مالی | `finance/journals`, `analytics/reports` | `[x]` محدودهٔ Stage 1 پیاده و تست شد |
| `Chabokyaar.Application` | Application (CQRS) | UseCaseها (`Commands`/`Queries`)، `DTO`ها، پورت‌ها (`IRepository`) و آداپتورهای `InMemory` | پل ارتباطی ماژول‌ها با UI | `[x]` محدودهٔ مصوب Platform v0.3 و برش Onboarding خزانه و حسابداری پیاده و تست شد |
| `Chabokyaar.Infrastructure` | Infrastructure | پیاده‌سازی واقعی دیتابیس، فایل، کش، چاپ و سرویس‌های بیرونی | بدون ارتباط مستقیم با UI (فقط در Composition Root) | `🔒` اسکلت خالی (قفل تا تایید UI) |

---

## ۱.۵. وضعیت تصمیم‌نامه و صندوق افکار هسته‌ها (`Core Decision Ledgers — Stage 0 -> Stage 1 Gate`)

> **قانون قفل کدنویسی Core:** تا زمانی که تصمیم‌های باز (`[OPEN]`) یک هسته در فایل `.agent/blueprint/cores/Core.<Name>.md` با کاربر تعیین تکلیف و `[DECIDED]` نشده باشند، ایجنت در `Stage 1` موظف است ابتدا سوالات و تطبیق‌ها را از کاربر بپرسد و بعد کدنویسی آن `Core` را آغاز کند.

| هستهٔ دامنه | فایل تصمیم‌نامه و صندوق افکار | وضعیت تصمیم‌نامه (`Foundation Status`) | مجوز ورود به کدنویسی `Stage 1` |
|---|---|---|---|
| `Core.Platform` | `.agent/blueprint/cores/Core.Platform.md` | `[x]` `READY_FOR_CORE_CODING` (`PLT-D01..17`) | `[x]` Stage 1 تکمیل شد |
| `Core.AiFragrance` | `.agent/blueprint/cores/Core.AiFragrance.md` | `[~]` `THOUGHT_INTAKE_IN_PROGRESS` | `🔒` منوط به تکمیل Thought Intake و تصمیم‌های کاربر |
| `Core.SharedKernel` | `.agent/blueprint/cores/Core.SharedKernel.md` | `[x]` تصمیم‌های `SHK-D01..02` و `ADR-02` تعیین تکلیف شدند | `[x]` محدودهٔ Stage 1 پیاده و تست شد |
| `Core.Catalog` | `.agent/blueprint/cores/Core.Catalog.md` | `[x]` CAT-D01..15 مصوب | `[x]` Core برش عملیات؛ ثبت گروهی تکمیل شد |
| `Core.Inventory` | `.agent/blueprint/cores/Core.Inventory.md` | `[x]` INV-D01..16 مصوب | `[x]` Core آستانه پیاده و تست شد؛ ثبت گروهی تکمیل شد |
| `Core.Commerce` | `.agent/blueprint/cores/Core.Commerce.md` | `[~]` آمادهٔ تخلیه افکار + تصمیم‌های پایه (`COM-D01..03`) | `🔒` منوط به پرسش و تایید کاربر |
| `Core.Treasury` | `.agent/blueprint/cores/Core.Treasury.md` | `[x]` `READY_FOR_CORE_CODING`؛ `TRS-D01..08` بسته شد | `[x]` محدودهٔ Stage 1 پیاده و تست شد |
| `Core.Accounting` | `.agent/blueprint/cores/Core.Accounting.md` | `[x]` `READY_FOR_CORE_CODING`؛ `ACC-D01..09` بسته شد | `[x]` محدودهٔ Stage 1 پیاده و تست شد |

---

## ۲. جدول پیگیری مراحل فیچرها (نقشهٔ دو موجی — رجوع به `SYSTEM_DOMAINS_MAP.md`)

> **جلسهٔ فعال:** `INV-01` — INV-W05/W06/W15؛ طراحی v5.2 کاردکس، گزارش ارزش و هشدار Hub `[x]` تأیید شد؛ INV-UX20..24 و INV-A20..24 بسته‌اند. گردش تکمیلی v0.10 `[x]` مصوب؛ Stage 2B در انتظار پیاده‌سازی. UI Sign-Off برش‌های v0.1/v0.2/v0.3 معتبر است؛ زیرساخت فعلاً در انتظار.

> **توجه معماری:** تصمیم‌های `ADR-01` تا `ADR-04` در `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` تعیین تکلیف شده‌اند؛ محدودهٔ دقیق هر تصمیم در همان سند مرجع است.

### الف) موج اول (`Wave 1 — Walking Skeletons`: برش‌های پایه و مستقل هر دامنه)

> آخرین وضعیت: Core و برش Onboarding Application برای `ACC-01` و `TRS-01` پیاده و تست شده‌اند؛ سایر جریان‌ها و UI/Infrastructure تکمیل نشده‌اند.

| کد فیچر | ماژول Core | عنوان فیچر | Blueprint کاربر | ۱. Core | ★ ۲A. Application Workflow Approval | ۲B. App + DTO | ★ ۳. UI UX Design Approval | ۴. UI + InMemory | ★ UI Sign-Off (تایید کاربر) | ۵. Infrastructure |
|---|---|---|---|---|---|---|---|---|---|---|
| `SHELL-00` | — | پوستهٔ پایه WPF، تم، ناوبری و کامپوننت‌ها | `[x]` | — | — | — | — (پوستهٔ موجود) | `[x]` | `[x]` | — |
| `PLT-01` | `Core.Platform` | راه‌اندازی، ثبت‌نام اولیه و ورود | `[x]` | `[x]` Stage 1 پیاده و تست شد | `[x]` workflow نسخهٔ `v0.3` تأیید شد | `[x]` محدودهٔ `v0.3` پیاده و تست شد | `[x]` طرح `v1-draft` در ۲۰۲۶-۱۲-۲۱ تأیید شد | `[~]` UI در حال تکمیل و بازبینی | `[ ]` | `🔒` |
| `AIF-01` | `Core.AiFragrance` | دامنهٔ هوشمندی عطر (در حال تعریف) | `[~]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `CAT-01` | `Core.Catalog` | مدیریت کاتالوگ اقلام و واحدهای سنجش | `[x]` محدودهٔ Core مصوب | `[x]` Gate 1 و CAT-D15 | `[x]` v0.1/v0.6/v0.7 مصوب | `[x]` v0.1/v0.6/v0.7 پیاده و تست | `[x]` v2.3 و v3.0 عملیات موجودی مصوب | `[x]` ثبت گروهی و عملیات v0.2 | `[x]` برش v0.1/v0.2، 2026-12-22 | `[ ]` برنامهٔ Stage 5 در انتظار |
| `INV-01` | `Core.Inventory` | موجودی انبار، گردش کالا و بهای موزون | `[x]` محدودهٔ Core | `[x]` Core موجود؛ قواعد وضعیت بین اسناد و مانده در Application | `[x]` v0.4/v0.5/v0.6/v0.7/v0.8/v0.9/v0.10 | `[x]` گردش‌های پایه و v0.6/v0.7/v0.8/v0.9 پیاده و تست شد؛ `[ ]` v0.10 | `[x]` v2.3/v3.0/v4.2/v5.2 (کاردکس، گزارش ارزش و هشدار Hub، 2026-12-23) | `[x]` برش v0.1/v0.2/v0.3؛ `[ ]` v5.2 در انتظار برنامهٔ اجرا | `[x]` برش v0.1/v0.2، 2026-12-22؛ `[x]` v0.3، 2026-12-23؛ `[ ]` برش v5.2 | `[ ]` برنامهٔ Stage 5 برش مصوب در انتظار؛ سایر برش‌ها قفل |
| `COM-01` | `Core.Commerce` *(ADR-01)* | مدیریت مشتریان و طرف‌حساب‌ها | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `TRS-01` | `Core.Treasury` | حساب‌های خزانه (صندوق/بانک)، دریافت و پرداخت پایه | `[x]` محدودهٔ Core مصوب | `[x]` | `[x]` `application_workflows.md` v0.1 تأیید شد | `[x]` Onboarding Application + InMemory پیاده و تست شد | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `COM-02` | `Core.Commerce` | ثبت و مدیریت سفارش / فاکتور فروش پایه | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `ACC-01` | `Core.Accounting` | کدینگ حساب‌ها، ثبت سند روزنامهٔ تراز و دفاتر پایه | `[x]` محدودهٔ Core مصوب | `[x]` | `[x]` `application_workflows.md` v0.1 تأیید شد | `[x]` Onboarding Application + InMemory پیاده و تست شد | `[ ]` | `[ ]` | `[ ]` | `🔒` |

> ممیزی Stage 1 در 2026-12-19 برای `Core.SharedKernel`، `Core.Treasury` و `Core.Accounting` موفق بود؛ تنها برش Onboarding Application برای `ACC-01` و `TRS-01` پیاده شده است.

### ب) موج دوم (`Wave 2 — Deep Vertical Slices & Cross-Domain Workflows`: پس از تثبیت موج اول و تایید `ADR`ها)

| کد فیچر | ماژول‌های درگیر | عنوان فیچر / جریان بین‌دامنه‌ای | Blueprint کاربر | ۱. Core | ★ ۲A. Application Workflow Approval | ۲B. App + DTO | ★ ۳. UI UX Design Approval | ۴. UI + InMemory | ★ UI Sign-Off (تایید کاربر) | ۵. Infrastructure |
|---|---|---|---|---|---|---|---|---|---|---|
| `TRS-02` | `Core.Treasury` | چرخهٔ کامل چک‌ها، سررسیدها و تعهدات | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `INT-01` | `Commerce` + `Inventory` + `Treasury` | زنجیرهٔ قطعی‌سازی فاکتور ↔ رزرو/خروج انبار ↔ تسویه/تعهد (`ADR-04`) | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `INT-02` | همه دامنه‌ها ➔ `Core.Accounting` | صدور سند حسابداری از عملیات قطعی + گزارش‌های تحلیلی (`analytics`) | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
