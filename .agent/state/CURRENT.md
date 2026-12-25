# CURRENT — قطب‌نمای لحظه‌ای پروژه (`Precision Pipeline v2.1`)
> **قانون بودجه:** این فایل را همیشه **زیر ۳۵ خط** نگه دار (تاریخچه را فقط ۱ خط در `HISTORY.md` بنویس، نه اینجا!).

## ۱. موقعیت فعال فعلی
- **دامنه و Stage فعال:** `Commerce / Stage 1 — Domain & Core`؛ تصمیم‌نامه: `.agent/blueprint/cores/Core.Commerce.md`؛ پلی‌بوک: `.agent/playbooks/01_CORE.md`.
- **وضعیت سامانه:** ارتقا به **Precision Pipeline v2.1** انجام شد: هم‌ترازی صفحات در چت پیش از `spec.md`، نمایش اجباری جدول ۱به‌۱ (`RouteKey ⇄ ViewModel`) و موکاپ در چت برای Gate 2، و تفکیک اجرای Stage 3 به دو نوبت مجزا (**`3A: Application + InMemory + Tests`** سپس **`3B: Modular WPF UI`**) برای تضمین کیفیت کد و حذف فشرده‌سازی.
- **بیس‌لاین کدهای موجود در Solution (آماده و تست‌شده):**
  - `Core` + `Application` + `InMemory` + `UI` برای **`CAT-01`**، **`INV-01`** (شامل کاردکس، گزارش ارزش جایگزینی و هشدار کم‌موجودی Hub) و **`PLT-01`** (راه‌اندازی، ورود PIN و Onboarding چهارمرحله‌ای) پیاده‌سازی شده‌اند (`0 Error, 0 Warning`).
  - `Core.SharedKernel`، `Core.Treasury` (`TRS-D01..08` بسته) و `Core.Accounting` (`ACC-D01..09` بسته) در Stage 1 کامل‌اند و برش Onboarding آن‌ها در `Application` پیاده شده است.
  - هسته‌های نیازمند تکمیل: **`Core.Commerce`** (تصمیم‌های `COM-D01..06` بسته‌اند؛ مدل و تست Stage 1 در انتظار اجرا) و **`Core.AiFragrance`** (در ابتدای Thought Intake).

## ۲. گام بعدی
- تطبیق کد موجود `Core.Commerce` با تصمیم‌نامه در Gate 1، سپس تکمیل مدل دامنه و تست‌های لازم در `Core.UnitTests`.

## ۳. مراجع سریع
- **آخرین کار تکمیل‌شده:** اصلاح محدود Stage 3A در `TRS-01` برای عبور به Commerce: حفظ مانده در ویرایش و ثبت اتمیک سند معکوس. مرجع: `.agent/blueprint/features/TRS-01/spec.md`.
- **موارد موکول‌شدهٔ خزانه:** مهاجرت UI قدیمی، تکمیل فهرست کارت‌خوان و درگاه، و تعیین تکلیف Port حسابداری. `UI Sign-Off` باز است.
- **ارتقای ChabokUI:** گام ۴ تکمیل شد؛ مرجع مونتاژ `.agent/profile/chabok-ui-catalog.md` و دروازهٔ Stage 3B اسکریپت `.agent/scripts/verify-chabok-ui.py` است.
- جدول وضعیت فیچرها: `.agent/state/FEATURES.md` | ترتیب وابستگی‌ها: `.agent/state/ROADMAP.md`
- مرز دامنه‌ها و `ADR-01..04`: `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` | رادار قراردادها: `.agent/context/application-contracts.md`
