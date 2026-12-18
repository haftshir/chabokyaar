# CURRENT STATE — وضعیت لحظه‌ای پروژه (Hot Context)

> این فایل نقطهٔ شروع ایجنت است. مسیر مرحله‌ها را از [روتر داخل .agent](../AGENTS.md) بخوان. پس از هر تسک این فایل را به‌روز کن و زیر ۴۰ خط نگه دار.

## ۱. موقعیت فعال
- **مرحله:** `Stage 3 — UI UX Creation` (آمادهٔ گفت‌وگو؛ Application پیش از تعریف ۲A ساخته شد)
- **Feature فعال:** `PLT-01` — راه‌اندازی، ثبت‌نام و ورود `Core.Platform`.
- **دامنهٔ فعال:** `Core.Platform`.
- **مسیر نیازمندی‌ها:** `.agent/blueprint/features/platform-bootstrap/domain_rules.md` و `.agent/blueprint/features/platform-bootstrap/views_spec.md`؛ تصمیم‌نامهٔ هسته: `.agent/blueprint/cores/Core.Platform.md`.
- **UI UX Design Approval:** `[ ] NOT APPROVED` (طرح فیچر هنوز تهیه نشده)
- **UI Sign-Off:** `[ ] NOT APPROVED`

## ۲. اقدام بعدی
- قراردادها و Fakeهای راه‌اندازی، ویزارد و احراز هویت تکمیل شدند. ویزارد در همان اجرای برنامه از گام ناموفق ادامه پیدا می‌کند و حسابداری فقط دادهٔ نمونه دارد.
- بیلد Solution با ۰ خطا و ۰ هشدار؛ ۱۰ تست Application و ۲۲ تست Core پاس شدند. رادار ۲۸ قرارداد را ثبت کرد: `.agent/context/application-contracts.md`.
- طبق `playbooks/03_UI_UX_CREATION.md` مسیرهای پوسته، راه‌اندازی، ویزارد و ورود را بررسی کن؛ دربارهٔ تجربهٔ مطلوب از کاربر بپرس، خواستهٔ او را به رفتار قابل مشاهده تبدیل کن و تصمیم‌ها و طرح پیشنهادی را در `blueprint/features/platform-bootstrap/ui_ux_design.md` برای تأیید عرضه کن.

## ۳. بازبینی فرایند
- نقشهٔ `feature_map.md` از اولین پیاده‌سازی ساخته و برای تکمیل فیچر راستی‌آزمایی می‌شود. برای PLT-01، Core و Application موجود را هنگام آماده‌سازی نقشه ثبت کن و بخش‌های UI و زیرساخت را تا ساخت واقعی در انتظار بگذار.
- مرحلهٔ ۲ به طراحی فرایند (۲A) و ساخت Application (۲B) تقسیم شد. روال گفت‌وگو و تأیید در `architecture/STAGE_DECISIONS.md` برای ۲A، ۳، ۴ و ۵ اجباری است. برای PLT-01 تأیید گذشته‌ای برای ۲A ثبت نشده؛ هر بازگشت به ۲B از دروازهٔ ۲A می‌گذرد.
