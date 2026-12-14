# GeoPreviewer 5 插件开发指南

[地图扩展](map-extensions.md) · [桌面交互](ui-extensions.md) · [数据引擎](data-extensions.md) · [插件协作](services.md) · [运行环境与 Skill](runtime.md) · [交互面板](agent-panel.md) · [工作流](workflow.md)

[十二组操作索引](host-ops.md) · [图层与标注](scene-ops.md) · [数据处理](data-ops.md) · [交互与制图](map-ops.md)

第一次开发建议先跑通一个小功能。本文用面积换算演示同一个插件在桌面面板和 MCP 中复用 Python 模块。只需随包的 Python 和文本编辑器。若只想展示图层信息，从声明式面板开始即可。

## 01　选择入口

| 目标 | 清单入口 | 运行方式 |
|---|---|---|
| 图层信息、属性抽查 | contributes.panels | 声明控件与宿主命令，无需代码 |
| 面板自定义计算、短时 MCP 工具 | script | Python 每次启动，20 秒内返回一个对象 |
| 多模块、私有依赖、进度或长任务 | worker.entries.python | Python 独立进程，默认会话复用，可选 once |
| [右侧分析工具箱](toolbox.md) | toolbox 加 Python worker | 面板和 MCP 共用长任务入口 |
| 同一个包提供短调用面板和长任务 | script 加 Python worker | 面板走短调用，MCP 走任务，两者可共用模块 |
| C#、C++、Rust 独立计算 | worker.entries 按平台指定可执行文件 | 自带程序和依赖，采用相同的任务协议 |
| 自定义 Avalonia 控件、只读数据提供者 | managed | .NET 10 DLL 在桌面进程内运行 |

托管 DLL、原生 Worker 和 Python 的运行约束不同。原生 Worker 不声明面板，托管 DLL 不能直接注册 MCP 工具。Python Worker 与声明式面板同包时需要单独的面板脚本。若要从面板直接提交 MCP 长任务，当前面板接口没有自动转发能力。

## 02　检查开发环境

在 Windows 安装根目录运行。后续命令沿用相同 PowerShell 窗口中的变量。

```powershell
$gp = (Resolve-Path .\app\GeoPreviewer.Mcp.exe).Path
$sdk = (Resolve-Path .\resources\plugin-sdk).Path
$work = Join-Path $env:TEMP ('gp-dev-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
$cap = & $gp --plugin capabilities | ConvertFrom-Json
$cap | Select-Object apiVersion,pythonWorker,bundledPython,runtimes
& $gp --plugin sdk
```

核对实际程序路径和 API 版本。使用 Python Worker 前确认 `pythonWorker` 为 true，并且 `--plugin sdk pythonWorker` 可以读取指南。旧安装缺少这些能力时，仍可使用原版声明式面板或单文件脚本。把源文件复制到工作区后再编辑，以免安装升级覆盖修改。

## 03　不写代码，创建第一个面板

```powershell
$demo = Join-Path $work 'local.layers'
& $gp --plugin create $demo local.layers
& $gp --plugin validate $demo
Get-Content -Encoding utf8 (Join-Path $demo 'plugin.json')
Get-Content -Encoding utf8 (Join-Path $demo 'panel.json')
```

`plugin.json` 定义 ID、版本、权限、面板位置及入口。`panel.json` 的 children 定义控件顺序和数据绑定。可把 panel.json 替换为以下内容，再运行 validate。

```json
{
  "children": [
    {"type":"value","label":"当前图层","bind":"layer.name"},
    {"type":"value","label":"已选要素","bind":"selection.count"}
  ]
}
```

在客户端新增一个单独的开发会话，command 为 $gp 的实际路径，args 依次为 `--plugin-workspace` 和 $work 的绝对路径。目录名必须与清单 ID 一致。用 `geopreviewer_open_source` 打开可读样本，再依次将以下三组参数交给 `geopreviewer_plugin_dev`。

```jsonl
{"action":"validate","id":"local.layers"}
{"action":"reload","id":"local.layers"}
{"action":"test","id":"local.layers","panel":"inspector"}
```

检查面板是否可见、图层名称和选中数量是否随地图变化。重复修改时先 validate 再 reload。需要更多控件可复制 [UI Kit 入门模板](ui-kit/starter/plugin.json)。工作区可以校验含代码的插件，但不会运行未授权脚本或 DLL。

## 04　制作一个双入口 Python 插件

先复制完整的[面积换算与要素计数示例](../examples/python-worker/README.md)。下面沿用示例 ID 以便对照工具名称。开发自己的插件时，先换成唯一 ID，再同步目录名、命令和测试。

```powershell
$src = Join-Path $work 'example.pyworker'
Copy-Item -LiteralPath (Join-Path $sdk 'examples\python-worker') -Destination $src -Recurse
& $gp --plugin validate $src
```

| 文件 | 用途 |
|---|---|
| [plugin.json](../examples/python-worker/plugin.json) | 注册面板和 MCP 工具，声明权限及文件 |
| [panel.json](../examples/python-worker/panel.json) | 数值输入、按钮与返回值绑定 |
| [panel.py](../examples/python-worker/panel.py) | 读取一次面板请求，返回面积换算结果 |
| [main.py](../examples/python-worker/main.py) | 接收持续的 Worker 请求，报告进度 |
| [geopreviewer.py](../examples/python-worker/geopreviewer.py) | 提供 Plugin、Request 和 ToolError |
| [algorithms/area.py](../examples/python-worker/algorithms/area.py) | 校验输入并调用共享算法 |
| [vendor/area_units.py](../examples/python-worker/vendor/area_units.py) | 演示私有依赖 |

**面板调用链**　输入框把值写入 square_meters，按钮发送 hectares 命令。panel.py 读取 values 并调用 convert_area，返回对象中的 hectares 通过 `result.hectares` 显示。

**MCP 调用链**　客户端调用 `gp_example_pyworker_hectares`，宿主先返回 job_id。main.py 在独立进程中运行相同的 convert_area。任务完成后，查询 result 读取结果。两个入口各自启动进程，不能依赖共享 Python 全局变量。

## 05　读懂清单与权限

```json
{
  "id":"example.pyworker",
  "name":"面积换算与要素计数",
  "version":"1.0.0",
  "apiVersion":"1",
  "permissions":["worker.run","script.run","mcp.tools"],
  "worker":{
    "entries":{"python":"main.py"},
    "lifetime":"session",
    "files":["main.py","geopreviewer.py","algorithms/area.py","vendor/area_units.py"]
  },
  "script":"panel.py",
  "contributes":{"panels":[
    {"id":"area","title":"面积换算","position":"right","modes":["map"],"view":"panel.json"}
  ]},
  "mcpTools":[
    {"name":"hectares","description":"将平方米换算为公顷","inputs":{
      "square_meters":{"type":"number","description":"面积（平方米）","minimum":0,"required":true}
    }},
    {"name":"count","description":"统计源几何快照内的要素数量","inputs":{
      "data":{"type":"result","description":"source_geometry 快照的 result_id","required":true}
    }}
  ]
}
```

- script.run 允许 Python 运行。worker.run 允许独立计算进程。mcp.tools 申请对外提供工具。运行授权与工具发布授权分别核对。
- 仅提供 Python Worker 时删除 script，令 panels 为空数组，保留三项权限。原生程序的 worker.entries 则使用平台键，例如 `win-x64`。
- worker.files 按相对路径逐一列出入口和全部私有依赖。使用正斜杠，不允许路径穿越和链接文件。清单、面板脚本、视图由宿主单独收集，不再写进 worker.files。
- 单插件支持 1–32 个 MCP 工具。对外名称为 `gp_` 加点号替换成下划线的 ID、下划线和命令名，总长最多 64 个字符。名称冲突的工具不会发布。
- 清单和视图的结构见 [plugin.schema.json](schemas/plugin.schema.json) 与 [panel.schema.json](schemas/panel.schema.json)。跨文件引用、摘要和权限组合仍要通过 CLI 校验。

## 06　新增一个算法

以新增平方千米换算为例，在 algorithms/area.py 中添加函数。输入单位沿用平方米。

```python
def to_square_km(value):
    hectares = convert_area(value)["hectares"]
    return {"square_km": hectares / 100, "unit": "km²"}
```

在 main.py 的 `plugin.serve()` 之前注册处理函数。入口开始读取请求后才注册会导致命令找不到。

```python
from algorithms.area import to_square_km

@plugin.tool("square_km")
def square_km(job):
    return to_square_km(job.values["square_meters"])
```

把以下对象追加到 plugin.json 的 mcpTools 数组中。更新版本号并重新校验。

```json
{"name":"square_km","description":"将平方米换算为平方千米","inputs":{
  "square_meters":{"type":"number","description":"面积（平方米）","minimum":0,"required":true}
}}
```

用 `{"square_meters":12500}` 调用 `gp_example_pyworker_square_km`，预期 result.square_km 为 0.0125。若面板也需要此功能，在 panel.py 中用 `@panel.tool("square_km")` 注册同一函数，并在视图新增 command 为 square_km 的按钮及绑定 `result.square_km` 的输出。只增加 MCP 工具不会自动生成面板控件。

## 07　Python SDK 与数据

| API | 约定 |
|---|---|
| `Plugin()` 与 `@plugin.tool(name)` | 名称与清单命令一致，同一实例中不能重复 |
| `job.values` | 已校验的工具参数，面板数值也可能以文本传入 |
| `job.context` | 插件设置等上下文。普通 MCP 调用不会自动传入当前地图选择集 |
| `job.progress(0.5)` | 进度取值 0–1，面板单次调用没有进度流 |
| `job.read_result(id)` | 从本次声明的 result 输入读取 JSON，支持上一步任务的结果 |
| `job.output_path("rows.csv")` | 获取本任务输出路径。用独占创建模式写入，保留 result.json 给宿主 |
| `ToolError(code, message, recoverable=True)` | 返回可识别的错误码和恢复提示 |
| `plugin.serve()` 与 `panel.run_panel()` | 分别处理 Worker 连续请求和面板单次调用 |

参数支持 string、integer、number、boolean、array、object 和 result。数组需声明 items，对象需声明 properties。可为标量设置 enum、为数字设置 minimum 和 maximum，可选标量可声明 default。字段名、数组项数及嵌套约束以 schema 和 validate 为准。

**读取源数据**　先按 [MCP 指南](mcp-guide.md) 创建 source_geometry 快照，再传 result_id。快照包含 crs 与 features，每个要素包含 id、type、parts。记录单位，明确结果覆盖哪些对象。预览几何可能抽稀，空间索引候选也不能直接当作精确相交结果。

**私有依赖**　把依赖预先放入 vendor，逐个写入 worker.files。插件根、入口目录和 vendor 会加入模块搜索路径。标准库优先，禁用用户站点、字节码写入和 .pth 启动代码。宿主不会执行 pip。原生扩展须匹配目标解释器、系统及架构。用以下命令检查内置解释器。

```powershell
& $cap.bundledPython -I -B -c "import sys,platform; print(sys.version, platform.machine())"
```

**生命周期**　session 复用进程，同一插件串行执行，空闲两分钟回收。once 每次启动并在返回后退出。取消运行中的任务可能终止整个进程。缓存必须可重建，未完成写入不能当作成功结果。外部程序按当前用户权限运行，独立进程不提供安全沙箱。

## 08　打包、安装和授权

打包时使用新路径。示例中 $src 来自第 04 节。validate 成功后核对文件列表、运行环境、权限与实际代码。

```powershell
$out = Join-Path $work 'example.pyworker.gpplugin'
& $gp --plugin validate $src
& $gp --plugin pack $src $out
$review = & $gp --plugin validate $out | ConvertFrom-Json
$review.manifest | ConvertTo-Json -Depth 20
$review.digest
Get-FileHash -Algorithm SHA256 -LiteralPath $out
```

文件 SHA-256 用于核对分发包。启用时用 validate 输出的插件 digest。若已安装同名插件，先核实来源和版本，走更新流程。首次安装只将文件放入插件目录。

```powershell
& $gp --plugin install $out
& $gp --plugin list
```

**仅在人工审阅并同意后**，输入核对过的摘要，再分别启用 Python、Worker 和 MCP 发布。第三方插件可执行本地代码，安装操作本身不代表同意运行。

```powershell
$id = $review.manifest.id
$digest = Read-Host '输入已核对的插件 digest'
& $gp --plugin enable $id $digest --trust-python --trust-worker
& $gp --plugin mcp-enable $id $digest
& $gp --plugin mcp-list
```

桌面端重启后加载已启用的面板。客户端缓存工具列表时重新连接。插件升级和撤销命令如下，按需要逐条执行。

| 目的 | 命令 |
|---|---|
| 只撤销 MCP 工具 | `& $gp --plugin mcp-disable $id` |
| 停用整个插件 | `& $gp --plugin disable $id` |
| 更新到已核对的新包 | `& $gp --plugin update $newPackage` |
| 回退到更新返回的备份目录 | `& $gp --plugin update $backup` |
| 卸载并保留备份 | `& $gp --plugin uninstall $id` |

更新或回退后重新核对摘要与授权。先停用依赖当前插件的其他插件。不要在计算进程仍占用文件时替换目录。

## 09　用最少的测试覆盖关键路径

| 场景 | 预期 |
|---|---|
| 手工输入 12500 平方米 | 面板显示 1.25 公顷，MCP 结果中的 hectares 也为 1.25 |
| 输入负数、缺参数、错误类型 | 明确拒绝，不能产生成功结果 |
| 传入未成功或已释放的 result_id | 调用被拒绝 |
| 同一 Worker 连续执行两次 | 上一次参数不污染新结果 |
| 取消长任务后重新提交 | 原任务进入终态，新任务可独立完成 |
| 撤销 MCP 授权并刷新 | 工具从普通会话的列表消失 |
| 修改已安装的依赖文件 | 摘要校验失败，需重新审核插件 |

常见故障可从三个位置排查。命令找不到时核对清单名称与注册顺序。导入失败时查看 worker.files、vendor 目录层级和解释器版本。收到协议错误时检查 stdout 是否混有日志，诊断应写到 stderr。

## 10　深入开发

- [宿主操作](actions.md) 覆盖图层、选择、属性、几何、栅格及地图命令。
- [面板控件](controls.md) 和 [设置](settings.md) 说明绑定、交互与持久化。
- [MCP 插件协议](mcp.md) 给出原生程序的请求帧、进度帧、错误和结果约定。
- [分发与更新](distribution.md) 说明包结构、安装目录、手工安装流程与[扩展超市分享规范](distribution.md#扩展超市)。
- [托管插件](../examples/managed/README.md) 和 [数据提供者](../examples/providers/README.md) 提供 .NET 10 示例与构建方法。

[插件兼容性与能力协商](compatibility.md)

## 地图联动

[宿主操作](actions.md)提供图层样式、底图切换、视口读写与视口变化事件。亮色空心边框见[快捷样式](symbology.md)。
