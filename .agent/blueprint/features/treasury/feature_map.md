# نقشهٔ پیاده‌سازی فیچر — TRS-01 / حساب‌های خزانه و چک‌های پایه

- محدوده و نتیجهٔ قابل مشاهده: Stage 1؛ اسکلت صندوق، حساب بانکی، کارتخوان، درگاه و چرخهٔ پایهٔ چک در `Core.Treasury`.
- وضعیت نقشه: `IN PROGRESS`؛ بخش Core با کد و آزمون تطبیق داده شد.
- آخرین بررسی: 2026-12-19.
- تصمیم‌ها: [تصمیم‌نامهٔ هسته](../../cores/Core.Treasury.md)، `TRS-D01..08` و محدودهٔ Stage 1.

## مسیر اجرای سناریوها

| سناریو و نقطهٔ ورود | View → ViewModel | Command/Query → Handler و DTO/Result | Core و قانون/عملیات | Port → آداپتور و DI | نتیجه و تست |
|---|---|---|---|---|---|
| تعریف صندوق یا حساب بانکی | در انتظار | در انتظار | `CashBox.Create`، `BankAccount.Create` و اعتبارسنجی موجودی/شماره‌ها | در انتظار | `BankAccountRequiresCardNumberAndAllowsOptionalAccountAndIban` |
| تعریف کارتخوان یا درگاه | در انتظار | در انتظار | `PosTerminal.Create` و `PaymentGateway.Create` با `BankAccountId` اجباری | در انتظار | `PosAndGatewayMustBeLinkedToBankAccount` |
| فعال/غیرفعال‌سازی منبع | در انتظار | در انتظار | `Activate` و `Deactivate` روی منابع | در انتظار | `ResourcesCanBeDeactivatedAndActivated` |
| انتخاب پیش‌فرض منبع | در انتظار | در انتظار | `TreasuryDefaultsPolicy.SetCashBoxDefault` و `SetPosDefault`؛ حداکثر یک پیش‌فرض | در انتظار | `DefaultsPolicyKeepsAtMostOneCashBoxAndPosDefault` |
| ثبت و پاس‌کردن چک پرداختی | در انتظار | در انتظار | `Cheque.Create`، `Clear` و `BankAccount.DebitForOutgoingCheque` | در انتظار | `PayableChequeReducesBankBalanceOnlyWhenCleared` |
| اعتبارسنجی خطاهای چک | در انتظار | در انتظار | اجباری‌های چک و گذارهای وضعیت | در انتظار | `ChequeRejectsMissingRequiredFieldsAndInvalidTransitions` |

## فهرست فایل‌ها و نمادها

| لایه / نقش | مسیر فایل | نماد | کاربرد |
|---|---|---|---|
| Core / منابع | `Core.Treasury/Entities/CashBox.cs`، `BankAccount.cs` | `CashBox`، `BankAccount` | منابع پول، موجودی اولیه، دفترکل و وضعیت فعال |
| Core / ابزار دریافت | `Core.Treasury/Entities/PosTerminal.cs`، `PaymentGateway.cs` | `PosTerminal`، `PaymentGateway` | اتصال اجباری ابزار به حساب بانکی |
| Core / چک | `Core.Treasury/Entities/Cheque.cs`، `ChequeStatusHistory.cs` | `Cheque`، `ChequeStatusHistory` | چرخهٔ چک و تاریخچهٔ تغییرات |
| Core / مقدارها | `Core.Treasury/ValueObjects/*` | `BankCardNumber`، `BankAccountNumber`، `Iban`، `ChequeNumber` | اعتبارسنجی شماره‌ها و مقادیر اجباری |
| Core / سیاست پیش‌فرض | `Core.Treasury/Services/TreasuryDefaultsPolicy.cs` | `TreasuryDefaultsPolicy` | اعمال یکتایی پیش‌فرض صندوق و کارتخوان در سطح مجموعه |
| آزمون | `tests/Core.UnitTests/Treasury/TreasuryDomainTests.cs` | `TreasuryDomainTests` | آزمون‌های موفق و خطاهای دامنه |

## راستی‌آزمایی

- `dotnet build Core.Treasury/Core.Treasury.csproj --no-restore`: بدون خطا و هشدار.
- `dotnet test tests/Core.UnitTests/Core.UnitTests.csproj --no-restore`: ۵۵ آزمون موفق، شامل سناریوهای Treasury.
- هیچ ارجاع مستقیمی به `Core.Accounting` یا سایر Coreها ایجاد نشده است.
