#!/usr/bin/env python3
import argparse
import re
import sys
from dataclasses import dataclass
from pathlib import Path
from xml.parsers import expat


ROOT = Path(__file__).resolve().parents[2]
VIEWS = ROOT / "Chabokyaar.UI" / "Views"
ALLOWLIST = Path(__file__).with_name("chabok-ui-legacy-allowlist.list")
WPF = "http://schemas.microsoft.com/winfx/2006/xaml/presentation "
SHELL = "clr-namespace:Chabokyaar.UI.Views.Shells"
COMPONENT = "clr-namespace:Chabokyaar.UI.Views.Components"
PAGE_SHELLS = {
    "PagedDataPageShell", "DashboardPageShell",
    "DocumentWorkspaceShell", "SplitMasterDetailShell",
}
FORM_SHELL = "ModalDrawerFormShell"
SHARED_FOLDERS = {"Components", "Shells"}
HEX_COLOR = re.compile(r"(?<![\w#])#[0-9a-fA-F]{3,8}(?![\w])")
NUMBER = re.compile(r"[+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?")
PRIMARY = re.compile(r"(?<![\w.])Button\.Primary(?![\w.])")
OVERLAY_NAME = re.compile(r"overlay|backdrop|dimmer|scrim|modalhost|drawerhost", re.I)
PANEL = {"Grid", "Border", "Rectangle", "DockPanel", "Canvas", "StackPanel"}


@dataclass(frozen=True)
class Issue:
    line: int
    code: str
    message: str


def local(name):
    return name.rsplit(" ", 1)[-1]


def is_control(name, namespace, controls):
    uri, _, tag = name.rpartition(" ")
    return uri.partition(";")[0] == namespace and tag in controls


def properties(attrs):
    return {local(name): value for name, value in attrs.items()}


def inspect(path):
    parser = expat.ParserCreate(namespace_separator=" ")
    issues = []
    stack = []
    scopes = []

    def report(line, code, message):
        issues.append(Issue(line, code, message))

    def check_value(prop, value, line):
        if HEX_COLOR.search(value):
            report(line, "CUI001", f"Raw hex value in {prop}; use a theme resource.")
        if prop.rsplit(".", 1)[-1] == "FontSize" and NUMBER.fullmatch(value.strip()):
            report(line, "CUI002", "Literal FontSize; use a semantic text style or font token.")

    def add_primary(line):
        if not scopes:
            return
        first = scopes[-1]
        if first is None:
            scopes[-1] = line
        else:
            report(line, "CUI004", f"Multiple primary actions; first declared on line {first}.")

    def start(name, attrs):
        line = parser.CurrentLineNumber
        tag = local(name)
        props = properties(attrs)
        parent = stack[-1][0] if stack else None
        page = is_control(name, SHELL, PAGE_SHELLS)
        form = is_control(name, SHELL, {FORM_SHELL})
        dictionary = name == WPF + "ResourceDictionary"

        if parent is None and not (page or form or dictionary):
            report(line, "CUI003", "Use one of the four ChabokUI page shells or ModalDrawerFormShell as root.")
        if parent == WPF + "DataTemplate" and stack[0][0] == WPF + "ResourceDictionary" and len(stack) == 2:
            if not form:
                report(line, "CUI003", "A module view DataTemplate in a resource dictionary must root at ModalDrawerFormShell.")
        if name in {WPF + "Window", WPF + "Popup"}:
            report(line, "CUI005", f"{tag} in feature XAML; use IInteractionService instead.")

        scope = (parent is None and not dictionary) or form
        if scope:
            scopes.append(None)

        for prop, value in props.items():
            check_value(prop, value, line)
        if tag == "Setter" and "Value" in props:
            check_property = props.get("Property", "")
            if check_property.rsplit(".", 1)[-1] == "FontSize":
                if NUMBER.fullmatch(props["Value"].strip()):
                    report(line, "CUI002", "Literal FontSize setter; use a font token.")

        primary_command = (page or form or is_control(name, COMPONENT, {"PageHeaderBar"})) and bool(
            props.get("PrimaryActionCommand", "").strip()
        )
        if primary_command or (
            tag == "Button" and PRIMARY.search(props.get("Style", ""))
        ) or (
            tag in {"StaticResource", "DynamicResource", "StaticResourceExtension", "DynamicResourceExtension"}
            and props.get("ResourceKey") == "Button.Primary"
            and parent == WPF + "Button.Style"
        ):
            add_primary(line)
        if tag.endswith(".PrimaryActionCommand") and (
            (parent and is_control(parent, SHELL, PAGE_SHELLS | {FORM_SHELL}))
            or (parent and is_control(parent, COMPONENT, {"PageHeaderBar"}))
        ):
            add_primary(line)

        opacity = props.get("Opacity", "").strip()
        translucent = bool(NUMBER.fullmatch(opacity)) and 0 < float(opacity) < 1
        surface = bool(props.get("Background") or props.get("Fill"))
        named = OVERLAY_NAME.search(props.get("Name", ""))
        layered = any(key.endswith(".ZIndex") or key.endswith(".RowSpan") or key.endswith(".ColumnSpan") for key in props)
        if tag in PANEL and (named or (surface and translucent and (layered or parent == WPF + "Grid"))):
            report(line, "CUI005", "Possible manual overlay; host the form via IInteractionService.")

        stack.append((name, scope, line, []))

    def end(name):
        tag, scope, line, chunks = stack.pop()
        value = "".join(chunks).strip()
        if value:
            check_value(local(tag), value, line)
        if scope:
            scopes.pop()

    parser.StartElementHandler = start
    parser.EndElementHandler = end

    def text_data(value):
        if stack:
            stack[-1][3].append(value)

    parser.CharacterDataHandler = text_data
    try:
        parser.Parse(path.read_bytes(), True)
    except expat.ExpatError as error:
        report(error.lineno, "CUI000", f"Invalid XML: {error}.")
    return issues


def main():
    cli = argparse.ArgumentParser(description="Audit ChabokUI XAML under Views/<ModuleName>.")
    cli.add_argument("--strict", action="store_true", help="Check grandfathered files too.")
    cli.add_argument("paths", nargs="*", type=Path, help="Check specific module XAML files without exemptions.")
    args = cli.parse_args()

    files = {
        path.relative_to(VIEWS).as_posix(): path
        for path in VIEWS.glob("*/**/*.xaml")
        if path.relative_to(VIEWS).parts[0] not in SHARED_FOLDERS
    }
    exemptions = {
        line.strip() for line in ALLOWLIST.read_text(encoding="utf-8").splitlines()
        if line.strip() and not line.lstrip().startswith("#")
    }
    stale = exemptions - files.keys()
    if stale:
        for name in sorted(stale):
            print(f"{ALLOWLIST.relative_to(ROOT)}:1: CUI006: Remove stale exemption: {name}", file=sys.stderr)
        return 1

    selected = {}
    if args.paths:
        for path in args.paths:
            try:
                relative = path.resolve().relative_to(VIEWS).as_posix()
            except ValueError:
                relative = ""
            if relative not in files:
                cli.error(f"not a XAML file in Views/<ModuleName>: {path}")
            selected[relative] = files[relative]
    else:
        selected = files
    if not selected:
        cli.error("no module XAML files selected")

    failed = False
    for name, path in sorted(selected.items()):
        issues = inspect(path)
        if not args.paths and not args.strict and name in exemptions:
            if not issues:
                issues = [Issue(1, "CUI006", "Remove this migrated file from the legacy allowlist.")]
            else:
                issues = [issue for issue in issues if issue.code == "CUI000"]
        for issue in issues:
            print(f"{path.relative_to(ROOT).as_posix()}:{issue.line}: {issue.code}: {issue.message}", file=sys.stderr)
            failed = True

    if not failed:
        skipped = 0 if args.paths or args.strict else len(exemptions)
        print(f"ChabokUI: {len(selected) - skipped} XAML file(s) passed; {skipped} legacy exemption(s).")
    return int(failed)


if __name__ == "__main__":
    sys.exit(main())

