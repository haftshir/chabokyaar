# رادار قراردادهای لایهٔ Application (`application-contracts.md`)

> **تولیدشده به‌صورت خودکار توسط `.agent/scripts/sync-app-contracts.py`**
> **قانون Codex:** برای ساخت ViewModelها فقط از قراردادهای زیر استفاده کن. پوشهٔ `Chabokyaar.Application` برای ایجنتِ UI **فقط خواندنی (Read-Only)** است. اگر فیلدی کم است، `Contract Gap` گزارش بده.

---

## ۱. کوئری‌های خواندن داده (`Queries`) (3 مورد)

| نام قرارداد | فیلدها / امضا | ارث‌بری / خروجی | فایل منبع |
|---|---|---|---|
| `GetStartupStatusQuery` | `(record properties)` | `—` | `Modules/Platform/Queries/PlatformQueries.cs` |
| `GetCurrentSessionQuery` | `(record properties)` | `—` | `Modules/Platform/Queries/PlatformQueries.cs` |
| `GetPlatformDashboardQuery` | `(record properties)` | `—` | `Modules/Platform/Queries/PlatformQueries.cs` |

---

## ۲. فرمان‌های تغییر وضعیت (`Commands`) (5 مورد)

| نام قرارداد | فیلدها / امضا | ارث‌بری / خروجی | فایل منبع |
|---|---|---|---|
| `InitializePlatformCommand` | `(record properties)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |
| `SelectFragranceDatabaseCommand` | `(string Path)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |
| `CompleteOnboardingCommand` | `( BusinessProfileInputDto Business, TreasurySetupInputDto Treasury, WarehouseSetupInputDto Warehouse, AdminSetupInputDto Administrator, LogoInputDto? Logo = null)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |
| `SignInWithPinCommand` | `(string Username, string Pin)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |
| `SignOutCommand` | `(record properties)` | `—` | `Modules/Platform/Commands/PlatformCommands.cs` |

---

## ۳. مدل‌های انتقال داده و خروجی‌ها (`DTOs & Results`) (16 مورد)

| نام قرارداد | فیلدها / امضا | ارث‌بری / خروجی | فایل منبع |
|---|---|---|---|
| `PagedResult<T>` | `( IReadOnlyList<T> Items, int TotalCount, int PageNumber, int PageSize)` | `—` | `Common/Results.cs` |
| `StartupStatusDto` | `( bool IsRegistered, string FragranceDatabasePath, DependencyHealth FragranceDatabaseHealth, StartupDestination Destination, OnboardingStep? NextOnboardingStep)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `InitializationResult` | `(StartupStatusDto Startup, DependencyHealth PocketBaseHealth, AppError? Error)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `FragranceDatabaseSelectionResult` | `(StartupStatusDto Startup, AppError? Error)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `BusinessProfileInputDto` | `(string Name, string? Address = null, string? PhoneNumber = null)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `LogoInputDto` | `(string FileName, ImmutableArray<byte> Content)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `BankAccountInputDto` | `(string Name, string CardNumber, string? Iban = null, string? AccountNumber = null)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `TreasurySetupInputDto` | `(bool Skip, BankAccountInputDto? BankAccount = null)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `WarehouseSetupInputDto` | `(bool Skip, string? Name = null)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `AdminSetupInputDto` | `(string FullName, string Username, string Pin)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `OnboardingResult` | `( OnboardingStep NextStep, CurrentSessionDto? Session, AccountingSetupStatus Accounting, AppError? Error)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `CurrentSessionDto` | `(Guid UserId, string FullName, string Username, string Role)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `SignInResult` | `(CurrentSessionDto? Session, DateTimeOffset? LockedUntil, AppError? Error)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `SignOutResult` | `(bool IsSignedOut)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `BusinessLogoDto` | `(string FileName, ImmutableArray<byte> Content)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `PlatformDashboardDto` | `( string? BusinessName, BusinessLogoDto? Logo, int? ProductCount, bool ShowFirstProductBanner, AppError? Error)` | `—` | `Modules/Platform/DTOs/PlatformDtos.cs` |

---

## ۴. شمارش‌ها (`Enums`) (4 مورد)

| نام قرارداد | فیلدها / امضا | ارث‌بری / خروجی | فایل منبع |
|---|---|---|---|
| `StartupDestination` | `SelectFragranceDatabase \| Onboarding \| SignIn` | `enum` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `OnboardingStep` | `BusinessProfile \| Treasury \| Warehouse \| AccountingPreview \| Administrator \| Finalize \| Complete` | `enum` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `AccountingSetupStatus` | `NotPrepared \| SampleOnly` | `enum` | `Modules/Platform/DTOs/PlatformDtos.cs` |
| `DependencyHealth` | `NotChecked \| Available \| Missing \| Unavailable` | `enum` | `Modules/Platform/DTOs/PlatformDtos.cs` |
