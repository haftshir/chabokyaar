# گردش کار اجباری ایجنت (`agent-workflow.md`)

این سند گام‌های استانداردی را تعریف می‌کند که Codex (یا هر ایجنت هوش مصنوعی دیگر) هنگام دریافت یک تسک توسعه، بازآرایی یا رفع باگ باید دقیقاً به همین ترتیب اجرا کند.

---

## گام ۱: کشف کم‌مصرف در Context (Context-Lean Discovery)

1. **خواندن کاتالوگ‌ها به جای اسکن خام:**
   - اگر تسک شامل UI/XAML است ← ابتدا `.agent/profile/resources-catalog.md` را بخوان. **فایل‌های پوشهٔ `Resources/Styles/*.xaml` را باز نکن** مگر اینکه هدفِ خودِ تسک، ویرایش یا افزودن یک استایل پایه در سیستم طراحی باشد.
   - اگر تسک شامل داده یا عملیات تجاری است ← ابتدا `.agent/context/application-contracts.md` و `.agent/profile/application-bridge.md` را بخوان.
   - اگر تسک شامل افزودن صفحه/ماژول جدید است ← `.agent/profile/wpf-shell-guide.md` را بخوان.
2. **بررسی کسری قرارداد (`Contract Check`):**
   - پیش از نوشتن کد، مطمئن شو Command، Query و DTO لازم در `application-contracts.md` وجود دارد.
   - اگر وجود ندارد یا فیلدی کم دارد، آن را یادداشت کن تا با Stub/DesignData پیش بروی و در انتها `Contract Gap` گزارش دهی (هرگز در لایهٔ UI منطق جایگزین تجاری ننویس و لایهٔ Application را سرخود ویرایش نکن).

---

## گام ۲: طراحی شناختی نما (Cognitive Layout Plan)

پیش از تولید XAML، این ۴ تصمیم را برای صفحه مشخص کن:
1. **عنصر قهرمان (Single Hero CTA):** تنها اقدام اصلی صفحه کدام است؟ (فقط همان `Button.Primary` می‌گیرد).
2. **گروه‌بندی اطلاعات (Chunking):** فیلدها یا کارت‌ها چگونه در گروه‌های ۳ تا ۵ تایی دسته‌بندی می‌شوند تا بار شناختی پایین بماند؟
3. **چهار وضعیت صفحه:** وضعیت‌های `IsBusy`، `IsEmpty` (`EmptyStateView`)، `HasError` و `Loaded` در ViewModel و View چگونه نمایش داده می‌شوند؟
4. **سطح خطر اقدامات:** کدام اکشن نیاز به `IDirtyState`، کدام نیاز به `IToastService` (با Undo) و کدام نیاز به `IConfirmationService` (`Medium` یا `High`) دارد؟

---

## گام ۳: پیاده‌سازی ماژولار (Modular Implementation)

1. **ساخت ViewModel:**
   - ارث‌بری از `PageViewModelBase` (در `Chabokyaar.UI.ViewModels.Base`).
   - استفاده از `[ObservableProperty]` و `[RelayCommand]` از `CommunityToolkit.Mvvm`.
   - ارائهٔ سازندهٔ بدون پارامتر برای XAML Designer که دادهٔ نمونهٔ `*.DesignData.cs` را بارگذاری می‌کند + سازندهٔ اصلی برای DI که Handlerهای CQRS و سرویس‌های پوسته را می‌گیرد.
   - ثبت اشتراک‌های `IModuleEventBus` از طریق `TrackSubscription(...)` یا `Dispose` خودکار تا نشت حافظه رخ ندهد.
2. **ساخت View (`.xaml`):**
   - تنظیم `FlowDirection="RightToLeft"` و استفاده از توکن‌های `DynamicResource` برای رنگ‌ها و فونت‌ها.
   - استفاده از `FormField` برای ورودی‌های فرم، `EmptyStateView` برای لیست‌های خالی، و `Text.TabularNumber` برای ارقام مالی و ستون‌های عددی.
3. **ثبت در پوسته (`IUIModule` / `IPageRegistry`):**
   - صفحه را در کلاس ماژول مربوطه ثبت کن تا به صورت خودکار به سایدبار، `ViewLocator` و `CommandPalette` (`Ctrl+K`) متصل شود. از دستکاری متدهای `MainViewModel` خودداری کن.

---

## گام ۴: همگام‌سازی و دروازهٔ راستی‌آزمایی (Sync & Verification Gate)

هیچ تسکی بدون اجرای موفق دستورات زیر کامل محسوب نمی‌شود:

1. **اگر فایلی در `Chabokyaar.UI/Resources/` تغییر کرده است:**
   ```bash
   python .agent/scripts/sync-resources-catalog.py
   ```
   *(مطمئن شو `resources-catalog.md` به‌روز شده و هیچ کلید تکراری گزارش نشده است).*

2. **اگر پوشهٔ `Chabokyaar.Application` تغییر کرده است:**
   ```bash
   python .agent/scripts/sync-app-contracts.py
   ```

3. **اجرای بیلد کامل پروژهٔ UI:**
   ```bash
   dotnet build Chabokyaar.UI/Chabokyaar.UI.csproj -nologo
   ```
   - خروجی باید **`0 Error(s)` و `0 Warning(s)`** باشد. اگر خطا یا هشدار Nullable/XAML وجود دارد، پیش از پایان کار همگی را رفع کن.

4. **ممیزی نهایی با چک‌لیست ۲۰گانه:**
   - موارد بخش ۵ فایل `.agent/engine/ui-design-blueprint.md` را مرور کن و در گزارش تحویل، فهرست فایل‌های ایجادشده و هرگونه `Contract Gap` احتمالی را شفاف ارائه بده.
