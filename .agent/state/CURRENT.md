# CURRENT — قطب‌نمای لحظه‌ای پروژه (`Precision Pipeline v2.1`)
> **قانون بودجه:** این فایل را همیشه **زیر ۳۵ خط** نگه دار (تاریخچه را فقط ۱ خط در `HISTORY.md` بنویس، نه اینجا!).

## ۱. موقعیت فعال فعلی
- **فیچر و Stage فعال:** `AIF-01 / STAGE 3A — READY FOR APPLICATION & INMEMORY BUILD`؛ سند مشخصات تأییدشده: `.agent/blueprint/features/AIF-01/spec.md` و دفترچهٔ هسته: `.agent/blueprint/cores/Core.AiFragrance.md` (برش معلق قبلی: `Commerce / COM-02` در `STAGE 3B`).
- **وضعیت سامانه:** ارتقا به **Precision Pipeline v2.1** انجام شد: هم‌ترازی صفحات در چت پیش از `spec.md`، نمایش اجباری جدول ۱به‌۱ (`RouteKey ⇄ ViewModel`) و موکاپ در چت برای Gate 2، و تفکیک اجرای Stage 3 به دو نوبت مجزا (**`3A: Application + InMemory + Tests`** سپس **`3B: Modular WPF UI`**) برای تضمین کیفیت کد و حذف فشرده‌سازی.
- **بیس‌لاین کدهای موجود در Solution (آماده و تست‌شده):**
  - `Core` + `Application` + `InMemory` + `UI` برای **`CAT-01`**، **`INV-01`** (شامل کاردکس، گزارش ارزش جایگزینی و هشدار کم‌موجودی Hub) و **`PLT-01`** (راه‌اندازی، ورود PIN و Onboarding چهارمرحله‌ای) پیاده‌سازی شده‌اند (`0 Error, 0 Warning`).
  - `Core.SharedKernel`، `Core.Treasury` (`TRS-D01..08` بسته) و `Core.Accounting` (`ACC-D01..09` بسته) در Stage 1 کامل‌اند و برش Onboarding آن‌ها در `Application` پیاده شده است.
  - `Core.AiFragrance`: مدل دامنهٔ عطر (`PerfumeProfile`, `BlendConstraint`, `BlendResult` با دقت `decimal`)، موتور جستجوی ژنتیک/حریصانه (`BlendSearchEngine`) و نگاشت ۱۲ مناسبت ساخته شد؛ ۱۰۸ تست `Core.UnitTests` با `0 Error, 0 Warning` پاس شد.

## ۲. گام بعدی
- ۱) اجرای **Stage 3A (`03A_APPLICATION_BUILD.md`)** برای `AIF-01` (ساخت قراردادهای CQRS/DTO، پورت‌ها، مخازن `Singleton InMemory` و تست‌های `Application.UnitTests` طبق `spec.md`) یا بازگشت به `COM-02` در `Stage 3B`.

## ۳. مراجع سریع
- **آخرین کار تکمیل‌شده:** پیاده‌سازی کامل **Stage 3B** برش ثبت فاکتور فروش (`SalesInvoiceView` بر پایهٔ `DocumentWorkspaceShell` + ۶ مودال مستقل `ModalDrawerFormShell` + ثبت DI/Route در `CommerceModule`). ممیزی `verify-chabok-ui.py` (۱۳ فایل بدون خطا) و بیلد `Chabokyaar.UI` با `0 Error, 0 Warning` پاس شد.
- **موارد موکول‌شدهٔ خزانه:** مهاجرت UI قدیمی، تکمیل فهرست کارت‌خوان و درگاه، و تعیین تکلیف Port حسابداری. `UI Sign-Off` باز است.
- **ارتقای ChabokUI:** گام ۴ تکمیل شد؛ مرجع مونتاژ `.agent/profile/chabok-ui-catalog.md` و دروازهٔ Stage 3B اسکریپت `.agent/scripts/verify-chabok-ui.py` است.
- جدول وضعیت فیچرها: `.agent/state/FEATURES.md` | ترتیب وابستگی‌ها: `.agent/state/ROADMAP.md`
- مرز دامنه‌ها و `ADR-01..04`: `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` | رادار قراردادها: `.agent/context/application-contracts.md`
