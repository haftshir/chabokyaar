# رادار قراردادهای لایهٔ Application (`application-contracts.md`)

> **تولیدشده به‌صورت خودکار توسط `.agent/scripts/sync-app-contracts.py`**
> **قانون Codex:** برای ساخت ViewModelها فقط از قراردادهای زیر استفاده کن. پوشهٔ `Chabokyaar.Application` برای ایجنتِ UI **فقط خواندنی (Read-Only)** است. اگر فیلدی کم است، `Contract Gap` گزارش بده.

---

## ۱. کوئری‌های خواندن داده (`Queries`) (0 مورد)

_موردی در این دسته یافت نشد._

---

## ۲. فرمان‌های تغییر وضعیت (`Commands`) (0 مورد)

_موردی در این دسته یافت نشد._

---

## ۳. مدل‌های انتقال داده و خروجی‌ها (`DTOs & Results`) (1 مورد)

| نام قرارداد | فیلدها / امضا | ارث‌بری / خروجی | فایل منبع |
|---|---|---|---|
| `PagedResult<T>` | `( IReadOnlyList<T> Items, int TotalCount, int PageNumber, int PageSize)` | `—` | `Common/Results.cs` |

---

## ۴. شمارش‌ها (`Enums`) (0 مورد)

_موردی در این دسته یافت نشد._
