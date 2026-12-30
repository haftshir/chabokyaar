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
2026-12-25 — مدیریت انبار با پوستهٔ ChabokUI، کشوی تعریف و ویرایش و مودال انبارهای پیش‌فرض بازسازی شد.
2026-12-25 — اتصال ورودی‌های فرم‌های انبار به جایگاه `FormField.Field` اصلاح شد و بررسی زمان اجرای فرم‌ها به چک‌لیست UI اضافه شد.
2026-12-26 — گام ۴ ChabokUI: کاتالوگ مونتاژ، قواعد Stage 2/3A/3B و ممیزی XAML مسیر ماژول‌ها ثبت و اعتبارسنجی شدند.
2026-12-26 — TRS-01: حفظ مانده در ویرایش صندوق و بانک و ثبت اتمیک سند معکوس برای عبور به Commerce اصلاح و تست شد.
2026-12-26 — Commerce: دامنهٔ فعال به Stage 0 برای ثبت افکار در تصمیم‌نامهٔ Core.Commerce منتقل شد.
2026-12-26 — Commerce: طرف‌حساب مشترک، فروش رهگذر بدون نسیه، و گردش عطر گرمی سفارشی و پیش‌ساخته در Stage 0 ثبت شدند.
2026-12-26 — Commerce: نرخ روز فرمول، انتخاب کیفیت، طرف‌حساب عمومی رهگذر، تخفیف و مالیات فروش و تعویق هزینهٔ ارسال و بسته‌بندی ثبت شدند.
2026-12-26 — Commerce: پیش‌نویس و خروج قلم آماده قطعی شدند؛ امکان فروش بر اساس ظرفیت، غلظت و تعداد برای تأیید ثبت شد.
2026-12-26 — Commerce: کنترل موجودی بر اساس نیاز ردیف و حفظ نام‌های مصوب غلظت در Stage 0 قطعی شد.
2026-12-26 — Commerce: رتبه‌بندی کیفیت اسانس از A++ تا C برای انتخاب پیش‌فرض ثبت شد و COM-D04 بسته شد.
2026-12-26 — Commerce: با بسته‌شدن COM-D01..06، وضعیت فعال از Stage 0 به Stage 1 منتقل شد.
2026-12-26 — Commerce: Stage 1 مدل فاکتور و قواعد قیمت و موجودی عطر تکمیل شد؛ ۹۷ تست Core پاس شد.
2026-12-26 — Commerce: فیچر COM-02 وارد Stage 2 شد؛ گام ۲.۱ هم‌ترازی صفحات و مودال‌هاست.
2026-12-26 — Commerce: مشخصات برش تاریخچهٔ خرید و فروش COM-02 و مودال انتخاب شخص برای تأیید Gate 2 آماده شد.
2026-12-26 — Commerce: تأیید برش تاریخچهٔ COM-02 ثبت شد؛ Stage 3A با ۵۰ تست موفق تکمیل و Stage 3B آماده شد.
2026-12-26 — Commerce: رابط WPF تاریخچهٔ COM-02 و مودال انتخاب شخص ساخته و آزموده شدند؛ در انتظار UI Sign-Off.
- [2026-12-26] COM-02 Sales POS Stage 3A completed (atomic Commerce-Inventory-Treasury-Accounting orchestrator, 55 Application tests & 97 Core tests passing).

- `2026-12-27`: پیاده‌سازی Stage 3B برش ثبت فاکتور فروش (`COM-02 Sales POS`: صفحهٔ `SalesInvoiceView` + ۶ مودال مستقل + DI در `CommerceModule`) با موفقیت `verify-chabok-ui.py` و بیلد `0 Error, 0 Warning`.
- `2026-12-27`: تکمیل Stage 1 `Core.Commerce` برای خرید (`PurchaseSettlement`، `AddPurchaseLine`) و مرجوعی کامل/جزئی (`InvoiceReturn`) با ۵ تست جدید (مجموع ۱۰۲ تست موفق `Core.UnitTests`).

- 2026-12-27 | COM-02 Purchase & Return | Stage 2 Approved + Stage 3A Complete (61/61 Application.UnitTests passing, 0 Warning, 223 contracts synced)

- **2026-12-28:** تکمیل Stage 1 برای `Core.AiFragrance` (تبدیل Schema به Domain Entities/Value Objects با `decimal` و اتصال به `Core.SharedKernel`؛ ۱۰۸ تست `Core.UnitTests` با `0 Error, 0 Warning` پاس شد).
- **2026-12-30:** تأیید Gate 2 (`Spec Approval`) برای `AIF-01` (آتلیهٔ رایحه — ۷ صفحهٔ مستقل + ۲ فرم `Modal/Drawer`) ثبت شد؛ پروژه در ابتدای `Stage 3A` متوقف و آمادهٔ شروع کدنویسی لایهٔ Application است.
- **2026-12-30:** تکمیل Stage 3A برای `AIF-01` (۱۲ Query + ۴ Command اتمیک + مخازن `InMemory` فارسی + پل همگام‌سازی فرمول با `Commerce`؛ ۶۷/۶۷ تست `Application.UnitTests` با `0 Error, 0 Warning` پاس شد و رادار قراردادها سینک گردید).

- **2026-12-30:** تکمیل Stage 3B برای `AIF-01` (۴ کامپوننت جدید ChabokUI + ۷ صفحه مستقل ۱به‌۱ + ۲ فرم `Modal/Drawer` + ثبت `AiFragranceModule`؛ `verify-chabok-ui.py` و `dotnet build Chabokyaar.UI` با `0 Error, 0 Warning` پاس شد).
- **2026-12-30:** تکمیل Stage 3A گزارش ارزش جایگزینی `INV-01` با تفکیک انبار و تخمین فروش ۲۵٪؛ ۶۹ تست Application موفق و Stage 3B رابط کاربری در انتظار است.
- **2026-12-30:** تکمیل Stage 3B گزارش ارزش جایگزینی `INV-01` با پوستهٔ داشبورد و کارت انبارها؛ ممیزی UI و بیلد با صفر خطا و هشدار موفق، در انتظار بازبینی کاربر.
- **2026-12-30:** تغییر تمرکز فعال به توسعهٔ `TRS-01` در Stage 3B؛ پیش‌نیازهای Application موکول‌شده برای برش‌های خزانه باید بررسی شوند.
- **2026-12-30:** آغاز Stage 0 بازطراحی یکپارچهٔ مالی و حسابداری؛ ثبت نیازها و تصمیم‌های باز Treasury و Accounting، با تعویق تغییر Commerce.
