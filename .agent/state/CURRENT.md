# CURRENT STATE — وضعیت لحظه‌ای پروژه (Hot Context)

> **قانون ایجنت:** این فایل تنها نقطهٔ شروع توست. پس از پایان هر تسک، این فایل را به‌روز کن تا ایجنت بعدی (در سشن جدید و با توکن صفر) دقیقاً بداند کجا هستیم. این فایل هرگز نباید از ۴۰ خط بیشتر شود.

## ۱. موقعیت فعال (Active Pointer)
- **Active Domain / Module:** `Catalog` (`Core.Catalog` -> بخش `resources/catalog` در UI)
- **Active Feature ID:** `CAT-01` (تعریف و مدیریت اقلام و کالاها / عطرها و واحدها)
- **Active Pipeline Stage:** `STAGE 0 — WAITING FOR HUMAN BLUEPRINT` *(آمادهٔ دریافت توضیحات کاربر)*
- **UI Sign-Off Status:** `[ ] NOT APPROVED` *(ساخت Infrastructure در این وضعیت اکیداً ممنوع است)*

## ۲. فایل‌های مرجع این فیچر (فقط همین‌ها را بخوان)
- **قوانین دامنه (توضیحات کاربر):** `.agent/blueprint/features/catalog-items/domain_rules.md`
- **مشخصات صفحات UI (توضیحات کاربر):** `.agent/blueprint/features/catalog-items/views_spec.md`
- **پلی‌بوک فعال:** پس از تکمیل Blueprint توسط کاربر، از `.agent/playbooks/01_CORE.md` شروع کن.

## ۳. کارهای انجام‌شده در فیچر فعلی
- [x] پوستهٔ پایهٔ `Chabokyaar.UI` و اسکلت کامل ۹ پروژهٔ Solution (`Core.SharedKernel`, `Core.Catalog`, `Core.Inventory`, `Core.Commerce`, `Core.Treasury`, `Core.Accounting`, `Chabokyaar.Application`, `Chabokyaar.UI`, `Chabokyaar.Infrastructure`) در `Chabokyaar.slnx` آماده و قابل بیلد است.
- [ ] تکمیل Blueprint فیچر اول توسط کاربر
- [ ] Stage 1: پیاده‌سازی `Core.Catalog` + تست‌های واحد دامنه
- [ ] Stage 2: پیاده‌سازی Command/Query/DTO و `InMemory` فیک در `Chabokyaar.Application`
- [ ] Stage 3: ساخت صفحات واقعی در `Chabokyaar.UI` و چرخهٔ اصلاح با کاربر تا دریافت `UI Sign-Off`
- [ ] Stage 4: پیاده‌سازی دیتابیس و سرویس‌های واقعی در `Chabokyaar.Infrastructure`

## ۴. اقدام فوری بعدی (Next Immediate Action)
1. از کاربر بپرس روی کدام ماژول/فیچر می‌خواهد کار را آغاز کند (پیشنهاد استاندارد طبق ترتیب وابستگی دامنه: `Core.Catalog` یا `Core.Treasury`) و فایل‌های `domain_rules.md` و `views_spec.md` آن فیچر را با توضیحات کاربر پر کن.

## ۵. ابهامات / سوالات باز از کاربر (Open Questions / Blockers)
- واحد پول پایه در محاسبات دامنه و نمایش پیش‌فرض سیستم «تومان» باشد یا «ریال»؟
