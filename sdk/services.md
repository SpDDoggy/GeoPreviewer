# 窗口内插件协作

桌面托管插件在 Activate 中从 IPluginContext 获取 IPluginServices。已有插件无需实现新接口。每个窗口有独立的服务、事件和共享数据，旧宿主和无窗口上下文可能没有该接口。

~~~csharp
if (context is IPluginServices { Services: { } services })
{
    services.Register("area", "1.1", (request, token) =>
    {
        token.ThrowIfCancellationRequested();
        var area = request.Input.GetProperty("m2").GetDouble();
        return Task.FromResult(JsonSerializer.SerializeToElement(new { hectares = area / 10000 }));
    }, allowedCallers: new[] { "survey.report" });
}
~~~

服务提供方在 manifest 中申请 managed.run 与 services.provide。调用方申请 managed.run 与 services.call，并将提供方列为依赖，确保服务先于调用方启动。

~~~json
{"dependencies":["survey.measure"],"dependencyVersions":{"survey.measure":">=1.0 <2.0"}}
~~~

dependencyVersions 可选，键必须在 dependencies 中。版本为两到四段非负整数，省略的末段视为 0。支持精确版本和空格分隔的多个条件，比较符为 >、>=、=、<、<=。版本不满足时不能启用依赖方，更新也不能破坏正在使用的约束。服务版本与插件包版本独立。

~~~csharp
var result = await services.CallAsync("survey.measure", "area",
    JsonSerializer.SerializeToElement(new { m2 = 32000 }), ">=1.0 <2.0", context.Stopping);
~~~

| 权限 | 调用 | 边界 |
| --- | --- | --- |
| services.provide | Register | 名称在当前插件内唯一。allowedCallers 缺省表示允许所有已获得调用权限的插件，传入列表可限定调用方 |
| services.call | Discover、CallAsync | 仅列出当前调用方可以访问的服务。request.Caller 由宿主填入 |
| events.publish | Publish | 在自己的插件名下发布 topic，适合公开通知 |
| events.subscribe | Subscribe | 明确指定 publisher 和 topic。回调接收 Publisher、Topic、Payload |
| shared.write | Share、Revoke | 写入自己的 key，必须提供非空 readers 白名单。再次写入会替换原值和授权 |
| shared.read | Read | 以 owner 和 key 读取已授权的值。撤销不影响此前取得的副本 |

服务输入、返回值、事件与共享值使用 JsonElement，单份最多 1 Mi 字符。注册和订阅返回 IDisposable，可提前注销。宿主停止插件时撤销其注册、订阅和共享值，并取消关联调用。处理程序应响应 CancellationToken。托管代码运行在宿主进程内，须先信任代码来源。

## JSON 命令桥

在托管代码中调用 services.DispatchAsync(command, args, token)。命令使用与上表一致的授权，参数名区分大小写。

| command | args |
| --- | --- |
| plugin.services 或 plugin.discover | {} |
| plugin.dependencies | {}，返回当前插件的依赖和版本约束，宿主在加载时解析版本 |
| plugin.events | 发布时 action 为 publish，订阅时为 start、poll 或 stop，参数见下方发布与订阅行 |
| plugin.sharedData | action 为 share、read 或 revoke，分别提供下方对应参数 |
| plugin.jobs | 与 plugin.task 相同 |
| plugin.results | {"task_id":"…"}，返回任务状态和成功结果 |
| plugin.invoke | {"provider":"survey.measure","name":"area","input":{"m2":32000},"version":">=1.0 <2.0"} |
| plugin.publish | {"topic":"ready","payload":{"key":"result"}} |
| plugin.subscribe | {"action":"start","publisher":"survey.measure","topic":"ready"} |
| plugin.share | {"key":"result","value":{"hectares":3.2},"readers":["survey.report"]} 或 {"key":"result","revoke":true} |
| plugin.read | {"owner":"survey.measure","key":"result"} |
| plugin.task | {"action":"start","provider":"survey.measure","name":"area","input":{"m2":32000}} |

订阅 start 返回 subscription_id。传该 ID 和 action=poll 取出并清空事件，stop 取消订阅。每个订阅保留最近 64 条事件，dropped 记录溢出条数。

异步任务 start 返回 task_id。传该 ID 和 action=get 读取 running、succeeded、failed 或 cancelled。成功时 result 包含 JSON，可传入下一个服务的 input。cancel 请求取消，forget 释放完成的任务。每个调用方最多同时保留 32 个任务和 32 个桥接订阅，句柄仅限该调用方使用。
