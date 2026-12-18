# پلی‌بوک مرحله ۱: هستهٔ دامنه (`01_CORE.md`)

> **محدودهٔ اعمال:** پروژه‌های `Core.SharedKernel`، `Core.Catalog`، `Core.Inventory`، `Core.Commerce`، `Core.Treasury` و `Core.Accounting`.
> **پیش‌نیاز مطالعهٔ اجباری پیش از کدنویسی:** فقط `.agent/state/CURRENT.md`، `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` (مرز مالکیت دامنه‌ها و `ADR`ها)، **فایل تصمیم‌نامهٔ هستهٔ هدف `.agent/blueprint/cores/Core.<Domain>.md`** (و `Core.SharedKernel.md` در صورت نیاز به Primitives مشترک) و فایل `.agent/blueprint/features/<active>/domain_rules.md` (در صورت فعال بودن یک فیچر خاص) را بخوان. فایل‌های XAML و UI را در این مرحله باز نکن!

---

## ۰. 🛑 دروازهٔ اجباری پیش از کدنویسی Core (تطبیق تصمیم‌نامه و پرسش از کاربر)

کاربر پیش از رسیدن به این مرحله، ملاحظات، دغدغه‌ها و خواسته‌هایش دربارهٔ کل این هسته را در فایل **`.agent/blueprint/cores/Core.<Domain>.md`** تخلیه و ثبت کرده است. **هیچ ایجنتی تحت هیچ شرایطی حق ندارد مستقیم شروع به نوشتن فایل‌های `.cs` در `Core.<Domain>` کند!** ابتدا باید این ۴ گام را اجرا کنی:

1. **خوانش و تطبیق ۱۰۰٪ تصمیم‌نامهٔ هسته:**
   - تمام آیتم‌های فایل `.agent/blueprint/cores/Core.<Domain>.md` را بخوان: قوانین قطعی (`<PREFIX>-R##`)، تصمیم‌های باز (`<PREFIX>-D##`)، نقشهٔ موجودیت‌ها، نقاط تماس مرزی با سایر هسته‌ها و صندوق فیچرهای آتی (`<PREFIX>-F##`).
   - اگر کدهایی از قبل در `Core.<Domain>` وجود دارد، ملاحظات جدید فایل را با کد فعلی تطبیق بده تا ببینی کدام Entity یا Value Object نیاز به توسعه یا بازآرایی دارد.
   - فیچرهای آتی (`Future Features Backlog`) را بررسی کن: آن‌ها را الان کدنویسی نکن (پرهیز از Over-Engineering)، اما مطمئن شو طراحی فعلی Aggregateها راهِ اضافه شدن بعدی آن‌ها را نمی‌بندد!
2. **ارائهٔ خلاصهٔ تطبیق و پرسش اجباری دربارهٔ موارد `[OPEN]`:**
   - اگر در فایل `Core.<Domain>.md` حتی **یک تصمیم باز (`[OPEN]`)** وجود دارد (یا ابهامی بین ملاحظات فایل و `ADR`های باز هست)، **کدنویسی را متوقف کن!**
   - در چت یک **خلاصهٔ مهندسی کوتاه از تأثیر ملاحظات بر مدل `Core.<Domain>`** به کاربر ارائه بده و سوالات مربوط به آیتم‌های `[OPEN]` را شفاف (با گزینه‌های الف/ب) از کاربر بپرس.
3. **قفل کردن تصمیمات نهایی کاربر در فایل تصمیم‌نامه:**
   - پس از دریافت پاسخ و تایید نهایی کاربر، ابتدا فایل `.agent/blueprint/cores/Core.<Domain>.md` را آپدیت کن: وضعیت آیتم‌ها را از `[OPEN]` به `[DECIDED — YYYY-MM-DD]` تغییر بده، شمارندهٔ تصمیم‌های باز را `0` و وضعیت سرصفحه (`Foundation Status`) را `READY_FOR_CORE_CODING` کن.
4. **شروع کدنویسی تمیز `Core.<Domain>` و تست‌های واحد:**
   - تنها پس از نهایی‌سازی مرحلهٔ ۳، کلاس‌های `Core.<Domain>` و تست‌های واحد `tests/Core.UnitTests` را بنویس و پس از پاس شدن تست‌ها، ستون وضعیت قوانین پیاده‌سازی‌شده در `Core.<Domain>.md` را `[x] Implemented` کن.

---

## ۱. قوانین طلایی و غیرقابل‌مذاکرهٔ `Core.*`

1. **صفر وابستگی خارجی (Pure .NET 9 C#):**
   - فایل `.csproj` هر پروژهٔ `Core.*` باید `net9.0` خالص با `<Nullable>enable</Nullable>` باشد.
   - اضافه کردن **هرگونه** پکیج NuGet زیرساختی یا کمکی (مانند `EntityFrameworkCore`، `System.Text.Json` атрибуت‌های دیتابیس مثل `[Table]`/`[Column]`، یا وابستگی به WPF) **اکیداً ممنوع** است.
2. **استقلال مطلق دامنه‌ها از یکدیگر (Bounded Context Isolation):**
   - `Core.Commerce` اجازه ندارد به `Core.Catalog` یا `Core.Inventory` یا `Core.Treasury` رفرنس مستقیم (`ProjectReference`) داشته باشد!
   - ارتباط بین دامنه‌ها فقط از طریق **شناسه‌های تایپ‌شده (`Strongly-Typed IDs`) یا مقادیر ساده** است (مثلاً در `Core.Commerce` یک `readonly record struct CatalogItemId(Guid Value)` یا `Guid CatalogItemId` نگه می‌داریم، نه کلاس `CatalogItem`!). هماهنگی بین دو دامنه وظیفهٔ لایهٔ `Chabokyaar.Application` است.
3. **پرهیز از مدل دامنهٔ کم‌خون (Rich Domain Model over Anemic Model):**
   - پراپرتی‌های موجودیت‌ها نباید `public set;` باز داشته باشند (`private set;` یا `init;`).
   - تغییر وضعیت موجودیت‌ها فقط از طریق متدهای بامعنای دامنه انجام شود (مثلاً `order.Confirm()`, `cheque.MarkAsCleared(clearedDate)`, `journalEntry.AddLine(...)`).
   - تمام قوانین تغییرناپذیر کسب‌وکار (**Invariants**) که کاربر در `domain_rules.md` نوشته است، باید در سازنده یا متدهای Factory/Domain بررسی شوند (مثلاً مبلغ منفی، عدم تراز بدهکار و بستانکار در سند حسابداری، یا کسری موجودی غیرمجاز).

---

## ۲. استانداردهای کدنویسی دامنهٔ مالی و تجاری چابک‌یار

1. **مبالغ مالی و ارقام دقیق (`decimal` الزامی):**
   - استفاده از `double` یا `float` برای مبالغ پولی، وزن (گرم عطر)، موجودی انبار یا درصد تخفیف/مالیات **خطای بحرانی** است. همیشه از `decimal` (ترجیحاً در قالب Value Object مثل `Money` یا `Quantity`) استفاده کن.
2. **تاریخ و زمان:**
   - در لایهٔ Core تاریخ‌ها به صورت استاندارد میلادی/UTC (`DateTimeOffset` یا `DateOnly`) ذخیره و پردازش می‌شوند تا محاسبات اختلاف روز و سررسید دقیق باشد. تبدیل به تقویم شمسی (`1405/09/25`) مسئولیت لایهٔ نمایش یا Value Object اختصاصی نمایش تاریخ است.
3. **خطاهای دامنه (`DomainException` یا الگوی `Result`):**
   - خطاهای منطقی کسب‌وکار باید دارای کد خطای یکتا و **پیام انسانی شفاف به زبان فارسی** باشند تا لایهٔ Application و UI بتوانند مستقیم در الگوی سه‌بخشی خطا به کاربر نمایش دهند (مثلاً: `"مجموع بدهکار و بستانکار سند حسابداری تراز نیست."`).

---

## ۳. الگوی مرجع کد در `Core.*` (Golden Sample)

```csharp
namespace Core.Catalog.Entities;

public sealed class CatalogItem
{
    public Guid Id { get; private set; }
    public string Code { get; private set; }
    public string Title { get; private set; }
    public string BaseUnitTitle { get; private set; } // مثلاً: گرم، عدد، شیشه
    public decimal UnitPrice { get; private set; }
    public bool IsActive { get; private set; }

    private CatalogItem(Guid id, string code, string title, string baseUnitTitle, decimal unitPrice)
    {
        Id = id;
        Code = code;
        Title = title;
        BaseUnitTitle = baseUnitTitle;
        UnitPrice = unitPrice;
        IsActive = true;
    }

    public static CatalogItem Create(string code, string title, string baseUnitTitle, decimal unitPrice)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new CatalogDomainException("عنوان کالا نمی‌تواند خالی باشد.");
        if (unitPrice < 0)
            throw new CatalogDomainException("قیمت پایه کالا نمی‌تواند منفی باشد.");

        return new CatalogItem(
            Guid.NewGuid(),
            code.Trim(),
            title.Trim(),
            string.IsNullOrWhiteSpace(baseUnitTitle) ? "عدد" : baseUnitTitle.Trim(),
            unitPrice);
    }

    public void UpdatePrice(decimal newPrice)
    {
        if (newPrice < 0)
            throw new CatalogDomainException("قیمت جدید نمی‌تواند منفی باشد.");
        UnitPrice = newPrice;
    }
}
```

---

## ۴. دروازهٔ خروج از مرحله ۱ (Stage 1 Exit Checklist)

پیش از تغییر وضعیت `CURRENT.md` به `Stage 2A — Application Workflow Design` (یا آغاز تعریف فیچرهای روی این Core):
- [ ] آیا تمام ملاحظات و تصمیم‌های فایل `.agent/blueprint/cores/Core.<Domain>.md` با کاربر نهایی شده و هیچ آیتم `[OPEN]` مسدودکننده‌ای باقی نمانده است؟
- [ ] آیا تمام قوانین قطعی در `cores/Core.<Domain>.md` (و `blueprint/features/<active>/domain_rules.md` برای فیچر فعال) در کلاس‌های `Core` پیاده‌سازی و تیک `[x] Implemented` خورده‌اند؟
- [ ] آیا پروژهٔ `Core.<Domain>` هیچ وابستگی غیرمجازی ندارد؟
- [ ] آیا تست‌های واحد (`Unit Tests`) برای حالت‌های موفق و خطاهای دامنه نوشته شده و با `dotnet test` پاس می‌شوند؟
- [ ] آیا بیلد با `0 Error, 0 Warning` انجام شد؟
- [ ] اگر این پیاده‌سازی برای فیچر مشخصی است، مسیر و نام انواع و قواعد Core و تست‌های مربوط را در `blueprint/features/<feat>/feature_map.md` ثبت کن.
- [ ] وضعیت هسته در جدول ۰ فایل `FEATURES.md` و وضعیت `CURRENT.md` را به‌روز کن و ۱ خط به `HISTORY.md` اضافه کن.
