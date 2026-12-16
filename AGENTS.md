# AGENTS.md — نقطهٔ ورود Codex و ایجنت‌های توسعهٔ ریپازیتوری چابک‌یار

> **قانون اول Codex:** پیش از نوشتن یا ویرایش هر خط کد C# یا XAML، فایل‌های مرجع پوشهٔ `.agent/` را به ترتیب زیر بخوان. **هرگز** پوشهٔ `Chabokyaar.UI/Resources/**/*.xaml` یا منطق درونی Handlerهای `Chabokyaar.Application` را به‌صورت خام اسکن نکن؛ به جای آن از کاتالوگ‌های فشردهٔ `.agent/` استفاده کن.

## ۱. نقشهٔ ریپازیتوری (Repository Map)

- `Chabokyaar.UI/` — پوستهٔ دسکتاپ **WPF (.NET 9 / `net9.0-windows`)**، RTL-First، کاملاً مستقل از دامنه و بدون وابستگی مستقیم به Infrastructure/Database.
- `Chabokyaar.Application/` *(در صورت حضور کنار UI)* — لایهٔ Use-Caseها و قراردادهای CQRS (`Commands`, `Queries`, `DTOs`). برای ایجنتِ UI **صرفاً خواندنی (Read-Only)** است.
- `.agent/engine/` — قوانین تغییرناپذیر معماری تمیز، بلوپرینت نوروساینس/تایپوگرافی UI (پایهٔ `14px`، اعداد فارسی هم‌عرض) و چرخهٔ کار ایجنت.
- `.agent/profile/` — راهنمای پوستهٔ WPF، **کاتالوگ فشردهٔ منابع XAML** (`resources-catalog.md`) و **پروتکل اتصال به Application** (`application-bridge.md`).
- `.agent/context/application-contracts.md` — رادار خودکار امضای تمام Command/Query/DTOهای لایهٔ Application.
- `.agent/scripts/` — اسکریپت‌های Python همگام‌ساز خودکار (`sync-resources-catalog.py` و `sync-app-contracts.py`).

## ۲. ترتیب اجباری مطالعه پیش از کدنویسی (Mandatory Read Order)

1. **برای هر کار معماری یا ساخت ماژول:** `.agent/engine/agent-workflow.md` و `.agent/engine/clean-architecture.md`
2. **پیش از نوشتن هر فایل `.xaml`:** `.agent/profile/resources-catalog.md` + `.agent/engine/ui-design-blueprint.md`
3. **پیش از نوشتن هر `ViewModel` یا ثبت صفحه در Shell:** `.agent/profile/wpf-shell-guide.md` + `.agent/profile/application-bridge.md` + `.agent/context/application-contracts.md`

## ۳. خطوط قرمز غیرقابل‌مذاکره (Hard Guardrails)

1. **ممنوعیت مطلق توکن جعلی و Hex خام:** در Views هیچ رنگ Hex (`#...`)، `FontSize` عددی زیر `12`، یا کلید استایل حدسی ننویس. رنگ‌ها فقط با `{DynamicResource ...}` از `resources-catalog.md` خوانده شوند.
2. **قوانین شناختی UI:** حداکثر **۱ دکمهٔ قهرمان (`Button.Primary`)** در هر نما (اصل Von Restorff)، پایهٔ تایپوگرافی **`14px`** (`Font.Size.Base`)، اعداد مالی/جدولی **فارسی هم‌عرض (`Text.TabularNumber` + `PersianDigits`)**، شبکهٔ فاصلهٔ **`4/8px`**، و حداکثر **۵ ماژول اصلی** در سایدبار.
3. **مرز لایه‌ها (CQRS Seam):** `Chabokyaar.UI` فقط از طریق `IQueryHandler<TQuery, TResult>` و `ICommandHandler<TCommand, TResult>` با لایهٔ Application صحبت می‌کند. اگر فیلدی در DTO کم است، منطق تجاری در ViewModel ننویس؛ طبق `application-bridge.md` یک **Contract Gap** گزارش بده و فعلاً با `DesignData` کار کن.
4. **ثبت ماژولار بدون God-Class:** صفحات جدید را از طریق `IUIModule` و `IPageRegistry` ثبت کن؛ متدهای ناوبری خاص دامنه به `MainViewModel` اضافه نکن.

## ۴. دستورات همگام‌سازی و دروازهٔ بیلد (Verification Gate)

```bash
# ۱) پس از هر تغییر در Chabokyaar.UI/Resources:
python .agent/scripts/sync-resources-catalog.py

# ۲) پس از اضافه/تغییر قراردادها در Chabokyaar.Application:
python .agent/scripts/sync-app-contracts.py

# ۳) دروازهٔ اجباری تحویل (باید با 0 Error و 0 Warning پاس شود):
dotnet build Chabokyaar.UI/Chabokyaar.UI.csproj -nologo
```
