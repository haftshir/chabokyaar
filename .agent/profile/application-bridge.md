# پروتکل اتصال UI به لایهٔ Application (`application-bridge.md`)

> **هدف این سند:** نحوهٔ ارتباط تمیز و استاندارد بین `Chabokyaar.UI` و `Chabokyaar.Application` بدون نشت منطق تجاری به ViewModelها و بدون قفل شدن توسعه.

---

## ۱. منبع حقیقت قراردادها و آزادی عمل در Stage 3

1. **ابتدا از رادار بخوان، نه با گشتن کورکورانه در کل ریپو:**
   - پیش از نوشتن یا تغییر هر ViewModel، فایل **`.agent/context/application-contracts.md`** را باز کن تا امضای دقیق تمام `Commands`، `Queries`، `DTOs` و `Enums` موجود را ببینی.
2. **همکاری یکپارچهٔ Application و UI در Stage 3 (`Zero Contract-Gap Lockout`):**
   - در معماری **Turbo v2**، در مرحلهٔ **Stage 3 (`03_UNIFIED_BUILD.md`)** تو مسئول ساخت و اصلاح هم‌زمان `Chabokyaar.Application` و `Chabokyaar.UI` هستی.
   - اگر ViewModel به فیلد جدیدی در `DTO`، فیلتر تازه‌ای در `Query` یا فرمان جدیدی نیاز داشت، **هرگز منطق تجاری را داخل ViewModel ننویس و کار را هم متوقف نکن!** مستقیم قرارداد، Handler و `InMemory` Fake مربوطه را در `Chabokyaar.Application` بساز/تکمیل کن، دستور زیر را بزن تا رادار به‌روز شود و بلافاصله در ViewModel مصرفش کن:
     ```bash
     python .agent/scripts/sync-app-contracts.py
     ```
   - *(تنها استثنا: اگر کاربر صریحاً در پرامپت دستور داد که فقط روی `Chabokyaar.UI` در حالت ایزوله کار کنی، از دادهٔ `*.DesignData.cs` استفاده کن).*

---

## ۲. درز ارتباطی در کد (`CQRS Seam` در `Chabokyaar.UI/Abstractions`)

پروژهٔ `Chabokyaar.UI` عملیات تجاری را فقط از طریق این دو قرارداد فراخوانی می‌کند (یا پل DI متصل به Handlerهای `Chabokyaar.Application`):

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

---

## ۳. سه خط قرمز معماری در ViewModel (`Anti-Corruption Rules`)

1. **ممنوعیت محاسبهٔ تجاری در UI:** جمع کل فاکتور، مالیات، سود، بهای موزون و مانده حساب باید در Core/Application محاسبه و آماده داخل `DTO` تحویل داده شوند. ViewModel فقط وضعیت نمایش (`IsBusy`, `IsEmpty`, `HasError`, فوکوس، فیلتر و فرمت نمایش) را مدیریت می‌کند.
2. **ممنوعیت ارجاع به Entityهای `Core.*` در امضای عمومی ViewModel و XAML Binding:** بایندینگ‌ها فقط به مدل‌های نمایشی و `DTO`های تخت متصل می‌شوند.
3. **ممنوعیت مطلق زنجیره‌سازی غیراتمیک فرمان‌های چنددامنه‌ای از داخل UI:** اگر یک عملیات (مثل قطعی‌سازی فاکتور فروش) هم موجودی انبار را کم می‌کند و هم سند خزانه/حسابداری می‌زند، هماهنگی اتمیک آن (`ADR-04`) باید درون **یک CommandHandler در `Chabokyaar.Application`** انجام شود، نه با صدا زدن ۳ فرمان جداگانه پشت سر هم از داخل ViewModel!
