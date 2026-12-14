# 插件运行环境与 Agent 能力

## 运行环境

旧插件继续使用 IPluginContext。新插件在 Activate 中按需检测可选接口，按使用范围声明权限。主窗口关闭或热重载时，宿主取消 Stopping，清除注册并请求卸载托管程序集。插件要响应取消，在 Dispose 中解除自行创建的事件、窗口和系统资源。

~~~csharp
if (context is IPluginRuntime runtime)
{
    runtime.StartService("watch", async token =>
    {
        runtime.Log("started");
        await Task.Delay(Timeout.Infinite, token);
    });
    runtime.Schedule("sample", TimeSpan.FromMinutes(1), token =>
    {
        token.ThrowIfCancellationRequested();
        runtime.Log(JsonSerializer.Serialize(runtime.Metrics()));
        return Task.CompletedTask;
    });
    runtime.OnChange("refresh", "layer", (reason, token) =>
    {
        runtime.Log(reason);
        return Task.CompletedTask;
    });
}
~~~

上例使用 managed.run、runtime.background、runtime.schedule、runtime.logging、runtime.metrics 和 events.read。只允许在激活时注册任务，每个插件最多 32 个。常驻服务启动一次。周期任务首次运行在一个间隔后，间隔为 1 秒至 30 天。事件可选 layer、selection、data、window。回调在后台运行，相同任务忙时跳过重复触发，更新控件需切回 UI 线程。任务抛出异常后记录错误，周期任务可在下个周期继续运行。

日志写入插件 Paths.Data 下的 runtime.jsonl，每条最多 8192 字符，达到 1 MiB 后保留一份旧日志。不要写入凭据或原始要素。Metrics 返回本插件的后台任务和已执行的托管命令的调用次数、异常次数、累计耗时（毫秒）和运行状态。

在连接当前桌面窗口的 MCP 中，调用 geopreviewer_plugin_runtime，action 取 metrics 或 reload。先安装并授权新版本，再执行 reload。用户确认后，当前窗口关闭插件面板，按依赖顺序重新激活已授权插件。若已有打开的插件数据源，请先关闭。摘要或依赖校验失败时保留原实例。激活阶段的失败会列入 errors，修复后重新加载。此操作不保留未提交的面板输入，也不改变 MCP 授权。

## 进程与依赖隔离

Python Worker 使用应用内的解释器，每个插件从各自的 vendor 目录导入依赖。把依赖文件列入 worker.files。lifetime 取 once 或 session。长计算、原生库及可能异常退出的逻辑使用独立 [Worker 进程](mcp.md)，Python 示例见 [Python Worker](../examples/python-worker/README.md)。进程退出后该任务失败，下次调用重新启动。宿主不会自动重放失败的写操作。

直接操作 Avalonia 的 C# 插件在桌面进程中运行，仅加载可信代码。普通回调异常可记录和处理。强制终止进程、原生崩溃及无响应代码需要进程边界才能隔离。插件进程沿用当前用户的操作系统权限。

## Agent Skill 与动态工具

插件须声明 mcp.tools 并定义 mcpTools。用户启用插件并单独授权 MCP 后，tools/list 自动发现工具。下面的 plugin.json 片段适用于已有 run 工具且接受 seconds 整数的插件，在 contributes.settings 中定义 bind 为 active 的 checkbox。

~~~json
{
  "agent": {
    "skill": "读取数据前先核对图层，调用 run 后查询任务结果。",
    "examples": [{"tool":"run","arguments":{"seconds":0}}],
    "enabledWhen": {"run":"active"}
  }
}
~~~

skill 可以使用 Markdown，限 16384 字符。示例最多 32 个，参数必须通过对应工具的校验。enabledWhen 按工具名关联开关。保存设置后再次查询 tools/list 或调用 geopreviewer_plugin_sdk，topic 取 agentSkills。结果包含当前可用工具全名、包摘要、Skill 与示例，关闭开关后该工具也不能直接调用。Skill 与示例属于插件作者提供的内容，使用前应核对数据范围和用户授权。

可配合[临时交互面板](agent-panel.md)和[跨插件工作流](workflow.md)收集参数、保存和复用步骤。
