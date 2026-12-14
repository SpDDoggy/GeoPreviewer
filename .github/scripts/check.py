"""Check repository links, sample data and the public plugin contracts."""
from decimal import Decimal
import json
from pathlib import Path
import re
from urllib.parse import unquote, urlsplit
from xml.etree import ElementTree

from jsonschema import Draft202012Validator

ROOT = Path(__file__).resolve().parents[2]
IGNORED = {".git", ".venv", "__pycache__", "obj", "bin", "dist"}


def files(folder, pattern):
    for file in (ROOT / folder).rglob(pattern):
        if not (set(file.relative_to(ROOT).parts) & IGNORED):
            yield file


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def check_links():
    count = 0
    for doc in files(".", "*.md"):
        text = re.sub(r"(?ms)^(```|~~~).*?^\1[ \t]*$", "", doc.read_text(encoding="utf-8-sig"))
        for raw in re.findall(r'(?:\]\(|(?:src|href)=")([^)\s"]+)', text):
            url = urlsplit(raw)
            if url.scheme or url.netloc:
                continue
            target = (doc.parent / unquote(url.path)).resolve() if url.path else doc
            if not target.is_relative_to(ROOT) or not target.exists():
                raise ValueError(f"{doc.relative_to(ROOT)}: missing {raw}")
            if url.fragment and target.suffix == ".md":
                headings = re.findall(r"^#+ (.+)$", target.read_text(encoding="utf-8"), re.M)
                anchors = {re.sub(r"[^\w -]", "", h.lower()).replace(" ", "-") for h in headings}
                if unquote(url.fragment) not in anchors:
                    raise ValueError(f"{doc.relative_to(ROOT)}: missing heading {raw}")
            count += 1
    print(f"{count} local links and images")


def check_contracts():
    schemas = {}
    for path in files("sdk/schemas", "*.schema.json"):
        data = read(path)
        Draft202012Validator.check_schema(data)
        schemas[path.name.split(".")[0]] = Draft202012Validator(data)
    count = 0
    for folder in ("examples", "sdk/ui-kit", "plugins"):
        for path in files(folder, "*.json"):
            data = read(path)
            key = {"toolbox.ui": "toolbox-ui"}.get(path.stem, path.stem)
            if key in schemas:
                schemas[key].validate(data)
                count += 1
    print(f"{len(schemas)} schemas, {count} validated files")


def check_sample():
    features = read(ROOT / "examples/Qingyu.geojson")["features"]
    parks = [f["properties"] for f in features
             if f["properties"]["用地"] == "公园" and f["properties"]["片区"] == "青屿"]
    if len(features) != 825 or len(parks) != 6 or sum(Decimal(str(p["公顷"])) for p in parks) != Decimal("16.51"):
        raise ValueError("The Qingyu example no longer matches the tutorial.")
    palette = read(ROOT / "examples/land-use.json")
    if set(palette["values"]) != {f["properties"]["用地"] for f in features} or len(palette["colors"]) != 8:
        raise ValueError("The sample and palette do not match.")
    print("825 parcels, 6 parks, 16.51 ha")


if __name__ == "__main__":
    for graphic in files("assets", "*.svg"):
        ElementTree.parse(graphic)
    check_links()
    check_contracts()
    check_sample()
