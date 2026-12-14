# GeoPreviewer 5 托管插件

示例 `example.managed` 包括右侧的 Avalonia「选择概览」面板、属性栏中的声明式「统计」页签以及设置中的「显示要素编号」开关。插件与桌面程序共用进程和系统权限。只为已审阅的本地程序集授信。

## 从安装目录构建

在装有 .NET 10 SDK 的 Windows 上打开 PowerShell，将安装目录改为本机路径。示例引用安装包内的公共契约与 Avalonia 程序集，无需 GeoPreviewer 源码。

```powershell
$root = 'D:\Program Files\GeoPreviewer'
$gp = Join-Path $root 'app\GeoPreviewer.Mcp.exe'
$project = Join-Path $root 'resources\managed\Example.csproj'
$out = Join-Path $env:TEMP 'gp-managed-example'
dotnet build $project -c Release --artifacts-path $out "-p:GeoPreviewerRoot=$root"
if ($LASTEXITCODE) { throw 'Build failed' }
$package = Join-Path $out 'bin\Example\release'
& $gp --plugin validate $package
```

从源码仓库构建时可直接运行 `dotnet build examples/managed/Example.csproj -c Release`，包位于 `examples/managed/bin/Release/net10.0`。

## 安装和启用

在有安装目录写权限的终端中执行 `& $gp --plugin install $package`。核对源码、编译输出、权限和包摘要，经用户明确批准后，执行 `& $gp --plugin enable example.managed <已批准的摘要> --trust-managed`，将占位符整体替换为批准的摘要。重启后打开矢量数据，选择要素并检查右侧面板。修改设置后保存并重启。要停用，执行 `& $gp --plugin disable example.managed` 并重启。

## 公共接口

在单个 .NET 10 DLL 中提供唯一公开的、带无参构造函数的 `GeoPreviewer.PluginContracts.IGeoPlugin` 实现。清单设置 `managed`、`managed.run` 和所需权限，不得同时声明 Python 脚本。当前版本支持框架、Avalonia、GeoPreviewer.PluginContracts 和 GeoPreviewer.Contracts 引用，不加载附带的私有依赖或原生库。

在 `Activate(IPluginContext)` 内同步完成注册，避免文件扫描和耗时运算。方法返回后注册表关闭。激活失败会撤销本次注册，依赖该插件的包不会启动。

| 接口 | 使用方式 |
|---|---|
| RegisterPanel | 用清单中 `view` 为 `@managed` 的面板 ID 注册工厂。用户首次打开时返回一个尚未挂载的 Avalonia Control。 |
| RegisterCommand | 自定义命令由声明式按钮调用。参数为含 command、panel、context、values 的 JSON 对象，返回字典的键对应 `result.` 后缀。内置命令名不可覆盖。 |
| RegisterProvider | 按清单 extensions 注册只读数据提供者。用法见相邻的 providers 目录。 |
| Snapshot、ContextChanged | 面板显示时接收上下文快照，初始化时快照可能为空。使用带点的完整键读取图层、选择与 `setting.value`。 |
| InvokeAsync | 传递宿主命令名称、JSON 对象及取消令牌。命令必须在清单授权，需要图层的操作还须声明 `layers.read`。使用 `layer` 对象的 path 和 tableId 明确指定目标。 |
| Stopping、Dispose | 停止时取消相关任务。插件应响应取消，解除自身订阅，释放资源，并允许在激活中途失败后调用 Dispose。 |

每个包都有独立的可回收程序集加载上下文。停止会请求卸载，存活的插件引用和任务可能推迟回收。更新插件后须重新校验摘要并授权。跨宿主版本升级时，请用对应版本的契约重新构建并验证。
