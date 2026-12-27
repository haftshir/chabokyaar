# کاتالوگ فشردهٔ منابع سیستم طراحی (`resources-catalog.md`)

> **تولیدشده به‌صورت خودکار توسط `.agent/scripts/sync-resources-catalog.py`**
> **قانون اجباری Codex:** هنگام نوشتن هر فایل `.xaml`، **فقط و فقط** از کلیدهای ثبت‌شده در این سند استفاده کن. نوشتن رنگ `#Hex` خام، حدس زدن نام استایل یا باز کردن بی‌مورد ۱۸ فایل XAML ممنوع است.

---

## ۱. قواعد نحوهٔ ارجاع (`DynamicResource` در برابر `StaticResource`)

| دستهٔ منبع | فایل منشأ در `Chabokyaar.UI/Resources/` | روش ارجاع الزامی در XAML | دلیل معماری |
|---|---|---|---|
| رنگ‌ها و گرادیان‌ها | `Tokens/Palette.Light.xaml` و `Palette.Dark.xaml` | **`{DynamicResource <Key>}`** | تغییر زندهٔ تم روشن/تیره در `ThemeService` |
| سایز فونت و ارتفاع کنترل‌ها | `Tokens/Typography.xaml` و `Tokens/Structure.xaml` | **`{DynamicResource <Key>}`** | تغییر زندهٔ مقیاس فونت (`A+/A-`) و تراکم (`Density`) |
| استایل‌های کنترل‌ها | `Styles/*.xaml` (بارگذاری از `DesignSystem.xaml`) | **`{DynamicResource <Key>}`** یا `{StaticResource <Key>}` | سازگاری کامل با بارگذاری دیکشنری مادر |
| آیکون‌های برداری (`Geometry`) | `Icons/Geometries.xaml` | **`{StaticResource Icon.<Name>}`** | دادهٔ برداری ثابت و بدون نیاز به تغییر در زمان اجرا |

---

## ۲. توکن‌های رنگ و براش (41 کلید — الزاماً `DynamicResource`)

| کلید (`x:Key`) | نوع | مقدار Light | مقدار Dark | نقش و قانون شناختی |
|---|---|---|---|---|
| `Bg` | `SolidColorBrush` | `#FFF4F7F4` | `#FF08110D` | پس‌زمینهٔ بوم اصلی پنجره و صفحات (۶۰٪ سطح خنثی) — الزامی با `DynamicResource` |
| `Surface` | `SolidColorBrush` | `#FFFFFFFF` | `#FF101D17` | پس‌زمینهٔ کارت‌ها، پنل‌ها و جدول‌ها روی `Bg` (اصل شکل و زمینه گشتالت) |
| `Surface2` | `SolidColorBrush` | `#FFF6F9F6` | `#FF16271F` | پس‌زمینهٔ فیلدهای ورودی، هدر جدول و وضعیت Hover ملایم |
| `Surface3` | `SolidColorBrush` | `#FFEEF4EF` | `#FF1E3329` | سطح سوم برای چیپ‌های غیرفعال یا تفکیک ظریف درونی |
| `Glass` | `SolidColorBrush` | `#9EFFFFFF` | `#E0101D17` | سطح نیمه‌شفاف اورلی‌ها و هدر شناور |
| `GlassStrong` | `SolidColorBrush` | `#D1FFFFFF` | `#F2101D17` | سطح نیمه‌شفاف غلیظ برای دیالوگ‌ها و پاپ‌آپ‌ها |
| `Border` | `SolidColorBrush` | `#12162D20` | `#1AFFFFFF` | حاشیهٔ ظریف کارت‌ها و جداکننده‌ها (`1px`) |
| `BorderStrong` | `SolidColorBrush` | `#FF758C82` | `#FF789088` | حاشیهٔ کنترل‌های تعاملی و ورودی‌ها (کنتراست ≥ ۳:۱ طبق WCAG) |
| `Text` | `SolidColorBrush` | `#FF10241A` | `#FFF0F7F3` | متن اصلی و تیترها (کنتراست ≥ ۴.۵:۱ در هر دو تم) |
| `Text2` | `SolidColorBrush` | `#FF4A5F52` | `#FFA3C2B1` | متن ثانویه، برچسب فیلدها و زیرتیترها |
| `Text3` | `SolidColorBrush` | `#FF526B61` | `#FFAFC5BD` | متن راهنما، واحد پول/شمارش کنار عدد و Placeholder |
| `Green50` | `SolidColorBrush` | `#FFE9F5EE` | `#FF0E261B` | توکن مقیاس رنگ سیستم طراحی |
| `Green100` | `SolidColorBrush` | `#FFC8E6D4` | `#FF153828` | توکن مقیاس رنگ سیستم طراحی |
| `Green200` | `SolidColorBrush` | `#FF9DD4B5` | `#FF1E4D38` | توکن مقیاس رنگ سیستم طراحی |
| `Green300` | `SolidColorBrush` | `#FF6ABF91` | `#FF2B6E50` | توکن مقیاس رنگ سیستم طراحی |
| `Green400` | `SolidColorBrush` | `#FF3EA874` | `#FF38966B` | توکن مقیاس رنگ سیستم طراحی |
| `Green500` | `SolidColorBrush` | `#FF1F8F5C` | `#FF42D18E` | توکن مقیاس رنگ سیستم طراحی |
| `Green600` | `SolidColorBrush` | `#FF14724A` | `#FF67DF9F` | توکن مقیاس رنگ سیستم طراحی |
| `Green700` | `SolidColorBrush` | `#FF0E5A3B` | `#FF91EBB9` | توکن مقیاس رنگ سیستم طراحی |
| `Green800` | `SolidColorBrush` | `#FF0A4530` | `#FFBFF5D6` | توکن مقیاس رنگ سیستم طراحی |
| `Accent` | `SolidColorBrush` | `#FF176B60` | `#FF42D18E` | رنگ تأکیدی برند (۱۰٪ سهم صفحه؛ فقط عنصر قهرمان و وضعیت فعال) |
| `Accent2` | `SolidColorBrush` | `#FF216F67` | `#FF67DF9F` | حالت Hover/Pressed رنگ برند |
| `AccentSoft` | `SolidColorBrush` | `#1A176B60` | `#2442D18E` | پس‌زمینهٔ ملایم آیتم انتخاب‌شده در سایدبار و چیپ فعال |
| `AccentRing` | `SolidColorBrush` | `#FF176B60` | `#FF67DF9F` | حلقهٔ فوکوس کیبورد (`FocusRing`) |
| `Mint` | `SolidColorBrush` | `#FFD8F3E5` | `#FF123324` | پس‌زمینهٔ Badge وضعیت عادی/فعال برند |
| `MintText` | `SolidColorBrush` | `#FF0E6B44` | `#FF7BE8B0` | متن روی پس‌زمینهٔ `Mint` |
| `Warn` | `SolidColorBrush` | `#FF916000` | `#FFF0B446` | هشدار و عملیات نیازمند دقت (سطح خطر متوسط) |
| `WarnSoft` | `SolidColorBrush` | `#1A916000` | `#24F0B446` | پس‌زمینهٔ ملایم Badge یا بنر هشدار |
| `Danger` | `SolidColorBrush` | `#FFB8503A` | `#FFF27466` | خطای اعتبارسنجی و عملیات مخرب/حذف دائمی (سطح خطر زیاد) |
| `DangerSoft` | `SolidColorBrush` | `#17B8503A` | `#24F27466` | پس‌زمینهٔ ملایم پیام خطا یا Badge خطر |
| `Success` | `SolidColorBrush` | `#FF14724A` | `#FF42D18E` | وضعیت موفق/تأییدشده (همیشه همراه با آیکون + متن) |
| `SuccessSoft` | `SolidColorBrush` | `#1A14724A` | `#2442D18E` | پس‌زمینهٔ ملایم Badge یا اعلان موفقیت |
| `TextOnAccent` | `SolidColorBrush` | `#FFFFFFFF` | `#FF051A10` | متن روی دکمه‌های اصلی (`Accent`) |
| `Info` | `SolidColorBrush` | `#FF17658A` | `#FF5CB8F2` | اطلاع‌رسانی خنثی و راهنمای سیستمی |
| `InfoSoft` | `SolidColorBrush` | `#1A17658A` | `#245CB8F2` | پس‌زمینهٔ ملایم اعلان اطلاعاتی |
| `AuroraTop` | `SolidColorBrush` | `#1A1F8F5C` | `#1F1F8F5C` | توکن مقیاس رنگ سیستم طراحی |
| `AuroraBottom` | `SolidColorBrush` | `#141F8F5C` | `#143EA874` | توکن مقیاس رنگ سیستم طراحی |
| `Gradient.Primary` | `LinearGradientBrush` | `LinearGradientBrush` | `LinearGradientBrush` | توکن مقیاس رنگ سیستم طراحی |
| `Gradient.CardHero` | `LinearGradientBrush` | `LinearGradientBrush` | `LinearGradientBrush` | توکن مقیاس رنگ سیستم طراحی |
| `Gradient.Brand` | `LinearGradientBrush` | `LinearGradientBrush` | `LinearGradientBrush` | توکن مقیاس رنگ سیستم طراحی |
| `Gradient.Avatar` | `LinearGradientBrush` | `LinearGradientBrush` | `LinearGradientBrush` | توکن مقیاس رنگ سیستم طراحی |

---

## ۳. توکن‌های تایپوگرافی (14 کلید — پایهٔ مصوب `14px`)

> **خط قرمز بلوپرینت:** هیچ متنی در رابط کاربری نباید سایز زیر `12px` داشته باشد. برای اعداد مالی و جدولی حتماً از استایل `Text.TabularNumber` استفاده شود.

| کلید (`x:Key`) | نوع | مقدار پایه | یادداشت کاربردی |
|---|---|---|---|
| `Font.Family` | `FontFamily` | `Vazirmatn, Vazir, IRANSansX, Segoe UI` | خانوادهٔ فونت فارسی با Fallback استاندارد |
| `Font.Size.Xs` | `sys:Double` | `12` | مقیاس تایپوگرافی / وزن فونت |
| `Font.Size.Sm` | `sys:Double` | `12.5` | مقیاس تایپوگرافی / وزن فونت |
| `Font.Size.Base` | `sys:Double` | `14` | ★ سایز متن پایهٔ مصوب کل نرم‌افزار |
| `Font.Size.Md` | `sys:Double` | `15.5` | مقیاس تایپوگرافی / وزن فونت |
| `Font.Size.Lg` | `sys:Double` | `18` | مقیاس تایپوگرافی / وزن فونت |
| `Font.Size.Xl` | `sys:Double` | `22` | مقیاس تایپوگرافی / وزن فونت |
| `Font.Size.Xxl` | `sys:Double` | `28` | مقیاس تایپوگرافی / وزن فونت |
| `Font.Size.Display` | `sys:Double` | `34` | مقیاس تایپوگرافی / وزن فونت |
| `Font.Weight.Regular` | `FontWeight` | `Normal` | مقیاس تایپوگرافی / وزن فونت |
| `Font.Weight.Medium` | `FontWeight` | `Medium` | مقیاس تایپوگرافی / وزن فونت |
| `Font.Weight.SemiBold` | `FontWeight` | `SemiBold` | مقیاس تایپوگرافی / وزن فونت |
| `Font.Weight.Bold` | `FontWeight` | `Bold` | مقیاس تایپوگرافی / وزن فونت |
| `Font.Weight.ExtraBold` | `FontWeight` | `ExtraBold` | مقیاس تایپوگرافی / وزن فونت |

---

## ۴. توکن‌های ساختار، فاصله، اندازه و سایه (35 کلید)

| کلید (`x:Key`) | نوع | مقدار | یادداشت |
|---|---|---|---|
| `Radius.Xs` | `CornerRadius` | `6` | توکن ساختاری شبکهٔ فضایی |
| `Radius.Sm` | `CornerRadius` | `8` | توکن ساختاری شبکهٔ فضایی |
| `Radius.Md` | `CornerRadius` | `12` | توکن ساختاری شبکهٔ فضایی |
| `Radius.Lg` | `CornerRadius` | `16` | توکن ساختاری شبکهٔ فضایی |
| `Radius.Xl` | `CornerRadius` | `20` | توکن ساختاری شبکهٔ فضایی |
| `Radius.Xxl` | `CornerRadius` | `24` | توکن ساختاری شبکهٔ فضایی |
| `Radius.Full` | `CornerRadius` | `9999` | توکن ساختاری شبکهٔ فضایی |
| `Space.CardPadding` | `Thickness` | `16` | توکن ساختاری شبکهٔ فضایی |
| `Space.CardPadding.Sm` | `Thickness` | `12` | توکن ساختاری شبکهٔ فضایی |
| `Space.PagePadding` | `Thickness` | `24,8,24,28` | توکن ساختاری شبکهٔ فضایی |
| `Space.RowPadding` | `Thickness` | `12,8,12,8` | توکن ساختاری شبکهٔ فضایی |
| `Space.Stack` | `Thickness` | `0,0,0,12` | توکن ساختاری شبکهٔ فضایی |
| `Space.Inline` | `Thickness` | `0,0,8,0` | توکن ساختاری شبکهٔ فضایی |
| `Space.Section` | `Thickness` | `0,0,0,20` | توکن ساختاری شبکهٔ فضایی |
| `Control.Height` | `sys:Double` | `40` | حداقل هدف کلیکی قانون فیتس |
| `Control.Height.Sm` | `sys:Double` | `32` | حداقل هدف کلیکی قانون فیتس |
| `Control.Height.Lg` | `sys:Double` | `44` | حداقل هدف کلیکی قانون فیتس |
| `Control.Height.Input` | `sys:Double` | `40` | حداقل هدف کلیکی قانون فیتس |
| `Interaction.Modal.Width` | `sys:Double` | `520` | توکن ساختاری شبکهٔ فضایی |
| `Interaction.Drawer.Width` | `sys:Double` | `480` | توکن ساختاری شبکهٔ فضایی |
| `Metric.MinWidth` | `sys:Double` | `120` | توکن ساختاری شبکهٔ فضایی |
| `Skeleton.CardHeight` | `sys:Double` | `104` | توکن ساختاری شبکهٔ فضایی |
| `Lookup.ListMaxHeight` | `sys:Double` | `240` | توکن ساختاری شبکهٔ فضایی |
| `Space.FieldGap` | `Thickness` | `0,4,0,0` | توکن ساختاری شبکهٔ فضایی |
| `Sidebar.Width.Collapsed` | `sys:Double` | `68` | توکن ساختاری شبکهٔ فضایی |
| `Sidebar.Width.Expanded` | `sys:Double` | `248` | توکن ساختاری شبکهٔ فضایی |
| `Sidebar.IconSize` | `sys:Double` | `40` | توکن ساختاری شبکهٔ فضایی |
| `Icon.Size` | `sys:Double` | `18` | توکن ساختاری شبکهٔ فضایی |
| `Icon.Size.Sm` | `sys:Double` | `14` | توکن ساختاری شبکهٔ فضایی |
| `Icon.Size.Lg` | `sys:Double` | `22` | توکن ساختاری شبکهٔ فضایی |
| `Shadow.Sm` | `DropShadowEffect` | `Color=#FF000000` | تک‌منبع نوری از بالا (تعریف سایهٔ دستی ممنوع) |
| `Shadow.Md` | `DropShadowEffect` | `Color=#FF000000` | تک‌منبع نوری از بالا (تعریف سایهٔ دستی ممنوع) |
| `Shadow.Lg` | `DropShadowEffect` | `Color=#FF000000` | تک‌منبع نوری از بالا (تعریف سایهٔ دستی ممنوع) |
| `Breakpoint.CompactMax` | `sys:Double` | `720` | توکن ساختاری شبکهٔ فضایی |
| `Breakpoint.MediumMax` | `sys:Double` | `1100` | توکن ساختاری شبکهٔ فضایی |

---

## ۵. کاتالوگ استایل‌ها و انیمیشن‌ها (83 کلید در `Resources/Styles/`)

| کلید (`x:Key`) | نوع / `TargetType` | ارث‌بری (`BasedOn`) | فایل منبع | قانون کاربرد شناختی |
|---|---|---|---|---|
| `Badge.Base` | `Border` | `—` | `Styles/Badges.xaml` | استایل استاندارد سیستم طراحی |
| `Badge.Mint` | `Border` | `Badge.Base` | `Styles/Badges.xaml` | استایل استاندارد سیستم طراحی |
| `Badge.Warn` | `Border` | `Badge.Base` | `Styles/Badges.xaml` | استایل استاندارد سیستم طراحی |
| `Badge.Danger` | `Border` | `Badge.Base` | `Styles/Badges.xaml` | استایل استاندارد سیستم طراحی |
| `Badge.Success` | `Border` | `Badge.Base` | `Styles/Badges.xaml` | استایل استاندارد سیستم طراحی |
| `Text.Badge` | `TextBlock` | `—` | `Styles/Badges.xaml` | استایل استاندارد سیستم طراحی |
| `Button.Base` | `Button` | `—` | `Styles/Buttons.xaml` | استایل استاندارد سیستم طراحی |
| `Button.Primary` | `Button` | `Button.Base` | `Styles/Buttons.xaml` | ★ دکمهٔ قهرمان (حداکثر ۱ عدد در هر صفحه/دیالوگ — اصل Von Restorff؛ ارتفاع ۴۰/۴۴px) |
| `Button.Secondary` | `Button` | `Button.Base` | `Styles/Buttons.xaml` | اقدام ثانویه و انصراف استاندارد در کنار دکمهٔ قهرمان |
| `Button.Ghost` | `Button` | `Button.Secondary` | `Styles/Buttons.xaml` | اقدام کم‌وزن بدون کادر (بازگشت، پاک کردن فیلتر، لینک عملیاتی) |
| `Button.Danger` | `Button` | `Button.Base` | `Styles/Buttons.xaml` | اقدام مخرب/حذف نهایی (فقط با فاصلهٔ ایمن از ذخیره و در دیالوگ تأیید خطر) |
| `Button.Secondary.Small` | `Button` | `Button.Secondary` | `Styles/Buttons.xaml` | اقدام ثانویهٔ فشرده در ردیف جدول یا نوار ابزار کارت |
| `Button.Icon` | `Button` | `—` | `Styles/Buttons.xaml` | دکمهٔ آیکونی مربعی (همیشه همراه با `ToolTip` فارسی) |
| `Button.Icon.Small` | `Button` | `Button.Icon` | `Styles/Buttons.xaml` | دکمهٔ آیکونی کوچک برای کنترل‌های هدر و جدول |
| `Button.QuickAction` | `Button` | `—` | `Styles/Buttons.xaml` | کارت-دکمهٔ دسترسی سریع در صفحهٔ خانه/پیشخوان |
| `Button.QuickAction.Primary` | `Button` | `Button.QuickAction` | `Styles/Buttons.xaml` | کارت-دکمهٔ دسترسی سریع برجسته |
| `Button.Subtle` | `Button` | `Button.Ghost` | `Styles/Buttons.xaml` | استایل استاندارد سیستم طراحی |
| `ChabokUI.PagerButton` | `Button` | `Button.Secondary.Small` | `Styles/Buttons.xaml` | استایل استاندارد سیستم طراحی |
| `Button.Card` | `Button` | `—` | `Styles/Buttons.xaml` | استایل استاندارد سیستم طراحی |
| `Button.Card.Selectable` | `Button` | `Button.Card` | `Styles/Buttons.xaml` | استایل استاندارد سیستم طراحی |
| `Card` | `Border` | `—` | `Styles/Cards.xaml` | کارت سطح اول محتوا روی `Bg` (`Surface` + `Border` + `Shadow.Sm`؛ کارت تودرتو ممنوع) |
| `Card.Surface` | `Border` | `Card` | `Styles/Cards.xaml` | نام استاندارد یکپارچه برای کارت سطح اول |
| `GlassPanel` | `Border` | `—` | `Styles/Cards.xaml` | پنل شیشه‌ای مخصوص اورلی‌ها (`Ctrl+K` و دیالوگ‌ها) |
| `StatCard` | `Border` | `—` | `Styles/Cards.xaml` | کارت شاخص کلیدی (KPI) — حداکثر ۳ تا ۴ کارت در یک ردیف |
| `StatIcon` | `Border` | `—` | `Styles/Cards.xaml` | استایل استاندارد سیستم طراحی |
| `ReminderRow` | `Border` | `—` | `Styles/Cards.xaml` | استایل استاندارد سیستم طراحی |
| `ChabokUI.Component` | `Control` | `—` | `Styles/ChabokBase.xaml` | استایل استاندارد سیستم طراحی |
| `ChabokUI.HasText` | `conv:StringToVisibilityConverter` | `—` | `Styles/ChabokDisplay.xaml` | استایل استاندارد سیستم طراحی |
| `ChabokUI.MetricNumber` | `conv:MetricNumberConverter` | `—` | `Styles/ChabokDisplay.xaml` | استایل استاندارد سیستم طراحی |
| `ChabokUI.SkeletonBlock` | `Border` | `—` | `Styles/ChabokDisplay.xaml` | استایل استاندارد سیستم طراحی |
| `ChabokUI.SearchPlaceholder` | `TextBlock` | `—` | `Styles/ChabokInputs.xaml` | استایل استاندارد سیستم طراحی |
| `ChabokUI.PageRange` | `conv:PageRangeConverter` | `—` | `Styles/ChabokNavigation.xaml` | استایل استاندارد سیستم طراحی |
| `Header.HasText` | `conv:StringToVisibilityConverter` | `—` | `Styles/ChabokNavigation.xaml` | استایل استاندارد سیستم طراحی |
| `Pager.PersianNumber` | `conv:PersianNumberConverter` | `—` | `Styles/ChabokNavigation.xaml` | استایل استاندارد سیستم طراحی |
| `ChabokUI.PageShell` | `shell:PageShellBase` | `—` | `Styles/ChabokPageShells.xaml` | استایل استاندارد سیستم طراحی |
| `ChabokUI.StatePageShell` | `shell:StatePageShellBase` | `ChabokUI.PageShell` | `Styles/ChabokPageShells.xaml` | استایل استاندارد سیستم طراحی |
| `ChabokUI.PageStateHost` | `ContentControl` | `—` | `Styles/ChabokPageShells.xaml` | استایل استاندارد سیستم طراحی |
| `ChipToggle` | `ToggleButton` | `—` | `Styles/Chips.xaml` | چیپ فیلتر چندحالته (حداکثر ۵ تا ۷ چیپ هم‌زمان) |
| `ToggleGroup` | `RadioButton` | `—` | `Styles/Controls.xaml` | دکمهٔ انتخاب گروهی (`Segmented Control` برای ۲ تا ۴ وضعیت) |
| `FilterPill` | `RadioButton` | `—` | `Styles/Controls.xaml` | قرص فیلتر تک‌انتخابی (`RadioButton`) |
| `GroupToggle` | `RadioButton` | `—` | `Styles/Controls.xaml` | استایل استاندارد سیستم طراحی |
| `TabButton` | `Button` | `—` | `Styles/Controls.xaml` | استایل استاندارد سیستم طراحی |
| `Checkbox.Card` | `CheckBox` | `—` | `Styles/Controls.xaml` | استایل استاندارد سیستم طراحی |
| `FocusRing` | `Control` | `—` | `Styles/Core.xaml` | حلقهٔ فوکوس واضح کیبورد برای دسترس‌پذیری |
| `BtnPrimary` | `Button` | `—` | `Styles/Core.xaml` | نام مستعار سازگار با نسخهٔ پایه (در کدهای جدید `Button.Primary` ترجیح دارد) |
| `BtnDanger` | `Button` | `BtnPrimary` | `Styles/Core.xaml` | دکمهٔ حذف پررنگ (فقط درون `RiskConfirmDialog` سطح زیاد) |
| `BtnOutline` | `Button` | `—` | `Styles/Core.xaml` | دکمهٔ خطی ثانویه (در کدهای جدید `Button.Secondary` ترجیح دارد) |
| `BtnDangerOutline` | `Button` | `BtnOutline` | `Styles/Core.xaml` | دکمهٔ حذف خطی کم‌وزن در صفحات (جلوگیری از کلیک تصادفی طبق قانون فیتس) |
| `BtnPrimarySmall` | `Button` | `BtnPrimary` | `Styles/Core.xaml` | استایل استاندارد سیستم طراحی |
| `BtnOutlineSmall` | `Button` | `BtnOutline` | `Styles/Core.xaml` | استایل استاندارد سیستم طراحی |
| `BtnIcon` | `Button` | `—` | `Styles/Core.xaml` | استایل استاندارد سیستم طراحی |
| `BtnBack` | `Button` | `—` | `Styles/Core.xaml` | دکمهٔ بازگشت به نمای قبلی در هدر صفحات فرعی |
| `FormTextBox` | `TextBox` | `—` | `Styles/Core.xaml` | فیلد متنی استاندارد فرم (ارتفاع ۴۰px؛ همیشه زیر برچسب یا درون `FormField`) |
| `FormPasswordBox` | `PasswordBox` | `—` | `Styles/Core.xaml` | استایل استاندارد سیستم طراحی |
| `SearchBox` | `TextBox` | `—` | `Styles/Core.xaml` | فیلد جستجو (همیشه در ViewModel با `Debouncer` حدود ۲۵۰-۳۰۰ms متصل شود) |
| `Input.Text` | `TextBox` | `FormTextBox` | `Styles/Core.xaml` | نام استاندارد یکپارچه برای فیلد متنی فرم (`40px`) |
| `Input.Password` | `PasswordBox` | `FormPasswordBox` | `Styles/Core.xaml` | استایل استاندارد سیستم طراحی |
| `Input.Search` | `TextBox` | `SearchBox` | `Styles/Core.xaml` | نام استاندارد یکپارچه برای فیلد جستجوی Debounceشده |
| `GridInput` | `TextBox` | `—` | `Styles/Core.xaml` | ورودی فشردهٔ درون‌سلولی جدول |
| `ChabokUI.NumericEditor` | `TextBox` | `Input.Text` | `Styles/Core.xaml` | استایل استاندارد سیستم طراحی |
| `GridHost` | `Border` | `—` | `Styles/DataGrid.xaml` | ظرف `Border` بیرونی جدول داده |
| `GridBase` | `DataGrid` | `—` | `Styles/DataGrid.xaml` | استایل استاندارد `DataGrid` با ردیف‌های خوانا و هدر متمایز |
| `PulseStoryboard` | `Storyboard` | `—` | `Styles/Effects.xaml` | استایل استاندارد سیستم طراحی |
| `FadeInStoryboard` | `Storyboard` | `—` | `Styles/Effects.xaml` | استایل استاندارد سیستم طراحی |
| `ModernComboBox` | `ComboBox` | `—` | `Styles/Inputs.xaml` | لیست کشویی استاندارد (شناخت بر یادآوری؛ برای > ۷ گزینه قابل جستجو باشد) |
| `Input.Combo` | `ComboBox` | `ModernComboBox` | `Styles/Inputs.xaml` | نام استاندارد یکپارچه برای `ComboBox` |
| `ReminderIconBox` | `Border` | `—` | `Styles/ListRows.xaml` | استایل استاندارد سیستم طراحی |
| `ReminderIconPath` | `Path` | `—` | `Styles/ListRows.xaml` | استایل استاندارد سیستم طراحی |
| `SidebarContainer` | `Border` | `—` | `Styles/Navigation.xaml` | استایل استاندارد سیستم طراحی |
| `SidebarItemButton` | `Button` | `—` | `Styles/Navigation.xaml` | استایل استاندارد سیستم طراحی |
| `SidebarSubItemButton` | `Button` | `—` | `Styles/Navigation.xaml` | استایل استاندارد سیستم طراحی |
| `SidebarIcon` | `Path` | `—` | `Styles/Navigation.xaml` | استایل استاندارد سیستم طراحی |
| `SidebarDivider` | `Border` | `—` | `Styles/Navigation.xaml` | استایل استاندارد سیستم طراحی |
| `PersianNumber` | `conv:PersianNumberConverter` | `—` | `Styles/Numbers.xaml` | استایل استاندارد سیستم طراحی |
| `Text.TabularNumber` | `TextBlock` | `—` | `Styles/Numbers.xaml` | ★ الزامی برای تمام اعداد مالی، مبالغ، درصدها و ستون‌های عددی (`Tabular` بدون لرزش) |
| `ChabokUI.MetricValue` | `TextBlock` | `Text.TabularNumber` | `Styles/Numbers.xaml` | استایل استاندارد سیستم طراحی |
| `ScrollBar.PageButton` | `RepeatButton` | `—` | `Styles/ScrollBars.xaml` | استایل استاندارد سیستم طراحی |
| `ScrollBar.Thumb` | `Thumb` | `—` | `Styles/ScrollBars.xaml` | استایل استاندارد سیستم طراحی |
| `PageScrollViewer` | `ScrollViewer` | `—` | `Styles/ScrollBars.xaml` | اسکرول‌ویوئر استاندارد صفحات محتوایی |
| `Text.Body` | `TextBlock` | `—` | `Styles/Typography.xaml` | استایل استاندارد سیستم طراحی |
| `Text.PageTitle` | `TextBlock` | `Text.Body` | `Styles/Typography.xaml` | استایل استاندارد سیستم طراحی |
| `Text.SectionTitle` | `TextBlock` | `Text.Body` | `Styles/Typography.xaml` | استایل استاندارد سیستم طراحی |
| `Text.Caption` | `TextBlock` | `Text.Body` | `Styles/Typography.xaml` | استایل استاندارد سیستم طراحی |

---

## ۶. فهرست آیکون‌های برداری مجاز (51 آیکون در `Icons/Geometries.xaml`)

نحوهٔ استفادهٔ استاندارد در XAML:
```xml
<Path Data="{StaticResource Icon.Search}" Stroke="{DynamicResource Text2}" StrokeThickness="1.8" Width="18" Height="18" Stretch="Uniform" Fill="Transparent"/>
```

- `Icon.Bottle` · `Icon.Dashboard` · `Icon.Sales` · `Icon.Purchase` · `Icon.Warehouse` · `Icon.Inventory`
- `Icon.Threshold` · `Icon.Treasury` · `Icon.Journal` · `Icon.Cheque` · `Icon.Ledger` · `Icon.CalendarPeriod`
- `Icon.Customers` · `Icon.Reports` · `Icon.Settings` · `Icon.ChevronLeft` · `Icon.ChevronRight` · `Icon.Sun`
- `Icon.Bell` · `Icon.Calendar` · `Icon.Warning` · `Icon.Home` · `Icon.Sparkles` · `Icon.Catalog`
- `Icon.TrendUp` · `Icon.TrendDown` · `Icon.Search` · `Icon.Plus` · `Icon.Lightning` · `Icon.Grid`
- `Icon.ChevronDown` · `Icon.ChevronUp` · `Icon.More` · `Icon.Clock` · `Icon.CheckCircle` · `Icon.Info`
- `Icon.ArrowLeft` · `Icon.ArrowUpRight` · `Icon.ArrowDownLeft` · `Icon.Refresh` · `Icon.ClearFilter` · `Icon.Edit`
- `Icon.Trash` · `Icon.Perfume` · `Icon.Essence` · `Icon.EmptyBottle` · `Icon.Fixative` · `Icon.Spray`
- `Icon.Deodorant` · `Icon.BodySplash` · `Icon.RollOn`

---

## ۷. مبدل‌های سراسری و کامپوننت‌های آمادهٔ پوسته

- **مبدل‌ها (`Chabokyaar.UI.Converters`):** `BoolToVis`، `InverseBoolToVis`، `NullToVis`، `NotNullToVis`، `PersianNumber` (تبدیل ارقام و هزارگان فارسی)، `EnumToBoolConverter`، `LocalImageConverter`.
- **کامپوننت‌های پایه (`Chabokyaar.UI.Views.Components`):**
  - `PersianDatePicker` — انتخابگر تاریخ شمسی بومی
  - *(در بستهٔ Chunk 3B اضافه می‌شوند)*: `FormField` (فیلد استاندارد گشتالت)، `EmptyStateView` (وضعیت خالی)، `ToastHost` (اعلان با Undo)، `RiskConfirmDialog` (تأیید سه‌سطحی خطر).
