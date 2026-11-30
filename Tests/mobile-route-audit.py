"""Source-level route and literal internal-link checks, not device UI tests."""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1] / "Frontend" / "Elvorysa.Mobile"
pages = list(root.rglob("*.razor"))
routes = {}
links = []
for file in pages:
    content = file.read_text(encoding="utf-8-sig")
    for route in re.findall(r'^\s*@page\s+"([^"]+)"', content, re.M):
        key = route.rstrip("/").lower() or "/"
        if key in routes:
            raise SystemExit(f"Duplicate route: {route} ({file}, {routes[key]})")
        routes[key] = file
    for tag, link in re.findall(r'<(a|NavLink)\b[^>]*?\bhref\s*=\s*"([^"@{}]*)"', content, re.I):
        if link.startswith("//") or ":" in link or link.startswith("#"):
            continue
        if link.startswith("/") or tag.lower() == "navlink":
            links.append((file, "/" + link.split("?", 1)[0].split("#", 1)[0].strip("/")))
def matches(pattern, link):
    parts = pattern.strip("/").split("/")
    target = link.strip("/").split("/")
    if len(parts) != len(target):
        return False
    return all(a.startswith("{") and a.endswith("}") and bool(b) or a == b for a,b in zip(parts,target))
for file, link in links:
    if not any(matches(pattern, link.lower()) for pattern in routes):
        raise SystemExit(f"Unresolved internal link: {link} in {file}")
print(f"Validated {len(routes)} declared routes and {len(links)} literal internal links.")
