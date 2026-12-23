# مشخصات یکپارچهٔ فیچرها (`.agent/blueprint/features/` — Precision Pipeline v2.1)

در معماری **Precision Pipeline v2.1**، طراحی هر فیچر جدید تنها در **یک فایل واحد و دقیق** نگهداری می‌شود:
- مسیر استاندارد: `.agent/blueprint/features/<FEATURE-ID>/spec.md`
- قالب اجباری: `.agent/blueprint/_templates/feature_spec.template.md`
- پلی‌بوک مرحلهٔ ۲: `.agent/playbooks/02_FEATURE_SPEC.md`

### قوانین کلیدی:
1. پیش از نوشتن `spec.md`، فهرست صفحات (`RouteKey`ها) و `Modal`های اختصاصی فیچر در ۵–۱۰ خط در چت با کاربر هم‌تراز می‌شود.
2. فایل `spec.md` باید شامل **جدول ۱به‌۱ (`RouteKey ⇄ ViewModel مستقل ⇄ View.xaml ⇄ Modal`)**، قراردادهای اتمیک `Application` و **موکاپ‌های ASCII** باشد و هم جدول و هم موکاپ باید در خودِ چت به کاربر نشان داده شوند (**Gate 2**).
3. پس از تأیید کاربر (`APPROVED`)، ساخت کد در دو نوبت مجزا اجرا می‌شود: ابتدا **`Stage 3A` (`03A_APPLICATION_BUILD.md`)** و در نوبت بعد **`Stage 3B` (`03B_UI_BUILD.md`)**.
*(فیچرهای قدیمی ساخته‌شده در نسخهٔ اول مانند `CAT-01`, `INV-01`, `PLT-01` که کدشان در Solution کامل است نیاز به بازنویسی اسناد گذشته ندارند).*
