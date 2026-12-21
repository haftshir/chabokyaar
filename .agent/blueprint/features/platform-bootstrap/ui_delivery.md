# تحویل UI مرحله ۴ — PLT-01

- نسخهٔ اجرا: `v1-contract-aligned`
- وضعیت: `IN PROGRESS — AWAITING UI SIGN-OFF`
- مرجع رفتاری: `application_workflows.md` نسخهٔ `v0.3`
- مرجع قرارداد: `.agent/context/application-contracts.md`

## قابلیت‌های متصل به قرارداد

| قابلیت | قرارداد | وضعیت |
|---|---|---|
| تشخیص شروع | `GetStartupStatusQuery` | پیاده‌سازی‌شده |
| انتخاب fragrance database | `SelectFragranceDatabaseCommand` | پیاده‌سازی‌شده |
| ورود PIN | `SignInWithPinCommand` | پیاده‌سازی‌شده |
| پروفایل کسب‌وکار | `BusinessProfileInputDto` | پیاده‌سازی‌شده |
| چند انبار و کد یکتا | `WarehouseSetupInputDto.Warehouses` | پیاده‌سازی‌شده در UI؛ اعتبارسنجی نهایی Handler |
| چند صندوق | `TreasurySetupInputDto.CashBoxes` | پیاده‌سازی‌شده |
| چند حساب بانکی | `TreasurySetupInputDto.BankAccounts` | پیاده‌سازی‌شده |
| چند کارتخوان و اتصال به بانک | `PosTerminals` + `BankIndex` | پیاده‌سازی‌شده؛ رد خطا به Handler واگذار می‌شود |
| چند درگاه و اتصال به بانک | `PaymentGateways` + `BankIndex` | پیاده‌سازی‌شده؛ رد خطا به Handler واگذار می‌شود |
| حساب مدیر | `AdminSetupInputDto` | پیاده‌سازی‌شده |
| ثبت نهایی | `CompleteOnboardingCommand` / `OnboardingResult` | پیاده‌سازی‌شده؛ موفقیت فقط از Result واقعی |

## قابلیت‌های پشتیبانی‌نشده و گزارش‌شده

- انتخاب و ذخیرهٔ لوگو (`LogoInputDto`) در این View هنوز پیاده‌سازی نشده است.
- موجودی افتتاحیه و تاریخ افتتاح (`OpeningBalanceRials`, `OpeningDate`) ورودی UI ندارند.
- مرور نهایی چهار کارت و نمایش خطای ردیفی هنوز View مستقل ندارد.
- Draft قابل مشاهده و retry مرحله‌ای در UI مستقل نشده؛ نگهداری state فعلاً به `IBootstrapState` Application وابسته است.

هیچ‌یک از موارد بالا با موفقیت جعلی، Adapter خالی یا `NoOp` جایگزین نشده‌اند.

## فایل‌های اجرا

- `Chabokyaar.UI/Views/Platform/PlatformBootstrapWindow.xaml`
- `Chabokyaar.UI/ViewModels/Platform/PlatformBootstrapViewModel.cs`
- `Chabokyaar.UI/App.xaml.cs`

## راستی‌آزمایی

- `dotnet build Chabokyaar.UI/Chabokyaar.UI.csproj --nologo`

## Stage 4 user corrections — locked UI behavior (2026-12-21)

- Login and Onboarding are separate WPF windows selected from `StartupStatusDto.Destination`.
- Every `+` opens a centered modal editor; it never appends an unlabeled empty row.
- Required fields show `*` in the modal label. Optional fields have no optional marker.
- The onboarding form is centered and constrained to `520px` so the business name field does not span the window.
- Warehouse rows are labeled cards with edit/delete actions; the add modal contains name, code, and description.
- Each finance toggle reveals only its own section. When all toggles are off, the UI submits `TreasurySetupInputDto.Skip=true` and the Application handler creates the default cashbox.
- General and purchase warehouse defaults are explicit selectors submitted as `GeneralIndex` and `PurchaseIndex`.
