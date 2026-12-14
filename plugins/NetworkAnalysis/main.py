"""GeoPreviewer Network Analysis. Same entry points for toolbox and MCP."""
import json
import math
from pathlib import Path
from geopreviewer import Plugin, ToolError

plugin = Plugin()
TOOLS = {t["id"]: t for t in json.loads(Path(__file__).with_name("catalog.json").read_text(encoding="utf8"))}


@plugin.tool("catalog")
def catalog(job):
    key = job.values.get("algorithm")
    if key:
        if key not in TOOLS:
            raise ToolError("unknown_algorithm","找不到网络分析工具",recoverable=True)
        return TOOLS[key]
    return dict(count=len(TOOLS),tools=[{k:t[k] for k in ("id","title","group")} for t in TOOLS.values()])


def params(job):
    raw = job.values
    key = raw["algorithm"]
    if key not in TOOLS:
        raise ValueError("未知工具，请使用 catalog 查看算法")
    v = {"algorithm":key}
    if raw.get("output_name"):
        v["output_name"] = raw["output_name"]
    allowed = {"algorithm","output_name"}
    if any(k.endswith("_xy") for k in raw):
        allowed.add("point_crs")
    for item in TOOLS[key]["parameters"]:
        k, kind = item["key"],item["type"]
        allowed.add(k)
        val = raw.get(k,item.get("value"))
        if kind == "layer":
            allowed.add(k+"_result")
            if item.get("pick"):
                allowed.add(k+"_xy")
                if k+"_xy" in raw:
                    if val is not None: raise ValueError("图层与坐标只能指定一项")
                    val = dict(xy=raw[k+"_xy"],crs=raw.get("point_crs","EPSG:4326"))
            result = raw.get(k+"_result")
            if result:
                if val is not None:
                    raise ValueError(item["label"]+"不能同时提供数据源与结果")
                val = job.read_result(result)
                if k=="roads" and val.get("algorithm") in ("build","components"):
                    v.update(speed_field="speed",direction_field="direction",level_field="road_level")
        if val is None or val == "":
            if item["required"]:
                raise ValueError("请选择或填写"+item["label"])
            continue
        if kind in ("number","integer"):
            val = float(val)
            if not math.isfinite(val) or val < 0 or (val == 0 and k != "tolerance"):
                raise ValueError(item["label"]+"超出范围")
            if kind == "integer":
                if not val.is_integer(): raise ValueError("需要整数")
                val = int(val)
        elif kind == "bool":
            if val not in (True,False,"true","false"): raise ValueError("无效开关")
            val = val in (True,"true")
        elif kind == "choice" and val not in item["options"]:
            raise ValueError("无效成本单位")
        v[k] = val
    if raw.keys() - allowed:
        raise ValueError("该工具不支持参数 "+", ".join(sorted(raw.keys()-allowed)))
    return v


@plugin.tool("execute")
def execute(job):
    try:
        job.progress(.01)
        v = params(job)
        from analysis import run
        result = run(job,v)
        job.progress(1)
        return result
    except ToolError:
        raise
    except Exception as e:
        raise ToolError("network_failed",str(e)[:1200],recoverable=True) from e


if __name__ == "__main__":
    plugin.serve()
