# نقشهٔ ساختار Solution و مرز پروژه‌ها (`SOLUTION_MAP.md`)

مرجع وضعیت فیچرها `.agent/state/FEATURES.md`، نقشهٔ ترتیب ساخت `.agent/state/ROADMAP.md` و مرجع مرزهای دامنه `.agent/blueprint/SYSTEM_DOMAINS_MAP.md` است.

## ۱. ساختار ریپازیتوری

```text
Chabokyaar/
├── Chabokyaar.slnx
├── AGENTS.md                        # نقطهٔ ورود ایجنت (Precision Pipeline v2.1)
├── .agent/
│   ├── architecture/                # PIPELINE_ALGORITHM, UX_DECISION_ENGINE, SOLUTION_MAP, STAGE_DECISIONS, MODEL_ROUTING
│   ├── blueprint/
│   │   ├── 00_DOMAIN_VISION.md      # چشم‌انداز کلان دامنه
│   │   ├── SYSTEM_DOMAINS_MAP.md    # مرز مالکیت هسته‌ها و ADR-01..04 (همه DECIDED)
│   │   ├── _templates/              # core_ledger.template.md و feature_spec.template.md
│   │   ├── cores/                   # ۸ تصمیم‌نامهٔ دائمی هسته‌ها (Core.*.md)
│   │   └── features/<feat>/spec.md  # تنها سند یکپارچهٔ هر فیچر (Workflow + Contracts + UX)
│   ├── context/                     # application-contracts.md (رادار خودکار قراردادهای C#)
│   ├── playbooks/                   # پلی‌بوک‌های ۴ مرحله‌ای (00 تا 04)
│   ├── profile/                     # resources-catalog.md, wpf-shell-guide.md, application-bridge.md
│   ├── scripts/                     # sync-app-contracts.py, sync-resources-catalog.py
│   └── state/                       # CURRENT.md (≤35 خط), FEATURES.md, ROADMAP.md, HISTORY.md
├── Core.SharedKernel/               # Entity, AggregateRoot, Money (ریال), شناسه‌ها و Primitives
├── Core.Platform/                   # راه‌اندازی، پروفایل کسب‌وکار، احراز هویت PIN
├── Core.AiFragrance/                # دامنهٔ هوشمندی و پیشنهاد عطر
├── Core.Catalog/                    # کاتالوگ اقلام، پروفایل عطر، واحدها، قیمت جایگزینی، فرمول
├── Core.Inventory/                  # انبارها، موجودی، گردش، انبارگردانی، کاردکس و بهای موزون
├── Core.Commerce/                   # طرف‌حساب‌ها (مشتری/تأمین‌کننده)، فاکتور فروش و خرید
├── Core.Treasury/                   # صندوق، بانک، کارتخوان، دریافت/پرداخت، چک و تعهدات
├── Core.Accounting/                 # حساب‌های سیستمی، دسته‌های هزینه، اسناد دوطرفه، سال مالی و سود/زیان
├── Chabokyaar.Application/          # CQRS Commands/Queries/DTOs/Handlers، پورت‌ها و آداپتورهای InMemory
├── Chabokyaar.UI/                   # پوستهٔ دسکتاپ WPF .NET 9 (RTL فارسی، MVVM، ۵ ماژول سایدبار)
├── Chabokyaar.Infrastructure/       # پیاده‌سازی واقعی دیتابیس و سرویس‌ها (فقط در Stage 4 پس از UI Sign-Off)
└── tests/
    ├── Core.UnitTests/              # (توجه: هنگام تست، مسیر csproj را مستقیم به dotnet test بده)
    └── Chabokyaar.Application.UnitTests/
```

## ۲. جدول وابستگی‌های مجاز معماری تمیز

| پروژه | ارجاع مجاز | خط قرمز (ممنوعیت مطلق) |
|---|---|---|
| `Core.SharedKernel` | هیچ | بدون هیچ پکیج NuGet یا منطق تجاری خاص یک دامنه |
| `Core.<Domain>` (۷ هسته) | فقط `Core.SharedKernel` | **صفر پکیج NuGet خارجی**، **صفر رفرنس بین دو پروژهٔ `Core.*`**، ممنوعیت `float`/`double` برای پول و مقدار |
| `Chabokyaar.Application` | `Core.SharedKernel` + پروژه‌های `Core.*` | بدون رفرنس به `UI` یا `Infrastructure`؛ ممنوعیت برگرداندن مستقیم Entity به UI؛ ممنوعیت `NoOp` فریبنده |
| `Chabokyaar.UI` | فقط `Chabokyaar.Application` | بدون رفرنس به `Infrastructure` یا پکیج دیتابیس؛ **صفر محاسبهٔ تجاری در ViewModel**؛ صفر `#Hex` خام |
| `Chabokyaar.Infrastructure` | `Application` + `Core.*` | ورود به کدنویسی آن برای هر فیچر تا پیش از تیک خوردن `UI Sign-Off` ممنوع است |
