# پروتکل اتصال UI به لایهٔ Application (`application-bridge.md`)

> **هدف این سند:** ارتباط ۱۰۰٪ تمیز، ماژولار و استاندارد بین `Chabokyaar.UI` و `Chabokyaar.Application` — بدون نشت منطق تجاری به UI، بدون God-ViewModel و بدون کلاس‌های واسط جعلی!

---

## ۱. منبع حقیقت قراردادها و نحوهٔ تزریق وابستگی (`Direct CQRS Injection`)

1. **اول از رادار بخوان، نه با گشتن کورکورانه:**
   - پیش از نوشتن یا ویرایش هر ViewModel، فایل **`.agent/context/application-contracts.md`** را بخوان تا امضای دقیق تمام `Commands`، `Queries`، `DTOs` و `Enums` ساخته‌شده در **Stage 3A** را ببینی.
2. **فقط تزریق مستقیم اینترفیس‌های `IQueryHandler` و `ICommandHandler` (ممنوعیت مطلق کلاس واسط `*Session`!):**
   - پوستهٔ `Chabokyaar.UI` فقط از طریق این دو اینترفیس استاندارد با Application حرف می‌زند:
     ```csharp
     public interface IQueryHandler<in TQuery, TResult>
     {
         Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken = default);
     }

     public interface ICommandHandler<in TCommand, TResult>
     {
         Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
     }
     ```
   - هر ViewModel صفحه **باید مستقیماً فقط Handlerهای موردنیاز همان صفحه** (حداکثر ۴ تا ۶ وابستگی در سازنده) را دریافت کند.
   - 🚫 **اکیداً ممنوع:** ساختن کلاس‌های واسط Service-Locator مانند `TreasurySession`, `InventorySession` یا تزریق `IServiceProvider` به ViewModel برای صدا زدن جنریک همهٔ فرمان‌های دامنه از یک کلاس واحد!

---

## ۲. چهار خط قرمز معماری در ViewModel (`Anti-Corruption & 1-to-1 MVVM`)

1. **قانون ۱به‌۱ مطلق صفحه و ViewModel:**
   - هر `RouteKey` در `IPageRegistry` کلاس ViewModel کاملاً مستقل خودش را دارد که مستقیم از `PageViewModelBase` ارث می‌برد.
   - ارث‌بری چند ViewModel صفحه از یک ViewModel بزرگ مشترک (`class LedgerViewModel : MasterDomainViewModel`) **ممنوع و مردود** است.
2. **صفر محاسبهٔ تجاری در UI:**
   - جمع کل، مالیات، سود، بهای موزون، موجودی لحظه‌ای هر حساب و مانده پس از سند (`BalanceAfterRials`) باید در Core/Application محاسبه و آماده داخل `DTO` تحویل داده شوند.
3. **صفر ارجاع به Entityهای `Core.*` در امضای عمومی ViewModel و XAML Binding:**
   - بایندینگ‌ها فقط به مدل‌های نمایشی و `DTO`های تخت متصل می‌شوند.
4. **ممنوعیت زنجیره‌سازی غیراتمیک فرمان‌ها از داخل UI:**
   - عملیات چندگامی یا چنددامنه‌ای (`ADR-04`) باید درون یک `CommandHandler` اتمیک در `Chabokyaar.Application` انجام شود، نه با صدا زدن چند Command پیاپی از داخل ViewModel.
   - اگر در بازبینی **Stage 3B** فیلد یا فیلتر جدیدی در `DTO`/`Query` لازم شد، ابتدا قرارداد و تست آن را تمیز در `Chabokyaar.Application` تکمیل کن، `PYTHONIOENCODING=utf-8 python .agent/scripts/sync-app-contracts.py` را بزن و سپس در ViewModel مصرف کن.
