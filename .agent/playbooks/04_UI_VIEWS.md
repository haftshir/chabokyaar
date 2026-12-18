# پلی‌بوک مرحله ۴: قوانین تولید View و ViewModel در WPF .NET 9 (`04_UI_VIEWS.md`)

> **محدودهٔ اعمال:** پروژهٔ `Chabokyaar.UI` (`net9.0-windows`, WPF, RTL-First, `CommunityToolkit.Mvvm`).
> **دروازه:** قبل از کدنویسی، تأیید نسخه و دامنهٔ `ui_ux_design.md` و تیک `UI UX Design Approval` را در `FEATURES.md` بررسی کن. بدون این دو، به Stage 3 برگرد.
> **ورودی‌ها:** پیش از ساخت یا ویرایش نما، این فایل‌ها و فقط بخش‌های مرتبط پوسته را بخوان. منابع خام XAML و کد درونی Core را باز نکن:
> 1. `.agent/blueprint/features/<active>/views_spec.md` (توضیحات کاربر برای این صفحه)
> 2. `.agent/profile/resources-catalog.md` (فهرست تمام کلیدهای مجاز رنگ، فونت، استایل و آیکون)
> 3. `.agent/context/application-contracts.md` (امضای دقیق تمام Command/Query/DTOهای آماده)
> 4. همین فایل و طرح تأییدشدهٔ فیچر (`ui_ux_design.md`)

پیش از کدنویسی، طبق [روال گفت‌وگو و تأیید](../architecture/STAGE_DECISIONS.md) از کاربر دربارهٔ اولویت ساخت، انتظار از نسخهٔ اجرایی و سناریوهای بازبینی بپرس. گفته‌ها را به محدوده، رفتار قابل مشاهده و معیار پذیرش تبدیل کن و در `blueprint/features/<feat>/ui_delivery.md` همراه تصمیم‌ها ثبت کن. فقط وقتی تصمیم‌های این محدوده بسته و نسخهٔ برنامهٔ اجرا صریحاً تأیید شد، همان بخش را بساز.

---

## ۱. قوانین سخت‌افزاری سیستم طراحی و نوروساینس UI چابک‌یار

### ۱.۱ رنگ، تم و توکن‌ها (ممنوعیت مطلق Hex خام)
- در فایل‌های `.xaml` نوشتن هرگونه کد رنگ خام (`#FFFFFF`, `Red`, ` Transparent` غیرضروری به‌جای توکن) **ممنوع** است.
- رنگ‌ها، سایز فونت‌ها و اندازه‌ها **الزاماً با `{DynamicResource <Key>}`** از `resources-catalog.md` خوانده شوند تا تغییر زندهٔ تم (Light/Dark) و مقیاس فونت (`A+/A-`) در `ThemeService` کار کند:
  - سطوح (قانون ۶۰-۳۰-۱۰): بوم اصلی `Bg`، کارت سطح اول `Surface` (با استایل `Card` یا `Card.Surface`؛ **کارتِ تودرتو ممنوع**)، فیلد و هدر جدول `Surface2`، حاشیه `Border` و برای ورودی‌ها `BorderStrong`.
  - متن‌ها: متن اصلی `Text`، برچسب و متن فرعی `Text2`، راهنما و واحد پول/شمارش `Text3`.
  - رنگ برند و معنایی: `Accent` (فقط عنصر قهرمان)، `Success`/`SuccessSoft`، `Warn`/`WarnSoft`، `Danger`/`DangerSoft`، `Info`/`InfoSoft`، `Mint`/`MintText`. *(هرگز رنگ تنها حامل پیام نباشد؛ همیشه همراه با آیکون `StaticResource Icon.*` + متن فارسی).*
- سایه‌ها: فقط از `{DynamicResource Shadow.Sm}`، `Shadow.Md` یا `Shadow.Lg` استفاده کن؛ تعریف `DropShadowEffect` دستی ممنوع است.

### ۱.۲ تایپوگرافی فارسی (`14px`) و اعداد هم‌عرض مالی (`Tabular`)
- سایز پایهٔ کل نرم‌افزار **`Font.Size.Base` (`14px`)** است. استفاده از هر سایز فونت زیر **`12px` (`Font.Size.Xs`)** در کل برنامه **اکیداً ممنوع** است.
- تراز متن فارسی همیشه `Right` است (`Justify` ممنوع). فیلدهای انگلیسی فنی (کد لاتین، شبا/شماره فنی، ایمیل، URL) باید صریحاً `FlowDirection="LeftToRight"` بگیرند.
- **اعداد مالی، مقادیر انبار، درصدها و ستون‌های عددی جدول:**
  1. حتماً استایل **`Style="{StaticResource Text.TabularNumber}"`** بگیرند تا رقم‌ها زیر هم تراز شوند و هنگام تغییر نلرزند.
  2. حتماً با مبدل فارسی (`PersianNumber` / `PersianDigits`) و جداکنندهٔ هزارگان نمایش داده شوند.
  3. واحد سنجش («تومان»، «ریال»، «گرم»، «عدد») با سایز `Font.Size.Xs` و رنگ `Text3` جدا از عدد در کنارش قرار گیرد.

### ۱.۳ قوانین شناختی، گشتالت و قانون فیتس
- **قانون ۱ قهرمان (Von Restorff):** در هر صفحه یا دیالوگ، **حداکثر ۱ دکمه** مجاز است استایل `Button.Primary` داشته باشد! بقیه دکمه‌ها باید `Button.Secondary`، `Button.Ghost` یا `Button.Icon` (همراه با `ToolTip` فارسی) باشند. دکمهٔ حذف در صفحات باید `BtnDangerOutline` و با فاصلهٔ ایمن از دکمهٔ ذخیره باشد.
- **شبکهٔ فضایی `4/8px` و گشتالت نزدیکی:** تمام `Margin` و `Padding`ها مضرب ۴ یا ۸ باشند (`4, 8, 12, 16, 24, 32`). فاصلهٔ درونی اجزای یک فیلد `4px` و فاصلهٔ بین دو فیلد/گروه `12px` تا `24px` باشد.
- **محدودیت میلر (۵ تا ۷ آیتم):** حداکثر ۵ ماژول اصلی در سایدبار (در `PageRegistry.cs` قفل شده است) و حداکثر ۷ زیرصفحه در هر ماژول؛ حداکثر ۳ تا ۴ `StatCard` در یک ردیف؛ فیلترهای پیشرفته پشت بخش بازشونده پنهان شوند.
- **ارتفاع هدف کلیکی (قانون فیتس):** ورودی‌ها و دکمه‌های اصلی حداقل `40px` (`Control.Height`)؛ هیچ دکمهٔ تعاملی کوچک‌تر از `32x32` نباشد.

---

## ۲. کامپوننت‌های آماده و استانداردهای تعاملی پوستهٔ `Chabokyaar.UI`

به‌جای بازنویسی کنترل‌های تکراری، از کامپوننت‌های موجود در `Chabokyaar.UI.Views.Components` و سرویس‌های پوسته استفاده کن:
1. **فیلدهای فرم (`<comp:FormField>`):** دارای پراپرتی‌های `Label` (ثابت بالای فیلد)، `IsRequired`، `HelpText`، `ErrorText` و `Field` (که درونش `TextBox` با استایل `Input.Text` یا `ComboBox` با استایل `Input.Combo` قرار می‌گیرد). اعتبارسنجی زودهنگام هنگام تایپ اول ممنوع است (فقط در `LostFocus` یا Submit).
2. **تاریخ شمسی (`<comp:PersianDatePicker SelectedDate="{Binding ...}" />`):** انتخابگر تاریخ شمسی بومی آماده در پوسته.
3. **چهار وضعیت الزامی هر صفحه (4 Mandatory States):**
   - هر ViewModel باید از **`PageViewModelBase`** ارث‌بری کند و عملیات Async را درون `RunSafeAsync(ct => ..., errorWhat, errorActionHint, errorWhy)` اجرا کند.
   - در XAML هر ۴ وضعیت باید پوشش داده شوند:
     1. `IsBusy`: نمایش بارگذاری / اسکلتون (`PulseStoryboard`).
     2. `IsEmpty`: نمایش `<comp:EmptyStateView Title="..." Message="..." ActionLabel="..." Action="{Binding ...}" Icon="{StaticResource Icon...}" />`.
     3. `HasError`: نمایش بنر خطای سه‌بخشی (`Error.What`, `Error.Why`, `Error.ActionHint`) + دکمهٔ «تلاش مجدد».
     4. `Loaded`: نمایش محتوا / `DataGrid` (با استایل `GridHost` و `GridBase`) و جستجوی متصل به `Debouncer` (`280ms`).
4. **بخشش و محافظت از دادهٔ کاربر (Forgiveness):**
   - فرم‌های ویرایشی باید **`IDirtyState`** (یا **`IDraftable`**) را پیاده‌سازی کنند تا هنگام خروج ناخواسته، `UnsavedChangesDialog` فعال شود.
   - عملیات کم‌خطر (مثل بایگانی): بدون دیالوگ، انجام فوری + **`IToastService.ShowSuccess(..., undoAction)`**.
   - عملیات متوسط (ثبت سند مالی/تغییر وضعیت): **`IConfirmationService.ConfirmMediumRiskAsync(title, summary)`**.
   - عملیات پرخطر و برگشت‌ناپذیر (حذف دائمی/بستن دوره): **`IConfirmationService.ConfirmHighRiskAsync(title, consequence, confirmationPhrase)`**.

---

## ۳. معماری ثبت ماژولار ViewModel و View

1. **محل ساخت فایل‌ها:**
   - `Chabokyaar.UI/ViewModels/<SidebarSection>/<PageName>ViewModel.cs`
   - `Chabokyaar.UI/ViewModels/<SidebarSection>/<PageName>ViewModel.DesignData.cs` (متد `partial void LoadDesignData()` برای پیش‌نمایش طراح و حالت بدون بک‌اند)
   - `Chabokyaar.UI/Views/<SidebarSection>/<PageName>View.xaml` (و `.xaml.cs` بدون هیچ منطق تجاری)
2. **قوانین سازندهٔ ViewModel:**
   - یک سازندهٔ بدون پارامتر برای XAML Designer + یک سازندهٔ DI با حداکثر ۴ تا ۵ وابستگی (`IQueryHandler`, `ICommandHandler`, `INavigationService`, `IToastService`, `IConfirmationService`, `IModuleEventBus`).
   - اشتراک‌های `IModuleEventBus` حتماً با `TrackSubscription(_eventBus.SubscribeDisposable<...>(...))` ثبت شوند تا Memory Leak رخ ندهد.
3. **ثبت در پوسته (`IUIModule` و `IPageRegistry`):**
   - هرگز به `MainViewModel` یا `App.xaml` متد ناوبری خاص دامنه اضافه نکن!
   - صفحه را در کلاس `IUIModule` بخش مربوطه (مثلاً جایگزین کردن `Placeholder(...)` مربوطه در `BuiltInModules.cs` یا ماژول تفکیک‌شدهٔ آن بخش) ثبت کن تا خودکار به سایدبار، `PageViewTemplates` و `CommandPalette` (`Ctrl+K`) اضافه شود.
   - قانون استارت‌آپ: سازندهٔ `MainViewModel` نباید صفحه‌ای بسازد که به `INavigationService` نیاز دارد (بارگذاری اولیه فقط در `mainVm.Initialize()`).

---

## ۴. پروتکل حلقهٔ بازخورد کاربر در Stage 4 (UI Iteration & Contract Gap)

در این مرحله کاربر برنامه را با داده‌های `InMemory` باز می‌کند و بارها تغییر می‌خواهد:
- بازخورد کاربر را به رفتار قابل مشاهده تبدیل کن و تصمیم‌ها را در `ui_delivery.md` به‌روز کن. تطبیق با طرح و محدودهٔ مصوب در همین مرحله انجام می‌شود. اگر بازخورد محدودهٔ اجرا یا معیار پذیرش را عوض کرد، نسخهٔ تغییرکرده را پیش از ساخت دوباره تأیید کن. تغییر طرح به Stage 3، تغییر قانون به Stage 1، تغییر فرایند به Stage 2A و شکاف قرارداد به Stage 2B برمی‌گردد. تأییدهای تحت تأثیر را باز کن.
- اگر کاربر فیلد، محاسبه یا ستونی خواست که در `application-contracts.md` وجود ندارد:
  - **حالت الف (توسعهٔ یکپارچه):** شکاف را در `views_spec.md` ثبت کن و طبق مسیر بازگشت بالا رفع کن. پس از به‌روزرسانی قراردادها، رادار Application را همگام کن. منطق تجاری در ViewModel قرار نمی‌گیرد.
  - **حالت ب (اگر کاربر صریحاً تو را فقط به پوشهٔ `Chabokyaar.UI` محدود کرده است):** صفحه را با `*.DesignData.cs` کامل کن و یک گزارش ساختاریافتهٔ `Contract Gap` با امضای پیشنهادی C# به کاربر بده.

---

## ۵. دروازهٔ راستی‌آزمایی و چک‌لیست تحویل Stage 4

پیش از تحویل صفحه به کاربر برای بازبینی:
1. اگر استایلی در `Resources/` اضافه شده: `python .agent/scripts/sync-resources-catalog.py`
2. اجرای بیلد اجباری با **صفر خطا و صفر هشدار**:
   ```bash
   dotnet build Chabokyaar.UI/Chabokyaar.UI.csproj -nologo
   ```
3. ممیزی سریع: حداکثر ۱ `Button.Primary`؟ بدون `#Hex`؟ سایز فونت ≥ `12px` (پایه `14px`)؟ اعداد فارسی + `Text.TabularNumber`؟ ۴ وضعیت نما (`Busy/Empty/Error/Loaded`)؟
4. مسیر View، ViewModel، عضو فراخوان و ثبت ناوبری را به `feature_map.md` اضافه و به قراردادهای Application همان سناریو وصل کن.
5. سناریوهای پذیرش را روی نسخهٔ اجرایی با `InMemory` بررسی و به کاربر نشان بده. در `CURRENT.md` روی `STAGE 4 — AWAITING USER UI REVIEW & SIGN-OFF` بمان. فقط پس از بسته‌شدن تصمیم‌های محدوده و تأیید صریح نسخهٔ اجرایی، نتیجه و مرجع تأیید را در `ui_delivery.md` ثبت کن و `UI Sign-Off` را تیک بزن.
6. اگر زیرساخت در محدوده است، به Stage 5 برو. اگر صریحاً خارج از محدودهٔ مصوب است، دلیل را در `feature_map.md` ثبت کن، نقشه را با پیاده‌سازی تطبیق بده و به‌عنوان `VERIFIED` تحویل بده؛ ستون زیرساخت را در `FEATURES.md` با `—` ثبت کن. نبود آداپتور واقعی برای یک نیاز مصوب، خودش دلیل حذف Stage 5 نیست.
