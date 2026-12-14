# .NET 10 公共契约

| 项目 | 从哪里读起 | 用在哪里 |
| --- | --- | --- |
| [GeoPreviewer.PluginContracts](GeoPreviewer.PluginContracts/) | [IGeoPlugin](GeoPreviewer.PluginContracts/IGeoPlugin.cs) · [地图](GeoPreviewer.PluginContracts/IMapExtensions.cs) · [桌面](GeoPreviewer.PluginContracts/IUiExtensions.cs) | 注册命令、控件、绘制层和服务 |
| [GeoPreviewer.Contracts](GeoPreviewer.Contracts/) | [数据源](GeoPreviewer.Contracts/DataSources/IDataProvider.cs) · [目录](GeoPreviewer.Contracts/Catalog/DataSourceCatalog.cs) · [空间读取](GeoPreviewer.Contracts/Rendering/ISpatialSceneReader.cs) | 描述图层、属性和供预览使用的几何 |
| [GeoPreviewer.Automation.Contracts](GeoPreviewer.Automation.Contracts/) | [自动化接口](GeoPreviewer.Automation.Contracts/AutomationContracts.cs) · [版本](GeoPreviewer.Automation.Contracts/AutomationContractVersion.cs) | 连接 [MCP 服务](../../mcp/) 与本机桌面宿主 |

在仓库根目录构建两个插件和服务。项目引用会同时编译上述三个契约程序集。

~~~powershell
dotnet build examples/managed -c Release
dotnet build examples/providers -c Release
dotnet build mcp -c Release
~~~

使用本仓库的契约可独立编译示例。在桌面端加载插件前，请按[托管示例](../../examples/managed/)或[数据提供者](../../examples/providers/)的步骤，针对目标安装目录核对程序集版本并验证插件。

[插件 SDK](../) · [示例](../../examples/)
