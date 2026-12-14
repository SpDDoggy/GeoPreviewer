"""Generate the desktop toolbox and MCP input schema from a shared catalog."""
from pathlib import Path
import json

root = Path(__file__).parent
def save(name, obj):
    (root / name).write_text(json.dumps(obj, ensure_ascii=False, indent=2)+"\n", encoding="utf8")

def param(key, label, kind="number", value=None, **extra):
    item = dict(key=key, label=label, type=kind, required=True)
    if value is not None:
        item["value"] = str(value)
    return item | extra

def field(key, label, source="roads", required=False):
    return param(key,label,"field",source=source,required=required,advanced=not required)

def points(key, label, **extra):
    return param(key,label,"layer",pick=True,**extra)

roads = param("roads","道路图层","layer")
origins = points("origins","起点")
ends = points("destinations","终点")
facilities = points("destinations","设施点")
obstacles = points("barriers","障碍点",required=False,advanced=True)
weight = param("cost","通行成本","choice","距离（米）",options=["距离（米）","时间（分钟）"])
time = dict(weight,value="时间（分钟）")
limit = param("limit","成本上限",value=15)
network = [
    param("speed","默认速度（千米/小时）",value=40,advanced=True),
    field("speed_field","速度字段（千米/小时）"),
    field("direction_field","方向字段（双向 0，顺向 1，逆向 -1）"),
    param("intersections","在同层交点打断","bool","false",advanced=True),
    field("level_field","道路层级字段")]
tools = []
def tool(key, title, icon, help, *params, routing=True, blocking=True):
    parameters = [roads,*params]
    if routing:
        if blocking: parameters.append(obstacles)
        parameters.append(param("tolerance","最大吸附距离（米）",value=100,advanced=True))
    if routing:
        parameters.append(param("cgcs_approx","近似对齐 WGS84 与 CGCS2000","bool","false",advanced=True))
    parameters.extend(network)
    tools.append(dict(id=key,title=title,group=group,icon=icon,help=help,keywords=key.replace("_"," "),
                      command="execute",parameters=parameters))

group="路径分析"
tool("shortest","最短路径","BranchFork","沿允许通行的道路最小化总距离。起终点按图层读取顺序配对，单个起点或终点可与多个点配对。结果含米数、分钟数和吸附距离。",origins,ends)
tool("fastest","最快路径","WindDirection","最小化通行时间，速度为千米/小时。未选字段、空值或零值使用默认速度。结果不含实时拥堵和路口等待。",origins,ends)
tool("via","途经点路径","Dataflows","从一个起点依次经过所有途经点，到达一个终点。按拾取或数据读取顺序通行，不调整顺序。",origins,points("via","途经点"),ends,weight)
tool("alternative","备选路径","Relationship","计算最优路线及另一条最优的不同路线。逐段排除首选路线的边，允许共用部分道路。仅支持单对起终点，首选路线最多 500 段。",origins,ends,weight)
group="设施与服务区"
tool("nearest","最近设施","SearchNearby","从每个起点向可达设施行驶，按路网成本排序并输出前 N 条路径。不可达设施不参与排名。",origins,facilities,time,param("k","设施数量","integer",1))
thresholds=param("breaks","累计阈值（逗号分隔）","text","5,10,15")
tool("reachable","可达路段","LineStyle","从每个设施沿允许方向出发，按阈值截取可达道路。每级为累计覆盖范围，边界按剩余成本插值。",points("origins","设施点"),time,thresholds)
tool("service","等时圈 / 等距圈","CircleRing","按多级阈值截取出行可达路段，按指定半宽缓冲并融合，生成累计覆盖面。面代表道路走廊，不代表沿线所有地块可通行。",points("origins","设施点"),time,thresholds,param("width","道路走廊半宽（米）",value=50))
tool("od","OD 成本矩阵","Table","计算全部起终点组合。用直线表示联系，起终点有重合时改用起点表示。字段为实际路网距离和时间。不可达组合保留，成本为空。",origins,ends,weight)
group="路网构建"
for key,title,icon,help in [
    ("build","构建路网","MapLayers","将线要素拆成有向通行路段，记录节点、长度、时间、方向和原始要素编号。默认仅连接共享顶点。立交应设置层级字段。"),
    ("nodes","路网节点","LocationDot","输出吸附前的路网节点，记录相邻边数、入度、出度及弱连通分量编号。"),
    ("deadends","悬挂端点检查","Warning","找出仅连接一条路段的端点。真实尽头与疑似断点都会保留，需结合道路情况判断。"),
    ("components","连通分量","GroupObject","忽略方向划分弱连通分量，按原路段输出分量编号、分量路段数量及总长度。")]:
    tool(key,title,icon,help,routing=False)
group="可达性"
demand=points("origins","需求点")
for key,title,icon,help,params in [
    ("cumulative","累积机会","TableTotalRow","统计各需求点成本上限以内的设施数量。选择供给字段后，同时累计可达的供给量。",[field("supply","供给字段","destinations")]),
    ("gravity","重力可达性","AreaChart","将可达设施供给量按 exp(−成本/衰减尺度) 加权求和。尺度与当前成本单位一致。无供给字段时每处供给按 1 计算。",[field("supply","供给字段","destinations"),param("scale","衰减尺度",value=10)]),
    ("two_step","两步移动搜索法","TableLink","先将设施供给除以阈值内可到达该设施的总需求，再对每个需求点求和。两个步骤都使用需求点到设施的有向成本。",[field("population","需求字段","origins",True),field("supply","供给字段","destinations",True)])]:
    tool(key,title,icon,help,demand,facilities,time,limit,*params)
group="中断与绕行"
tool("detour","道路中断影响","BorderDash","逐对比较封闭前后的最优路径。障碍点封闭最近的路段。中断后不可达时保留原路线并标记 disconnected，原本不可达的组合不绘制。",origins,ends,points("barriers","中断点"),weight,blocking=False)
group="选址与配送"
tool("median","最小总成本选址","MapPin","从候选点中选取指定数量的设施，最小化各需求点到最近设施的需求加权总成本。穷举求解，所有需求点必须可达。",demand,points("destinations","候选点"),time,param("k","选址数量","integer",1),field("population","需求权重字段","origins"))
tool("tour","最优往返路线","History","从一个起点出发，访问全部站点后返回起点。使用有向路网成本精确求解，最多 12 个站点。按访问顺序输出各段路径。",origins,points("destinations","站点"),weight)

def arg(kind,label,**opts):
    return dict(type=kind,description=label,**opts)
inputs=dict(algorithm=arg("string","算法标识",required=True,enum=[t["id"] for t in tools]),
            output_name=arg("string","输出名称"))
for t in tools:
    for p in t["parameters"]:
        key=p["key"]
        if key in inputs: continue
        if p.get("pick"):
            inputs[key+"_xy"]=arg("array",p["label"]+"坐标 [[x,y],…]，默认 WGS84 经度、纬度",
                items=arg("array","坐标对",items=arg("number","坐标分量"),minItems=2,maxItems=2),minItems=1)
        if p["type"]=="layer":
            inputs[key]=arg("object",key,properties=dict(path=arg("string","本地绝对路径",required=True),
                layer=arg("string","图层名称"),table_id=arg("integer","表编号"),
                ids=arg("array","要素编号",items=arg("integer","FID"),minItems=1)))
            inputs[key+"_result"]=arg("result","同会话图层结果或源几何快照")
        else:
            inputs[key]=arg(dict(number="number",integer="integer",bool="boolean").get(p["type"],"string"),p["label"])
inputs["point_crs"]=arg("string","所有内联坐标的坐标系，如 EPSG:4522。默认 EPSG:4326")
assert len(inputs)<=32
# The 00539 parser rejects new properties. Keep optional presentation hints
# in an integrity-covered worker resource that legacy hosts can ignore.
# In particular, the old layer picker auto-selects even optional layers.
# Sending that unintended selection as barriers would silently close roads.
basic = []
pick_keys = []
barrier_tools = []
for tool in tools:
    fields = []
    for item in tool["parameters"]:
        if item.get("pick") and item["key"] not in pick_keys:
            pick_keys.append(item["key"])
        if item["key"] == "barriers" and not item["required"]:
            barrier_tools.append(tool["id"])
            continue
        fields.append({name:value for name,value in item.items() if name!="pick"})
    basic.append(dict(tool,parameters=fields))

save("panel.json",dict(children=[],toolbox=basic))
save("toolbox.ui.json",dict(
    optional=["map.pick","panel.icons","toolbox.optional-layers"],
    panels=dict(network=dict(icon="NetworkAnalysis",pick=pick_keys,
        optionalLayers=[dict(key=obstacles["key"],label=obstacles["label"],tools=barrier_tools)]))))
save("catalog.json",tools)
save("plugin.json",dict(id="geo.network",name="网络分析",version="1.0.1",apiVersion="1",author="GeoPreviewer",
    permissions=["layers.read","selection.read","toolbox.results","worker.run","script.run","mcp.tools"],
    worker=dict(entries=dict(python="main.py"),lifetime="session",
        files=["geopreviewer.py","main.py","catalog.json","toolbox.ui.json","vector_io.py","graph.py","analysis.py"]),
    contributes=dict(panels=[dict(id="network",title="网络分析",position="right",modes=["map"],
        icon="Extensions",view="panel.json",acceptsTools=True)]),
    mcpTools=[dict(name="catalog",description="查询路网工具、参数及帮助",inputs=dict(algorithm=arg("string","工具标识"))),
              dict(name="execute",description="运行网络分析。用 catalog 获取参数。道路须为线，位置须为点。",inputs=inputs)]))
print(len(tools),"tools",len(inputs),"inputs")
