# CURRENT STATE — وضعیت لحظه‌ای پروژه (Hot Context)

> این فایل نقطهٔ شروع ایجنت است. پس از هر تسک آن را به‌روز کن و زیر ۴۰ خط نگه دار.

## ۱. موقعیت فعال
- **مرحله:** `Stage 3 — UI_VIEWS` (آمادهٔ شروع؛ Stage 2 تکمیل شد)
- **Feature فعال:** `PLT-01` — راه‌اندازی، ثبت‌نام و ورود `Core.Platform`.
- **دامنهٔ فعال:** `Core.Platform`.
- **مسیر نیازمندی‌ها:** `.agent/blueprint/features/platform-bootstrap/domain_rules.md` و `.agent/blueprint/features/platform-bootstrap/views_spec.md`؛ تصمیم‌نامهٔ هسته: `.agent/blueprint/cores/Core.Platform.md`.
- **UI Sign-Off:** `[ ] NOT APPROVED`

## ۲. اقدام بعدی
- قراردادها و Fakeهای راه‌اندازی، ویزارد و احراز هویت تکمیل شدند. ویزارد در همان اجرای برنامه از گام ناموفق ادامه پیدا می‌کند و حسابداری فقط دادهٔ نمونه دارد.
- بیلد Solution با ۰ خطا و ۰ هشدار؛ ۱۰ تست Application و ۲۲ تست Core پاس شدند. رادار ۲۸ قرارداد را ثبت کرد: `.agent/context/application-contracts.md`.
- در نوبت UI، پلی‌بوک Stage 3 و مشخصات نماها را بخوان و رابط را به Handlerها و Fakeهای Application وصل کن. UI هنوز پیاده‌سازی یا تأیید نشده است.
