# CURRENT STATE — وضعیت لحظه‌ای پروژه (Hot Context)

> **قانون ایجنت:** این فایل تنها نقطهٔ شروع توست. پس از پایان هر تسک، این فایل را به‌روز کن تا ایجنت بعدی (در سشن جدید و با توکن صفر) دقیقاً بداند کجا هستیم. این فایل هرگز نباید از ۴۰ خط بیشتر شود.

## ۱. موقعیت فعال (Active Pointer)
- **Active Phase / Focus:** `STAGE 0 — CORE THOUGHT INTAKE & ADR/LEDGER ALIGNMENT` *(تخلیه افکار در فایل‌های مجزای `cores/Core.*.md` پیش از کدنویسی هسته‌ها)*
- **Candidate Wave-1 Starter:** `Core.Catalog` / `Core.Inventory` (`CAT-01` -> `INV-01`؛ منوط به نهایی‌سازی تصمیم‌های باز در `cores/` و `ADR-01..04`)
- **UI Sign-Off Status:** `[ ] NOT APPROVED` *(ساخت Infrastructure اکیداً ممنوع است)*

## ۲. فایل‌های مرجع فعال (فقط همین‌ها را بخوان)
- **پلی‌بوک تخلیه افکار (۲ حالته):** `.agent/playbooks/00_THOUGHT_INTAKE.md`
- **صندوق‌های مجزای تصمیم‌نامهٔ هسته‌ها:** `.agent/blueprint/cores/Core.{SharedKernel,Catalog,Inventory,Commerce,Treasury,Accounting}.md`
- **قانون اساسی بین‌دامنه‌ای و تصمیم‌های باز:** `.agent/blueprint/SYSTEM_DOMAINS_MAP.md`
- **پیش‌نویس فیچر کاندید اول:** `.agent/blueprint/features/catalog-items/domain_rules.md` و `views_spec.md`

## ۳. کارهای انجام‌شده تا این لحظه
- [x] پوستهٔ پایهٔ `Chabokyaar.UI`، اسکلت ۹ پروژهٔ `Chabokyaar.slnx` و سند مرجع بین‌دامنه‌ای `SYSTEM_DOMAINS_MAP.md` آماده است.
- [x] سیستم «تخلیه افکار و تصمیم‌نامهٔ مجزای هسته‌ها» (`.agent/blueprint/cores/Core.*.md` + پلی‌بوک دوحالتهٔ `00_THOUGHT_INTAKE.md` + قفل پرسش اجباری پیش از کدنویسی در `01_CORE.md`) مستقر شد.
- [ ] تخلیه افکار کاربر و نهایی‌سازی تصمیم‌های `[OPEN]` در فایل‌های `cores/Core.*.md` و `ADR-01..04`
- [ ] عبور از دروازهٔ تطبیق `Core` و ورود به `Stage 1: Core`

## ۴. اقدام فوری بعدی (Next Immediate Action)
1. دریافت افکار و ملاحظات کاربر برای هسته‌های هدف (مثلاً `Core.Catalog` و `Core.Inventory`) طبق `00_THOUGHT_INTAKE.md`، یا پرسش و نهایی‌سازی تصمیم‌های `[OPEN]` پیش از نوشتن کد `Core`.

## ۵. تصمیم‌های معماری باز نیازمند تایید کاربر (`Open ADRs`)
- **`ADR-01` (مالکیت طرف‌حساب/`Party`):** در `Core.Commerce` بماند یا به عنوان مفهوم پایهٔ مشترک برای `Commerce`/`Treasury`/`Accounting` دیده شود؟
- **`ADR-02` (`SharedKernel` و پول):** واحد پول پایه «ریال» باشد یا «تومان»؟ و چه شناسه‌ها/Value Objectهایی در `Core.SharedKernel` قرار بگیرند؟
- **`ADR-03` (ترتیب موج ۱):** شروع موج اول با `CAT-01` ➔ `INV-01` تایید است؟
- **`ADR-04` (رفتار شکست/یکپارچگی موج ۲):** تراکنش اتمیک یکپارچه (`All-or-Nothing`) یا وضعیت‌های مرحله‌ای مستقل (فاکتور / حواله انبار / تسویه خزانه)؟
