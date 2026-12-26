# CURRENT — قطب‌نمای لحظه‌ای پروژه (`Precision Pipeline v2.1`)
> **قانون بودجه:** این فایل را همیشه **زیر ۳۵ خط** نگه دار (تاریخچه را فقط ۱ خط در `HISTORY.md` بنویس، نه اینجا!).

## ۱. موقعیت فعال فعلی
- **فیچر و Stage فعال:** `Commerce / COM-02 (Sales POS) / Stage 3B — AWAITING USER APPROVAL FOR UI BUILD`؛ طرح‌ها: `.agent/blueprint/features/COM-02/spec.md` و `.agent/blueprint/features/COM-02/sales-spec.md`.
- **وضعیت سامانه:** ارتقا به **Precision Pipeline v2.1** انجام شد: هم‌ترازی صفحات در چت پیش از `spec.md`، نمایش اجباری جدول ۱به‌۱ (`RouteKey ⇄ ViewModel`) و موکاپ در چت برای Gate 2، و تفکیک اجرای Stage 3 به دو نوبت مجزا (**`3A: Application + InMemory + Tests`** سپس **`3B: Modular WPF UI`**) برای تضمین کیفیت کد و حذف فشرده‌سازی.
- **بیس‌لاین کدهای موجود در Solution (آماده و تست‌شده):**
  - `Core` + `Application` + `InMemory` + `UI` برای **`CAT-01`**، **`INV-01`** (شامل کاردکس، گزارش ارزش جایگزینی و هشدار کم‌موجودی Hub) و **`PLT-01`** (راه‌اندازی، ورود PIN و Onboarding چهارمرحله‌ای) پیاده‌سازی شده‌اند (`0 Error, 0 Warning`).
  - `Core.SharedKernel`، `Core.Treasury` (`TRS-D01..08` بسته) و `Core.Accounting` (`ACC-D01..09` بسته) در Stage 1 کامل‌اند و برش Onboarding آن‌ها در `Application` پیاده شده است.
  - `Core.Commerce`: مدل فاکتور فروش و خرید، قواعد قیمت و موجودی عطر، و ارجاع طرف‌حساب مشترک پیاده شدند؛ ۹۷ تست Core پاس شد. `Core.AiFragrance` در ابتدای Thought Intake است.

## ۲. گام بعدی
- اجرای `dotnet run --project Chabokyaar.UI -- --demo` و بازبینی تاریخچه از بخش «عملیات» برای UI Sign-Off. اقلام معامله و مرجوعی جزئی مسیرهای موقت هستند.

## ۳. مراجع سریع
- **آخرین کار تکمیل‌شده:** پیاده‌سازی Stage 3A برش ثبت فاکتور فروش (`ICommerceTransactionOrchestrator` اتمیک، کوئری‌های کاتالوگ/عطر/شخص، فیک‌های InMemory، ۵۵ تست موفق `Application.UnitTests` و ۹۷ تست `Core.UnitTests`). منتظر اجازهٔ کاربر برای شروع Stage 3B.
- **موارد موکول‌شدهٔ خزانه:** مهاجرت UI قدیمی، تکمیل فهرست کارت‌خوان و درگاه، و تعیین تکلیف Port حسابداری. `UI Sign-Off` باز است.
- **ارتقای ChabokUI:** گام ۴ تکمیل شد؛ مرجع مونتاژ `.agent/profile/chabok-ui-catalog.md` و دروازهٔ Stage 3B اسکریپت `.agent/scripts/verify-chabok-ui.py` است.
- جدول وضعیت فیچرها: `.agent/state/FEATURES.md` | ترتیب وابستگی‌ها: `.agent/state/ROADMAP.md`
- مرز دامنه‌ها و `ADR-01..04`: `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` | رادار قراردادها: `.agent/context/application-contracts.md`
