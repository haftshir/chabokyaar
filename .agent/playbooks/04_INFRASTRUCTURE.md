# پلی‌بوک مرحله ۴: زیرساخت و ذخیره‌سازی واقعی (`04_INFRASTRUCTURE.md`)

> 🛑 **دروازهٔ سخت ورود به زیرساخت (`HARD GATE`):**
> ۱. ستون **`★ ۳. UI Sign-Off`** برای فیچر هدف در `.agent/state/FEATURES.md` باید حتماً `[x]` باشد.
> ۲. کاربر باید صریحاً اجرای زیرساخت واقعی (`Chabokyaar.Infrastructure`) را خواسته باشد (تا پیش از آن، فیچرها با `InMemory` کار می‌کنند تا سرعت تکمیل کل محصول حفظ شود).

---

## ۱. هدف مرحله ۴
در این نقطه، مدل‌های `Core.*`، قراردادهای `Chabokyaar.Application` و صفحات `Chabokyaar.UI` روی دسکتاپ تست و ۱۰۰٪ تثبیت شده‌اند.
وظیفهٔ تو جایگزینی `InMemory...Repository` با ذخیره‌سازی واقعی (SQLite / SQL / EF Core / فایل و سرویس‌های واقعی) در پروژهٔ **`Chabokyaar.Infrastructure`** است، **بدون آنکه کدهای `Core.*` به ORM آلوده شوند یا `Chabokyaar.UI` مستقیم به `Infrastructure` رفرنس بدهد.**

---

## ۲. قوانین معماری `Chabokyaar.Infrastructure`

1. **پاکی مطلق `Core.*`:**
   - هرگز اتریبیوت‌های دیتابیس یا JSON به کلاس‌های `Core.*` اضافه نکن. تمام نگاشت‌ها (`IEntityTypeConfiguration<T>`, `decimal(18,2)` / `decimal(18,4)`, Value Object Converters) درون `Chabokyaar.Infrastructure/Persistence/` نوشته می‌شوند.
2. **پیاده‌سازی پورت‌ها و تراکنش اتمیک (`ADR-04`):**
   - پیاده‌سازی دقیق اینترفیس‌های `Ports/` لایهٔ Application با پشتیبانی کامل از `CancellationToken`.
   - کوئری‌های خواندنی (`Queries`) بدون Tracking اضافی (`AsNoTracking` / Read Query) و با صفحه‌بندی در سطح دیتابیس اجرا شوند تا پاسخگویی UI زیر `400ms` بماند.
   - تمام عملیات چندجدولی و چنددامنه‌ای مالی/انبار/حسابداری در یک تراکنش اتمیک (`IUnitOfWork`) ذخیره شوند (`All-or-Nothing`).
3. **تزریق وابستگی (`Composition Root`):**
   - ثبت آداپتورهای واقعی در `AddChabokyaarInfrastructure(...)` به طوری که بدون تغییر حتی یک خط در ViewModelها یا XAML جایگزین `AddChabokyaarInMemoryFakes()` شود.

---

## ۳. راستی‌آزمایی و تکمیل کامل فیچر

1. نوشتن و اجرای تست‌های یکپارچگی زیرساخت (مثلاً روی SQLite واقعی/موقت) برای اطمینان از صحت نگاشت‌ها، دقت اعداد `decimal` ریالی و تراکنش‌های اتمیک.
2. اجرای بیلد کامل Solution و کل تست‌ها با **`0 Error(s), 0 Warning(s)`**:
   ```bash
   dotnet build Chabokyaar.slnx -nologo
   dotnet test tests/Core.UnitTests/Core.UnitTests.csproj -nologo
   dotnet test tests/Chabokyaar.Application.UnitTests/Chabokyaar.Application.UnitTests.csproj -nologo
   ```
3. تیک زدن ستون `۴. Infrastructure` در `.agent/state/FEATURES.md`، به‌روزرسانی `CURRENT.md` و افزودن ۱ خط خلاصه به `HISTORY.md`.
