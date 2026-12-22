# CURRENT STATE — وضعیت لحظه‌ای پروژه (Hot Context)

> این فایل نقطهٔ شروع ایجنت است. مسیر مرحله‌ها را از `AGENTS.md` ریشهٔ پروژه بخوان. پس از هر تسک این فایل را به‌روز کن و زیر ۴۰ خط نگه دار.

## ۱. موقعیت فعال
- **مرحله:** `Stage 3 — UI UX Creation`؛ Application v0.6 تکمیل و تست شد؛ برش ثبت گروهی Stage 4 v2.3/v0.1 محفوظ و UI Sign-Off آن باز است.
- **Feature فعال:** `CAT-01` و `INV-01` برای عملیات مدیریت موجودی؛ انتخاب چند قلم و انتقال گروهی در Stage 3 طراحی خواهد شد.
- **دامنهٔ فعال:** Catalog و Inventory؛ `inventory/application_workflows.md v0.6` مصوب و پیاده؛ Application 20/20، بیلد صفر خطا/هشدار، رادار 117 قرارداد؛ طرح عملیات موجودی v3.0 و موکاپ stock_operations_mockup.html آماده بازبینی است؛ OP-05/06 و تأیید طرح باز؛ باکس‌ها و فهرست Hub مستقل.
- **مسیر نیازمندی‌ها:** [تصمیم‌نامهٔ Catalog](../blueprint/cores/Core.Catalog.md)، [تصمیم‌نامهٔ Inventory](../blueprint/cores/Core.Inventory.md)، [پیش‌نویس ثبت گروهی](../blueprint/features/inventory/initial_stock_batch.md) و [مسیر اجرا و پرامپت‌ها](../blueprint/features/inventory/initial_stock_delivery.md).
- **زمینهٔ موقتاً کنار گذاشته‌شده:** `PLT-01` در Stage 4؛ UI Sign-Off هنوز ثبت نشده است. به درخواست کاربر فعلاً Stage 4 فیچرهای دیگر آغاز نمی‌شود تا ساخت فیچرها تثبیت شود.
- **زمینهٔ تکمیل‌شده:** Core و Application برای `PLT-01` پیاده و تست شده‌اند؛ طراحی UI تأیید و پیاده‌سازی Stage 4 آغاز شده است. Infrastructure در انتظار UI Sign-Off است.

## ۲. اقدام بعدی
- 2026-12-22: درخواست اجرای Stage 4 عملیات تکمیلی دریافت شد؛ برنامهٔ اجرا v0.2 در `inventory/ui_delivery.md` آمادهٔ تأیید است. OP-05 و OP-06 باز؛ Stage 3 تا تأیید طرح و تعیین تکلیف قرارداد گروهی آستانه/وضعیت برقرار است.
- 2026-12-22: عرض نسبی و حداقل عرض ستون‌های موجودی، هزارگان فارسی و نمایش قیمت null با «نامعلوم» اعمال شد؛ قرارداد قیمت جایگزینی همچنان اجباری (CAT-R04) است؛ بیلد صفر خطا/هشدار، ۹۳ تست موفق. جداکنندهٔ زندهٔ ورودی قیمت و استایل هدر نیز برقرارند.
- 2026-12-22: بازخورد چهار نمای موجودی/بسته/تعریف/مرجع پیاده شد؛ ۹۳ تست موفق و بیلد صفر خطا/هشدار؛ تصاویر واقعی نیازمند داده مرجع و UI Sign-Off باز است.
- 2026-12-22: فرم تعریف کارت v2.3، انتخابگر مرجع و دیالوگ تخصیص بازسازی شدند؛ بیلد خروجی جداگانه ۰ خطا/هشدار، ۹۳ تست موفق؛ بازبینی Desktop طبق درخواست کاربر انجام نشد.
- 2026-12-22: منابع محلی Visibility در پنج نمای Inventory برای رفع XDG اصلاح شدند؛ بیلد UI صفر خطا/هشدار.
- 2026-12-22: درخواست اجرای Stage 4 طبق Agent دریافت شد؛ دروازهٔ v2.3 تأیید است و برنامهٔ v0.1 و نوع افزایش موجودی قلم موجود برای تأیید عرضه شد.
- 2026-12-22: B07..09 قطعی؛ CAT-D10 تطبیق شد (`Unspecified` همان Flat)؛ تست Core موفق.
- 2026-12-22: پرامپت ۱ و Gate 1 کاتالوگ کامل شد؛ D13/14 مصوب، ProductProfile/variant و فیکساتور، تشخیص تکرار و Money ریالی پیاده شد؛ ۷۴ تست Core و ۱۵ تست Application موفق، بیلد بدون خطا/هشدار.
- Stage 0 برای `TRS-01` و `ACC-01` تکمیل شد؛ ADR-01..04 و تمام تصمیم‌های `TRS-D01..08` و `ACC-D01..09` قفل شدند.
- 2026-12-22: پرامپت ۲ و Gate 1 انبار تکمیل شد؛ INV-D11/12 مصوب، Money ریالی و تبدیل سازگار تومان پیاده شد؛ 76 تست Core و 15 تست Application موفق، بیلد بدون خطا/هشدار.
- 2026-12-22: Stage 2A CAT v0.1 و INV v0.5 مصوب؛ Stage 2B قراردادهای مرجع، کاتالوگ، پیش‌نویس، ثبت اتمیک و فهرست ترکیبی پیاده شد. 76 تست Core، 17 تست Application، build صفر خطا/هشدار؛ 102 قرارداد در رادار.
- 2026-12-22: طرح v2.3 مصوب در محدودهٔ مستقل؛ پرچم مبدأ، تأیید حذف و بازیابی خودکار آخرین بسته قطعی. کاربر ورود به Stage 4 را صریحاً خواست؛ برنامهٔ اجرا v0.1 در انتظار تأیید و تعیین نوع افزایش موجودیِ قلم موجود است. Stage 5 قفل است.

## ۳. بازبینی فرایند
- نقشهٔ `architecture/SOLUTION_MAP.md` با پروژه‌ها و ارجاع‌های موجود تطبیق داده شد؛ `Core.UnitTests` در فایل Solution ثبت نشده است.
- نقشهٔ `feature_map.md` از اولین پیاده‌سازی ساخته و برای تکمیل فیچر راستی‌آزمایی می‌شود. برای `AIF-01` ابتدا Thought Intake و مرزهای Core ثبت می‌شوند.
- مرحلهٔ ۲ به طراحی فرایند (۲A) و ساخت Application (۲B) تقسیم شد. روال گفت‌وگو و تأیید در `architecture/STAGE_DECISIONS.md` برای ۲A، ۳، ۴ و ۵ اجباری است.
- Core.SharedKernel، Core.Treasury و Core.Accounting در Stage 1 پیاده‌سازی و تست شدند؛ برش Onboarding برای Treasury و Accounting در Application پیاده شده است.

### آخرین وضعیت
- 2026-12-21: Stage 4 PLT-01 با قراردادهای `application_workflows.md v0.3` بازطراحی شد؛ UI چندانباره/چندحسابی و گزارش صریح شکاف قرارداد در `ui_delivery.md` ثبت شد. UI Sign-Off هنوز باز است.
- 2026-12-21: Stage 4 برای PLT-01 اجرا شد؛ پنجره‌ی Bootstrap، انتخاب fragrance.db، ورود PIN، onboarding چهارمرحله‌ای و handoff به Shell پیاده‌سازی شد. UI Sign-Off هنوز پس از بازبینی بصری کاربر باز است.
- `ACC-01`، `Core.Accounting` و `Core.Platform` در Stage 1 پیاده‌سازی و تست شدند؛ workflowهای `PLT-01` تأیید و Application آن در Stage 2B پیاده/تست شد.
- آخرین تکمیل Core.Accounting: زیرحساب خزانه، معکوس/تعدیل سند، گزارش سود و قرارداد Auto-Posting؛ تست‌های Core حسابداری پاس شدند.
- برش مستقل Onboarding برای `TRS-01` و `ACC-01` و Application مربوط به `PLT-01` در Stage 2B پیاده و تست شده‌اند؛ UI Platform در Stage 4 و Infrastructure در انتظار UI Sign-Off است.
- ممیزی Stage 1 در 2026-12-19 برای SharedKernel، Treasury و Accounting موفق شد: قراردادهای ID/Money، استقلال Coreها، تست‌های واحد و build کل Solution بدون خطا/هشدار تأیید شد.
- 2026-12-21: Stage 4 correction applied: Login and Onboarding are separate windows; + actions use labeled centered modals; finance toggles are independent with explicit default-cashbox fallback. UI Sign-Off remains pending.
- 2026-12-21: Stage 4 visual refinement applied: active step styling, centered section headings, modal scrim, finance checkbox/card styling, and confirmed 4–6 digit admin PIN.
- 2026-12-21: PLT-01 visual hierarchy refinements completed; build passed with 0 warnings/errors.
- 2026-12-21: Repaired Platform UI text encoding; Persian labels restored and verified by source scan.
- 2026-12-21: Feature status audit: CAT-01 awaits Stage 2A; INV-01 is at Stage 3 (v0.4 scope); TRS-01/ACC-01 have onboarding-only Stage 2B delivery; AIF-01/COM-01/COM-02 and Wave 2 remain at Stage 0 or not started. PLT-01 UI Sign-Off remains pending.
