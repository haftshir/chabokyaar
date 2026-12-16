# پروتکل اتصال UI به لایهٔ Application (`application-bridge.md`)

> **هدف این سند (حل معمای دوم هوش مصنوعی):** ایجنتِ نویسندهٔ UI چگونه بدون خواندن کدهای طولانی منطق تجاری، بدون شکستن مرز معماری تمیز، و حتی زمانی که بک‌اند هنوز کامل نیست، View و ViewModel بنویسد.

---

## ۱. قانون دسترسی Read-Only و منبع حقیقت قراردادها

1. **فهرست قراردادها را از کاتالوگ بخوان، نه با گشتن در کل ریپو:**
   - پیش از نوشتن هر ViewModel، فایل **`.agent/context/application-contracts.md`** را باز کن.
   - این فایل توسط اسکریپت `.agent/scripts/sync-app-contracts.py` به صورت خودکار از روی پوشهٔ `../Chabokyaar.Application` تولید می‌شود و امضای دقیق تمام `Command`ها، `Query`ها و فیلدهای `DTO` را نشان می‌دهد.
   - اگر کاربر اعلام کرد که لایهٔ `Application` به‌تازگی آپدیت شده است، ابتدا دستور زیر را اجرا کن تا رادار قراردادها تازه شود:
     ```bash
     python .agent/scripts/sync-app-contracts.py
     ```
2. **ممنوعیت ویرایش `Chabokyaar.Application` هنگام تسک‌های UI:**
   - هنگام انجام تسک‌های طراحی صفحه و پوسته، پوشهٔ `Chabokyaar.Application` **صرفاً خواندنی (Read-Only)** است، مگر اینکه کاربر صریحاً از تو خواسته باشد هر دو لایهٔ Application و UI را با هم پیاده‌سازی کنی.

---

## ۲. قرارداد اتصال در کد (`CQRS Seam` در `Chabokyaar.UI/Abstractions`)

پروژهٔ `Chabokyaar.UI` تنها دو اینترفیس زیر را برای اجرای عملیات تجاری می‌شناسد:

```csharp
namespace Chabokyaar.UI.Abstractions;

public interface IQueryHandler<in TQuery, TResult>
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken = default);
}

public interface ICommandHandler<in TCommand, TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}
```

### نحوهٔ اتصال در دو فاز پروژه

- **فاز ۱ — توسعهٔ مستقل UI (وقتی `Chabokyaar.Application` یا یک فیچر خاص هنوز آماده نیست):**
  - قرارداد موقت (DTO/Query/Command پیشنهادی) را در یک فایل مشخص با پسوند `*.Contracts.Stub.cs` داخل زیرپوشهٔ همان ماژول تعریف کن و دادهٔ نمایشی را از `*.DesignData.cs` تغذیه کن.
  - در سازندهٔ DI، وابستگی Handler را به صورت اختیاری (`IQueryHandler<TQuery, TResult>? handler = null`) یا با یک `DesignStubHandler` ثبت کن تا پروژه با `dotnet build` کامپایل و اجرا شود.
- **فاز ۲ — پس از اتصال `Chabokyaar.Application` در Composition Root:**
  - آداپتور DI در نقطهٔ راه‌اندازی، Handlerهای واقعی لایهٔ `Application` را به `IQueryHandler` / `ICommandHandler` متصل می‌کند، فایل `*.Contracts.Stub.cs` حذف می‌شود و هیچ تغییری در XAML یا ساختار ViewModel لازم نخواهد بود.

---

## ۳. قوانین ممنوعه در ViewModel (Anti-Corruption Rules)

1. **ممنوعیت محاسبهٔ تجاری در UI:** اگر DTO فاکتور دارای `Lines` است اما `FinalPayableAmount` یا `TaxAmount` ندارد، **اجازه نداری** فرمول مالیات یا تخفیف را در `ViewModel` بنویسی.
2. **ممنوعیت فیلتر و صفحه‌بندی دیتاست‌های بزرگ در حافظهٔ UI:** روی ۵۰,۰۰۰ رکورد در ViewModel دستور `.Where(...)` نزن؛ پارامتر `SearchTerm` و `Page/PageSize` باید در `TQuery` به لایهٔ Application ارسال شود.
3. **ممنوعیت نشت استثناهای زیرساختی:** پیام خطای نمایش‌داده‌شده به کاربر همواره از طریق الگوی سه‌بخشی `PageViewModelBase` (چه شد؟ چرا شد؟ چه کنم؟) تولید می‌شود.

---

## ۴. قالب استاندارد گزارش کسری قرارداد (`Contract Gap Report`)

هر زمان در حین ساخت یک View متوجه شدی که یک Command، Query یا فیلدی از DTO در `.agent/context/application-contracts.md` کم است، کار UI را با `DesignData` تکمیل کن و در پایان پاسخ خود، بلوک زیر را دقیقاً با همین ساختار گزارش بده:

```markdown
### 📋 گزارش کسری قرارداد لایه Application (`Contract Gap`)

- **صفحه / ماژول UI:** `<Module>/<PageName>`
- **قرارداد موردنیاز:** `<Command / Query / DTO Name>`
- **کسری مشاهده‌شده:** `<توضیح دقیق فیلد یا عملیات غایب>`
- **امضای پیشنهادی برای ایجنت Application:**
  ```csharp
  public sealed record GetCustomerLedgerQuery(Guid CustomerId, DateOnly? FromDate, DateOnly? ToDate);
  public sealed record CustomerLedgerDto(string DocumentNumber, DateOnly Date, decimal Debit, decimal Credit, decimal RunningBalance);
  ```
- **وضعیت فعلی در UI:** صفحه با دادهٔ نمونه در `<ViewModel>.DesignData.cs` کاملاً پیاده‌سازی و بیلد شد و آمادهٔ اتصال به Handler واقعی است.
```
