# HISTORY — لاگ تک‌خطی رویدادهای کلیدی پروژه (`Append-Only — Never Read in Full`)

- `2026-12-19` | `Stage 1` | تکمیل و ممیزی موفق `Core.SharedKernel`، `Core.Treasury` و `Core.Accounting` با بیلد صفر خطا/هشدار.
- `2026-12-21` | `PLT-01` | تکمیل `Core.Platform`، Application Onboarding (شامل برش خزانه و حسابداری) و ساخت پنجره‌های Login/Onboarding در `Chabokyaar.UI`.
- `2026-12-22` | `CAT-01 & INV-01` | تکمیل `Core.Catalog` و `Core.Inventory`، ساخت کامل Application + InMemory و صفحات کاتالوگ، ثبت گروهی، مدیریت موجودی و انبارگردانی (`UI Sign-Off` برش‌های پایه ثبت شد).
- `2026-12-23` | `INV-01` | تکمیل Application و UI کاردکس مستقل کالا، سند معکوس انتقال، گزارش ارزش جایگزینی و هشدار کم‌موجودی Hub (۱۰۸ تست سبز، ۱۲۷ قرارداد در رادار).
- `2026-12-23` | `ARCH-V2` | مهاجرت کامل معماری ایجنت به **Turbo Pipeline v2 (۴ مرحله‌ای)**: ادغام طراحی Workflow+UX در یک `spec.md`، ادغام ساخت و اصلاح هم‌زمان Application+UI در Stage 3، افزودن `UX_DECISION_ENGINE.md` و `ROADMAP.md` و حذف کامل بوروکراسی اسناد قدیمی.
- `2026-12-24` | `ARCH-V2.1` | ارتقا به **Precision Pipeline v2.1**: هم‌ترازی صفحات پیش از `spec.md`، نمایش اجباری جدول ۱به‌۱ MVVM و موکاپ در چت (Gate 2)، تفکیک ساخت به دو نوبت `Stage 3A` (Application اتمیک + تست) و `Stage 3B` (WPF UI مستقل ۱به‌۱ بدون `*Session` و بدون ارث‌بری ViewModelها) و ممنوعیت بیلد هم‌زمان `dotnet`.
- `2026-12-24` | `TRS-01` | تأیید Gate 2 و شروع Stage 3A؛ قراردادهای خزانه، InMemory Snapshot و تست‌های Rollback در Application اضافه شد.
2026-12-24 — TRS-01 Stage 3B UI صفحات، ViewModelهای مستقل و Modalهای خزانه ساخته و build/test موفق شد.
2026-12-25 — ChabokUI گام ۱: قراردادهای صفحه‌بندی، ناوبری تایپ‌شده، میزبان مرکزی تعامل و توکن‌های معنایی به پوسته اضافه شدند.
2026-12-25 — ChabokUI: مبدل `BoolToVis` در میزبان تعامل و نمای تغییرات ذخیره‌نشده محلی شد تا طراح XAML مستقل از پنجرهٔ اصلی آن را پیدا کند.
2026-12-25 — ChabokUI گام ۲: کامپوننت‌های نمایش، بازخورد، فرم، انتخابگر، هدر و صفحه‌بندی به پوستهٔ WPF اضافه شدند.
2026-12-25 — ChabokUI گام ۳: چهار پوستهٔ استاندارد صفحه و ظرف فرم مودال/کشو به WPF اضافه شدند.
