# CURRENT — قطب‌نمای لحظه‌ای پروژه (`Precision Pipeline v2.1`)
> **قانون بودجه:** این فایل را همیشه **زیر ۳۵ خط** نگه دار (تاریخچه را فقط ۱ خط در `HISTORY.md` بنویس، نه اینجا!).

## ۱. موقعیت فعال فعلی
- **وضعیت سامانه:** ارتقا به **Precision Pipeline v2.1** انجام شد: هم‌ترازی صفحات در چت پیش از `spec.md`، نمایش اجباری جدول ۱به‌۱ (`RouteKey ⇄ ViewModel`) و موکاپ در چت برای Gate 2، و تفکیک اجرای Stage 3 به دو نوبت مجزا (**`3A: Application + InMemory + Tests`** سپس **`3B: Modular WPF UI`**) برای تضمین کیفیت کد و حذف فشرده‌سازی.
- **بیس‌لاین کدهای موجود در Solution (آماده و تست‌شده):**
  - `Core` + `Application` + `InMemory` + `UI` برای **`CAT-01`**، **`INV-01`** (شامل کاردکس، گزارش ارزش جایگزینی و هشدار کم‌موجودی Hub) و **`PLT-01`** (راه‌اندازی، ورود PIN و Onboarding چهارمرحله‌ای) پیاده‌سازی شده‌اند (`0 Error, 0 Warning`).
  - `Core.SharedKernel`، `Core.Treasury` (`TRS-D01..08` بسته) و `Core.Accounting` (`ACC-D01..09` بسته) در Stage 1 کامل‌اند و برش Onboarding آن‌ها در `Application` پیاده شده است.
  - تنها دو هستهٔ دارای تصمیم باز / نیازمند تکمیل Core: **`Core.Commerce`** (`COM-D01..03` باز) و **`Core.AiFragrance`** (در ابتدای Thought Intake).

## ۲. گام پیشنهادی بعدی (به انتخاب کاربر — رجوع به `ROADMAP.md`)
1. **تأیید سریع برش‌های آمادهٔ UI (`Quick Sign-Off`):** بستن پروندهٔ اجرایی `INV-01` یا `PLT-01` و ثبت تیک `UI Sign-Off`.
2. **شروع فیچر جدید با دقت و سرعت v2.1:**
   - **مسیر الف (مالیِ آمادهٔ Core):** ورود به **`Stage 2 (02_FEATURE_SPEC.md)`** برای **`TRS-01`** (اول هم‌ترازی ۵–۱۰ خطی فهرست صفحات و Modalهای خزانه در چت، سپس تدوین `spec.md` با جدول ۱به‌۱ ViewModelها، سپس ساخت دوگامی ۳A و ۳B) یا **`ACC-01`**.
   - **مسیر ب (بازرگانی و فروش):** ورود به **`Stage 1 (01_CORE.md)`** برای **`Core.Commerce`** جهت بستن ۳ تصمیم باز `COM-D01..03` و سپس ساخت `COM-01` و `COM-02`.

## ۳. مراجع سریع
- **Stage فعال:** `Stage 3B — WPF UI Build` برای `TRS-01`؛ Application، مخزن Snapshot و UnitTests در Stage 3A تکمیل شده‌اند.
- **ارتقای ChabokUI:** گام ۴ تکمیل شد؛ مرجع مونتاژ `.agent/profile/chabok-ui-catalog.md` و دروازهٔ Stage 3B اسکریپت `.agent/scripts/verify-chabok-ui.py` است.
- جدول وضعیت فیچرها: `.agent/state/FEATURES.md` | ترتیب وابستگی‌ها: `.agent/state/ROADMAP.md`
- مرز دامنه‌ها و `ADR-01..04`: `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` | رادار قراردادها: `.agent/context/application-contracts.md`
