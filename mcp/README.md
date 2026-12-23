# GeoPreviewer MCP

用标准输入输出连接 MCP 客户端和本机 GeoPreviewer。服务提供会话管理、工具发现、插件校验和任务调用。读取 GIS 数据、渲染地图与导出版面需要配套的 **Windows x64 GeoPreviewer 5.0**。[下载 Windows x64 稳定版](https://github.com/SpDDoggy/GeoPreviewer/releases/latest)。

[客户端接入与查询示例](../docs/developers.md) · [工具指南](../sdk/mcp-guide.md) · [插件工具](../sdk/mcp.md) · [批量制图](../sdk/symbology.md)

## 无桌面程序也能做的事

在仓库根目录运行。需要 .NET 10 SDK，测试脚本使用 Python 3.11+ 标准库。

~~~powershell
dotnet build mcp -c Release
$server = 'mcp/bin/Release/net10.0/GeoPreviewer.Mcp.dll'
dotnet $server --plugin validate examples/qingyu.lookup
dotnet $server --plugin validate sdk/ui-kit/starter
python -B mcp/tests/test_protocol.py --command dotnet $server --protocol-test
python -B -m unittest discover -s mcp/tests -p test_agent_setup.py
~~~

`--protocol-test` 使用回显后端检查协议、工具清单和错误响应。该后端不读取真实地理数据。`agent_setup.py` 用于客户端配置，测试使用临时文件。

## 连接 5.0

使用安装版自带的 `app/GeoPreviewer.Mcp.exe` 时，按[连接步骤](../docs/developers.md#连接-mcp)获取客户端配置。如果使用上面编译的服务，在 PowerShell 中选择 5.0 安装目录下的 `app` 文件夹。

~~~powershell
$app = Read-Host 'GeoPreviewer 5.0 app 目录的完整路径'
$dll = (Resolve-Path $server).Path
dotnet $dll --app-root $app --describe
~~~

为客户端选择本地 stdio 服务，命令为 `dotnet`，参数依次填写 DLL 的绝对路径、`--app-root`、app 目录的绝对路径。每个参数独立填写。重新连接后，先读取 `geopreviewer_get_capabilities` 和 `geopreviewer_get_state`。实际工具以该会话的 `tools/list` 为准。

| 用途 | 附加参数 | 操作范围 |
| --- | --- | --- |
| 查询、分析和出图 | 无 | 独立工作区。导出仍会写入指定路径 |
| 调试声明式面板 | `--plugin-workspace` 和工作区绝对路径 | 在独立会话中校验、重载和测试面板 |
| 操作已打开的地图 | `--attach`，可再传入目标进程号 | 先在桌面设置中允许连接。操作会影响当前窗口，用完关闭授权 |

普通独立会话可以调用已单独授权的插件工具。带任务编号的调用需使用 `geopreviewer_plugin_job` 读取完成状态。只在状态为 `succeeded` 时使用结果。向外部 AI 服务发送属性、路径或截图前，请检查客户端的数据处理设置。

## 源码导航

[入口](Program.cs) · [协议与工具](Protocol.cs) · [宿主定位](ProductHostLoader.cs) · [连接已有窗口](AttachedBackend.cs) · [插件命令行](PluginCli.cs) · [任务](PluginJobs.cs) · [自动化契约](../sdk/contracts/GeoPreviewer.Automation.Contracts/) · [测试](tests/)
