# الگوریتم خط لولهٔ دقیق چابک‌یار (`PIPELINE_ALGORITHM.md` — v2.1 Precision)

> **فلسفهٔ معماری Precision Pipeline v2.1 چابک‌یار:**
> ۱. **تک‌سندیِ شفاف، بدون حدس کورکورانه (`spec.md`):** خبری از ۵ فایل بوروکراتیک قدیمی نیست؛ امّا قبل از نوشتن `spec.md` معماری صفحات با کاربر هم‌تراز می‌شود و در Gate 2 جدول ۱به‌۱ صفحات/ViewModelها و موکاپ مستقیم داخل چت نمایش داده می‌شود.
> ۲. **تفکیک نوبتِ ساخت برای حفظ کیفیت کد (`Stage 3A` ≠ `Stage 3B`):** ساخت هم‌زمان Application و UI در یک پیام واحد ممنوع است چون باعث فشرده‌سازی یک‌خطی، حذف کامپوننت‌های پوسته و باگ‌های غیراتمیک می‌شود! اول در **۳A** فقط Application تمیز و اتمیک + تست‌ها ساخته می‌شود، و در نوبت بعد (**۳B**) تمام بودجهٔ دقت مدل صرف WPF UI استاندارد پوسته می‌شود.
> ۳. **تأخیر هوشمندانهٔ دیتابیس (`Infrastructure Last`):** تا پیش از تیک خوردن `UI Sign-Off`، دیتابیس واقعی قفل می‌ماند.

---

## ۱. ماشین وضعیت و دروازه‌های کیفیت (`State Machine`)

```text
[STAGE 0: Thought Intake] (اختیاری — ثبت دغدغه‌های دامنه در Core.<Domain>.md)
          │
          ▼
[STAGE 1: Domain & Core] (پلی‌بوک: 01_CORE.md)
   ★ دروازهٔ ۱: بستن تصمیم‌های [OPEN] در Core.<Domain>.md ➔ ساخت Core.* + Core.UnitTests
          │
          ▼
[STAGE 2: Topology Alignment + Unified Feature Spec] (پلی‌بوک: 02_FEATURE_SPEC.md)
   گام ۲.۱: هم‌ترازی سریع فهرست صفحات (Routeها) و Modalها با کاربر در چت (ضد تک‌صفحه‌سازی!)
   گام ۲.۲: نگارش spec.md + نمایش مستقیم جدول ۱به‌۱ Route⇄ViewModel و موکاپ ASCII در چت
   ★ دروازهٔ ۲ (Spec Approval): تأیید آگاهانهٔ کاربر بر نقشهٔ صفحات، Workflow و موکاپ
          │
          ▼
[STAGE 3A: Clean Application + InMemory + UnitTests] (پلی‌بوک: 03A_APPLICATION_BUILD.md)
   تمرکز ۱۰۰٪ این نوبت: فقط Chabokyaar.Application (اتمیک/Immutable) + InMemory Seed + تست‌های واحد + sync-app-contracts.py
   (ساخت کد UI در همان نوبت ۳A اکیداً ممنوع است!)
          │
          ▼
[STAGE 3B: Modular WPF UI Build] (پلی‌بوک: 03B_UI_BUILD.md)
   تمرکز ۱۰۰٪ این نوبت: ۱ ViewModel مستقل از PageViewModelBase به ازای هر RouteKey (تزریق مستقیم Handlerها، بدون *Session و بدون ارث‌بری صوری) + DesignData + کامپوننت‌های پوسته + ۴ وضعیت
          │  ▲
          └──┴── تست دسکتاپ توسط کاربر و اصلاحات با کیفیت استاندارد ──┘
          ▼
   ★ دروازهٔ ۳ (UI Sign-Off): رضایت اجرایی کاربر و تیک خوردن در FEATURES.md
          │
          ▼
[STAGE 4: Real Infrastructure] (پلی‌بوک: 04_INFRASTRUCTURE.md — فقط پس از UI Sign-Off)
```

---

## ۲. جدول مرز اختیارات ایجنت در حلقهٔ بازخورد (`Stage 3B Feedback Rules`)

| نوع بازخورد کاربر پس از اجرای دسکتاپ | اقدام استاندارد ایجنت | قانون ضد سرهم‌بندی |
|---|---|---|
| **اصلاح بصری، اصلاح Modal، اعتبارسنجی، فوکوس، کیبورد یا ستون‌های جدول** | اصلاح تمیز در `Chabokyaar.UI` با رعایت کامل `resources-catalog.md` و کامپوننت‌های `<comp:FormField>` / `<comp:EmptyStateView>` | ممنوعیت XAML فشرده یا کد رنگ `#Hex` یا ارسال رشته به `RelayCommand<bool>`. |
| **نیاز به فیلد جدید در `DTO`، فیلتر تازه در `Query`، یا یک `Command` کمکی** | تکمیل تمیز در `Chabokyaar.Application` (با حفظ اتمیک‌بودن + تست) + `sync-app-contracts.py` + اتصال به ViewModel مربوطه | ممنوعیت انجام محاسبهٔ تجاری در ViewModel یا شکستن ایمنی Rollback. |
| **شکستن ۱ صفحه به چند صفحه یا افزودن صفحه/Route جدید** | ۱. به‌روزرسانی جدول ۱به‌۱ صفحات و ViewModelها در `spec.md` و اعلام در چت.<br>۲. ساخت کلاس ViewModel **کاملاً مستقل** از `PageViewModelBase` برای هر صفحه با تزریق مستقیم Handlerهای خودش. | 🚫 **اکیداً ممنوع:** ساخت زیرکلاس‌های خالی ۲ خطی از یک God-ViewModel مشترک! |
| **تغییر قانون بنیادی کسب‌وکار (`Core Invariant`) یا مرز مالکیت بین دو دامنه** | توقف تغییر آن قانون، پرسش کوتاه با ۲ گزینه از کاربر و به‌روزرسانی `Core.<Domain>.md` پس از تأیید | قوانین مالی و دامنه بدون اجازهٔ کاربر عوض نمی‌شوند. |

---

## ۳. قوانین بیلد ترتیبی و بهداشت وضعیت (`Sequential Build & State Hygiene`)

1. **ممنوعیت مطلق اجرای موازی دستورات `dotnet`:**
   - هرگز دو دستور `dotnet build` یا `dotnet test` را هم‌زمان/موازی اجرا نکن! اجرای هم‌زمان باعث قفل شدن DLLهای مشترک (`Chabokyaar.Application.dll` / `Core.*.dll`) و هدر رفتن زمان می‌شود. همیشه دستورات بیلد/تست را **تک‌به‌تک و ترتیبی** اجرا کن.
2. **بیلد هدفمند پروژه‌های درگیر:**
   - در Stage 1: `dotnet test tests/Core.UnitTests/Core.UnitTests.csproj -nologo`
   - در Stage 3A: `dotnet test tests/Chabokyaar.Application.UnitTests/Chabokyaar.Application.UnitTests.csproj -nologo`
   - در Stage 3B: `dotnet build Chabokyaar.UI/Chabokyaar.UI.csproj -nologo`
3. **حفظ سبکی اسناد وضعیت:**
   - تنها سند طراحی هر فیچر: `.agent/blueprint/features/<feat>/spec.md`.
   - فایل `.agent/state/CURRENT.md` همیشه **≤ ۳۵ خط** بماند و تاریخچه فقط ۱ خط در `.agent/state/HISTORY.md` ثبت شود.
