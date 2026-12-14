# Python 计算插件

本例用一个插件包提供面积换算面板和两个 MCP 工具。面板和计算进程都调用 `algorithms/area.py`，该模块从 `vendor/area_units.py` 导入私有依赖。仅需 Python 标准库。

## 打包与启用

在 Windows 安装根目录运行 PowerShell。若已复制示例，请将 `$src` 指向副本。

```powershell
$gp = (Resolve-Path .\app\GeoPreviewer.Mcp.exe).Path
$src = (Resolve-Path .\resources\plugin-sdk\examples\python-worker).Path
$pkg = Join-Path $env:TEMP 'example.pyworker.gpplugin'
& $gp --plugin validate $src
& $gp --plugin pack $src $pkg
& $gp --plugin validate $pkg
& $gp --plugin install $pkg
```

打包时使用尚不存在的目标文件。插件以当前用户权限执行。请先检查源码、私有依赖和摘要，再决定是否授予 Python 和 Worker 执行权限。向 MCP 客户端发布工具需要独立授权。

```powershell
$digest = Read-Host '已核对的插件摘要'
& $gp --plugin enable example.pyworker $digest --trust-python --trust-worker
& $gp --plugin mcp-enable example.pyworker $digest
& $gp --plugin mcp-list
```

## 使用

重启桌面应用，打开地图中的「面积换算」面板，输入 12500 并点击「换算」，结果为 1.25 公顷。

使用普通 MCP 会话。若客户端缓存工具列表，请重新连接。

1. 调用 `gp_example_pyworker_hectares`，传入 `{"square_meters":12500}`，记录返回的 `job_id`。
2. 调用 `geopreviewer_plugin_job`，传入 `{"action":"result","job_id":"实际任务 ID"}`。任务完成时 `status` 为 `succeeded`，`result` 为 `{"hectares":1.25,"unit":"ha"}`。
3. 调用 `geopreviewer_plugin_job` 的 `snapshot` 操作获取 `source_geometry` 快照。快照任务成功后，把 `result_id` 传给 `gp_example_pyworker_count` 的 `data` 参数。新任务的结果包含快照内的要素数。

## 编写工具

复制 `geopreviewer.py` 和入口脚本，在 `plugin.json` 中更新插件 ID、工具名及参数。把所有运行时依赖的相对路径列入 `worker.files`，包括 `main.py`、SDK、算法模块和 `vendor` 下的文件。面板入口和视图分别由 `script` 与 `view` 声明。安装后不要向插件目录写入文件。

| Python API | 用途 |
|---|---|
| `@plugin.tool("name")` | 注册一个接收 Request 的函数，返回可序列化为 JSON 对象的字典 |
| `plugin.serve()` | 逐行处理 Worker 请求 |
| `plugin.run_panel()` | 处理一次面板请求，与 Worker 分属不同进程 |
| `request.values`、`request.context`、`request.payload` | 参数、上下文、完整请求 |
| `request.progress(0.5)` | 报告 Worker 进度，面板调用时不发送进度帧 |
| `request.read_result(result_id)` | 读取本次 Worker 请求声明的输入结果 |
| `request.output_path("table.csv")` | 获取任务目录内的新文件路径，写入时使用独占创建模式，输出依赖任务存续 |
| `raise ToolError("invalid_input", "输入无效", recoverable=True)` | 返回结构化错误，面板通过标准错误报告失败 |

宿主保留 `result.json`。大文件写入任务目录，返回路径和统计值。诊断日志写到标准错误，标准输出由 SDK 发送协议消息。
