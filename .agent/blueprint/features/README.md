# پوشهٔ مشخصات یکپارچهٔ فیچرها (`blueprint/features/`)

در معماری **Turbo Pipeline v2**، به ازای هر فیچر **فقط و فقط یک فایل سبک** در مسیر زیر ساخته می‌شود:
`blueprint/features/<feature-slug>/spec.md` (بر اساس قالب `../_templates/feature_spec.template.md`).

- دیگر نیازی به ساخت فایل‌های متعدد و بوروکراتیک (`application_workflows.md`, `ui_ux_design.md`, `ui_delivery.md`, `domain_rules.md`, `views_spec.md`, `feature_map.md`) **نیست**.
- برای اطلاع از کدهایی که تا پیش از مهاجرت به نسخهٔ ۲ در Solution ساخته شده‌اند (در `Core.*`، `Chabokyaar.Application` و `Chabokyaar.UI`)، به جدول وضعیت در `.agent/state/FEATURES.md`، نقشهٔ راه `.agent/state/ROADMAP.md` و رادار خودکار `.agent/context/application-contracts.md` مراجعه کن.
