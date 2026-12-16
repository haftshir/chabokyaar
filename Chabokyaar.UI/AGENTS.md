# قوانین محلی `Chabokyaar.UI` (WPF .NET 9 Shell)

اگر Codex یا ایجنت مستقیماً داخل پوشهٔ `Chabokyaar.UI` اجرا شده است، تابع قوانین مادر در `../AGENTS.md` و پوشهٔ `../.agent/` هستی. پیش از نوشتن یا تغییر هر کد، فقط فایل‌های زیر را بخوان:

1. **وضعیت فعلی:** `../.agent/state/CURRENT.md` و مشخصات نمای فعلی در `../.agent/blueprint/features/<active>/views_spec.md`
2. **پلی‌بوک UI و پوستهٔ WPF:** `../.agent/playbooks/03_UI_VIEWS.md`
3. **کاتالوگ کلیدهای XAML (به‌جای باز کردن فایل‌های `Resources/`):** `../.agent/profile/resources-catalog.md`
4. **رادار قراردادهای Application (به‌جای اسکن کدهای Application):** `../.agent/context/application-contracts.md`

## خطوط قرمز سریع `Chabokyaar.UI`
- **پکیج‌ها:** هیچ پکیج دیتابیس، ORM یا شبکه/زیرساخت به `Chabokyaar.UI.csproj` اضافه نکن.
- **طراحی شناختی و XAML:** بدون رنگ `#Hex` خام (فقط `{DynamicResource ...}`)، سایز پایه `14px` (زیر `12px` ممنوع)، حداکثر ۱ `Button.Primary` در هر صفحه، اعداد مالی/جدولی با `Text.TabularNumber` و ارقام فارسی، ثبت صفحات فقط با `IUIModule` و `IPageRegistry` (حداکثر ۵ ماژول سایدبار و ۷ صفحه در هر ماژول).
- **چرخهٔ Stage 3:** در فاز UI، برنامه با داده‌های `InMemory` (در لایه Application) یا `*.DesignData.cs` بالا می‌آید تا کاربر بارها UI، DTOها و Core را اصلاح کند. تا پیش از تایید نهایی کاربر (`UI Sign-Off`) سراغ Infrastructure نرو.
- **دروازهٔ بیلد:**
  ```bash
  python ../.agent/scripts/sync-resources-catalog.py --check
  dotnet build Chabokyaar.UI.csproj -nologo
  ```
