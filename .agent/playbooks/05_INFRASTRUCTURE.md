# پلی‌بوک مرحله ۵: لایهٔ زیرساخت (`05_INFRASTRUCTURE.md`)

> 🛑 **دروازهٔ مرحله ۵ (HARD GATE):** تأیید طرح Stage 3 جای تأیید نسخهٔ اجرایی Stage 4 را نمی‌گیرد.
> پیش از نوشتن حتی **یک خط کد** در پروژهٔ `Chabokyaar.Infrastructure`، فایل `.agent/state/FEATURES.md` را باز کن و ردیف فیچر فعلی را ببین.
> - اگر ستون **`★ UI Sign-Off (تایید کاربر)`** هنوز `[ ]` است ➔ **فوراً متوقف شو!** به کاربر یادآوری کن که طبق قانون معماری چابک‌یار، تا پیش از تثبیت کامل UI، DTOها و Core، ساخت Infrastructure ممنوع است.
> - تنها زمانی مجاز به ادامه هستی که کاربر صراحتاً تایید نهایی UI را اعلام کرده و تیک `[x]` در `FEATURES.md` ثبت شده باشد.

---

## ۱. هدف مرحله ۵
در این مرحله، تمام موجودیت‌های `Core.*`، تمام `Command/Query`ها و `DTO`های `Chabokyaar.Application` و تمام صفحات `Chabokyaar.UI` توسط کاربر با داده‌های `InMemory` تست شده و ۱۰۰٪ تثبیت (Frozen) شده‌اند.
وظیفهٔ تو در این مرحله **صرفاً جایگزینی `InMemory...Repository` با ذخیره‌سازی و سرویس‌های واقعی در `Chabokyaar.Infrastructure`** است، بدون آنکه حتی یک خط از کدهای `Core.*` یا `Chabokyaar.UI` بشکند یا تغییر کند!

---

## ۲. قوانین معماری و کدنویسی `Chabokyaar.Infrastructure`

1. **عدم آلوده‌سازی `Core.*` به جزئیات دیتابیس:**
   - هرگز به کلاس‌های درون `Core.*` اتریبیوت‌های ORM یا سریالایزر اضافه نکن.
   - اگر از EF Core استفاده می‌کنی، تمام نگاشت‌ها (جدول، کلیدها، `decimal(18,2)` یا `decimal(18,4)`، Value Object Conversions) باید به صورت مجزا در کلاس‌های `IEntityTypeConfiguration<T>` درون `Chabokyaar.Infrastructure/Persistence/Configurations/` نوشته شوند (یا اگر ساختار جدول بسیار متفاوت است، از Persistence Model + Mapper استفاده کن).
2. **پیاده‌سازی دقیق پورت‌ها (`Ports`):**
   - هر اینترفیس تعریف‌شده در `Chabokyaar.Application/Modules/<Module>/Ports/` را در `Chabokyaar.Infrastructure/Persistence/Repositories/` پیاده‌سازی کن.
   - از `CancellationToken` در تمام عملیات I/O و دیتابیس استفاده کن.
   - برای کوئری‌های خواندنی (`Queries`) که نیاز به تغییر وضعیت ندارند، از کوئری‌های بدون رهگیری (`AsNoTracking()` یا Dapper Read Query) با صفحه‌بندی در سطح دیتابیس استفاده کن تا آستانهٔ پاسخگویی `< 400ms` در UI حفظ شود.
3. **مدیریت تراکنش (`IUnitOfWork`):**
   - عملیات مالی، انبار و حسابداری (به‌ویژه ثبت سند یا فاکتور که چند جدول را تغییر می‌دهد) باید به صورت اتمیک (Atomic Transaction) ذخیره شوند.
4. **تزریق وابستگی (`DependencyInjection.cs`):**
   - متد `AddChabokyaarInfrastructure(configuration)` را بساز تا در نقطهٔ راه‌اندازی (Composition Root)، پیاده‌سازی‌های واقعی جایگزین `AddChabokyaarInMemoryFakes()` شوند.
   - توجه: هیچ کلاس یا ViewModelی در `Chabokyaar.UI` نباید مستقیم به فضای نام `Chabokyaar.Infrastructure` وابسته شود.

---

## ۳. دروازهٔ خروج از مرحله ۵ (تکمیل کامل فیچر)

- [ ] آیا تمام Repositoryها و سرویس‌های زیرساختی فیچر پیاده‌سازی شدند؟
- [ ] آیا تست‌های یکپارچگی (Integration Tests روی دیتابیس تست/SQLite In-Memory یا دیتابیس واقعی) نوشته و پاس شدند؟
- [ ] آیا کل Solution با `dotnet build` بدون هیچ خطا و هشداری (`0 Error, 0 Warning`) کامپایل می‌شود؟
- [ ] در `.agent/state/FEATURES.md` ستون `۴. Infrastructure` این فیچر را `[x]` کن، `CURRENT.md` را برای فیچر بعدی آماده کن و ۱ خط گزارش تکمیل نهایی به `.agent/state/HISTORY.md` اضافه کن.
