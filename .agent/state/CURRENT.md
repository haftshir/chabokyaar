# CURRENT STATE — وضعیت لحظه‌ای پروژه (Hot Context)

> این فایل نقطهٔ شروع ایجنت است. مسیر مرحله‌ها را از `AGENTS.md` ریشهٔ پروژه بخوان. پس از هر تسک این فایل را به‌روز کن و زیر ۴۰ خط نگه دار.

## ۱. موقعیت فعال
- **مرحله:** `STAGE 4 — AWAITING USER UI REVIEW & SIGN-OFF`؛ Stage 2B v0.10 و طراحی v5.2 مصوب؛ برنامهٔ v0.4 تأیید و پیاده شد؛ بیلد صفر خطا و هشدار، 108 تست موفق؛ بازبینی اجرایی و UI Sign-Off باز است.
- **Feature فعال:** `INV-01` — INV-W05/W06/W15؛ کاردکس مستقل کالا، گزارش ارزش جایگزینی موجودی، هشدار کمبود و اتمام موجودی در Hub.
- **دامنهٔ فعال:** کاردکس مستقل و سند معکوس انتقال، گزارش خلاصهٔ ارزش جایگزینی، هشدار کم‌موجودی و اقلام صفر در «نیازمند توجه» قابل اسکرول و زیرصفحهٔ مستقل با ماندهٔ تفکیکی انبار/دسته؛ آستانه تجمعی ثابت. تأییدهای UI پیشین محفوظ‌اند.
- **مسیر نیازمندی‌ها:** [برنامهٔ اجرای Stage 4](../blueprint/features/inventory/ui_delivery.md)، [طرح مصوب v5.2](../blueprint/features/inventory/ui_ux_design.md)، [گردش Application](../blueprint/features/inventory/application_workflows.md)، [نقشهٔ فیچر](../blueprint/features/inventory/feature_map.md)، [رادار قراردادها](../context/application-contracts.md).
- **زمینهٔ موقتاً کنار گذاشته‌شده:** `PLT-01` در Stage 4؛ UI Sign-Off هنوز ثبت نشده است. به درخواست کاربر فعلاً Stage 4 فیچرهای دیگر آغاز نمی‌شود تا ساخت فیچرها تثبیت شود.
- **زمینهٔ تکمیل‌شده:** Core و Application برای `PLT-01` پیاده و تست شده‌اند؛ طراحی UI تأیید و پیاده‌سازی Stage 4 آغاز شده است. Infrastructure در انتظار UI Sign-Off است.

## ۲. اقدام بعدی
- 2026-12-23: کاربر برنامهٔ v0.4 را تأیید و درخواست اجرا کرد؛ کاردکس، سند معکوس، خلاصهٔ ارزش و هشدار Hub به CQRS و InMemory متصل شدند. بازبینی Desktop و UI Sign-Off مستقل باقی است.
- 2026-12-23: کاربر انتقال وضعیت به Stage 4 را خواست؛ پیش‌نویس برنامهٔ اجرای v0.4 ثبت شد. تأیید محدوده و نسخهٔ اجرا پیش از کدنویسی و UI Sign-Off پس از بازبینی مستقل‌اند.
- 2026-12-23: Stage 2B v0.10 تکمیل شد؛ فهرست مشترک و ماندهٔ تفکیکی، Application 28/28، Core 80/80، بیلد صفر خطا/هشدار و رادار 127 قرارداد. برنامهٔ اجرای Stage 4 و UI Sign-Off جدید در انتظار تأیید مستقل‌اند.
- 2026-12-23: UI UX Design Approval v5.2 ثبت شد؛ کاربر موکاپ را مشاهده و تأیید کرد و انتقال به 2B را مشروط به بسته بودن سؤال‌ها و مشخص بودن تغییرات خواست. INV-UX20..24 و INV-A23/24 بسته، گردش v0.10 مصوب؛ اقدام بعدی تکمیل Query مشترک و ماندهٔ تفکیکی، تست/بیلد و همگام‌سازی رادار. Stage 4 نیازمند تأیید برنامهٔ اجرا؛ UI Sign-Off جدید هنوز باز است.
- 2026-12-23: Stage 2B v0.9 تکمیل شد؛ فیلتر، صفحه‌بندی، ماندهٔ تاریخی و برگشت انتقال اتمیک؛ Application 27/27، Core 80/80، بیلد صفر خطا/هشدار و رادار 126 قرارداد. INV-A20..22 بسته‌اند.
- 2026-12-23: پس از تکمیل Stage 2B v0.9، طراحی Stage 3 کاردکس، گزارش ارزش (v0.4) و هشدار Hub (v0.6) بررسی شود.
- 2026-12-23: ممیزی Inventory؛ چهار زیرصفحه و عملیات v0.1..0.3 تأیید شده‌اند؛ کاردکس و سند معکوس، UI گزارش ارزش و هشدار Hub، یکپارچگی Commerce و Infrastructure باقی‌اند.
- 2026-12-23: UI Sign-Off مدیریت انبار و انبارگردانی v0.3 پس از اصلاحات با پیام «تایید شد .» ثبت شد؛ برنامهٔ Stage 5 نیازمند تأیید جداگانه است.
- 2026-12-22: Stage 4 v0.3 پیاده شد؛ دو زیرصفحه به InMemory متصل شدند؛ Core 80/80، Application 24/24 و بیلد UI بدون خطا/هشدار. بازبینی نسخهٔ اجرایی و UI Sign-Off مستقل باقی است.
- 2026-12-22: فیلتر همهٔ انبارها، برند انتخابی با تکمیل خودکار از تمام صفحات کاتالوگ، و فیلتر خالی بدون محدودیت؛ بیلد صفر خطا/هشدار.
- 2026-12-22: فیلتر برند خالی نمای مدیریت موجودی به null تبدیل شد تا هر پنج قلم نمونهٔ مشترک نمایش داده شوند.
- 2026-12-22: اجرای Debug با دادهٔ نمونهٔ InMemory (۵ کالا و ۵ انبار، ورود admin/1234)؛ اجرای خالی با `--empty` برای تست onboarding.
- 2026-12-22: عملیات جدول و فرم مشترک انتقال، ضایعات، آستانه و وضعیت به Handlerهای واقعی متصل شد؛ اقدام بعدی: بازبینی اجرایی سناریوهای v0.2 و UI Sign-Off مستقل.
- 2026-12-22: عرض نسبی و حداقل عرض ستون‌های موجودی، هزارگان فارسی و نمایش قیمت null با «نامعلوم» اعمال شد؛ قرارداد قیمت جایگزینی همچنان اجباری (CAT-R04) است؛ بیلد صفر خطا/هشدار، ۹۳ تست موفق. جداکنندهٔ زندهٔ ورودی قیمت و استایل هدر نیز برقرارند.
- 2026-12-22: بازخورد چهار نمای موجودی/بسته/تعریف/مرجع پیاده شد؛ ۹۳ تست موفق و بیلد صفر خطا/هشدار؛ تصاویر واقعی نیازمند داده مرجع و UI Sign-Off باز است.
- 2026-12-22: فرم تعریف کارت v2.3، انتخابگر مرجع و دیالوگ تخصیص بازسازی شدند؛ بیلد خروجی جداگانه ۰ خطا/هشدار، ۹۳ تست موفق؛ بازبینی Desktop طبق درخواست کاربر انجام نشد.
- 2026-12-22: منابع محلی Visibility در پنج نمای Inventory برای رفع XDG اصلاح شدند؛ بیلد UI صفر خطا/هشدار.
- 2026-12-22: دروازهٔ v2.3 و برنامهٔ v0.1 ثبت گروهی قبلاً تأیید و پیاده شده‌اند؛ افتتاحیهٔ مستقل قلم موجود مصوب است.
- 2026-12-22: B07..09 قطعی؛ CAT-D10 تطبیق شد (`Unspecified` همان Flat)؛ تست Core موفق.
- 2026-12-22: پرامپت ۱ و Gate 1 کاتالوگ کامل شد؛ D13/14 مصوب، ProductProfile/variant و فیکساتور، تشخیص تکرار و Money ریالی پیاده شد؛ ۷۴ تست Core و ۱۵ تست Application موفق، بیلد بدون خطا/هشدار.
- Stage 0 برای `TRS-01` و `ACC-01` تکمیل شد؛ ADR-01..04 و تمام تصمیم‌های `TRS-D01..08` و `ACC-D01..09` قفل شدند.
- 2026-12-22: پرامپت ۲ و Gate 1 انبار تکمیل شد؛ INV-D11/12 مصوب، Money ریالی و تبدیل سازگار تومان پیاده شد؛ 76 تست Core و 15 تست Application موفق، بیلد بدون خطا/هشدار.
- 2026-12-22: Stage 2A CAT v0.1 و INV v0.5 مصوب؛ Stage 2B قراردادهای مرجع، کاتالوگ، پیش‌نویس، ثبت اتمیک و فهرست ترکیبی پیاده شد. 76 تست Core، 17 تست Application، build صفر خطا/هشدار؛ 102 قرارداد در رادار.
- 2026-12-22: طرح v2.3 مصوب در محدودهٔ مستقل؛ پرچم مبدأ، تأیید حذف و بازیابی خودکار آخرین بسته قطعی. برنامهٔ v0.1 و افتتاحیهٔ مستقل مصوب و پیاده‌اند؛ UI Sign-Off باز است.

## ۳. بازبینی فرایند
- نقشهٔ `architecture/SOLUTION_MAP.md` با پروژه‌ها و ارجاع‌های موجود تطبیق داده شد؛ `Core.UnitTests` در فایل Solution ثبت نشده است.
- نقشهٔ `feature_map.md` از اولین پیاده‌سازی ساخته و برای تکمیل فیچر راستی‌آزمایی می‌شود. برای `AIF-01` ابتدا Thought Intake و مرزهای Core ثبت می‌شوند.
- مرحلهٔ ۲ به طراحی فرایند (۲A) و ساخت Application (۲B) تقسیم شد. روال گفت‌وگو و تأیید در `architecture/STAGE_DECISIONS.md` برای ۲A، ۳، ۴ و ۵ اجباری است.
- Core.SharedKernel، Core.Treasury و Core.Accounting در Stage 1 پیاده‌سازی و تست شدند؛ برش Onboarding برای Treasury و Accounting در Application پیاده شده است.

### آخرین وضعیت
- 2026-12-21: Stage 4 PLT-01 با قراردادهای `application_workflows.md v0.3` بازطراحی شد؛ UI چندانباره/چندحسابی و گزارش صریح شکاف قرارداد در `ui_delivery.md` ثبت شد. UI Sign-Off هنوز باز است.
- 2026-12-21: Stage 4 برای PLT-01 اجرا شد؛ پنجره‌ی Bootstrap، انتخاب fragrance.db، ورود PIN، onboarding چهارمرحله‌ای و handoff به Shell پیاده‌سازی شد. UI Sign-Off هنوز پس از بازبینی بصری کاربر باز است.
- `ACC-01`، `Core.Accounting` و `Core.Platform` در Stage 1 پیاده‌سازی و تست شدند؛ workflowهای `PLT-01` تأیید و Application آن در Stage 2B پیاده/تست شد.
- آخرین تکمیل Core.Accounting: زیرحساب خزانه، معکوس/تعدیل سند، گزارش سود و قرارداد Auto-Posting؛ تست‌های Core حسابداری پاس شدند.
- برش مستقل Onboarding برای `TRS-01` و `ACC-01` و Application مربوط به `PLT-01` در Stage 2B پیاده و تست شده‌اند؛ UI Platform در Stage 4 و Infrastructure در انتظار UI Sign-Off است.
- ممیزی Stage 1 در 2026-12-19 برای SharedKernel، Treasury و Accounting موفق شد: قراردادهای ID/Money، استقلال Coreها، تست‌های واحد و build کل Solution بدون خطا/هشدار تأیید شد.
- 2026-12-21: Stage 4 correction applied: Login and Onboarding are separate windows; + actions use labeled centered modals; finance toggles are independent with explicit default-cashbox fallback. UI Sign-Off remains pending.
- 2026-12-21: Stage 4 visual refinement applied: active step styling, centered section headings, modal scrim, finance checkbox/card styling, and confirmed 4–6 digit admin PIN.
- 2026-12-21: PLT-01 visual hierarchy refinements completed; build passed with 0 warnings/errors.
- 2026-12-21: Repaired Platform UI text encoding; Persian labels restored and verified by source scan.
- 2026-12-21: Feature status audit: CAT-01 awaits Stage 2A; INV-01 is at Stage 3 (v0.4 scope); TRS-01/ACC-01 have onboarding-only Stage 2B delivery; AIF-01/COM-01/COM-02 and Wave 2 remain at Stage 0 or not started. PLT-01 UI Sign-Off remains pending.
