"""Validate a source folder or a packed .gpplugin without third-party imports."""
import json
from pathlib import Path
import sys
from zipfile import ZipFile


def check(read):
    manifest = read("plugin.json")
    ui = read("toolbox.ui.json")
    panel, = manifest["contributes"]["panels"]
    items = read(panel["view"])["toolbox"]
    assert "toolbox.ui.json" in manifest["worker"]["files"]
    assert manifest["apiVersion"] == "1"
    assert panel["icon"] == "Extensions"
    options = ui["panels"][panel["id"]]
    assert options["icon"] == "NetworkAnalysis"
    assert set(ui["optional"]) == {"map.pick", "panel.icons", "toolbox.optional-layers"}
    extra, = options["optionalLayers"]
    assert extra["key"] == "barriers"
    full = read("catalog.json")
    assert len(items) == len(full) == 18
    command = next(tool for tool in manifest["mcpTools"] if tool["name"] == "execute")
    inputs = command["inputs"]
    assert len(inputs) <= 32
    expected_optional = set()
    expected_pick = set()
    for basic, rich in zip(items, full, strict=True):
        key = basic["id"]
        assert key == rich["id"]
        fields = {p["key"]: p for p in basic["parameters"]}
        assert "barriers" not in fields or key == "detour"
        assert all("pick" not in p for p in fields.values())
        assert all(p["required"] for p in fields.values() if p["type"] == "layer")
        if key in extra["tools"]:
            fields["barriers"] = dict(key="barriers",type="layer",label=extra["label"],required=False,advanced=True)
        # Compare by key: the host may append advanced fields after standard ones.
        for name,p in fields.items():
            assert name in inputs
            if name in options["pick"]:
                assert p["type"] == "layer" and name+"_xy" in inputs
                p["pick"] = True
        for p in rich["parameters"]:
            if p.get("pick"):
                expected_pick.add(p["key"])
            if p["key"] == "barriers" and not p["required"]:
                expected_optional.add(key)
        assert fields == {p["key"]:p for p in rich["parameters"]}, key
    assert set(extra["tools"]) == expected_optional
    assert set(options["pick"]) == expected_pick
    assert len(expected_optional) == 13


if __name__ == "__main__":
    if len(sys.argv) > 1:
        with ZipFile(sys.argv[1]) as archive:
            check(lambda name: json.loads(archive.read(name)))
    else:
        check(lambda name: json.loads(Path(__file__).with_name(name).read_text(encoding="utf-8-sig")))
    print("Compatibility checks passed")
