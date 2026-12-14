# 只读数据提供者示例

此项目为 GeoPreviewer 5 注册独有的 `.gpfixture` 文件格式。样本 `sample.gpfixture` 包含三个 WGS 84 点。文件以 UTF-8 编码，第一行是 `GPFIXTURE 1`，后续每行为 `对象编号|名称|经度|纬度`。对象编号唯一，示例中为 11、17、39。

## 构建

使用 .NET 10 SDK。在 GeoPreviewer 源码目录下运行以下命令。

```powershell
dotnet build examples/providers/FixturePlugin.csproj -c Release
```

使用安装包中的 SDK 时，先把示例复制到可写目录，在该目录打开 PowerShell，将变量设为本机安装根目录。

```powershell
$root = 'D:\Program Files\GeoPreviewer'
dotnet build FixturePlugin.csproj -c Release "-p:GeoPreviewerRoot=$root"
$gp = Join-Path $root 'app\GeoPreviewer.Mcp.exe'
$package = (Resolve-Path '.\bin\Release\net10.0').Path
& $gp --plugin validate $package
```

## 安装与验证

托管插件在桌面进程中以当前用户权限执行。人工检查代码、清单和摘要，确认可信后，运行 `& $gp --plugin install $package`。核对安装返回的摘要，使用 `& $gp --plugin enable example.fixture <已核对的摘要> --trust-managed` 授权，重启桌面应用。

通过打开文件、拖放或命令行打开 `sample.gpfixture`。勾选 Cities 后应显示三个点，选择编号 17 的点应显示上海，经纬度为 121.47、31.23。可通过 `& $gp --plugin disable example.fixture` 停用，再重启应用。

## 接口

- 在 plugin.json 的 extensions 中声明小写扩展名，在 IGeoPlugin.Activate 中用相同扩展名注册 IDataProvider 工厂。内置格式和其他插件已注册的格式不可覆盖。
- 宿主在读取目录时打开 IDataProviderSession。同一文件的目录、预览、分页、按对象编号读取和空间操作共享该会话。每次返回的源和表号必须与请求一致。
- ReadTableAsync 的 rowLimit 为 0 时仅返回元数据。ReadPageAsync 的页码从 0 开始，返回完整总行数和稳定的字段顺序。ReadFeaturesAsync 依据对象编号查询，不受当前分页影响。
- 点、线、面图层实现 ISpatialSceneReader，按源坐标返回几何并声明坐标系。支持选择几何时再实现 ISpatialSelectionGeometryReader。示例使用全量点集，适用于小文件。
- 每个文件的操作串行执行。移除数据源或注销插件时，宿主取消在途读取并等待其结束后释放会话。提供者应及时响应 CancellationToken，在 Dispose 中关闭文件、释放缓存。
