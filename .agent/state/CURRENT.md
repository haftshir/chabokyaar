# CURRENT — قطب‌نمای لحظه‌ای پروژه (`Precision Pipeline v2.1`)
> **قانون بودجه:** این فایل را همیشه **زیر ۳۵ خط** نگه دار (تاریخچه را فقط ۱ خط در `HISTORY.md` بنویس، نه اینجا!).

## ۱. موقعیت فعال فعلی
- **فیچر و Stage فعال:** `FIN-01`، بازطراحی مشترک «مالی و حسابداری» / `STAGE 2.2 — FEATURE SPEC`؛ توپولوژی تأیید شده و شناخت رفتار صفحات در جریان است؛ مرجع قواعد: `.agent/blueprint/cores/Core.Treasury.md` و `.agent/blueprint/cores/Core.Accounting.md`؛ مسیر آتی مشخصات: `.agent/blueprint/features/FIN-01/spec.md`.
- **وضعیت سامانه:** ارتقا به **Precision Pipeline v2.1** انجام شد: هم‌ترازی صفحات در چت پیش از `spec.md`، نمایش اجباری جدول ۱به‌۱ (`RouteKey ⇄ ViewModel`) و موکاپ در چت برای Gate 2، و تفکیک اجرای Stage 3 به دو نوبت مجزا (**`3A: Application + InMemory + Tests`** سپس **`3B: Modular WPF UI`**) برای تضمین کیفیت کد و حذف فشرده‌سازی.
- **بیس‌لاین کدهای موجود در Solution (آماده و تست‌شده):**
  - `Core` + `Application` + `InMemory` + `UI` برای **`CAT-01`**، **`INV-01`** (شامل کاردکس، گزارش ارزش جایگزینی و هشدار کم‌موجودی Hub) و **`PLT-01`** (راه‌اندازی، ورود PIN و Onboarding چهارمرحله‌ای) پیاده‌سازی شده‌اند (`0 Error, 0 Warning`).
  - بازطراحی Stage 1 حسابداری و تست‌های Core انجام شد؛ مدل خزانه بازسازی شده و هماهنگی بین‌دامنه‌ای آن در Application باقی است.
  - `Core.AiFragrance` + `Application.Modules.AiFragrance`: مدل دامنه با دقت `decimal`، موتور جستجوی ژنتیک، ۱۶ هندلر CQRS، مخازن `Singleton InMemory` (۱۲ عطر مرجع، ۱۰ اسانس کارگاه، ۶ فرمول مشتری) و همگام‌سازی اتمیک با فروش ساخته شد؛ ۶۷ تست `Application.UnitTests` و ۱۰۸ تست `Core.UnitTests` با `0 Error, 0 Warning` پاس شد.

## ۲. گام بعدی
- توپولوژی `FIN-01` تأیید شد: `finance/dashboard`, `resources`, `ledger`, `payments`, `cheques`, `expenses`, `parties`, `profit`, `accounting`, `owner` (همگی با پیشوند `finance/` و ViewModel مستقل). ده نمونهٔ پیشنهادی در `features/FIN-01/prototypes/` و خواسته‌های داشبورد در پیش‌نویس `spec.md` ثبت شد؛ رفتار صفحات و تأیید مشخصات باقی است.
- قواعد مالک در Core پیاده‌سازی و با ۱۲۸ آزمون Core بررسی شد؛ سقف برداشت موجودی منبع است و مازاد بر حقوق مالکانه هشدار دارد. نمایش هشدار، محاسبهٔ حقوق مالکانه، اتصال اتمیک دو دامنه و نمایش افتتاحیه با ارجاع معتبر در Application و UI آینده باقی است.
- ترتیب تأییدشده: پس از تصویب spec، بازسازی Application مالی و سپس UI در نوبت جداگانه؛ هماهنگی Commerce در پایان.
- گزارش ارزش جایگزینی `INV-01`: مرحلهٔ `3B` با `DashboardPageShell` و کارت‌های انبار تکمیل شد؛ در انتظار بازبینی اجرایی و تأیید کاربر است.
- برش‌های معلق: بازبینی اجرایی `AIF-01` و ادامهٔ `COM-02` در `Stage 3B`.

## ۳. مراجع سریع
- **آخرین کار تکمیل‌شده:** پیاده‌سازی کامل **Stage 3A** فیچر `AIF-01` (۱۲ کوئری + ۴ فرمان اتمیک + ۲۹ DTO تخت + مخازن `InMemory` غنی فارسی و پل همگام‌سازی فرمول با `Commerce`) با `67/67` تست موفق `Application.UnitTests` (`0 Error, 0 Warning`) و سینک ۲۷۴ قرارداد در `application-contracts.md`.
- **موارد موکول‌شدهٔ خزانه:** مهاجرت UI قدیمی، تکمیل فهرست کارت‌خوان و درگاه، و تعیین تکلیف Port حسابداری. `UI Sign-Off` باز است.
- **ارتقای ChabokUI:** گام ۴ تکمیل شد؛ مرجع مونتاژ `.agent/profile/chabok-ui-catalog.md` و دروازهٔ Stage 3B اسکریپت `.agent/scripts/verify-chabok-ui.py` است.
- جدول وضعیت فیچرها: `.agent/state/FEATURES.md` | ترتیب وابستگی‌ها: `.agent/state/ROADMAP.md`
- مرز دامنه‌ها و `ADR-01..04`: `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` | رادار قراردادها: `.agent/context/application-contracts.md`
