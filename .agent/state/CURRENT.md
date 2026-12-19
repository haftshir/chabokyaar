# CURRENT STATE — وضعیت لحظه‌ای پروژه (Hot Context)

> این فایل نقطهٔ شروع ایجنت است. مسیر مرحله‌ها را از [روتر داخل .agent](../AGENTS.md) بخوان. پس از هر تسک این فایل را به‌روز کن و زیر ۴۰ خط نگه دار.

## ۱. موقعیت فعال
- **مرحله:** `Stage 1 — Core Coding`؛ Thought Intake برای Treasury و Accounting تکمیل و همهٔ تصمیم‌ها قفل شد.
- **Feature فعال:** `ACC-01` — کدینگ حساب‌ها و اسناد روزنامهٔ دوطرفه.
- **دامنهٔ فعال:** `Core.Accounting`.
- **مسیر نیازمندی‌ها:** [تصمیم‌نامهٔ Treasury](../blueprint/cores/Core.Treasury.md)، [تصمیم‌نامهٔ Accounting](../blueprint/cores/Core.Accounting.md) و [نقشهٔ دامنه‌ها](../blueprint/SYSTEM_DOMAINS_MAP.md).
- **زمینهٔ موقتاً کنار گذاشته‌شده:** `INV-01` در Stage 3، [پیش‌نویس طراحی v1](../blueprint/features/inventory/ui_ux_design.md) در انتظار پاسخ‌های گام انبار، نمای نخست و ادامهٔ شمارش است. تأیید طرح و UI Sign-Off ثبت نشده‌اند؛ [Application مصوب v0.4](../blueprint/features/inventory/application_workflows.md) آماده است؛ آستانه، اتصال Catalog و ذخیرهٔ واقعی خارج از آن محدوده‌اند.
- **زمینهٔ متوقف‌شده:** `PLT-01` در Stage 3؛ ادامهٔ طراحی گام انبار به گردش تعریف چند انبار و انتخاب پیش‌فرض عمومی و خرید در تنظیمات وابسته است.

## ۲. اقدام بعدی
- Stage 0 برای `TRS-01` و `ACC-01` تکمیل شد؛ ADR-01..04 و تمام تصمیم‌های `TRS-D01..08` و `ACC-D01..09` قفل شدند.
- گام بعد: طراحی Application Workflow برای `ACC-01` در Stage 2A.
- مایعات در نوع «وزنی» با میلی‌لیتر و گرد کردن تا سه اعشار ثبت می‌شوند. اثر بر مدل `Counted/Weighed` انبار هنگام طراحی اتصال بررسی شود.

## ۳. بازبینی فرایند
- نقشهٔ `feature_map.md` از اولین پیاده‌سازی ساخته و برای تکمیل فیچر راستی‌آزمایی می‌شود. برای PLT-01، Core و Application موجود را هنگام آماده‌سازی نقشه ثبت کن و بخش‌های UI و زیرساخت را تا ساخت واقعی در انتظار بگذار.
- مرحلهٔ ۲ به طراحی فرایند (۲A) و ساخت Application (۲B) تقسیم شد. روال گفت‌وگو و تأیید در `architecture/STAGE_DECISIONS.md` برای ۲A، ۳، ۴ و ۵ اجباری است. برای PLT-01 تأیید گذشته‌ای برای ۲A ثبت نشده؛ هر بازگشت به ۲B از دروازهٔ ۲A می‌گذرد.
- Core.SharedKernel، Core.Treasury و Core.Accounting در Stage 1 پیاده‌سازی و تست شدند؛ نقشهٔ `ACC-01` ثبت شد و هیچ کد Application/UI/Infrastructure اضافه نشد.

### آخرین وضعیت
- `ACC-01` و `Core.Accounting` در Stage 1 پیاده‌سازی و تست شدند؛ گام بعد طراحی Application Workflow در Stage 2A است.
- آخرین تکمیل Core.Accounting: زیرحساب خزانه، معکوس/تعدیل سند، گزارش سود و قرارداد Auto-Posting؛ تست‌های Core حسابداری پاس شدند.
- ممیزی Stage 1 در 2026-12-19 برای SharedKernel، Treasury و Accounting موفق شد: قراردادهای ID/Money، استقلال Coreها، تست‌های واحد و build کل Solution بدون خطا/هشدار تأیید شد.
