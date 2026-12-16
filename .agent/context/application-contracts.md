# رادار قراردادهای لایهٔ Application (`application-contracts.md`)

> **تولیدشده توسط `.agent/scripts/sync-app-contracts.py`**
> **وضعیت فعلی ریپازیتوری:** `Standalone UI Skeleton` (پروژهٔ `Chabokyaar.Application` هنوز در کنار `Chabokyaar.UI` اضافه نشده است).

---

## دستورالعمل Codex در وضعیت فعلی (`Standalone Mode`)

1. پروژهٔ `Chabokyaar.UI` در حال حاضر یک پوستهٔ خالص و مستقل از دامنه است و صرفاً با قراردادهای سبک در `Chabokyaar.UI/Abstractions` (`IQueryHandler<TQuery, TResult>` و `ICommandHandler<TCommand, TResult>`) کار می‌کند.
2. به محض اینکه پروژهٔ `Chabokyaar.Application` در ریشهٔ ریپازیتوری (در مسیر `./Chabokyaar.Application`) قرار بگیرد، دستور زیر را اجرا کن تا فهرست کامل تمام `Commands`، `Queries`، `DTOs` و `Enums` در همین فایل استخراج شود:
   ```bash
   python .agent/scripts/sync-app-contracts.py
   ```
3. اگر پیش از اضافه شدن `Chabokyaar.Application` از تو خواسته شد صفحهٔ جدیدی را در `Chabokyaar.UI` طراحی کنی:
   - صفحه را با دادهٔ نمونهٔ استاندارد در `<ViewModel>.DesignData.cs` بساز؛
   - قرارداد پیشنهادی `Query`/`Command`/`DTO` را طبق قالب بخش ۴ فایل `.agent/profile/application-bridge.md` به عنوان **`Contract Gap`** گزارش بده؛
   - **هرگز** منطق محاسباتی دامنه یا دسترسی مستقیم به دیتابیس/API را داخل `Chabokyaar.UI` ننویس.
