# تاریخچهٔ فشردهٔ پروژه (`HISTORY.md`)

> **قانون مصرف توکن (Append-Only):** هیچ ایجنتی نباید کل این فایل را در Context خود بخواند! در صورت نیاز به سوابق یک فیچر خاص فقط با `grep "FEAT-ID" .agent/state/HISTORY.md` یا خواندن ۱۰ خط آخر (`tail -n 10`) استفاده کن. در پایان هر مرحله فقط **یک خط** با فرمت زیر به انتهای فایل اضافه کن:
> `[YYYY-MM-DD] [FEATURE-ID] [STAGE] [MODEL] Summary of changes & test/build status`

---
[2026-12-16] [SHELL-00] [UI] [INIT] Chabokyaar.UI WPF .NET 9 shell, design tokens, components (FormField, PersianDatePicker, EmptyStateView, ToastHost, RiskConfirmDialog) & modular PageRegistry initialized.
[2026-12-16] [ARCH-01] [SYSTEM] [GEMINI-4-CARBON] Restructured .agent governance system for multi-Core Clean Architecture with Core->App->UI(InMemory)->Infra pipeline and human blueprint folder.

[2026-12-16] [ARCH-02] [SOLUTION] [GEMINI-4-CARBON] Scaffolded 9-project Clean Architecture solution in Chabokyaar.slnx (Core.SharedKernel, 5 Core.* modules, Chabokyaar.Application, Chabokyaar.UI, Chabokyaar.Infrastructure) and synced .agent catalogs.
