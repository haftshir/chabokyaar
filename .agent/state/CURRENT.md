# CURRENT STATE — وضعیت لحظه‌ای پروژه (Hot Context)

> این فایل نقطهٔ شروع ایجنت است. مسیر مرحله‌ها را از `AGENTS.md` ریشهٔ پروژه بخوان. پس از هر تسک این فایل را به‌روز کن و زیر ۴۰ خط نگه دار.

## ۱. موقعیت فعال
- **مرحله:** `Stage 4 — UI + InMemory` برای دامنهٔ `Core.Platform`، در حال تکمیل و بازبینی.
- **Feature فعال:** `PLT-01` — افتتاح نرم‌افزار، Onboarding و احراز هویت (`Core.Platform`).
- **دامنهٔ فعال:** `Core.Platform`.
- **مسیر نیازمندی‌ها:** [تصمیم‌نامهٔ Platform](../blueprint/cores/Core.Platform.md) و [نقشهٔ دامنه‌ها](../blueprint/SYSTEM_DOMAINS_MAP.md).
- **زمینهٔ موقتاً کنار گذاشته‌شده:** `INV-01` در Stage 3، [پیش‌نویس طراحی v1](../blueprint/features/inventory/ui_ux_design.md) در انتظار پاسخ‌های گام انبار، نمای نخست و ادامهٔ شمارش است. تأیید طرح و UI Sign-Off ثبت نشده‌اند؛ [Application مصوب v0.4](../blueprint/features/inventory/application_workflows.md) آماده است؛ آستانه، اتصال Catalog و ذخیرهٔ واقعی خارج از آن محدوده‌اند.
- **زمینهٔ تکمیل‌شده:** Core و Application برای `PLT-01` پیاده و تست شده‌اند؛ طراحی UI تأیید و پیاده‌سازی Stage 4 آغاز شده است. Infrastructure در انتظار UI Sign-Off است.

## ۲. اقدام بعدی
- Stage 0 برای `TRS-01` و `ACC-01` تکمیل شد؛ ADR-01..04 و تمام تصمیم‌های `TRS-D01..08` و `ACC-D01..09` قفل شدند.
- گام فعلی: تکمیل موارد باقی‌ماندهٔ UI در `ui_delivery.md` و بازبینی بصری کاربر؛ UI Sign-Off هنوز ثبت نشده است.
- مایعات در نوع «وزنی» با میلی‌لیتر و گرد کردن تا سه اعشار ثبت می‌شوند. اثر بر مدل `Counted/Weighed` انبار هنگام طراحی اتصال بررسی شود.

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
