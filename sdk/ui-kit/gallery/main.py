"""Summarize the current query page and mark the first visible vertex of selected features."""

import json
import sys
from collections import Counter
from pathlib import PureWindowsPath


def summarize(request):
    form = request["values"]
    context = request["context"]
    field = form["field"]
    if not field:
        raise ValueError("请选择字段")
    counts = Counter()
    for row in request["data"]["rows"]:
        value = row["values"][field]
        if value is None or not str(value).strip():
            if form["skip"]:
                continue
            value = None
        counts[value] += 1

    pairs = counts.most_common()
    if form["order"] == "字段值升序":
        pairs.sort(key=lambda item: (item[0] is None, str(item[0])))
    bars = []
    records = []
    for value, count in pairs:
        label = "（空值）" if value is None else str(value)
        if len(label) > 64:
            label = label[:63] + "…"
        bars.append({"label": label, "value": count})
        records.append({"字段值": label, "频次": count})

    tags = [{"label": form["color"]}]
    if form.get("reference"):
        tags.append({"label": PureWindowsPath(form["reference"]).name})

    markers = []
    if context["setting.value"]:
        for feature in context["selection.preview"]["features"][:100]:
            for part in feature["parts"]:
                if part["coordinates"]:
                    p = part["coordinates"][0]
                    markers.append({"type": "point", "coordinates": [{"x": p["x"], "y": p["y"]}]})
                    break
    return {
        "valid": sum(counts.values()),
        "bars": bars,
        "records": records,
        "nodes": [{"label": field, "children": tags}],
        "markers": markers,
    }


if __name__ == "__main__":
    print(json.dumps(summarize(json.load(sys.stdin)), ensure_ascii=False, allow_nan=False))
