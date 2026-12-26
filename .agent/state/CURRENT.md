# CURRENT — قطب‌نمای لحظه‌ای پروژه (`Precision Pipeline v2.1`)
> **قانون بودجه:** این فایل را همیشه **زیر ۳۵ خط** نگه دار (تاریخچه را فقط ۱ خط در `HISTORY.md` بنویس، نه اینجا!).

## ۱. موقعیت فعال فعلی
- **فیچر و Stage فعال:** `Commerce / COM-02 / Stage 2 — گام ۲.۱: هم‌ترازی صفحات و مودال‌ها`؛ پلی‌بوک: `.agent/playbooks/02_FEATURE_SPEC.md`؛ تصمیم‌نامه: `.agent/blueprint/cores/Core.Commerce.md`؛ مقصد سند: `.agent/blueprint/features/COM-02/spec.md` پس از تأیید نقشهٔ صفحات.
- **وضعیت سامانه:** ارتقا به **Precision Pipeline v2.1** انجام شد: هم‌ترازی صفحات در چت پیش از `spec.md`، نمایش اجباری جدول ۱به‌۱ (`RouteKey ⇄ ViewModel`) و موکاپ در چت برای Gate 2، و تفکیک اجرای Stage 3 به دو نوبت مجزا (**`3A: Application + InMemory + Tests`** سپس **`3B: Modular WPF UI`**) برای تضمین کیفیت کد و حذف فشرده‌سازی.
- **بیس‌لاین کدهای موجود در Solution (آماده و تست‌شده):**
  - `Core` + `Application` + `InMemory` + `UI` برای **`CAT-01`**، **`INV-01`** (شامل کاردکس، گزارش ارزش جایگزینی و هشدار کم‌موجودی Hub) و **`PLT-01`** (راه‌اندازی، ورود PIN و Onboarding چهارمرحله‌ای) پیاده‌سازی شده‌اند (`0 Error, 0 Warning`).
  - `Core.SharedKernel`، `Core.Treasury` (`TRS-D01..08` بسته) و `Core.Accounting` (`ACC-D01..09` بسته) در Stage 1 کامل‌اند و برش Onboarding آن‌ها در `Application` پیاده شده است.
  - `Core.Commerce`: مدل فاکتور فروش و خرید، قواعد قیمت و موجودی عطر، و ارجاع طرف‌حساب مشترک پیاده شدند؛ ۹۷ تست Core پاس شد. `Core.AiFragrance` در ابتدای Thought Intake است.

## ۲. گام بعدی
- در چت نقشهٔ یک‌به‌یک مسیر، ViewModel و View و مودال‌های فروش و خرید `COM-02` را برای هم‌ترازی ارائه کن. در طراحی، وابستگی به مدل مشترک طرف‌حساب `COM-01` را صریح ثبت کن؛ آن مدل هنوز تکمیل نشده است.

## ۳. مراجع سریع
- **آخرین کار تکمیل‌شده:** Stage 1 در `Core.Commerce`؛ ارتباط با کاتالوگ، انبار و خزانه در مرحلهٔ Application طراحی و پیاده می‌شود.
- **موارد موکول‌شدهٔ خزانه:** مهاجرت UI قدیمی، تکمیل فهرست کارت‌خوان و درگاه، و تعیین تکلیف Port حسابداری. `UI Sign-Off` باز است.
- **ارتقای ChabokUI:** گام ۴ تکمیل شد؛ مرجع مونتاژ `.agent/profile/chabok-ui-catalog.md` و دروازهٔ Stage 3B اسکریپت `.agent/scripts/verify-chabok-ui.py` است.
- جدول وضعیت فیچرها: `.agent/state/FEATURES.md` | ترتیب وابستگی‌ها: `.agent/state/ROADMAP.md`
- مرز دامنه‌ها و `ADR-01..04`: `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` | رادار قراردادها: `.agent/context/application-contracts.md`
