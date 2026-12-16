# AGENTS.md — قوانین محلی پوشهٔ `Chabokyaar.UI` (مخصوص Codex)

این پروژه زیرمجموعهٔ قوانین ریشهٔ ریپازیتوری (`../AGENTS.md`) و مغز معماری در `../.agent/` است. اگر Codex را مستقیماً داخل پوشهٔ `Chabokyaar.UI` اجرا کرده‌ای، پیش از هر تغییری این اسناد را از مسیر نسبی `../.agent/` بخوان:

1. **`../.agent/profile/resources-catalog.md`** ← فهرست کامل و به‌روز تمام کلیدهای مجاز رنگ (`DynamicResource`)، تایپوگرافی (`Font.Size.Base = 14`)، فاصله‌گذاری، استایل‌ها و آیکون‌های `Resources/`. **هرگز** کلید استایل را حدس نزن و رنگ `#Hex` هاردکد نکن.
2. **`../.agent/engine/ui-design-blueprint.md`** ← قوانین الزامی نوروساینس، گشتالت، قانون فیتس (`40px/44px`)، اعداد فارسی هم‌عرض (`Text.TabularNumber`)، سطوح خطر سه گانه و چک‌لیست ۲۰گانهٔ تحویل.
3. **`../.agent/profile/wpf-shell-guide.md`** ← الگوی استاندارد `PageViewModelBase`، ثبت صفحه در `IPageRegistry` از طریق `IUIModule`، پشتیبانی از `IDirtyState`/`IDraftable`، چیدمان RTL و دادهٔ نمونه (`*.DesignData.cs`).
4. **`../.agent/profile/application-bridge.md`** و **`../.agent/context/application-contracts.md`** ← نحوهٔ تزریق `IQueryHandler` / `ICommandHandler` و پروتکل Read-Only نسبت به لایهٔ `Chabokyaar.Application`.

## یادآور سریع قوانین کلیدی در `Chabokyaar.UI`

- **پکیج‌های مجاز هسته:** فقط `CommunityToolkit.Mvvm` و `Microsoft.Extensions.DependencyInjection`. اضافه کردن پکیج‌های دیتابیس، ORM یا HTTP/Infrastructure به `Chabokyaar.UI.csproj` ممنوع است.
- **استارت‌آپ بدون چرخهٔ وابستگی (No Circular DI):** سازندهٔ `MainViewModel` نباید هیچ صفحه‌ای را از `IServiceProvider` بسازد که خودش به `INavigationService` نیاز دارد؛ بارگذاری صفحهٔ آغازین فقط در متد `Initialize()` پس از ساخت کامل گراف DI انجام می‌شود.
- **بیلد نهایی پیش از پایان کار:**
  ```bash
  python ../.agent/scripts/sync-resources-catalog.py --check
  dotnet build Chabokyaar.UI.csproj -nologo
  ```
