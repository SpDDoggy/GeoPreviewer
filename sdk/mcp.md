# 随插件分发 MCP 工具

正常启动 GeoPreviewer.Mcp.exe 时，tools/list 列出当前用户已授权且仍有效的工具。插件复用宿主 stdio 连接。--attach、--plugin-workspace 和协议测试会话不加载随包工具。只缓存工具列表的客户端在增删工具后需要重新连接。

## 清单

## Python 单次调用

在 plugin.json 顶层声明 mcpTools 和 script，并申请 script.run、mcp.tools。可同时贡献桌面面板。纯工具插件使用空的 contributes.panels 数组。完整示例见 [面积换算](../examples/mcp/plugin.json) 和 [Python 入口](../examples/mcp/main.py)。

- 每个插件可声明 1 至 32 个工具，每个工具有 name、description 和 inputs。每个输入声明 type、description 和可选的 required。参数类型见下文。参数最多 32 个，名称使用小写字母开头的字母、数字和下划线，最长 40 个字符。timeout_ms 保留。
- 对外名称为 gp_ 加插件 ID（点替换为下划线）、下划线和工具名，合计不超过 64 个字符。名称冲突时不发布同名工具。使用 --plugin mcp-list 查看当前可用名称。
- 脚本标准输入为 {"source":"mcp","command":"hectares","values":{"square_meters":12345},"context":{"setting.digits":3}}。仅传入本插件的设置以及调用方提供的参数。标准输出写一个 JSON 对象，允许嵌套结构。执行上限 20 秒，输入和输出各限 64K 字符。工具拥有当前用户的系统权限，独立进程不提供沙箱。

## 本机授权

在安装根目录执行。先审阅代码和权限，再分别决定是否允许 Python 执行和发布 MCP 工具。Agent 不得自动授信。

```powershell
$gp = (Resolve-Path .\app\GeoPreviewer.Mcp.exe).Path
$source = (Resolve-Path .\resources\plugin-sdk\examples\mcp).Path
& $gp --plugin validate $source
& $gp --plugin install $source
& $gp --plugin enable example.area '<已核对的插件摘要>' --trust-python
& $gp --plugin mcp-enable example.area '<已核对的插件摘要>'
& $gp --plugin mcp-list
```

调用 tools/call 的参数示例为 {"name":"gp_example_area_hectares","arguments":{"square_meters":12500}}。默认返回 {"hectares":1.25,"unit":"ha"}。独立撤销工具使用 `--plugin mcp-disable example.area`。工具授权绑定当前用户、安装目录和插件摘要。每次调用前重新检查插件、依赖、设置和授权。

## Python 多文件计算插件

[完整示例](../examples/python-worker/README.md) 包含 [Python SDK](../examples/python-worker/geopreviewer.py)、常驻入口、面板脚本、算法子目录与私有依赖。通过 MCP 读取 pythonWorker 或 pythonSdk 主题即可获取指南或 SDK 源码。

在 worker.entries 中只声明 `{"python":"main.py"}`，在 worker.files 中逐一列出入口、模块、SDK 和 vendor 依赖。权限包含 script.run、worker.run 和 mcp.tools。只提供 MCP 时，panels 留空且不设 script。[右侧工具箱](toolbox.md) 可以直接使用 Worker。提供短调用面板时用 script 指定另一个单次调用脚本，面板脚本与视图文件均由宿主单独归档，不要重复列入 worker.files。

- Worker 通过标准输入输出逐行收发任务，支持 session 和 once。面板脚本每次启动，仍受 20 秒限制，两者共用已打包模块，进程内状态不共享。
- 使用宿主配置或随包 Python。插件根目录、入口目录和 vendor 会加入独立搜索路径，禁用字节码写入、用户站点和 .pth 启动代码。依赖需预先放入 vendor，宿主不联网安装。原生扩展必须匹配解释器版本、系统与架构。
- CLI 启用时同时指定 --trust-python 和 --trust-worker，MCP 工具仍需单独授权。插件运行权限与当前用户相同。

## 独立计算进程

纯 MCP 插件可用 worker 代替 script。以下清单使用 Win64 入口，依赖随插件独立分发。

```json
{
  "id": "example.compute", "name": "Compute", "apiVersion": "1", "version": "1.0.0",
  "permissions": ["worker.run", "mcp.tools"], "contributes": {"panels":[]},
  "worker": {
    "entries": {"win-x64":"bin/win-x64/compute.exe"},
    "files": ["bin/win-x64/compute.exe"],
    "lifetime": "session"
  },
  "mcpTools": [{
    "name":"count", "description":"统计输入要素数量",
    "inputs":{"data":{"type":"result","description":"源几何快照 ID","required":true}}
  }]
}
```

- entries 按操作系统与进程架构选择入口。files 列出入口和全部依赖，使用正斜杠相对路径，最多 4096 个文件、展开后总计 2 GiB、压缩包 1 GiB。插件目录不得写入缓存或额外 DLL。
- 安装前核对来源和摘要。可执行程序具有当前用户的系统权限，进程隔离不构成沙箱。仅允许可信代码。安装后分别执行 `--plugin enable example.compute <摘要> --trust-worker` 和 `--plugin mcp-enable example.compute <摘要>`。更新后重新审核授权。回退时使用 `--plugin update <备份目录>`。
- session 首次调用时启动，同插件串行复用，空闲两分钟回收。once 每次启动一个进程，输出结果后以 0 退出。禁用或撤销授权后周期检查并停止进程。运行时和平台依赖由插件提供。
- 工具参数支持 string、integer、number、boolean、object、array、result。对象字段用 properties，数组元素用 items，数量用 minItems 和 maxItems。标量可设置 enum，数字可用 minimum 和 maximum，可选标量支持 default。result 为会话内已成功的结果 ID，可嵌套。

### 数据与任务

调用 `geopreviewer_plugin_job`，请求示例如下。

```json
{"action":"snapshot","operation":"source_geometry","arguments":{"source_path":"D:\\data\\sample.gdb","table_id":11,"object_ids":[1,2]}}
```

snapshot 和计算工具返回 job_id。以 `{"action":"status","job_id":"…"}` 查询，只有 succeeded 才会给出 result_id。将该值作为 data 参数调用 gp_example_compute_count。用 result 获取计算结果，list 查看任务，cancel 取消排队或运行中的任务，release 释放不再使用的已结束任务。取消运行任务会终止对应进程。会话最多保留 256 个任务。结果和中间文件仅在本会话有效，正常关闭时清理。

| snapshot 操作 | 输入及范围 |
|---|---|
| inspect_source、inspect_layer_schema、query_attributes、spatial_query | 同名内置工具参数，省略 timeout_ms。按页读取属性，空间候选保留原始匹配语义 |
| source_geometry | source_path、table_id、object_ids。每批 1–1000 个源要素、最多 10 万顶点，超限或缺失时失败 |
| raster_window | 本地 TIFF 绝对路径 source_path、从 1 起的 band、window 数组 [x,y,width,height]，最多 1000 个原始像素 |
| transform_batch | source、target 坐标系和 points 二维坐标数组，最多 1000 对 |

### 进程通信

宿主无参数启动可执行文件，以 UTF-8 单行 JSON 读写标准流。每次请求一个对象，包含 protocol=1、command、source、job_id、values、context、inputs 和 output_directory。inputs 将 result ID 映射到只读使用的本地 JSON 路径。源几何快照包含 crs 和 features，每个要素有 id、type、parts。大型产物写入本任务的 output_directory，保留 result.json 给宿主，返回产物路径并在使用结束前保留上游任务。诊断写入 stderr。

每行响应不超过 65536 字符，换行后刷新。可先发送多条 `{"event":"progress","progress":0.5}`，最后发送一个结果对象，例如 `{"count":2}`。失败时返回 `{"error":{"code":"invalid_crs","message":"缺少坐标系","recoverable":true}}`。进程异常退出时任务失败，下次调用重新启动。
