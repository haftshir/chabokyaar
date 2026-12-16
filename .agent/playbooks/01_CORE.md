# پلی‌بوک مرحله ۱: هستهٔ دامنه (`01_CORE.md`)

> **محدودهٔ اعمال:** پروژه‌های `Core.SharedKernel`، `Core.Catalog`، `Core.Inventory`، `Core.Commerce`، `Core.Treasury` و `Core.Accounting`.
> **پیش‌نیاز مطالعه پیش از کدنویسی:** فقط `.agent/state/CURRENT.md` و فایل `.agent/blueprint/features/<active>/domain_rules.md` را بخوان. فایل‌های XAML و UI را در این مرحله باز نکن!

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

پیش از تغییر وضعیت `CURRENT.md` به `STAGE 2`:
- [ ] آیا تمام قوانین ذکرشده در `blueprint/features/<active>/domain_rules.md` در کلاس‌های `Core` پیاده‌سازی شده‌اند؟
- [ ] آیا پروژهٔ `Core.<Domain>` هیچ وابستگی غیرمجازی ندارد؟
- [ ] آیا تست‌های واحد (`Unit Tests`) برای حالت‌های موفق و خطاهای دامنه نوشته شده و با `dotnet test` پاس می‌شوند؟
- [ ] آیا بیلد با `0 Error, 0 Warning` انجام شد؟
- [ ] `CURRENT.md` را به `STAGE 2: APPLICATION` تغییر بده و ۱ خط به `HISTORY.md` اضافه کن.
