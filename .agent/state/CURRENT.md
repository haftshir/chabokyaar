# CURRENT STATE — وضعیت لحظه‌ای پروژه (Hot Context)

> این فایل نقطهٔ شروع ایجنت است. مسیر مرحله‌ها را از [روتر داخل .agent](../AGENTS.md) بخوان. پس از هر تسک این فایل را به‌روز کن و زیر ۴۰ خط نگه دار.

## ۱. موقعیت فعال
- **مرحله:** `Stage 0 — Thought Intake` برای دامنهٔ `Core.Platform`.
- **Feature فعال:** `PLT-01` — افتتاح نرم‌افزار، Onboarding و احراز هویت (`Core.Platform`).
- **دامنهٔ فعال:** `Core.Platform`.
- **مسیر نیازمندی‌ها:** [تصمیم‌نامهٔ Platform](../blueprint/cores/Core.Platform.md) و [نقشهٔ دامنه‌ها](../blueprint/SYSTEM_DOMAINS_MAP.md).
- **زمینهٔ موقتاً کنار گذاشته‌شده:** `INV-01` در Stage 3، [پیش‌نویس طراحی v1](../blueprint/features/inventory/ui_ux_design.md) در انتظار پاسخ‌های گام انبار، نمای نخست و ادامهٔ شمارش است. تأیید طرح و UI Sign-Off ثبت نشده‌اند؛ [Application مصوب v0.4](../blueprint/features/inventory/application_workflows.md) آماده است؛ آستانه، اتصال Catalog و ذخیرهٔ واقعی خارج از آن محدوده‌اند.
- **زمینهٔ حذف‌شده:** کدهای Core/Application/UI و تست‌های `PLT-01` حذف شدند؛ Blueprintهای Platform برای بازطراحی بعدی باقی مانده‌اند.

## ۲. اقدام بعدی
- Stage 0 برای `TRS-01` و `ACC-01` تکمیل شد؛ ADR-01..04 و تمام تصمیم‌های `TRS-D01..08` و `ACC-D01..09` قفل شدند.
- گام بعد: تصمیم‌گیری دربارهٔ `PLT-D06..D11` و `PLT-D14..D15` و تأیید نسخهٔ پیش‌نویس Stage 2A برای `PLT-01`؛ قراردادها می‌توانند موازی آماده شوند اما تکمیل عمودی Onboarding تا حل وابستگی همسایه‌ها متوقف است.
- مایعات در نوع «وزنی» با میلی‌لیتر و گرد کردن تا سه اعشار ثبت می‌شوند. اثر بر مدل `Counted/Weighed` انبار هنگام طراحی اتصال بررسی شود.

## ۳. بازبینی فرایند
- نقشهٔ `feature_map.md` از اولین پیاده‌سازی ساخته و برای تکمیل فیچر راستی‌آزمایی می‌شود. برای `AIF-01` ابتدا Thought Intake و مرزهای Core ثبت می‌شوند.
- مرحلهٔ ۲ به طراحی فرایند (۲A) و ساخت Application (۲B) تقسیم شد. روال گفت‌وگو و تأیید در `architecture/STAGE_DECISIONS.md` برای ۲A، ۳، ۴ و ۵ اجباری است.
- Core.SharedKernel، Core.Treasury و Core.Accounting در Stage 1 پیاده‌سازی و تست شدند؛ نقشهٔ `ACC-01` ثبت شد و هیچ کد Application/UI/Infrastructure اضافه نشد.

### آخرین وضعیت
- `ACC-01` و `Core.Accounting` در Stage 1 پیاده‌سازی و تست شدند؛ کار فعال اکنون Thought Intake برای `Core.Platform` است.
- آخرین تکمیل Core.Accounting: زیرحساب خزانه، معکوس/تعدیل سند، گزارش سود و قرارداد Auto-Posting؛ تست‌های Core حسابداری پاس شدند.
- برش مستقل Onboarding برای `TRS-01` و `ACC-01` در Stage 2B پیاده و تست شد؛ `UI` و `Infrastructure` هنوز شروع نشده‌اند و تمرکز فعال پروژه همچنان `Core.Platform` در Stage 0 است.
- ممیزی Stage 1 در 2026-12-19 برای SharedKernel، Treasury و Accounting موفق شد: قراردادهای ID/Money، استقلال Coreها، تست‌های واحد و build کل Solution بدون خطا/هشدار تأیید شد.
