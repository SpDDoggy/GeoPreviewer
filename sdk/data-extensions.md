# 数据引擎扩展

在桌面托管插件的 Activate 中检查 context 是否支持 IDataExtensions。Data 属于当前窗口。不同窗口、无界面进程和其他插件实例没有同一份注册表。已有 IPluginContext.RegisterProvider 和 IDataProvider 仍用于在桌面打开自定义扩展名的文件。

~~~csharp
if (context is IDataExtensions { Data: { } data })
{
    data.RegisterSource("stations", PluginDataKind.VirtualLayer,
        (request, token) => Task.FromResult(JsonSerializer.SerializeToElement(
            new[] { new { id = 1, x = 120.5, y = 31.7 } })),
        allowedCallers: new[] { "survey.report" });
}
~~~

所有托管插件需声明 managed.run。每个数据端点以提供方 ID 和名称唯一标识，返回的 IDisposable 可提前注销。宿主停止时清除注册并取消关联请求。数据端点的读写、函数和空间查询通过下列接口显式调用，不会替换主程序的内置数据驱动和 SQL 环境。

| 授权 | 注册项 | 用途 |
| --- | --- | --- |
| data.provide | RegisterSource，Format | 自定义格式读写，按 Options 解析文件 |
| data.provide | RegisterSource，Database | 在提供方维护数据库连接和查询 |
| data.provide | RegisterSource，VirtualLayer 或 Dynamic | 按请求生成派生数据或返回当前快照 |
| data.provide | RegisterSource，Online | 返回在线服务快照，stream 参数提供 IAsyncEnumerable<JsonElement> 增量数据 |
| data.provide | RegisterIndex | 接收 PluginSpatialQuery.Extent 和 Options，返回匹配的整数要素 ID |
| data.functions | RegisterFieldFunction | 逐行计算自定义值 |
| data.functions | RegisterSqlFunction | 以 SQLite 标量函数接收参数并返回一个值 |
| data.intercept | Intercept | 校验本插件提供或发起的读取及写入，在 beforeRead、afterRead、beforeWrite 抛出异常可阻止交付或写入 |
| data.consume | Discover、DispatchAsync、StreamAsync | 发现和使用端点 |
| data.write | RegisterSource 的 write 和 data.write | 提供方和调用方都要授权，调用方还需要 data.consume |

## 读取和写入

RegisterSource 的 read、write 和 stream 接收 PluginDataRequest，其中 Caller 为宿主确定的调用方 ID，Options 为双方约定的 JSON 对象。allowedCallers 缺省允许所有已获相应权限的调用方。配置受限数据源时请列出可使用的插件 ID。文件路径、数据库连接和网络地址由提供方校验，读写处理程序应响应传入的 CancellationToken。

~~~csharp
var rows = await data.DispatchAsync("data.read",
    JsonSerializer.SerializeToElement(new { provider = "survey.base", name = "stations" }),
    context.Stopping);
~~~

| command | 参数示例 |
| --- | --- |
| data.discover | {} |
| data.read | {"provider":"survey.base","name":"stations","options":{"limit":50}} |
| data.write | {"provider":"survey.base","name":"records","options":{"key":"a"},"value":{"n":3}} |
| data.query | {"provider":"survey.base","name":"index","extent":[120,30,121,32]} |
| data.calculate | {"provider":"survey.base","name":"area_ha","rows":[{"sqm":12000}]} |
| data.sql | {"provider":"survey.base","name":"ratio","arguments":[25,100]} |

data.sql 仅在临时内存数据库中执行注册的函数，参数按值绑定，支持数字、文本、布尔和 null。data.calculate 返回与输入行顺序一致的结果数组。

## 实时数据

~~~csharp
await foreach (var update in data.StreamAsync("survey.base", "feed",
    JsonSerializer.SerializeToElement(new { region = "north" }), context.Stopping))
{
    // update 是当前数据项。
}
~~~

每个数据项经过 afterRead 校验。调用方停止枚举或取消请求时，提供方应及时结束网络读取并释放连接。
