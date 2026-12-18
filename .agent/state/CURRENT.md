# CURRENT STATE — وضعیت لحظه‌ای پروژه (Hot Context)

> این فایل نقطهٔ شروع ایجنت است. مسیر مرحله‌ها را از [روتر داخل .agent](../AGENTS.md) بخوان. پس از هر تسک این فایل را به‌روز کن و زیر ۴۰ خط نگه دار.

## ۱. موقعیت فعال
- **مرحله:** `Stage 3 — UI UX Creation` (آمادهٔ بررسی؛ Stage 2 تکمیل شد)
- **Feature فعال:** `PLT-01` — راه‌اندازی، ثبت‌نام و ورود `Core.Platform`.
- **دامنهٔ فعال:** `Core.Platform`.
- **مسیر نیازمندی‌ها:** `.agent/blueprint/features/platform-bootstrap/domain_rules.md` و `.agent/blueprint/features/platform-bootstrap/views_spec.md`؛ تصمیم‌نامهٔ هسته: `.agent/blueprint/cores/Core.Platform.md`.
- **UI UX Design Approval:** `[ ] NOT APPROVED` (طرح فیچر هنوز تهیه نشده)
- **UI Sign-Off:** `[ ] NOT APPROVED`

## ۲. اقدام بعدی
- قراردادها و Fakeهای راه‌اندازی، ویزارد و احراز هویت تکمیل شدند. ویزارد در همان اجرای برنامه از گام ناموفق ادامه پیدا می‌کند و حسابداری فقط دادهٔ نمونه دارد.
- بیلد Solution با ۰ خطا و ۰ هشدار؛ ۱۰ تست Application و ۲۲ تست Core پاس شدند. رادار ۲۸ قرارداد را ثبت کرد: `.agent/context/application-contracts.md`.
- طبق `playbooks/03_UI_UX_CREATION.md` مسیرهای موجود پوسته، راه‌اندازی، ویزارد و ورود را بررسی کن؛ پیشنهاد و تصمیم‌های باز را عرضه کن و طرح تأییدنشدهٔ `blueprint/features/platform-bootstrap/ui_ux_design.md` را برای بازبینی آماده کن. ساخت UI پس از تأیید طرح در Stage 4 انجام می‌شود.
