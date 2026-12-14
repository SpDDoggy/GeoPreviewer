# GeoPreviewer 5 MCP 使用指南

[地图扩展](map-extensions.md) · [桌面交互](ui-extensions.md) · [数据引擎](data-extensions.md) · [插件协作](services.md) · [运行环境与 Skill](runtime.md) · [交互面板](agent-panel.md) · [工作流](workflow.md)

[十二组操作索引](host-ops.md) · [图层与标注](scene-ops.md) · [数据处理](data-ops.md) · [交互与制图](map-ops.md)

用自然语言查询本地 GIS 数据、操作地图或执行插件任务时，由 AI 客户端启动 `GeoPreviewer.Mcp.exe`。第一次使用建议先查一份数据的目录和字段，确认读到了正确的图层，再执行选择、制图和导出。

## 01　连接本机服务

在 GeoPreviewer 安装根目录打开 PowerShell。以下命令只读，分别检查程序信息、客户端登记状态和插件能力。

```powershell
$gp = (Resolve-Path .\app\GeoPreviewer.Mcp.exe).Path
& $gp --describe
& $gp --agents status
& $gp --plugin capabilities
```

已登记的客户端可先重启或重新连接，再查看工具列表。`current` 表示配置指向当前程序。确认实际连通时，在客户端调用 `geopreviewer_get_capabilities`，参数为 `{}`，接着调用 `geopreviewer_get_state`。两次都应收到正常的工具结果。

手动接入时，选择本地 stdio 服务。按客户端生成配置，把输出合并到已有配置，保留其他服务。路径中有空格时，将完整路径作为单个 command 值。

```powershell
& $gp --print-config codex
& $gp --print-config claude
& $gp --print-config cursor
& $gp --print-config vscode
& $gp --print-config generic
```

下面是支持 mcpServers 格式的客户端示例。将安装路径替换为本机实际路径。

```json
{"mcpServers":{"geopreviewer":{"command":"D:\\Program Files\\GeoPreviewer\\app\\GeoPreviewer.Mcp.exe","args":[]}}}
```

若需要让程序写入客户端登记，先检查 `--agents status`。例如 `--agents sync --client codex` 更新当前用户的 Codex 登记，`--agents remove --client codex` 移除受管登记。遇到 preserved 时先查看现有同名配置。仅查看配置使用 `--print-config`。

## 02　选择会话

| 想做什么 | 启动参数 | 能影响的对象 |
|---|---|---|
| 查看 GDB、查属性、运行已授权的插件 | 留空 | 独立会话。数据查询可无窗运行，地图操作按需打开隔离窗口 |
| 操作已经打开的地图 | `--attach` 或 `--attach 1234` | 已允许连接的 Windows 窗口，1234 为示例 PID |
| 试做声明式面板 | `--plugin-workspace D:\GPDev` | 指定开发目录，使用独立会话 |

**连接当前窗口**时，先在桌面端「设置 → 常规」打开「MCP 连接当前窗口」。只有一个已启用窗口时可省略 PID。多个窗口时用 `Get-Process GeoPreviewer | Select-Object Id,MainWindowTitle` 核对目标。客户端参数示例为 `["--attach","1234"]`。读取能力并确认 PID 后再改选择集或视图。结束时关闭连接开关。

附着模式会改变用户当前地图。出现 `pending_edits` 时由用户处理编辑，再读取状态。附着和插件开发会话均不加载已安装的自定义 MCP 工具。需要执行 Python Worker 时，用普通会话重新连接。

## 03　从一句话开始

下面的提示可直接交给已接入的 AI 客户端。将路径换成本机数据。

> 读取 D:\GIS\城市.gdb，列出所有图层的名称、编号、几何类型、记录数和坐标系。只读取，不打开地图，不写文件。把缺失坐标系或读取异常的图层单独列出。

> 在上一步找到的道路图层中，先核对道路等级字段，再统计各等级的记录数。告诉我统计覆盖了全表还是当前页。

> 打开道路图层，定位到选中要素，返回地图截图。若没有选中要素，停在查询结果，不改变地图范围。

后文的 JSON 是工具参数，粘贴到对应工具的参数区。客户端负责封装 MCP 消息。示例中 `11` 是一次查询得到的图层编号，`1` 和 `2` 是示例要素编号，使用时均需替换。

## 04　查目录、字段和属性

**第一步**　调用 `geopreviewer_inspect_source`，GDB 路径应指向整个 .gdb 目录。

```json
{"path":"D:\\GIS\\城市.gdb","include_fields":false}
```

从 `layers` 读取 `table_id`、`name` 和 `row_count`。多个图层同名时同时核对目录路径。数据源入口使用 `path`，后续图层工具通常使用 `source_path` 加 `table_id`。

**第二步**　调用 `geopreviewer_inspect_layer_schema`，确认真实字段名、类型、OID 字段和坐标系。

```json
{"source_path":"D:\\GIS\\城市.gdb","table_id":11}
```

**第三步**　调用 `geopreviewer_query_attributes`。先不加筛选，确认返回的 `rows` 中包含预期数据及 `object_id`。

```json
{"source_path":"D:\\GIS\\城市.gdb","table_id":11,"offset":0,"limit":20}
```

若已确认存在数值字段 `CLASS_ID`，可按条件筛选并限制返回列。

```json
{"source_path":"D:\\GIS\\城市.gdb","table_id":11,"where":"CLASS_ID = 2","fields":["CLASS_ID"],"limit":100}
```

每页最多 1000 行。后续页保持查询条件和字段不变，按已读取的行数推进 offset。检查结果的分页标志和 issues。统计字段可直接用 `geopreviewer_summarize_field`。若数据源在翻页期间变化，重新开始查询。

## 05　从空间查询到地图

用 `geopreviewer_spatial_query` 在源坐标系内给出矩形范围。下例适用于覆盖相应经纬度范围的图层。投影数据需要使用投影坐标。

```json
{"source_path":"D:\\GIS\\城市.gdb","table_id":11,"extent":[115.1,38.2,115.3,38.4],"limit":100}
```

检查 `match_mode` 和 `has_more`。包围盒命中或索引候选可能包含范围外的真实几何。需要精确判断时，根据要素 ID 分批读取源几何，再由相应算法计算。

要把查询结果显示在地图上，按以下顺序调用。每次操作后检查当前图层与选择状态。

| 工具 | 参数或判定 |
|---|---|
| `geopreviewer_open_source` | 使用第一步的 path，返回后检查图层 |
| `geopreviewer_set_layer_visibility` | source_path、table_id、visible=true |
| `geopreviewer_select_features` | source_path、table_id 和查询得到的 object_ids |
| `geopreviewer_zoom_to_selection` | 选择数大于零时调用，参数为 `{}` |
| `geopreviewer_capture_viewport` | 获取地图图像。需要整个窗口时用 `geopreviewer_capture_window` |

地图样式修改见[符号与批量制图](symbology.md)，图框、图例和页面输出见[布局制图](layout.md)。

### 底图与视口联动

工具名使用 geopreviewer_ 前缀。在当前窗口联动时先连接目标窗口，独立会话作用于隔离画布。

1. 调用 list_basemaps 获取 layers，按 id 匹配年份对应的底图。用 get_basemap 读取已添加底图，或传 id 查单个预设。
2. 调用 set_basemap，示例参数为 `{"id":"builtin:esri-imagery","opacity":0.8}`。仅给 id 或同时给 opacity 会独占切换。显式给 visible 时仅修改目标层，便于叠加标注。opacity 取 0 到 1。用 active_ids 核对结果。
3. 调用 get_viewport 读取 extent、crs 和像素宽高 width、height。extent 为当前地图坐标系中的 [minX,minY,maxX,maxY]，未就绪时为 null。set_viewport 接受同格式范围。平移、缩放、定比例尺使用 pan、zoom、set_scale。
4. 调用 wait_viewport_change 等待下一次变化，wait_ms 默认为 10000，范围 1 到 30000。返回 changed 和 viewport。超时返回 changed=false。每次等待只返回一次，客户端超时应长于等待时间。持续跟随可使用[插件视口事件](actions.md)。

[快捷样式](symbology.md)支持空心边框。用 preview_symbology 预览，再用 apply_symbology 或 patch_symbology 修改，restore_symbology 可撤销。

## 06　导出 KML 或 KMZ

确认输出目录可写、源坐标系可用。用 `geopreviewer_export_kml` 导出整个图层。下例保留同名文件。

```json
{"layers":[{"source_path":"D:\\GIS\\城市.gdb","table_id":11}],"output_path":"D:\\GIS\\输出\\道路.kmz","selected_only":false,"overwrite":false}
```

仅导出选择集时，先检查目标图层和选择数量，再设 `selected_only` 为 true。完成后核对返回路径、导出数量及警告，重新打开结果抽查位置。缺少坐标系时先查明原始定义，不要直接假设为 WGS 84。

## 07　运行 Python 分析任务

下面使用[示例插件](../examples/python-worker/README.md)。运行 `& $gp --plugin mcp-list`，确认已出现 `gp_example_pyworker_count`。在普通会话中查询工具列表，确认有 `geopreviewer_plugin_job`。安装授权方式见[插件开发指南](plugin-guide.md)。

**创建快照**　调用 `geopreviewer_plugin_job`。先把 object_ids 换成查询得到的源要素 ID。

```json
{"action":"snapshot","operation":"source_geometry","arguments":{"source_path":"D:\\GIS\\城市.gdb","table_id":11,"object_ids":[1,2]}}
```

**等待快照完成**　用返回的 job_id 查询同一工具。下例全零值代表需要替换的任务编号。

```json
{"action":"result","job_id":"00000000000000000000000000000000"}
```

**执行计数**　当 status 为 succeeded 时，复制 result_id，作为 `gp_example_pyworker_count` 的 data 参数。工具会返回第二个 job_id。

```json
{"data":"00000000000000000000000000000000"}
```

再用第二个 job_id 查询 result。若输入含两个有效且不同的要素，最终 `result.count` 应为 2。计数器只统计输入快照。单次源几何快照限 1–1000 个 ID 和 10 万顶点，遇到上限时拆批，不要用预览图形代替源数据。

| 状态 | 下一步 |
|---|---|
| queued、running | 用 status 间隔查询，可读取 progress |
| cancelling | 等待终态，暂时保留上游结果 |
| succeeded | 用 result 查看返回值，保存需要的产物 |
| cancelled、failed | 检查 error 和输出状态，确认是否适合重新执行 |

`{"action":"list"}` 列出本会话任务。cancel、release 与 result 使用相同的 job_id 结构。先处理下游结果，再释放已结束的上游任务。最多保留 256 个任务。正常关闭会话时工作目录会清理，重要文件应提前复制到持久目录。

## 08　自行编写 MCP 客户端

服务通过标准输入输出传输 UTF-8 JSON-RPC 消息。每行写一条完整消息并刷新。初始化后等待服务应答，再发送 initialized 通知。按 id 对应响应，日志从标准错误读取。

```jsonl
{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"gis-client","version":"1.0"}}}
{"jsonrpc":"2.0","method":"notifications/initialized"}
{"jsonrpc":"2.0","id":2,"method":"tools/list","params":{}}
{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"geopreviewer_get_capabilities","arguments":{}}}
```

优先读取 `result.structuredContent`。先判断顶层 error 和 `result.isError`，然后再检查异步任务状态。截图从 content 中的 image 块读取。工具是否可用、参数是否必填以当前会话 `tools/list` 的 inputSchema 为准。

## 09　排查常见问题

| 现象 | 检查方法 |
|---|---|
| 程序启动后一直等待 | stdio 服务正在等待消息。用 --describe 单次检查，或让客户端启动服务 |
| 登记成功但找不到工具 | 检查客户端实际启动路径和参数，重连后重新请求 tools/list |
| 插件工具缺失 | 核对普通会话、安装目录、启用摘要、用户授权和依赖，检查 --plugin mcp-list |
| 查询为空 | 先移除 where，检查图层编号、字段名称、范围单位和读取异常 |
| invalid_arguments | 对照 inputSchema 检查大小写、数值类型、必填项和额外字段 |
| timeout 或 effect 为 unknown | 先读当前状态、选择集和输出文件，再决定是否重试，避免重复写入 |
| partial 或候选结果 | 核对分页、范围、match_mode 与读取警告，并说明实际覆盖范围 |
