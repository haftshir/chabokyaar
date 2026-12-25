# پلی‌بوک مرحله ۳B: ساخت استاندارد و ماژولار صفحات WPF (`03B_UI_BUILD.md`)

> 🛑 **پیش‌نیاز ورود:** لایهٔ `Chabokyaar.Application`، آداپتورهای `InMemory`، تست‌های واحد و رادار `.agent/context/application-contracts.md` در **Stage 3A** کامل و سبز شده باشند (`[x]` در `FEATURES.md`).
> در این نوبت، تمام بودجهٔ توجه و توکن خود را صرف ساختن یک رابط کاربری دسکتاپ **در سطح استاندارد طلایی پوستهٔ چابک‌یار** کن — خوانا، خوش‌فرم، بدون میان‌برهای تنبلانه و کاملاً منطبق بر جدول ۱به‌۱ صفحات در `spec.md`.

---

## ۱. مطالعهٔ پیش‌نیاز پیش از نوشتن کد UI

پیش از نوشتن هر خط XAML، [کاتالوگ الزامی مونتاژ ChabokUI](../profile/chabok-ui-catalog.md) را بخوان. فایل‌های فیچر در `Views/{ModuleName}/` و `ViewModels/{ModuleName}/` قرار می‌گیرند.

فقط این منابع را بخوان (**هرگز فایل‌های خام `Chabokyaar.UI/Resources/**` را باز نکن!**):
1. `.agent/blueprint/features/<feat>/spec.md` (به‌ویژه **جدول ۱به‌۱ صفحات ⇄ ViewModelها** و موکاپ‌های تأییدشده).
2. `.agent/context/application-contracts.md` (امضای دقیق تمام `Commands`, `Queries` و `DTOs` ساخته‌شده در ۳A).
3. `.agent/profile/resources-catalog.md` (کلیدهای مجاز رنگ، فونت، استایل، آیکون و سایه) + `.agent/profile/wpf-shell-guide.md`.
4. کامپوننت‌های آماده در `Chabokyaar.UI/Views/Components/` و یک ماژول استاندارد قبلی پوسته برای رعایت دقیق الگوی `PageViewModelBase`.

---

## ۲. چهار خط قرمز مطلق معماری MVVM (تخلف = رد کامل کد!)

> ریشهٔ XAML هر صفحهٔ جدید ماژول باید یکی از چهار پوستهٔ `PagedDataPageShell`، `DashboardPageShell`، `DocumentWorkspaceShell` یا `SplitMasterDetailShell` از `Chabokyaar.UI.Views.Shells` باشد. چیدمان محتوا در Slotهای پوسته قرار می‌گیرد؛ چیدمان سطح صفحه با `Grid` یا `StackPanel` جداگانه پذیرفته نیست. فرم‌های مودال و کشو از `ModalDrawerFormShell` در میزبان مرکزی استفاده می‌کنند.

1. **قانون ۱به‌۱ واقعی View و ViewModel (`Zero God-ViewModel & Zero Dummy Subclassing`):**
   - هر `RouteKey` در جدول `spec.md` **باید کلاس ViewModel کاملاً مستقل خودش را در فایل جداگانهٔ `<PageName>ViewModel.cs` داشته باشد** که از `PageViewModelBase` یا پایهٔ استاندارد `PagedPageViewModelBase` ارث می‌برد و **فقط** پراپرتی‌ها، کوئری‌ها و فرمان‌های مربوط به همان صفحه را نگه می‌دارد!
   - 🚫 **اکیداً ممنوع:** اشتراک یک ViewModel بین چند View (که باعث کرش `PageRegistry` می‌شود).
   - 🚫 **اکیداً ممنوع:** ساختن یک `GodViewModel` بزرگ و ایجاد کلاس‌های ۲ خطی خالی که از آن ارث‌بری کنند (`public sealed class LedgerViewModel : GodTreasuryViewModel` ➔ **تخلف بحرانی معماری!**).
2. **تزریق مستقیم Handlerها در سازنده (`Zero Session / Service-Locator Wrapper`):**
   - هر ViewModel باید یک سازندهٔ بدون پارامتر (برای XAML Designer که `LoadDesignData()` را صدا می‌زند) و یک سازندهٔ DI با تزریق مستقیم اینترفیس‌های استاندارد (`IQueryHandler<TQuery, TResult>`, `ICommandHandler<TCommand, TResult>`, `INavigationService`, `IToastService`, `IConfirmationService`, `IModuleEventBus`) داشته باشد.
   - 🚫 **اکیداً ممنوع:** ساختن کلاس‌های واسط من‌درآوردی مثل `*Session` یا پاس دادن `IServiceProvider` به ViewModel برای دور زدن تزریق وابستگی شفاف!
3. **Modalها و فرم‌های اختصاصی تمیز + ایمنی نوعی `RelayCommand`:**
   - اگر دو موجودیت فیلدهای متفاوتی دارند (مثلاً «تعریف صندوق» در برابر «تعریف حساب بانکی» یا «کارتخوان»)، برای هرکدام فرم/Modal اختصاصی با فیلدها، برچسب‌ها و `AutomationProperties.Name` دقیق خودش بساز.
   - 🚫 **تلهٔ کرش زمان اجرا در WPF:** هرگز در XAML مقدار رشته‌ای `CommandParameter="True"` یا `"False"` را به `RelayCommand<bool>` پاس نده (WPF مبدل خودکار `string -> bool` برای `CommandParameter` ندارد و کرش می‌کند!). به‌جایش دو فرمان صریح بدون پارامتر بساز (مثلاً `OpenNewReceiptModalCommand` و `OpenNewPaymentModalCommand`)!
4. **ممنوعیت مطلق XAML فشردهٔ یک‌خطی (`Zero Minified XAML`):**
   - تمام فایل‌های `.xaml` باید با تورفتگی استاندارد، خط‌به‌خط، تمیز و قابل نگهداری نوشته شوند.

---

## ۳. قوانین سیستم طراحی، کامپوننت‌های پوسته و ۴ وضعیت اجباری

### ۳.۱ رنگ، تایپوگرافی فارسی (`14px`) و اعداد مالی (`Tabular`)

- `FontSize` عددی، Overlay/Modal دستی و بیش از یک اکشن اصلی در هر نما یا فرم ممنوع‌اند. فرمان اصلی پوسته خودش یک اکشن حساب می‌شود. از `IInteractionService` و `ModalDrawerFormShell` برای فرم‌های میزبانی‌شده استفاده کن.
- **صفر رنگ `#Hex` خام:** تمام رنگ‌ها، سایز فونت‌ها و سایه‌ها الزاماً با `{DynamicResource <Key>}` از `resources-catalog.md` خوانده شوند (`Bg`, `Surface`, `Surface2`, `Border`, `BorderStrong`, `Text`, `Text2`, `Text3`, `Accent`, `Success/SuccessSoft`, `Warn/WarnSoft`, `Danger/DangerSoft`, `Info/InfoSoft`, `Shadow.Sm/Md`). کارت تودرتو (`Card` داخل `Card`) ممنوع است.
- **تایپوگرافی:** سایز پایه `Font.Size.Base` (`14px`)؛ **هر سایز فونت زیر `12px` (`Font.Size.Xs`) اکیداً ممنوع است**. فیلدهای فنی لاتین (شماره کارت، شبا، شماره پایانه، کد) صریحاً `FlowDirection="LeftToRight"` بگیرند.
- **اعداد مالی و ستون‌های عددی:** الزاماً استایل `Style="{StaticResource Text.TabularNumber}"` + نمایش ارقام فارسی و جداکنندهٔ هزارگان داشته باشند و واحد سنجش («ریال» / «تومان») با `Font.Size.Xs` و رنگ `Text3` تفکیک شود.
- **قانون ۱ قهرمان (`Von Restorff`) و شبکهٔ `4/8px`:** در هر صفحه یا Modal فعال **حداکثر ۱ دکمه** استایل `Button.Primary` داشته باشد! بقیه `Button.Secondary`، `Button.Ghost` یا `Button.Icon` (با `ToolTip` فارسی). تمام فواصل مضرب ۴ یا ۸ و ارتفاع کنترل‌های ورودی/دکمه‌ها حداقل `40px`.

### ۳.۲ استفادهٔ اجباری از کامپوننت‌ها و سرویس‌های پوستهٔ `Chabokyaar.UI`
به‌جای نوشتن `TextBox` و `StackPanel` خام و ابتدایی، از اجزای استاندارد پوسته استفاده کن:
1. **`<comp:FormField>`:** برای تمام فیلدهای فرم/Modal (با `Label` فارسی بالای فیلد، `IsRequired`، `HelpText`، `ErrorText` و اعتبارسنجی مؤدبانه در `LostFocus` یا Submit). کنترل ورودی را صریحاً داخل `<comp:FormField.Field>` قرار بده.
2. **`<comp:PersianDatePicker>`:** برای تمام فیلدهای تاریخ شمسی.
3. **پوشش کامل ۴ وضعیت اجباری در تک‌تک صفحات (`4 Mandatory States`):**
   - اجرای عملیات با `RunSafeAsync(ct => ..., errorWhat, errorActionHint, errorWhy)` از `PageViewModelBase`.
   - پوسته‌های فهرست، داشبورد و دوپنل بارگذاری، خالی، خطای سه‌بخشی با Retry و نمایش داده را از وضعیت ViewModel کنترل می‌کنند؛ از Slotها، `EmptyTitle` و `RetryCommand` استفاده کن. در پوستهٔ سند، حالت محتوایی اختصاصی در Slot متناظر قرار می‌گیرد.
   - از `SearchFilterBar` با `SearchCommand` و از جدول با `GridHost` و `GridBase` استفاده کن.
4. **بخشش، تأیید ریسک و همگام‌سازی بین صفحات:**
   - پیاده‌سازی `IDirtyState` برای فرم‌های دارای تغییر ذخیره‌نشده؛ استفاده از `IToastService` برای بازخورد عملیات موفق و `IConfirmationService.ConfirmMediumRiskAsync(...)` پیش از عملیات مالی حساس (مثل پرداخت قطعی یا ثبت سند معکوس).
   - استفاده از `IModuleEventBus` در صورت نیاز به اطلاع‌رسانی بین صفحات: `SubscribeSmartRefresh<TEvent>` در پایهٔ صفحه‌بندی یا `TrackSubscription(...)` در پایهٔ عمومی.
5. **فایل‌های `DesignData` و ثبت ماژولار:**
   - برای هر ViewModel فایل همراه `<PageName>ViewModel.DesignData.cs` بساز.
   - ثبت تمیز تمام صفحات و ViewModelها در کلاس `IUIModule` مربوطه (رعایت سقف ۵ ماژول اصلی سایدبار و حداکثر ۷ زیرصفحه در هر ماژول).

---

## ۴. چک‌لیست ممیزی کیفیت پیش از تحویل و حلقهٔ بازخورد کاربر (`Gate 3`)

1. **بیلد ترتیبی با صفر خطا و صفر هشدار (هرگز دو `dotnet build` را هم‌زمان اجرا نکن!):**
   ```bash
   python .agent/scripts/verify-chabok-ui.py
   dotnet build Chabokyaar.UI/Chabokyaar.UI.csproj -nologo
   ```
   هر دو باید سبز باشند. فایل تازه را به allowlist اضافه نکن. هنگام مهاجرت یک نمای قدیمی، استثنای دقیق آن را حذف کن و ممیزی را تکرار کن.
   *(اگر اصلاح کوچکی در Application هم لازم شد، بعد از اتمام بیلد اول، تست Application و `sync-app-contracts.py` را ترتیبی اجرا کن).*
2. **ممیزی خودکار ۸ بندی قبل از تحویل به کاربر (تک‌تک را چک کن!):**
   - [ ] آیا هر `RouteKey` یک ViewModel مستقل بر پایهٔ `PageViewModelBase` یا `PagedPageViewModelBase` دارد، بدون ارث‌بری از ViewModel صفحهٔ دیگر یا کلاس `*Session`؟
   - [ ] آیا هیچ `CommandParameter="True"/"False"` رشته‌ای به `RelayCommand<bool>` داده نشده است؟
   - [ ] آیا همهٔ فرم‌ها/Modalها از `<comp:FormField>` و تاریخ‌ها از `<comp:PersianDatePicker>` استفاده کرده‌اند؟
   - [ ] آیا هر مودال و کشو در اجرای WPF باز شده و نمایش ورودی‌ها و دکمه‌های ذخیره، انصراف و بستن بررسی شده است؟
   - [ ] آیا هر ۴ وضعیت (`IsBusy`, `IsEmpty` با `EmptyStateView`, `HasError`, `Loaded`) در هر صفحه پیاده شده است؟
   - [ ] آیا در هر نما/Modal حداکثر ۱ `Button.Primary` وجود دارد و صفر کد `#Hex` خام و صفر فونت زیر `12px` داریم؟
   - [ ] آیا تمام مبالغ `Text.TabularNumber` دارند و هیچ محاسبهٔ تجاری در ViewModel انجام نشده است؟
3. **قانون طلایی حلقهٔ بازخورد کاربر در Stage 3B:**
   - **اصلاحات جزئی و تکمیلی** (اضافه کردن فیلد، فیلتر، ستون، اصلاح Modal یا اضافه کردن یک Command کمکی در Application + UI): مستقیم و تمیز انجام بده، تست و بیلد را ترتیبی پاس کن و تحویل بده.
   - 🛑 **تغییر ساختاری در صفحات (مثلاً شکستن ۱ صفحه به چند صفحه یا افزودن Route جدید):** حق نداری پچ ارث‌بری صوری بزنی! ابتدا جدول ۱به‌۱ صفحات ⇄ ViewModelهای جدید را در ۵ خط بنویس و `spec.md` را آپدیت کن، سپس برای هر Route یک ViewModel کاملاً مستقل با تزریق مستقیم Handlerهای خودش بساز.
4. **ثبت `UI Sign-Off`:**
   - وضعیت `CURRENT.md` را روی `STAGE 3B — AWAITING USER UI REVIEW & SIGN-OFF` بگذار و دستور اجرای تست (`dotnet run --project Chabokyaar.UI -- --demo`) را بده.
   - پس از تأیید صریح اجرایی کاربر، ستون‌های `۳B. WPF UI` و **`★ ۳. UI Sign-Off`** را در `FEATURES.md` تیک `[x]` بزن.
