# پلی‌بوک مرحله ۳: ساخت و اصلاح یکپارچهٔ فیچر (`03_UNIFIED_BUILD.md`)

> **محدودهٔ اعمال هم‌زمان:** `Chabokyaar.Application` (+ `InMemory` Fakes + `Application.UnitTests`) **و** `Chabokyaar.UI` (WPF .NET 9 Views, ViewModels, Module Registration).
> **پیش‌شرط ورود:** تیک خوردن `★ ۲. Spec Approval` در `.agent/state/FEATURES.md` و وضعیت `APPROVED` در `.agent/blueprint/features/<feat>/spec.md`.
> **مزیت طلایی این مرحله (Zero Contract-Gap Lockout!):** تو در این مرحله مالک هم‌زمان Application و UI هستی! اگر حین ساخت UI یا هنگام اعمال بازخورد کاربر متوجه شدی یک `DTO` فیلدی کم دارد، یک `Query` فیلتر جدیدی می‌خواهد، یا یک `Command` و `InMemory` Fake باید اصلاح شود، **اجازه و وظیفه داری درجا هر دو لایه را با هم اصلاح کنی!** تنها خط قرمز که نیاز به پرسش از کاربر دارد، تغییر قوانین بنیادی `Core.*` یا نقض مرز مالکیت دامنه‌هاست.

---

## ۱. ورودی‌های مطالعه پیش از کدنویسی
فقط این منابع هدفمند را بخوان (منابع خام XAML در `Chabokyaar.UI/Resources/**` را هرگز باز نکن!):
1. `.agent/blueprint/features/<feat>/spec.md` (نقشهٔ مصوب فیچر)
2. `.agent/context/application-contracts.md` (رادار قراردادهای فعلی در کد)
3. `.agent/profile/resources-catalog.md` و `.agent/profile/wpf-shell-guide.md` (کلیدهای مجاز توکن‌ها، کامپوننت‌ها و ثبت ماژول)

---

## ۲. گام اول ساخت: لایهٔ `Chabokyaar.Application` و `InMemory`

1. **الگوی CQRS سازگار با پوسته:**
   - پیاده‌سازی دقیق `ICommandHandler<TCommand, TResult>` و `IQueryHandler<TQuery, TResult>` با پشتیبانی از `CancellationToken`.
   - نام‌گذاری استاندارد برای تشخیص خودکار توسط اسکریپت رادار: پسوندهای `Command`، `Query`، و برای خروجی‌ها `Dto` / `Result` / `Summary` / `ReadModel` (به صورت `public sealed record`).
2. **صفر محاسبهٔ تجاری در UI:**
   - هرگز Entityهای `Core.*` را مستقیم به UI برنگردان. تمام جمع‌ها، مانده‌ها، تخفیف‌ها، تبدیل نمایش و شمارنده‌های KPI را در Core/Application حساب کن و آماده در فیلدهای `DTO` بگذار.
   - پارامترهای جستجو (`string? SearchTerm = null`)، فیلترها و صفحه‌بندی را طبق `spec.md` در Queryها قرار بده.
3. **آداپتورهای حافظهٔ زنده (`Singleton InMemory Fakes`):**
   - در `Chabokyaar.Application/Modules/<Module>/Fakes/` برای پورت‌های جدید `InMemory...Repository` بساز و به صورت **Singleton** (با `lock` یا کالکشن ایمن) در `AddChabokyaarInMemoryFakes()` ثبت کن تا هر ثبت/ویرایش کاربر در UI بلافاصله در جداول و صفحات دیگر منعکس شود!
   - ۵ تا ۸ رکورد دادهٔ اولیهٔ واقع‌گرایانهٔ فارسی (`SeedData`) مرتبط با کسب‌وکار عطر/فروشگاه قرار بده (و حالت اجرای خالی `--empty` پوسته را هم در صورت وجود قراردادش حفظ کن).
   - **ممنوعیت `NoOp` فریبنده:** اگر دامنهٔ همسایه‌ای هنوز ساخته نشده، هرگز آداپتور دروغین که تظاهر به ثبت سند در دامنهٔ دیگر می‌کند نساز.
4. **تست هدفمند Application و همگام‌سازی رادار:**
   - تست‌های واحد سناریوهای اصلی و شکست‌های مهم را در `tests/Chabokyaar.Application.UnitTests` بنویس و اجرا کن:
     ```bash
     dotnet test tests/Chabokyaar.Application.UnitTests/Chabokyaar.Application.UnitTests.csproj -nologo
     python .agent/scripts/sync-app-contracts.py
     ```

---

## ۳. گام دوم ساخت (در همان حرکت!): لایهٔ `Chabokyaar.UI` (WPF .NET 9)

### ۳.۱ قوانین سخت‌افزاری سیستم طراحی و نوروساینس UI
- **صفر رنگ `#Hex` خام:** تمام رنگ‌ها، فونت‌ها و سایه‌ها الزاماً با `{DynamicResource <Key>}` از `resources-catalog.md` خوانده شوند (`Bg`, `Surface`, `Surface2`, `Border`, `Text`, `Text2`, `Text3`, `Accent`, `Success/Warn/Danger/Info`, `Shadow.Sm/Md`). کارت تودرتو (`Card` داخل `Card`) ممنوع است.
- **تایپوگرافی فارسی و اعداد مالی هم‌عرض (`Tabular`):**
  - فونت پایه `14px` (`Font.Size.Base`)؛ **هر سایز فونت زیر `12px` اکیداً ممنوع است**.
  - تراز متن فارسی `Right`؛ فیلدهای فنی لاتین صریحاً `FlowDirection="LeftToRight"`.
  - تمام مبالغ، موجودی‌ها، وزن‌ها و ستون‌های عددی جدول الزاماً استایل **`Style="{StaticResource Text.TabularNumber}"`** + مبدل ارقام فارسی و جداکنندهٔ هزارگان داشته باشند و واحد سنجش («تومان»، «ریال»، «گرم»، «میلی‌لیتر»، «عدد») با `Font.Size.Xs` و رنگ `Text3` کنارشان باشد.
- **قانون ۱ قهرمان (`Von Restorff`) و شبکهٔ `4/8px`:**
  - در هر صفحه یا دیالوگ فعال **حداکثر ۱ دکمه** استایل `Button.Primary` بگیرد! بقیه `Button.Secondary`، `Button.Ghost` یا `Button.Icon` (با `ToolTip` فارسی). دکمهٔ حذف در صفحات `BtnDangerOutline` با فاصلهٔ ایمن از ذخیره.
  - تمام `Margin` و `Padding`ها مضرب ۴ یا ۸ باشند؛ ارتفاع کنترل‌های ورودی و دکمه‌های اصلی حداقل `40px`.

### ۳.۲ ارگونومی، کامپوننت‌های پوسته و ۴ وضعیت اجباری
- از کامپوننت‌های بومی پوسته استفاده کن: `<comp:FormField>` (اعتبارسنجی مؤدبانه فقط در `LostFocus` یا Submit، نه در تایپ اول!)، `<comp:PersianDatePicker>`، `<comp:EmptyStateView>`، `GridHost` + `GridBase` و جستجوی متصل به `Debouncer` (`280ms`).
- ارث‌بری ViewModel صفحه از `PageViewModelBase` و اجرای عملیات Async با `RunSafeAsync(...)`.
- پوشش کامل **۴ وضعیت در XAML**: `IsBusy` (اسکلتون)، `IsEmpty` (`EmptyStateView` با دکمهٔ اقدام)، `HasError` (بنر سه‌بخشی + تلاش مجدد) و `Loaded`.
- پیاده‌سازی ارگونومی الگوی انتخاب‌شده در `spec.md` (فوکوس اولیه، `Enter`/`Esc` در Modal/Drawer، پیاده‌سازی `IDirtyState` برای فرم‌های ویرایشی، `IToastService` برای عملیات کم‌خطر و `IConfirmationService` برای عملیات قطعی/پرخطر).
- ساخت `<PageName>ViewModel.DesignData.cs` و ثبت تمیز صفحه در `IUIModule` / `IPageRegistry` بخش مربوطه (بدون دستکاری غیراصولی `MainViewModel` یا شکستن سقف ۵ ماژول سایدبار).

---

## ۴. حلقهٔ بازخورد فوق‌سریع کاربر و دروازهٔ ۳ (`Gate 3: UI Sign-Off`)

1. **راستی‌آزمایی نهایی پیش از تحویل به کاربر:**
   - اگر منبعی به `Chabokyaar.UI/Resources/**` اضافه شد: `python .agent/scripts/sync-resources-catalog.py`
   - اگر قراردادی در `Application` تغییر کرد: `python .agent/scripts/sync-app-contracts.py`
   - بیلد و تست پروژه‌های درگیر با **`0 Error(s), 0 Warning(s)`**:
     ```bash
     dotnet build Chabokyaar.UI/Chabokyaar.UI.csproj -nologo
     dotnet test tests/Chabokyaar.Application.UnitTests/Chabokyaar.Application.UnitTests.csproj -nologo
     ```
2. **تحویل برای تست دسکتاپ:**
   - وضعیت `CURRENT.md` را روی `STAGE 3 — AWAITING USER UI REVIEW & SIGN-OFF` بگذار و مسیر تست سریع در برنامه (با دادهٔ نمونهٔ InMemory) را در ۳ خط به کاربر بگو.
3. **هنگام دریافت بازخورد یا تغییر از کاربر:**
   - مستقیم تغییرات UI و هر تغییر لازم در DTO/Query/Command/InMemory را در همان نوبت اعمال کن، یک خط خلاصهٔ تصمیم جدید را به انتهای `spec.md` اضافه کن و بیلد تمیز تحویل بده (هرگز کاربر را در چرخهٔ تأیید اسناد متوقف نکن!).
4. **ثبت `UI Sign-Off`:**
   - به محض اینکه کاربر نسخهٔ اجرایی را تأیید کرد (**«تأیید شد»**)، ستون `۳. Unified Build` و ستون **`★ ۳. UI Sign-Off`** را در `.agent/state/FEATURES.md` تیک `[x]` بزن و `CURRENT.md` را برای فیچر بعدی (طبق `ROADMAP.md`) یا در صورت درخواست صریح کاربر برای Stage 4 آماده کن.
