#!/usr/bin/env python3
"""
sync-resources-catalog.py
همگام‌ساز خودکار کاتالوگ فشردهٔ منابع UI برای Codex و ایجنت‌های هوش مصنوعی.

کارکرد:
- پوشهٔ Chabokyaar.UI/Resources را اسکن می‌کند.
- تمام کلیدهای رنگ/براش (Light/Dark)، تایپوگرافی، ساختار، استایل‌ها و آیکون‌ها را استخراج می‌کند.
- تداخل کلیدهای تکراری را شناسایی و گزارش می‌کند.
- فایل .agent/profile/resources-catalog.md را بازتولید می‌کند (یا در حالت --check هماهنگی آن را راستی‌آزمایی می‌کند).
"""

from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path
from typing import Dict, List, Tuple

# راهنمای شناختی و کاربردی شناخته‌شده برای کلیدهای اصلی سیستم طراحی
COGNITIVE_RULES: Dict[str, str] = {
    # Brushes
    "Bg": "پس‌زمینهٔ بوم اصلی پنجره و صفحات (۶۰٪ سطح خنثی) — الزامی با `DynamicResource`",
    "Surface": "پس‌زمینهٔ کارت‌ها، پنل‌ها و جدول‌ها روی `Bg` (اصل شکل و زمینه گشتالت)",
    "Surface2": "پس‌زمینهٔ فیلدهای ورودی، هدر جدول و وضعیت Hover ملایم",
    "Surface3": "سطح سوم برای چیپ‌های غیرفعال یا تفکیک ظریف درونی",
    "Glass": "سطح نیمه‌شفاف اورلی‌ها و هدر شناور",
    "GlassStrong": "سطح نیمه‌شفاف غلیظ برای دیالوگ‌ها و پاپ‌آپ‌ها",
    "Border": "حاشیهٔ ظریف کارت‌ها و جداکننده‌ها (`1px`)",
    "BorderStrong": "حاشیهٔ کنترل‌های تعاملی و ورودی‌ها (کنتراست ≥ ۳:۱ طبق WCAG)",
    "Text": "متن اصلی و تیترها (کنتراست ≥ ۴.۵:۱ در هر دو تم)",
    "Text2": "متن ثانویه، برچسب فیلدها و زیرتیترها",
    "Text3": "متن راهنما، واحد پول/شمارش کنار عدد و Placeholder",
    "TextOnAccent": "متن روی دکمه‌های اصلی (`Accent`)",
    "Accent": "رنگ تأکیدی برند (۱۰٪ سهم صفحه؛ فقط عنصر قهرمان و وضعیت فعال)",
    "Accent2": "حالت Hover/Pressed رنگ برند",
    "AccentSoft": "پس‌زمینهٔ ملایم آیتم انتخاب‌شده در سایدبار و چیپ فعال",
    "AccentRing": "حلقهٔ فوکوس کیبورد (`FocusRing`)",
    "Success": "وضعیت موفق/تأییدشده (همیشه همراه با آیکون + متن)",
    "SuccessSoft": "پس‌زمینهٔ ملایم Badge یا اعلان موفقیت",
    "Warn": "هشدار و عملیات نیازمند دقت (سطح خطر متوسط)",
    "WarnSoft": "پس‌زمینهٔ ملایم Badge یا بنر هشدار",
    "Danger": "خطای اعتبارسنجی و عملیات مخرب/حذف دائمی (سطح خطر زیاد)",
    "DangerSoft": "پس‌زمینهٔ ملایم پیام خطا یا Badge خطر",
    "Info": "اطلاع‌رسانی خنثی و راهنمای سیستمی",
    "InfoSoft": "پس‌زمینهٔ ملایم اعلان اطلاعاتی",
    "Mint": "پس‌زمینهٔ Badge وضعیت عادی/فعال برند",
    "MintText": "متن روی پس‌زمینهٔ `Mint`",
    # Buttons
    "Button.Primary": "★ دکمهٔ قهرمان (حداکثر ۱ عدد در هر صفحه/دیالوگ — اصل Von Restorff؛ ارتفاع ۴۰/۴۴px)",
    "Button.Secondary": "اقدام ثانویه و انصراف استاندارد در کنار دکمهٔ قهرمان",
    "Button.Secondary.Small": "اقدام ثانویهٔ فشرده در ردیف جدول یا نوار ابزار کارت",
    "Button.Ghost": "اقدام کم‌وزن بدون کادر (بازگشت، پاک کردن فیلتر، لینک عملیاتی)",
    "Button.Danger": "اقدام مخرب/حذف نهایی (فقط با فاصلهٔ ایمن از ذخیره و در دیالوگ تأیید خطر)",
    "Button.Icon": "دکمهٔ آیکونی مربعی (همیشه همراه با `ToolTip` فارسی)",
    "Button.Icon.Small": "دکمهٔ آیکونی کوچک برای کنترل‌های هدر و جدول",
    "Button.QuickAction": "کارت-دکمهٔ دسترسی سریع در صفحهٔ خانه/پیشخوان",
    "Button.QuickAction.Primary": "کارت-دکمهٔ دسترسی سریع برجسته",
    "BtnPrimary": "نام مستعار سازگار با نسخهٔ پایه (در کدهای جدید `Button.Primary` ترجیح دارد)",
    "BtnOutline": "دکمهٔ خطی ثانویه (در کدهای جدید `Button.Secondary` ترجیح دارد)",
    "BtnDanger": "دکمهٔ حذف پررنگ (فقط درون `RiskConfirmDialog` سطح زیاد)",
    "BtnDangerOutline": "دکمهٔ حذف خطی کم‌وزن در صفحات (جلوگیری از کلیک تصادفی طبق قانون فیتس)",
    "BtnBack": "دکمهٔ بازگشت به نمای قبلی در هدر صفحات فرعی",
    # Inputs & Typography
    "FormTextBox": "فیلد متنی استاندارد فرم (ارتفاع ۴۰px؛ همیشه زیر برچسب یا درون `FormField`)",
    "Input.Text": "نام استاندارد یکپارچه برای فیلد متنی فرم (`40px`)",
    "SearchBox": "فیلد جستجو (همیشه در ViewModel با `Debouncer` حدود ۲۵۰-۳۰۰ms متصل شود)",
    "Input.Search": "نام استاندارد یکپارچه برای فیلد جستجوی Debounceشده",
    "GridInput": "ورودی فشردهٔ درون‌سلولی جدول",
    "ModernComboBox": "لیست کشویی استاندارد (شناخت بر یادآوری؛ برای > ۷ گزینه قابل جستجو باشد)",
    "Input.Combo": "نام استاندارد یکپارچه برای `ComboBox`",
    "Text.TabularNumber": "★ الزامی برای تمام اعداد مالی، مبالغ، درصدها و ستون‌های عددی (`Tabular` بدون لرزش)",
    # Cards & Containers
    "Card": "کارت سطح اول محتوا روی `Bg` (`Surface` + `Border` + `Shadow.Sm`؛ کارت تودرتو ممنوع)",
    "Card.Surface": "نام استاندارد یکپارچه برای کارت سطح اول",
    "StatCard": "کارت شاخص کلیدی (KPI) — حداکثر ۳ تا ۴ کارت در یک ردیف",
    "GlassPanel": "پنل شیشه‌ای مخصوص اورلی‌ها (`Ctrl+K` و دیالوگ‌ها)",
    "GridHost": "ظرف `Border` بیرونی جدول داده",
    "GridBase": "استایل استاندارد `DataGrid` با ردیف‌های خوانا و هدر متمایز",
    "ChipToggle": "چیپ فیلتر چندحالته (حداکثر ۵ تا ۷ چیپ هم‌زمان)",
    "FilterPill": "قرص فیلتر تک‌انتخابی (`RadioButton`)",
    "ToggleGroup": "دکمهٔ انتخاب گروهی (`Segmented Control` برای ۲ تا ۴ وضعیت)",
    "FocusRing": "حلقهٔ فوکوس واضح کیبورد برای دسترس‌پذیری",
    "PageScrollViewer": "اسکرول‌ویوئر استاندارد صفحات محتوایی",
}

ELEMENT_OPEN_RE = re.compile(
    r"<(?P<tag>[A-Za-z0-9_:]+)\b(?P<attrs>[^>]*?\bx:Key=\"(?P<key>[^\"]+)\"[^>]*?)(?P<self>/)?>",
    re.DOTALL,
)


def parse_attr(attrs: str, name: str) -> str:
    m = re.search(rf'\b{re.escape(name)}="([^"]*)"', attrs)
    return m.group(1).strip() if m else ""


def clean_target_type(raw: str) -> str:
    if not raw:
        return "—"
    m = re.search(r"x:Type\s+([^\}\s]+)", raw)
    return m.group(1) if m else raw


def clean_based_on(raw: str) -> str:
    if not raw:
        return "—"
    m = re.search(r"(?:StaticResource|DynamicResource)\s+([^\}\s]+)", raw)
    return m.group(1) if m else raw


def extract_file_entries(xaml_path: Path) -> List[Dict[str, str]]:
    text = xaml_path.read_text(encoding="utf-8")
    # حذف کامنت‌های XML تا کلیدهای کامنت‌شده وارد کاتالوگ نشوند
    text_no_comments = re.sub(r"<!--.*?-->", "", text, flags=re.DOTALL)
    entries: List[Dict[str, str]] = []

    for m in ELEMENT_OPEN_RE.finditer(text_no_comments):
        tag = m.group("tag")
        attrs = m.group("attrs")
        key = m.group("key")
        is_self = bool(m.group("self"))

        value = ""
        if not is_self and tag in ("sys:Double", "Thickness", "CornerRadius", "FontFamily", "FontWeight", "sys:String"):
            end_pos = text_no_comments.find(f"</{tag}>", m.end())
            if end_pos != -1:
                inner = text_no_comments[m.end():end_pos].strip()
                if "<" not in inner:
                    value = inner

        color = parse_attr(attrs, "Color")
        target_type = clean_target_type(parse_attr(attrs, "TargetType"))
        based_on = clean_based_on(parse_attr(attrs, "BasedOn"))

        entries.append(
            {
                "tag": tag,
                "key": key,
                "color": color,
                "value": value,
                "target": target_type,
                "based_on": based_on,
            }
        )
    return entries


def build_catalog_markdown(resources_dir: Path) -> Tuple[str, List[str]]:
    warnings: List[str] = []

    light_path = resources_dir / "Tokens" / "Palette.Light.xaml"
    dark_path = resources_dir / "Tokens" / "Palette.Dark.xaml"
    typo_path = resources_dir / "Tokens" / "Typography.xaml"
    struct_path = resources_dir / "Tokens" / "Structure.xaml"
    icons_path = resources_dir / "Icons" / "Geometries.xaml"
    styles_dir = resources_dir / "Styles"

    light_entries = {e["key"]: e for e in extract_file_entries(light_path)} if light_path.exists() else {}
    dark_entries = {e["key"]: e for e in extract_file_entries(dark_path)} if dark_path.exists() else {}

    # بررسی برابری کلیدهای Light و Dark
    only_light = sorted(set(light_entries) - set(dark_entries))
    only_dark = sorted(set(dark_entries) - set(light_entries))
    if only_light:
        warnings.append(f"کلیدهای موجود در Palette.Light ولی غایب در Palette.Dark: {', '.join(only_light)}")
    if only_dark:
        warnings.append(f"کلیدهای موجود در Palette.Dark ولی غایب در Palette.Light: {', '.join(only_dark)}")

    typo_entries = extract_file_entries(typo_path) if typo_path.exists() else []
    struct_entries = extract_file_entries(struct_path) if struct_path.exists() else []
    icon_entries = extract_file_entries(icons_path) if icons_path.exists() else []

    style_files = sorted(styles_dir.glob("*.xaml")) if styles_dir.exists() else []
    style_rows: List[Tuple[str, Dict[str, str]]] = []
    seen_non_palette_keys: Dict[str, str] = {}

    for sf in style_files:
        rel_name = f"Styles/{sf.name}"
        for e in extract_file_entries(sf):
            k = e["key"]
            if k in seen_non_palette_keys:
                warnings.append(f"تداخل کلید تکراری '{k}' بین {seen_non_palette_keys[k]} و {rel_name}")
            seen_non_palette_keys[k] = rel_name
            style_rows.append((rel_name, e))

    entry_dict = "DesignSystem.xaml" if (resources_dir / "DesignSystem.xaml").exists() else "Generic.xaml"

    lines: List[str] = []
    lines.append("# کاتالوگ فشردهٔ منابع سیستم طراحی (`resources-catalog.md`)")
    lines.append("")
    lines.append("> **تولیدشده به‌صورت خودکار توسط `.agent/scripts/sync-resources-catalog.py`**")
    lines.append("> **قانون اجباری Codex:** هنگام نوشتن هر فایل `.xaml`، **فقط و فقط** از کلیدهای ثبت‌شده در این سند استفاده کن. نوشتن رنگ `#Hex` خام، حدس زدن نام استایل یا باز کردن بی‌مورد ۱۸ فایل XAML ممنوع است.")
    lines.append("")
    lines.append("---")
    lines.append("")
    lines.append("## ۱. قواعد نحوهٔ ارجاع (`DynamicResource` در برابر `StaticResource`)")
    lines.append("")
    lines.append("| دستهٔ منبع | فایل منشأ در `Chabokyaar.UI/Resources/` | روش ارجاع الزامی در XAML | دلیل معماری |")
    lines.append("|---|---|---|---|")
    lines.append("| رنگ‌ها و گرادیان‌ها | `Tokens/Palette.Light.xaml` و `Palette.Dark.xaml` | **`{DynamicResource <Key>}`** | تغییر زندهٔ تم روشن/تیره در `ThemeService` |")
    lines.append("| سایز فونت و ارتفاع کنترل‌ها | `Tokens/Typography.xaml` و `Tokens/Structure.xaml` | **`{DynamicResource <Key>}`** | تغییر زندهٔ مقیاس فونت (`A+/A-`) و تراکم (`Density`) |")
    lines.append("| استایل‌های کنترل‌ها | `Styles/*.xaml` (بارگذاری از `" + entry_dict + "`) | **`{DynamicResource <Key>}`** یا `{StaticResource <Key>}` | سازگاری کامل با بارگذاری دیکشنری مادر |")
    lines.append("| آیکون‌های برداری (`Geometry`) | `Icons/Geometries.xaml` | **`{StaticResource Icon.<Name>}`** | دادهٔ برداری ثابت و بدون نیاز به تغییر در زمان اجرا |")
    lines.append("")
    lines.append("---")
    lines.append("")

    # Section 2: Palette
    all_palette_keys = list(dict.fromkeys(list(light_entries.keys()) + list(dark_entries.keys())))
    lines.append(f"## ۲. توکن‌های رنگ و براش ({len(all_palette_keys)} کلید — الزاماً `DynamicResource`)")
    lines.append("")
    lines.append("| کلید (`x:Key`) | نوع | مقدار Light | مقدار Dark | نقش و قانون شناختی |")
    lines.append("|---|---|---|---|---|")
    for k in all_palette_keys:
        le = light_entries.get(k)
        de = dark_entries.get(k)
        tag = (le or de or {}).get("tag", "Brush")
        lval = (le["color"] or tag) if le else "⚠️ غایب"
        dval = (de["color"] or tag) if de else "⚠️ غایب"
        rule = COGNITIVE_RULES.get(k, "توکن مقیاس رنگ سیستم طراحی")
        lines.append(f"| `{k}` | `{tag}` | `{lval}` | `{dval}` | {rule} |")
    lines.append("")
    lines.append("---")
    lines.append("")

    # Section 3: Typography
    lines.append(f"## ۳. توکن‌های تایپوگرافی ({len(typo_entries)} کلید — پایهٔ مصوب `14px`)")
    lines.append("")
    lines.append("> **خط قرمز بلوپرینت:** هیچ متنی در رابط کاربری نباید سایز زیر `12px` داشته باشد. برای اعداد مالی و جدولی حتماً از استایل `Text.TabularNumber` استفاده شود.")
    lines.append("")
    lines.append("| کلید (`x:Key`) | نوع | مقدار پایه | یادداشت کاربردی |")
    lines.append("|---|---|---|---|")
    for e in typo_entries:
        note = "خانوادهٔ فونت فارسی با Fallback استاندارد" if e["key"] == "Font.Family" else (
            "★ سایز متن پایهٔ مصوب کل نرم‌افزار" if e["key"] == "Font.Size.Base" else (
                "⚠️ در Chunk 3B به حداقل استاندارد `12` ارتقا می‌یابد (زیر ۱۲ ممنوع)" if e["key"] == "Font.Size.Xs" and e["value"] == "11" else "مقیاس تایپوگرافی / وزن فونت"
            )
        )
        lines.append(f"| `{e['key']}` | `{e['tag']}` | `{e['value']}` | {note} |")
    lines.append("")
    lines.append("---")
    lines.append("")

    # Section 4: Structure
    lines.append(f"## ۴. توکن‌های ساختار، فاصله، اندازه و سایه ({len(struct_entries)} کلید)")
    lines.append("")
    lines.append("| کلید (`x:Key`) | نوع | مقدار | یادداشت |")
    lines.append("|---|---|---|---|")
    for e in struct_entries:
        val = e["value"] or (f"Color={e['color']}" if e["color"] else e["tag"])
        note = "تک‌منبع نوری از بالا (تعریف سایهٔ دستی ممنوع)" if e["key"].startswith("Shadow.") else (
            "حداقل هدف کلیکی قانون فیتس" if e["key"].startswith("Control.Height") else "توکن ساختاری شبکهٔ فضایی"
        )
        lines.append(f"| `{e['key']}` | `{e['tag']}` | `{val}` | {note} |")
    lines.append("")
    lines.append("---")
    lines.append("")

    # Section 5: Styles
    lines.append(f"## ۵. کاتالوگ استایل‌ها و انیمیشن‌ها ({len(style_rows)} کلید در `Resources/Styles/`)")
    lines.append("")
    lines.append("| کلید (`x:Key`) | نوع / `TargetType` | ارث‌بری (`BasedOn`) | فایل منبع | قانون کاربرد شناختی |")
    lines.append("|---|---|---|---|---|")
    for rel_name, e in style_rows:
        target = e["target"] if e["target"] != "—" else e["tag"]
        rule = COGNITIVE_RULES.get(e["key"], "استایل استاندارد سیستم طراحی")
        lines.append(f"| `{e['key']}` | `{target}` | `{e['based_on']}` | `{rel_name}` | {rule} |")
    lines.append("")
    lines.append("---")
    lines.append("")

    # Section 6: Icons
    icon_keys = [f"`{e['key']}`" for e in icon_entries]
    lines.append(f"## ۶. فهرست آیکون‌های برداری مجاز ({len(icon_entries)} آیکون در `Icons/Geometries.xaml`)")
    lines.append("")
    lines.append("نحوهٔ استفادهٔ استاندارد در XAML:")
    lines.append("```xml")
    lines.append('<Path Data="{StaticResource Icon.Search}" Stroke="{DynamicResource Text2}" StrokeThickness="1.8" Width="18" Height="18" Stretch="Uniform" Fill="Transparent"/>')
    lines.append("```")
    lines.append("")
    # گروه‌بندی در خطوط ۶ تایی برای فشردگی حداکثری در Context مدل
    for i in range(0, len(icon_keys), 6):
        lines.append("- " + " · ".join(icon_keys[i : i + 6]))
    lines.append("")
    lines.append("---")
    lines.append("")
    lines.append("## ۷. مبدل‌های سراسری و کامپوننت‌های آمادهٔ پوسته")
    lines.append("")
    lines.append("- **مبدل‌ها (`Chabokyaar.UI.Converters`):** `BoolToVis`، `InverseBoolToVis`، `NullToVis`، `NotNullToVis`، `PersianNumber` (تبدیل ارقام و هزارگان فارسی)، `EnumToBoolConverter`، `LocalImageConverter`.")
    lines.append("- **کامپوننت‌های پایه (`Chabokyaar.UI.Views.Components`):**")
    lines.append("  - `PersianDatePicker` — انتخابگر تاریخ شمسی بومی")
    lines.append("  - *(در بستهٔ Chunk 3B اضافه می‌شوند)*: `FormField` (فیلد استاندارد گشتالت)، `EmptyStateView` (وضعیت خالی)، `ToastHost` (اعلان با Undo)، `RiskConfirmDialog` (تأیید سه‌سطحی خطر).")
    lines.append("")

    return "\n".join(lines), warnings


def main() -> int:
    parser = argparse.ArgumentParser(description="Sync Chabokyaar.UI XAML resources catalog for AI agents.")
    parser.add_argument("--repo-root", type=Path, default=None, help="مسیر ریشهٔ ریپازیتوری")
    parser.add_argument("--resources-dir", type=Path, default=None, help="مسیر سفارشی پوشهٔ Resources")
    parser.add_argument("--output", type=Path, default=None, help="مسیر خروجی فایل resources-catalog.md")
    parser.add_argument("--check", action="store_true", help="فقط بررسی به‌روز بودن کاتالوگ بدون نوشتن فایل")
    args = parser.parse_args()

    script_path = Path(__file__).resolve()
    repo_root = (args.repo_root or script_path.parents[2]).resolve()
    resources_dir = (args.resources_dir or (repo_root / "Chabokyaar.UI" / "Resources")).resolve()
    output_path = (args.output or (repo_root / ".agent" / "profile" / "resources-catalog.md")).resolve()

    if not resources_dir.exists():
        print(f"[ERROR] پوشهٔ Resources یافت نشد: {resources_dir}", file=sys.stderr)
        return 1

    markdown, warnings = build_catalog_markdown(resources_dir)

    for w in warnings:
        print(f"[WARN] {w}", file=sys.stderr)

    if args.check:
        if not output_path.exists():
            print(f"[FAIL] فایل کاتالوگ وجود ندارد: {output_path}", file=sys.stderr)
            return 1
        current = output_path.read_text(encoding="utf-8")
        if current != markdown:
            print("[FAIL] فایل resources-catalog.md با فایل‌های XAML همگام نیست. اسکریپت sync-resources-catalog.py را اجرا کنید.", file=sys.stderr)
            return 1
        print("[OK] resources-catalog.md کاملاً همگام است.")
        return 0

    output_path.parent.mkdir(parents=True, exist_ok=True)
    output_path.write_text(markdown, encoding="utf-8")
    print(f"[OK] کاتالوگ منابع بازتولید شد: {output_path} ({len(markdown.splitlines())} خط)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
