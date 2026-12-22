# تاریخچهٔ فشردهٔ پروژه (`HISTORY.md`)

> **قانون مصرف توکن (Append-Only):** هیچ ایجنتی نباید کل این فایل را در Context خود بخواند! در صورت نیاز به سوابق یک فیچر خاص فقط با `grep "FEAT-ID" .agent/state/HISTORY.md` یا خواندن ۱۰ خط آخر (`tail -n 10`) استفاده کن. در پایان هر مرحله فقط **یک خط** با فرمت زیر به انتهای فایل اضافه کن:
> `[YYYY-MM-DD] [FEATURE-ID] [STAGE] [MODEL] Summary of changes & test/build status`

---
[2026-12-16] [SHELL-00] [UI] [INIT] Chabokyaar.UI WPF .NET 9 shell, design tokens, components (FormField, PersianDatePicker, EmptyStateView, ToastHost, RiskConfirmDialog) & modular PageRegistry initialized.
[2026-12-16] [ARCH-01] [SYSTEM] [GEMINI-4-CARBON] Restructured .agent governance system for multi-Core Clean Architecture with Core->App->UI(InMemory)->Infra pipeline and human blueprint folder.

[2026-12-16] [ARCH-02] [SOLUTION] [GEMINI-4-CARBON] Scaffolded 9-project Clean Architecture solution in Chabokyaar.slnx (Core.SharedKernel, 5 Core.* modules, Chabokyaar.Application, Chabokyaar.UI, Chabokyaar.Infrastructure) and synced .agent catalogs.

[2026-12-16] [ARCH-03] [BLUEPRINT] [GEMINI-4-CARBON] Added .agent/blueprint/SYSTEM_DOMAINS_MAP.md (domain ownership boundaries, cross-domain port rules, anti-deceptive NoOp rule, two-wave roadmap & open ADRs 01-04) and wired AGENTS.md, playbooks, and state files.
[2026-12-17] [ARCH-04] [CORE-LEDGERS] [GEMINI-4-CARBON] Added per-Core Thought Intake & Decision Ledger system (.agent/playbooks/00_THOUGHT_INTAKE.md with Silent-Capture & Capture-and-Ask modes, 6 separate .agent/blueprint/cores/Core.*.md files, template, and mandatory pre-coding reconciliation/Q&A gate in 01_CORE.md & AGENTS.md).
[2026-12-17] [STATE] Reset the active pointer to Stage 0 with no selected feature; retained the roadmap, architecture and decision ledgers.
[2026-12-18] [CORE-PLATFORM] Started Stage 0 decision intake; PLT-D01 is first of four open decisions.
[2026-12-18] [CORE-PLATFORM] Recorded the temporary PIN lockout policy and reviewed the restored domain map; PLT-D02 through PLT-D04 remain open.
[2026-12-18] [CORE-PLATFORM] Recorded the original-format logo storage, blocking fragrance database selection, and onboarding defaults; only PIN lockout parameters remain open.
[2026-12-18] [CORE-PLATFORM] Confirmed five failed PIN attempts and a one-minute lockout; closed the ledger decisions and retained Stage 0.
[2026-12-18] [CORE-PLATFORM] Completed Stage 1 domain implementation; solution build passed with zero warnings and errors, and all 22 unit tests passed.
[2026-12-18] [PLT-01] Completed Stage 2 with resumable onboarding, PIN authentication, InMemory adapters and contract sync; clean solution build, 10 Application tests and 22 Core tests passed.
[2026-12-18] [PIPELINE] Added Stage 3 UI UX Creation and its design approval gate; renumbered UI and Infrastructure to Stages 4/5 and routed PLT-01 to design.
[2026-12-18] [PIPELINE] Reviewed the workflow and noted that AGENTS.md disagrees with the pipeline documents on stage numbering and design approval.
[2026-12-18] [PIPELINE] Split Application into workflow design and implementation; added user interviews, decision logs, and explicit approvals for Stages 2A, 3, 4, and 5.
[2026-12-18] [PIPELINE] Added a living feature map template and made its verification a requirement for feature completion.
- 2026-12-18 — آغاز Stage 0 و شنیدن افکار Core.Inventory به درخواست کاربر؛ PLT-01 در Stage 3 متوقف شد.
- 2026-12-18 — ثبت نیازهای انبار و بررسی قابلیت‌های آرشیو Core پیشین؛ تصمیم‌های باز Inventory به هشت مورد رسید.
- 2026-12-18 — ثبت تصمیم‌های INV-D01، INV-D02 و INV-D04؛ پنج تصمیم انبار باز است.
- 2026-12-18 — تصمیم INV-D03 برای ثبت اختیاری موجودی اولیه هنگام تعریف کالا قطعی شد.
- 2026-12-18 — انتخاب‌های قیمت جایگزینی، دلایل کاهش و گزارش ثبت شد؛ مدل هیبریدی نیازمند روشن‌سازی است.
- 2026-12-18 — فهرست دلایل کاهش و روش بررسی ترکیبی سورس پیشین تأیید شد.
- 2026-12-18 — سیاست اضافهٔ انبارگردانی و خواستهٔ برگشت‌ها و قیمت جایگزینی یکسان ثبت شد.
- 2026-12-18 — انتخاب بازگشت میانگین به قبل از خرید حتی پس از فروش و موارد لبهٔ آن ثبت شد.
- 2026-12-18 — تصمیم‌های گزارش، برگشت جزئی و مالکیت قیمت جایگزینی ثبت شد؛ سازگاری محاسبهٔ برگشت باز است.
- 2026-12-18 — نیاز سود تاریخی و قیمت فروش قابل تغییر ثبت و تصمیم تاریخچهٔ قیمت برای رفع تعارض باز شد.
- 2026-12-18 — نیاز به تاریخچهٔ مستقل قیمت جایگزینی علاوه بر اطلاعات سود تاریخی تأیید شد.
- 2026-12-18 — محاسبهٔ میانگین پس از برگشت و پنهان‌بودن بهای خرید در فرم فروش ثبت شد.
- 2026-12-18 — میانگین مبتنی بر موجودی جاری و وضعیت نامشخص پس از بازگشت همهٔ خریدها و صفر شدن موجودی تأیید شد.
- 2026-12-18 — در تطبیق پیش از Core، ابهام محاسبهٔ برگشت و واحد پول پایه برای تصمیم کاربر ثبت شد.
- 2026-12-18 — تومان به عنوان واحد پول پایه ثبت و برای توضیح روش میانگین پس از برگشت آماده شد.
- 2026-12-18 — سیاست بازپخش برگشت خرید تأیید و Stage 1 هستهٔ Inventory آغاز شد.
- 2026-12-18 — هستهٔ INV-01 و ۱۲ آزمون انبار پیاده شد؛ بیلد تمیز و ۴۴ آزمون موفق؛ Stage 2A آمادهٔ طراحی است.
- 2026-12-18 — پیش‌نویس اولیهٔ فرایندهای Stage 2A انبار و سه تصمیم باز نوبت اول گفت‌وگو ثبت شد.
- 2026-12-19 — روایت راه‌اندازی، آستانه‌ها، فهرست ترکیبی محصولات و انبارگردانی قابل ادامه در پیش‌نویس Stage 2A ثبت شد.
- 2026-12-19 — دامنهٔ تجمعی آستانه، کسر فروش پس از شمارش و ثبت اضافه با بهای جاری در پیش‌نویس Stage 2A ثبت شد.
- 2026-12-19 — رفتار خرید و انتقال پس از شمارش و دریافت بهای اضافه تأیید و بستهٔ پیشنهادی Application نسخهٔ v0.4 برای بازبینی آماده شد.
- 2026-12-19 — نسخهٔ v0.4 گردش کار تأیید و Stage 2B انبار تکمیل شد؛ بیلد تمیز و ۵۰ آزمون موفق، آمادهٔ Stage 3.
- 2026-12-19 — پیش‌نویس Stage 3 انبار و سه پرسش دربارهٔ ثبت‌نام، نمای نخست و بازیابی شمارش ثبت شد؛ طرح هنوز تأیید نشده است.
- 2026-12-19 — طراحی Stage 3 انبار موقتاً کنار گذاشته شد؛ Stage 0-A کاتالوگ آغاز و هفت تصمیم باز پیش از کدنویسی Core ثبت شد.
- 2026-12-19 — مدل پروفایل عطر و اقلام فروشگاه، شِمای SQLite، بایگانی و مرزهای واحد، قیمت و مصرف در Stage 0-A ثبت شدند.
- 2026-12-19 — میلی‌لیتر با گرد کردن، عنوان بدون محدودیت زبان، قیمت دستی، کد خودکار و کپی کامل مرجع با نشانی عکس ثبت شدند؛ سه تصمیم باز باقی ماند.
- 2026-12-19 — کد و شناسه، دستهٔ نهایی، ساخت ترکیب هنگام فروش و شرط استفاده از پروفایل دستی در هوش مصنوعی ثبت شدند.
- 2026-12-19 — ثبت دستی با نام و برند، معیار AiUsability و ثبت فرمول تأیید شدند؛ محدودهٔ قلم ترکیب پیش‌ساخته هنوز باز است.
- 2026-12-19 — ساخت سفارشی از روی فرمول و تولید قلم پیش‌ساختهٔ مستقل تأیید شدند؛ فهرست Core برای تأیید نهایی عرضه شد.
- 2026-12-19 — Stage 1 کاتالوگ تأیید، پیاده و راستی‌آزمایی شد؛ ۱۰ تست جدید Catalog و مجموعاً ۶۰ تست موفق، آمادهٔ Stage 2A.

1405-09-28 — Stage 0 Thought Intake برای Core.Treasury و Core.Accounting تکمیل شد؛ تمام تصمیم‌های دامنه و ADR-01..04 قفل شدند و مسیر Stage 1 آماده است.
- 2026-12-19 — Core.SharedKernel primitives, Rial Money, and Treasury/Accounting boundary IDs implemented; unit tests passed.

- 2026-12-19 — Stage 1 Core.Treasury implemented: cash boxes, bank accounts, POS/gateways, cheque lifecycle, tests, and TRS-01 feature map recorded.
- 2026-12-19 — Stage 1 Core.Accounting implemented: ledger skeleton, fiscal periods, balanced journal invariants, defaults, expense categories, party balances, tests, and ACC-01 feature map recorded.
- 2026-12-19 — Core.Accounting completed: treasury subaccounts, reversal/adjustment journals, party balance mutations, posted-only profit reporting, Auto-Posting contracts, and invariant/error tests.
- 2026-12-19 — Stage 1 audit passed for Core.SharedKernel, Core.Treasury, and Core.Accounting: net9.0, zero external Core packages, isolated project references, 72 Core tests, and solution build with 0 errors/0 warnings.
2026-12-20 — Platform Core/Application/UI and tests removed by approval; Core.AiFragrance project added and Stage 0 Thought Intake opened.
2026-12-20 — Fixed MainMenu theme toggle lookup so Light/Dark palette switching no longer fails on DesignSystem URI matching.
2026-12-20 — Fixed live Light/Dark updates by mutating the existing palette dictionary so DynamicResource-bound controls refresh immediately.
2026-12-20 — Removed DashboardView and reduced BuiltInModules to Hub and Settings shell pages; HubView retained.
2026-12-20 — Redesigned SettingsView with centered Gestalt grouping, clearer hierarchy, and functional switch-style CheckBoxes.
2026-12-20 — Added Settings tabs with appearance-only content and routed the active page as تنظیمات / تنظیمات ظاهری.
2026-12-20 — فعال‌سازی Stage 0 برای Core.Platform و ثبت فرایند افتتاح نرم‌افزار، Login/Onboarding چهارمرحله‌ای و تصمیم‌های باز PLT-D06..D11.
2026-12-20 — ثبت جزئیات مرحلهٔ انبار و منابع مالیِ ویزارد Platform، Toggleها، پیش‌فرض‌های خرید/فروش و پیش‌نویس Application Workflow v0.2؛ نبود Application هسته‌های همسایه به‌عنوان وابستگی صریح ثبت شد.
2026-12-20 — تصمیم‌های PLT-D12، PLT-D13 و PLT-D16 دربارهٔ کد یکتا، fallback انبار/صندوق و منابع چندگانه قفل شد؛ برآورد ساخت Application هسته‌های همسایه و راهبرد اجرای موازی ثبت شد.
2026-12-21 — استقلال POS و درگاه قطعی شد؛ پیش‌نویس Application Workflow برای TRS-01 با Portهای Treasury/Accounting و سیاست عدم استفاده از NoOp ثبت شد؛ Stage 2B تا تأیید workflow قفل است.
2026-12-21 — پیش‌نویس Application Workflow برای ACC-01 ثبت شد: Onboarding اتمیک منابع Treasury، زیرحساب بانک در Accounting، موجودی اولیه در دو مسیر و گزارش تفکیکی POS/درگاه با SourceId.
2026-12-21 — Application Workflow v0.1 برای ACC-01 تأیید شد؛ صندوق نیز در Onboarding افزوده شد، خطاهای اعتبارسنجی تجمیعی شدند و Stage 2B عمداً به تعویق افتاد.
2026-12-21 — Workflow هماهنگ Treasury/Accounting برای Onboarding تأیید شد؛ TRS-01 نیز v0.1 Approved شد و ورود به Stage 2B به درخواست کاربر انجام نشد.
2026-12-21 — Stage 2B برای برش Onboarding مشترک Treasury/Accounting پیاده شد؛ Command/Query/DTO/Fake، ساخت اتمیک منابع و اسناد افتتاحیه، sync قراردادها و ۹ تست موفق ثبت شد؛ UI/Infrastructure شروع نشد.
2026-12-21 — تصمیم‌های باز Core.Platform قفل شد؛ وضعیت به READY_FOR_CORE_CODING و Stage 1 تغییر کرد؛ ناسازگاری Applicationهای Onboarding اصلاح شد.
2026-12-21 — Core.Platform در Stage 1 بازسازی شد: BusinessProfile، User/PIN، OnboardingState و تست‌های واحد اضافه شدند؛ Solution با ۰ خطا/هشدار build شد و ۵۰ تست Core پاس شد.
2026-12-21 — Workflowهای Application فیچر PLT-01 در نسخه v0.3 تأیید شدند: username پیش‌فرض مدیر با امکان تغییر، Session حافظه‌ای تا پایان اجرای فعلی، Draft قابل retry و ثبت نهایی All-or-Nothing؛ ورود به Stage 2B مجاز شد.
2026-12-21 — Stage 2B برای PLT-01 پیاده و تست شد: قراردادهای Platform، Bootstrap، onboarding چهارگامه، Login با PIN، Session InMemory، Fakeهای واقعی و ۱۳ تست Application اضافه شدند؛ build کل Solution بدون خطا/هشدار و رادار قراردادها با ۷۷ قرارداد موفق بود.
2026-12-21 — Stage 3 برای PLT-01 آغاز شد: پیش‌نویس UI/UX مسیر کامل startup، انتخاب fragrance.db، Login مستقل، Onboarding چهارگامه و handoff به Dashboard ثبت شد؛ شکاف‌های قرارداد چندمنبعی و Code انبار جداگانه علامت‌گذاری شدند.
2026-12-21 — Stage 2B برای PLT-01 تکمیل شد: Platform به FinancialOnboardingWorkflows متصل شد، چند صندوق/بانک/POS/درگاه پشتیبانی شد، Code انبار اجباری/یکتا شد و ۱۵ تست Application پاس شدند.
2026-12-21 — تأیید UI UX Design برای PLT-01 نسخه v1-draft و محدوده Stage 4 ثبت شد؛ شروع Stage 4 به درخواست کاربر به نوبت بعد موکول ماند.

2026-12-21 — Stage 4 PLT-01 UI implemented: bootstrap/database selection, login, four-step onboarding, Application handler wiring, and shell handoff; UI build passed with 0 errors.
2026-12-21 — Fixed Platform startup DI: registered InMemory Application fakes in Chabokyaar.UI Composition Root; UI build passes with 0 warnings/errors.
2026-12-21 — Fixed PlatformBootstrap XAML resources, PasswordBox styles, malformed margins, and moved Platform View/ViewModel into module folders; UI build passes with 0 warnings/errors.
2026-12-21 — Redesigned PLT-01 Stage 4 against v0.3 Application contracts: multi-warehouse, multi-bank, cashbox, POS/gateway rows, explicit unsupported capability report, and no fake success/NoOp.
2026-12-21 — Corrected PLT-01 Stage 4 per user UI feedback: separate Login/Onboarding windows, centered modal editors with required-field *, labeled cards, independent finance toggles, and explicit default-cashbox fallback; UI build passed.
2026-12-21 — Refined PLT-01 Stage 4 visual hierarchy: active-step indicator, centered headings, full-window modal scrim, Checkbox.Card, balanced finance cards, and two-field 4–6 digit PIN confirmation; UI build passed.
2026-12-21 — Applied visual hierarchy refinements for PLT-01: active step indicator, centered headings, full-window modal scrim, styled finance checkboxes/cards, and confirmed admin PIN fields.
2026-12-21 — Repaired Platform XAML text encoding after accidental mojibake conversion and restored Persian UI labels; build passed.
2026-12-21 — Reconciled feature status, stage approvals, ADR decisions, and onboarding documentation with recorded implementation.
2026-12-21 — Updated solution map against project structure and reviewed cross-domain map without changing domain decisions.
- 2026-12-21: Audited feature stages and existing Core/Application scope; recorded findings in CURRENT.md; no stage transition or product code changes.
- 2026-12-21: Activated INV-01, audited Core/Application and stale UI references; 12 Core and 6 Application inventory tests passed; reconciliation findings recorded in feature_map.md before further implementation.
- 2026-12-22: Captured initial stock batch workflow draft and CAT/INV prerequisites, shared search, draft persistence and atomic commit; new scope awaits decisions and approval; no product code changed.
- 2026-12-22: Recorded batch decisions B01-B03: 20 cards, existing-item increase-stock navigation, mandatory opening stock and independent prices; general product variant design remains open.
- 2026-12-22: Recorded independent volume variants; prepared six gated delivery prompts through Stage 4 and activated CAT-01 Core reconciliation before INV-01 batch implementation.
- 2026-12-22: CAT-01 prompt 1 — Core reconciliation reviewed; CAT-D13/14 and implementation scope await user approval before code.
- 2026-12-22: CAT-01 prompt 1 Gate 1 passed: D13/14 approved, ProductProfile/variants, fixative identity and rial Money implemented; 74 Core and 15 Application tests pass, clean solution build; next INV-01 Q&A.
- 2026-12-22: INV-01 prompt 2 reconciliation reviewed; D11/12 and Core scope await user approval; no product code changed.
- 2026-12-22: INV-01 prompt 2 Gate 1 passed: D11/12 approved, rial Money and legacy toman compatibility implemented, 76 Core and 15 Application tests pass, clean build; next CAT/INV Stage 2A.
- 2026-12-22: Stage 2A CAT-01/INV-01: reviewed approved Core decisions, reconciled B04 and recorded open workflow questions B07..09; awaiting user answers.
- 2026-12-22: B07..09 approved; CAT-D10 revised for Flat notes, Core reconciliation pending; reusable Application capabilities proposed; no product code.
2026-12-22 — Stage 2B entry audit: CAT-01 and INV-01 initial-stock workflows await scoped Stage 2A approval; product code untouched.
2026-12-22 — CAT-01 v0.1 and INV-01 v0.5 workflows approved; CAT-D10 reconciled; shared catalog and atomic initial-stock Application implemented and verified (76 Core, 17 Application tests, zero build warnings/errors); Stage 3 next.
- 2026-12-22 — Stage 3 CAT-01/INV-01: پیش‌نویس طراحی v2 و موکاپ ثبت گروهی تهیه شد؛ تصمیم‌های طراحی و مقصد افزایش موجودی باز، تأیید طراحی ثبت نشده است.
- 2026-12-22 — Stage 3 ثبت گروهی v2.1: B-UX01..03 مصوب، هشت دسته مستقل، تومان و سه مبدأ ورود؛ موکاپ اصلاح شد، تأیید کل طرح باز است.
- 2026-12-22 — Stage 3 ثبت گروهی v2.2: رفتار پرچم موفقیت، هشدار خروج و بازشدن مستقیم افزایش موجودی ثبت شد؛ تصمیم‌های باقی‌مانده و شکاف مقصد باز است.
- 2026-12-22 — طراحی مستقل v2.3 ثبت گروهی مصوب؛ Stage 4 برنامه‌ریزی و تأیید محدوده آغاز شد؛ مقصد افزایش موجودی و تأیید برنامهٔ اجرا باقی است.
2026-12-22 | CAT-01/INV-01 Stage 4: verified scoped v2.3 design approval; delivery v0.1 and existing-item stock increase decision remain open before coding.
2026-12-22 | CAT-01/INV-01 Stage 4 v0.1: connected batch, reference, overview, hub and independent opening UI; build 0 warnings/errors, Core 76/76 and Application 17/17; visual review and sign-off pending.
2026-12-22 | Stage 4 Inventory: fixed missing local Visibility converter resources in five views; UI build 0 warnings/errors.
2026-12-22 | Stage 4 InitialStockCard: rebuilt two-step form, type tiles, reference cards and warehouse allocation dialog; isolated build 0 warnings/errors; Core 76/76 and Application 17/17; desktop review deferred at user request.
2026-12-22 | Stage 4 feedback: revised four inventory views, paging, icon geometry, responsive product cards, and reference image layout; build 0 warnings/errors, 93 tests passed; real reference images not provided by InMemory.
2026-12-22 | Stage 4: added live Persian price grouping and inventory column header style; UI build 0 warnings/errors.
- [2026-12-22] Stage 4 CAT-01/INV-01: inventory grid proportional stretch widths, nullable price formatting, replacement-price contract gap recorded; UI build 0 errors/warnings, 93 tests passed.
- [2026-12-22] CAT-01/INV-01 operations slice: collective threshold scope and drag multi-selection captured; CAT-D15 and INV-D14..16 await user decisions before Core coding.
- [2026-12-22] CAT-01/INV-01 operations Core: CAT-D15 and INV-D13..16 approved, threshold policy implemented, 80 Core and 17 Application tests passed; Core build 0 errors/warnings; next Stage 2A.
- [2026-12-22] Stage 2A INV-01/CAT-01 draft v0.6: group transfer, loss, thresholds, lifecycle, Hub low/zero counts and detail queries; INV-A13..15 and scope approval pending.
- [2026-12-22] Stage 2B v0.6 operations and stock alerts implemented; 20 Application tests passed, build 0 errors/warnings, 117 contracts synchronized; ready for Stage 3.
- 2026-12-22: Stage 3 عملیات تکمیلی موجودی v3.0: تصمیم‌های OP-01..03 ثبت، موکاپ و پرامپت یکپارچه آماده؛ OP-05/06 و تأیید طرح باز.
- 2026-12-22: Stage 4 stock operations requested; delivery v0.2 drafted, awaiting OP-05/06 and scoped approval before implementation.
- 2026-12-22: Recorded explicit user approval of Application v0.7 atomic group thresholds/lifecycle, UI design v3.0 and delivery v0.2; Stage 2B implementation pending, then direct Stage 4 without repeat approval; UI Sign-Off pending.
- 2026-12-22: Stage 2B v0.7 implemented and verified: atomic group threshold/lifecycle handlers, rollback tests, 22/22 Application tests, 0 warnings/errors, 121 contracts; Stage 4 ready.
- 2026-12-22: Stage 4 CAT-01/INV-01 v0.2 UI implemented with existing InMemory handlers; rebuild 0 warnings/errors, Core 80/80 and Application 22/22; Desktop review and UI Sign-Off pending.
- 2026-12-22: Enabled existing InMemory demo inventory for Debug startup; --empty preserves onboarding testing.
- 2026-12-22: Fixed inventory overview blank brand filter so seeded demo products are visible.
- 2026-12-22: Added all-warehouses inventory filter and catalog-backed autocomplete brand filter; UI build 0 warnings/errors.
- 2026-12-22: User UI Sign-Off recorded for CAT-01/INV-01 v0.1/v0.2; Inventory remaining-scope audit documented, stocktake next candidate; Stage 5 not started.
- 2026-12-22: INV-01 Stage 3 v4.0 opened for stocktake, warehouse administration and item ledger; contract limits recorded; Inventory Core 18/18 and Application 13/13 passed; prior scoped UI Sign-Off retained.
- 2026-12-22: Stage 3 v4.1 narrowed to warehouse administration and stocktake; reviewed six legacy UI files against current rules, recorded Toggle/no-delete and contract gaps, deferred independent item ledger.
- 2026-12-22: User approved automatic warehouse code, no deactivation of stocked/default warehouses, book quantity and fill; v4.2 visual draft prepared; state persistence contract gap and two design decisions remain.
- 2026-12-22: User approved scoped UI design v4.2; recorded decisions INV-UX4-07/08, drafted Application workflow v0.8 and Stage 4 delivery v0.3; awaiting explicit workflow and execution approval.
- 2026-12-22: Stage 2A INV-01؛ بازبینی محدوده v0.8 و عرضه سه گردش برای تأیید صریح کاربر.
- 2026-12-22: Stage 2A INV-01؛ ثبت پاسخ مثبت به سه تصمیم INV-W19..21؛ تأیید کل نسخه v0.8 در انتظار.
- 2026-12-22: INV-01 Application v0.8 صریحاً تأیید شد؛ دروازه 2A بسته و Stage 2B فعال شد.
2026-12-22 — INV-01 Stage 2B v0.8 تکمیل؛ 104 تست موفق، build صفر خطا/هشدار، رادار 124 قرارداد؛ Stage 3 و انتظار تأیید اجرای v0.3.
2026-12-22 — INV-01 برنامهٔ v0.3 با تأیید صریح کاربر مصوب؛ انتقال به Stage 4 بدون آغاز پیاده‌سازی؛ UI Sign-Off جدید باز است.
2026-12-23 — INV-01 Stage 4: stocktaking compact layout, automatic review, fixed shortage reasons, conditional price, paging and sidebar collapse; warehouse defaults moved to footer; UI sign-off pending.
2026-12-23 — INV-01 UI Sign-Off v0.3 approved by user for warehouse management and stocktaking; Stage 5 planning pending.
2026-12-23 — Inventory implementation audit: approved UI slices confirmed; remaining ledger/reversal, replacement report, Hub warnings, Commerce integration and infrastructure documented.
2026-12-23 — INV-01 focus shifted to independent stock ledger, replacement-value report and Hub stock alerts; Stage 2A workflow review for ledger/reversal, existing approved report and alerts ready for Stage 3.
- 2026-12-23: Stage 2A کاردکس INV-01؛ تصمیم‌های باز INV-A20..22 در پیش‌نویس v0.9 ثبت و برای پاسخ کاربر مطرح شد؛ تأیید نسخه در انتظار.
- 2026-12-23: Stage 2A v0.9؛ فقط انتقال با موجودی کافی برای معکوس و فیلتر با صفحه‌بندی مصوب؛ INV-A22 و تأیید کل نسخه در انتظار.
- 2026-12-23: Stage 2A v0.9 کاردکس؛ INV-A22 تأیید و همهٔ تصمیم‌ها بسته شدند؛ گردش‌ها و معیارهای پذیرش برای تأیید صریح نسخه آماده‌اند.
- 2026-12-23: INV-01 v0.9 گردش کاردکس و معکوس انتقال صریحاً تأیید شد؛ Application Workflow Approval ثبت و CURRENT به Stage 2B منتقل شد.
2026-12-23 — INV-01 Stage 2B v0.9 تکمیل: کاردکس، مانده تاریخی و معکوس انتقال اتمیک؛ Application 27/27، Core 80/80، بیلد صفر خطا/هشدار؛ Stage 3 آماده.
- 2026-12-23: Stage 3 INV-01: ممیزی و ثبت سه تصمیم باز INV-UX20..22 در پیش‌نویس طراحی v5.0؛ در انتظار پاسخ، موکاپ و تأیید.
- 2026-12-23: Stage 3 v5.1: کاردکس مستقل، گزارش خلاصه و هشدار قابل اسکرول Hub پذیرفته شدند؛ گزارش تحلیلی سود قلم به نسخه‌های نهایی موکول شد؛ INV-UX23/24 باز است.
- 2026-12-23: پاسخ‌های INV-UX23/24 قفل شدند؛ طرح v5.2 و موکاپ انبارداری آماده و گردش v0.10 برای تأیید 2A ثبت شد.
- 2026-12-23: UI UX Design Approval v5.2 پس از مشاهده موکاپ ثبت شد؛ INV-A23/24 بسته، گردش v0.10 مصوب و CURRENT به Stage 2B منتقل شد.
- 2026-12-23: INV-01 Stage 2B v0.10 تکمیل شد؛ هشدار مشترک و ماندهٔ تفکیکی، 28/28 Application و 80/80 Core، build صفر خطا/هشدار، 127 قرارداد؛ Stage 4 در انتظار تأیید برنامهٔ اجرا.
- 2026-12-23: INV-01 به درخواست کاربر وارد Stage 4 (برنامه‌ریزی) شد؛ طرح v5.2 مصوب، برنامهٔ اجرا v0.4 در انتظار تأیید مستقل، کد UI هنوز تغییر نکرده است.
2026-12-23: INV-01 Stage 4 v0.4 approved and implemented: ledger, transfer reversal, replacement report, Hub alerts; build 0 warnings/errors, Core 80/80, Application 28/28; UI Sign-Off pending.
