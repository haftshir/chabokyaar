# ماتریس وضعیت ماژول‌ها و فیچرها (`FEATURES.md`)

> **راهنمای نمادها:** `[ ]` شروع نشده | `[~]` در حال توسعه / بازبینی | `[x]` تکمیل و تست‌شده | `🔒` قفل تا تایید مرحلهٔ قبل
> **قانون طلایی دروازهٔ Infrastructure:** تا زمانی که ستون **`UI Sign-Off (تایید کاربر)`** برای یک فیچر تیک **`[x]`** نخورده باشد، هیچ ایجنتی تحت هیچ شرایطی اجازهٔ نوشتن کدهای `Chabokyaar.Infrastructure` (دیتابیس، EF/Dapper/ORM، Migration، API) برای آن فیچر را ندارد.

## ۱. وضعیت پروژه‌های Solution چابک‌یار

| نام پروژه (`.csproj`) | لایه معماری | نقش و محدوده دامنه | ارتباط با بخش سایدبار `Chabokyaar.UI` | وضعیت پروژه |
|---|---|---|---|---|
| `Chabokyaar.UI` | Presentation (WPF .NET 9) | پوستهٔ دسکتاپ، صفحات MVVM، سیستم طراحی فارسی | کل پوسته (`operations`, `resources`, `finance`, `analytics`, `assistant`) | `[x]` اسکلت آماده |
| `Core.SharedKernel` | Domain Base (Core) | کلاس‌های پایهٔ `Entity<TId>`, `AggregateRoot<TId>`, `IDomainEvent`, `DomainException` | مشترک بین ۵ هستهٔ `Core.*` | `[x]` اسکلت آماده |
| `Core.Catalog` | Domain (Core) | تعریف کالاها/اقلام، واحدها (گرم، شیشه، عدد)، دسته‌بندی، قیمت پایه و بارکد | `resources/catalog` | `[x]` اسکلت آماده |
| `Core.Inventory` | Domain (Core) | انبارها، موجودی لحظه‌ای، حواله ورود/خروج، کاردکس و آستانه‌های هشدار کسری | `resources/inventory-overview`, `resources/thresholds` | `[x]` اسکلت آماده |
| `Core.Commerce` | Domain (Core) | مشتریان/مخاطبان، سفارش‌های فروش و خرید، فاکتور، تخفیف و اقلام سفارش | `operations/orders`, `operations/customers` | `[x]` اسکلت آماده |
| `Core.Treasury` | Domain (Core) | خزانه، صندوق و حساب‌های بانکی، دریافت و پرداخت، چک‌ها، تعهدات و سررسیدها | `finance/treasury-overview`, `finance/commitments` | `[x]` اسکلت آماده |
| `Core.Accounting` | Domain (Core) | کدینگ حسابداری، اسناد روزنامه (دوطرفه تراز)، دفاتر کل/معین/تفصیلی و دوره مالی | `finance/journals`, `analytics/reports` | `[x]` اسکلت آماده |
| `Chabokyaar.Application` | Application (CQRS) | UseCaseها (`Commands`/`Queries`)، `DTO`ها، پورت‌ها (`IRepository`) و آداپتورهای `InMemory` | پل ارتباطی تمام ماژول‌ها با UI | `[x]` اسکلت آماده |
| `Chabokyaar.Infrastructure` | Infrastructure | پیاده‌سازی واقعی دیتابیس، فایل، کش، چاپ و سرویس‌های بیرونی | بدون ارتباط مستقیم با UI (فقط در Composition Root) | `🔒` اسکلت خالی (قفل تا تایید UI) |

---

## ۲. جدول پیگیری فیچرها در خط لولهٔ ۴ مرحله‌ای

| کد فیچر | ماژول Core | عنوان فیچر | Blueprint کاربر | ۱. Core | ۲. App + DTO | ۳. UI + InMemory | ★ UI Sign-Off (تایید کاربر) | ۴. Infrastructure |
|---|---|---|---|---|---|---|---|---|
| `SHELL-00` | — | پوستهٔ پایه WPF، تم، ناوبری و کامپوننت‌ها | `[x]` | — | — | `[x]` | `[x]` | — |
| `CAT-01` | `Core.Catalog` | مدیریت کاتالوگ اقلام و واحدهای سنجش | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `INV-01` | `Core.Inventory` | موجودی انبار و آستانه‌های هشدار | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `COM-01` | `Core.Commerce` | مدیریت مشتریان و طرف‌حساب‌ها | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `COM-02` | `Core.Commerce` | ثبت و مدیریت سفارش / فاکتور فروش | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `TRS-01` | `Core.Treasury` | حساب‌های خزانه، دریافت و پرداخت | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `TRS-02` | `Core.Treasury` | مدیریت چک‌ها، سررسیدها و تعهدات | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
| `ACC-01` | `Core.Accounting` | کدینگ حساب‌ها، ثبت سند روزنامه و دفاتر | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `[ ]` | `🔒` |
