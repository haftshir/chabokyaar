# CURRENT STATE — وضعیت لحظه‌ای پروژه (Hot Context)

> این فایل نقطهٔ شروع ایجنت است. پس از هر تسک آن را به‌روز کن و زیر ۴۰ خط نگه دار.

## ۱. موقعیت فعال
- **مرحله:** `STAGE 3 — AWAITING USER UI REVIEW & SIGN-OFF`
- **Feature فعال:** `PLT-01` — راه‌اندازی، ثبت‌نام و ورود `Core.Platform`.
- **دامنهٔ فعال:** `Core.Platform`.
- **مسیر نیازمندی‌ها:** `.agent/blueprint/features/platform-bootstrap/domain_rules.md` و `.agent/blueprint/features/platform-bootstrap/views_spec.md`؛ تصمیم‌نامهٔ هسته: `.agent/blueprint/cores/Core.Platform.md`.
- **UI Sign-Off:** `[ ] NOT APPROVED`

## ۲. اقدام بعدی
- رابط راه‌اندازی، انتخاب فایل، ویزارد چهارگامی، ورود، خروج و داشبورد به Handlerها و Fakeهای Application وصل شد. حسابداری فقط دادهٔ نمونه دارد.
- بیلد Solution با ۰ خطا و ۰ هشدار؛ ۱۰ تست Application و ۲۲ تست Core پاس شدند. کاتالوگ منابع همگام است.
- برای بررسی ویزارد: `dotnet run --project Chabokyaar.UI`. برای ورود نمونه: پس از `--` گزینهٔ `--registered-demo` و شناسهٔ `admin` با PIN نمونهٔ `1234`. برای بررسی انتخاب مرجع، گزینهٔ `--select-reference-demo` و مسیر نمونهٔ `C:\ChabokyaarDemo\fragrance.db`.
- گام بعد: بازبینی تعاملی و دریافت تأیید کاربر؛ Stage 4 تا آن زمان بسته است.
