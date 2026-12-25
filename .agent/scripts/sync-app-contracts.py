#!/usr/bin/env python3
"""
sync-app-contracts.py
رادار استخراج خودکار قراردادهای لایهٔ Chabokyaar.Application برای ایجنتِ UI (حل معمای ۲).

کارکرد:
- پوشهٔ Chabokyaar.Application را (در ریشهٔ ریپو کنار Chabokyaar.UI) به صورت Read-Only اسکن می‌کند.
- تمام Commandها، Queryها، DTOها، Enumها و امضای Handlerها را استخراج می‌کند.
- خروجی فشرده و دقیق را در .agent/context/application-contracts.md می‌نویسد تا ایجنت UI بدون خواندن منطق درونی Handlerها کد بزند.
- اگر پوشهٔ Chabokyaar.Application هنوز ساخته نشده باشد، فایل وضعیت اسکلت اولیه (Standalone Mode) را بدون خطا تولید می‌کند.
"""

from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path
from typing import Dict, List

RECORD_RE = re.compile(
    r"\bpublic\s+(?:sealed\s+|abstract\s+)?record(?:\s+class|\s+struct)?\s+"
    r"(?P<name>[A-Za-z_]\w*(?:<\s*\w+(?:\s*,\s*\w+)*\s*>)?)"
    r"\s*(?P<params>\([^;\{]*\))?(?:\s*:\s*(?P<bases>[^\{;]+))?",
    re.MULTILINE,
)

CLASS_RE = re.compile(
    r"\bpublic\s+(?:sealed\s+|abstract\s+|partial\s+)?class\s+"
    r"(?P<name>[A-Za-z_][A-Za-z0-9_<>]*)(?:\s*:\s*(?P<bases>[^\{]+))?",
    re.MULTILINE,
)

ENUM_RE = re.compile(
    r"\bpublic\s+enum\s+(?P<name>[A-Za-z_][A-Za-z0-9_]*)\s*\{(?P<body>[^\}]+)\}",
    re.MULTILINE,
)

PROP_RE = re.compile(
    r"\bpublic\s+(?:required\s+)?(?P<type>[A-Za-z_][A-Za-z0-9_<>,\?\.\[\]\s]*?)\s+"
    r"(?P<name>[A-Za-z_][A-Za-z0-9_]*)\s*\{\s*get;\s*(?:set;|init;)?\s*\}",
)


def strip_comments(code: str) -> str:
    code = re.sub(r"/\*.*?\*/", "", code, flags=re.DOTALL)
    code = re.sub(r"//.*?$", "", code, flags=re.MULTILINE)
    return code


def extract_block(text: str, open_brace_idx: int) -> str:
    depth = 0
    for i in range(open_brace_idx, len(text)):
        ch = text[i]
        if ch == "{":
            depth += 1
        elif ch == "}":
            depth -= 1
            if depth == 0:
                return text[open_brace_idx + 1 : i]
    return ""


def classify_type(name: str, bases: str) -> str | None:
    clean_name = name.split("<")[0]
    if "Handler" in clean_name or "IQueryHandler" in bases or "ICommandHandler" in bases:
        return None
    if clean_name.endswith("Command") or "ICommand" in bases or "IRequest" in bases and "Command" in clean_name:
        return "Commands"
    if clean_name.endswith("Query") or "IQuery" in bases:
        return "Queries"
    if clean_name.endswith(("Dto", "DTO", "Request", "Result", "Response", "Summary", "ReadModel", "View")):
        return "DTOs"
    return None


def scan_application_dir(app_dir: Path) -> Dict[str, List[Dict[str, str]]]:
    buckets: Dict[str, List[Dict[str, str]]] = {
        "Commands": [],
        "Queries": [],
        "DTOs": [],
        "Enums": [],
    }

    for cs_file in sorted(app_dir.rglob("*.cs")):
        if any(part in ("bin", "obj") for part in cs_file.parts):
            continue
        rel = cs_file.relative_to(app_dir).as_posix()
        raw = strip_comments(cs_file.read_text(encoding="utf-8", errors="replace"))

        ns_match = re.search(r"\bnamespace\s+([A-Za-z0-9_\.]+)", raw)
        namespace = ns_match.group(1) if ns_match else "Chabokyaar.Application"

        # ۱) Records
        seen_names = set()
        for m in RECORD_RE.finditer(raw):
            name = m.group("name").strip()
            params = " ".join((m.group("params") or "").split())
            bases = " ".join((m.group("bases") or "").split())
            kind = classify_type(name, bases)
            if not kind:
                continue
            seen_names.add(name)
            buckets[kind].append(
                {
                    "name": name,
                    "signature": params if params else "(record properties)",
                    "bases": bases or "—",
                    "namespace": namespace,
                    "file": rel,
                }
            )

        # ۲) Classes (Commands/Queries/DTOs که با class تعریف شده‌اند)
        for m in CLASS_RE.finditer(raw):
            name = m.group("name").strip()
            if name in seen_names:
                continue
            bases = " ".join((m.group("bases") or "").split())
            kind = classify_type(name, bases)
            if not kind:
                continue
            brace_idx = raw.find("{", m.end())
            props_summary = "—"
            if brace_idx != -1:
                body = extract_block(raw, brace_idx)
                props = [f"{pm.group('type').strip()} {pm.group('name')}" for pm in PROP_RE.finditer(body)]
                if props:
                    props_summary = ", ".join(props)
            buckets[kind].append(
                {
                    "name": name,
                    "signature": props_summary,
                    "bases": bases or "—",
                    "namespace": namespace,
                    "file": rel,
                }
            )

        # ۳) Enums عمومی در لایه Application
        for m in ENUM_RE.finditer(raw):
            name = m.group("name").strip()
            members = [
                part.split("=")[0].strip()
                for part in m.group("body").split(",")
                if part.split("=")[0].strip()
            ]
            buckets["Enums"].append(
                {
                    "name": name,
                    "signature": " | ".join(members),
                    "bases": "enum",
                    "namespace": namespace,
                    "file": rel,
                }
            )

    return buckets


def render_standalone_markdown() -> str:
    return """# رادار قراردادهای لایهٔ Application (`application-contracts.md`)

> **تولیدشده توسط `.agent/scripts/sync-app-contracts.py`**
> **وضعیت فعلی ریپازیتوری:** `Standalone UI Skeleton` (پروژهٔ `Chabokyaar.Application` هنوز در کنار `Chabokyaar.UI` اضافه نشده است).

---

## دستورالعمل Codex در وضعیت فعلی (`Standalone Mode`)

1. پروژهٔ `Chabokyaar.UI` در حال حاضر یک پوستهٔ خالص و مستقل از دامنه است و صرفاً با قراردادهای سبک در `Chabokyaar.UI/Abstractions` (`IQueryHandler<TQuery, TResult>` و `ICommandHandler<TCommand, TResult>`) کار می‌کند.
2. به محض اینکه پروژهٔ `Chabokyaar.Application` در ریشهٔ ریپازیتوری (در مسیر `./Chabokyaar.Application`) قرار بگیرد، دستور زیر را اجرا کن تا فهرست کامل تمام `Commands`، `Queries`، `DTOs` و `Enums` در همین فایل استخراج شود:
   ```bash
   python .agent/scripts/sync-app-contracts.py
   ```
3. اگر پیش از اضافه شدن `Chabokyaar.Application` از تو خواسته شد صفحهٔ جدیدی را در `Chabokyaar.UI` طراحی کنی:
   - صفحه را با دادهٔ نمونهٔ استاندارد در `<ViewModel>.DesignData.cs` بساز؛
   - قرارداد پیشنهادی `Query`/`Command`/`DTO` را طبق قالب بخش ۴ فایل `.agent/profile/application-bridge.md` به عنوان **`Contract Gap`** گزارش بده؛
   - **هرگز** منطق محاسباتی دامنه یا دسترسی مستقیم به دیتابیس/API را داخل `Chabokyaar.UI` ننویس.
"""


def render_populated_markdown(buckets: Dict[str, List[Dict[str, str]]]) -> str:
    lines: List[str] = []
    lines.append("# رادار قراردادهای لایهٔ Application (`application-contracts.md`)")
    lines.append("")
    lines.append("> **تولیدشده به‌صورت خودکار توسط `.agent/scripts/sync-app-contracts.py`**")
    lines.append("> **قانون Codex (Precision v2.1):** پیش از ساخت ViewModelها در **Stage 3B**، قراردادهای ساخته‌شده در **Stage 3A** را از این رادار بخوان و هندلرهای `IQueryHandler` / `ICommandHandler` را مستقیم به سازندهٔ ViewModel تزریق کن (ساخت کلاس واسط `*Session` ممنوع است). هر زمان در Stage 3A یا حلقهٔ بازخورد Stage 3 قراردادی در `Chabokyaar.Application` اضافه یا ویرایش شد، این اسکریپت را اجرا کن تا رادار به‌روز بماند.")
    lines.append("")

    sections = [
        ("Queries", "۱. کوئری‌های خواندن داده (`Queries`)"),
        ("Commands", "۲. فرمان‌های تغییر وضعیت (`Commands`)"),
        ("DTOs", "۳. مدل‌های انتقال داده و خروجی‌ها (`DTOs & Results`)"),
        ("Enums", "۴. شمارش‌ها (`Enums`)"),
    ]

    for key, title in sections:
        items = buckets[key]
        lines.append("---")
        lines.append("")
        lines.append(f"## {title} ({len(items)} مورد)")
        lines.append("")
        if not items:
            lines.append("_موردی در این دسته یافت نشد._")
            lines.append("")
            continue
        lines.append("| نام قرارداد | فیلدها / امضا | ارث‌بری / خروجی | فایل منبع |")
        lines.append("|---|---|---|---|")
        for it in items:
            sig = it["signature"].replace("|", "\\|")
            bases = it["bases"].replace("|", "\\|")
            lines.append(f"| `{it['name']}` | `{sig}` | `{bases}` | `{it['file']}` |")
        lines.append("")

    return "\n".join(lines)


def main() -> int:
    parser = argparse.ArgumentParser(description="Extract CQRS contracts from Chabokyaar.Application.")
    parser.add_argument("--repo-root", type=Path, default=None, help="مسیر ریشهٔ ریپازیتوری")
    parser.add_argument("--app-dir", type=Path, default=None, help="مسیر پوشهٔ Chabokyaar.Application")
    parser.add_argument("--output", type=Path, default=None, help="مسیر خروجی application-contracts.md")
    args = parser.parse_args()

    script_path = Path(__file__).resolve()
    repo_root = (args.repo_root or script_path.parents[2]).resolve()
    app_dir = (args.app_dir or (repo_root / "Chabokyaar.Application")).resolve()
    output_path = (args.output or (repo_root / ".agent" / "context" / "application-contracts.md")).resolve()

    if not app_dir.exists():
        md = render_standalone_markdown()
        mode = "Standalone Mode (Chabokyaar.Application غایب)"
    else:
        buckets = scan_application_dir(app_dir)
        md = render_populated_markdown(buckets)
        total = sum(len(v) for v in buckets.values())
        mode = f"Scanned {app_dir.name} ({total} قرارداد استخراج شد)"

    output_path.parent.mkdir(parents=True, exist_ok=True)
    output_path.write_text(md, encoding="utf-8")
    print(f"[OK] {mode} -> {output_path}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
