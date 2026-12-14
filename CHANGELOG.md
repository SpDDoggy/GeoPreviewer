# 更新日志

[GeoPreviewer](README.md)　·　[English](README.en.md)　·　[所有正式版本](https://github.com/SpDDoggy/GeoPreviewer/releases)

## 5.0 · 功能预览

5.0 尚未发布。当前 Windows x64 稳定版为 [4.3.0](https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000)。

### 数据目录、地图和属性表

- 在数据目录、空间预览和布局之间切换。要素数据集默认折叠，搜索时展开命中路径，清空搜索后恢复。
- 可按拼音首字母、类型和要素数整理目录，另行调整地图的绘制顺序。切换同一数据源、同一坐标系下的图层时默认保留视口。
- 属性表可停靠或浮动，多表共用页签。单击记录联动地图与属性，切换窗口模式时保留编辑内容、选择集与滚动位置。
- 条件构建和 SQL 分别保留草稿，支持 `IN`、`NOT IN`、`LIKE`、`AND`、`OR` 及括号。改进部分 FileGDB 的字段别名显示。

### 输入、输出和制图

- 扩展 FlatGeobuf、MapInfo TAB / MIF、OSM PBF、MBTiles、矢量 PMTiles 与栅格 TPKX 预览。继续支持 FileGDB 和 GeoPackage 栅格叠加。
- 自定义底图可编辑参数与请求头，WMTS 可单独设置图层目录。文件关联可分别调整，GDB 文件夹支持默认打开。
- 新增 GeoPackage 矢量导出。可将多个图层放进一份 KML / KMZ，按文件夹组织，转换为 WGS 84，保留可转换的基本样式。
- 布局支持底部和侧栏图例模板，可调整地图框、指北针、图片、文字和比例尺，导出 A4 或 A3 整页地图。

### 性能

- 减少大点图层反复分配和复制候选要素的开销，复用线面图层固定样式的准备结果。
- 500 万个均匀分布的 SHP 点返回全幅，后台像素准备中位数从 24.062 秒降至 0.484 秒。数字来自 5.0 开发期同源构建对照。[完整条件和 FileGDB 数据](docs/performance.md)

### 扩展与自动化

- 扩展超市支持浏览、收藏和管理插件。空间分析与网络分析分别提供 86 和 18 个工具，可单独安装。
- 开放声明式面板、Python Worker、.NET 扩展、地图交互、数据提供者和插件服务接口。提供 [SDK](sdk/)、[官方插件](plugins/)和[开发示例](examples/)。
- [MCP 服务](mcp/)支持独立会话和经授权的已有窗口连接。可查询数据、选择要素、预览符号、批量出图、编辑布局及调用已授权插件。
- 界面支持跟随系统及简体中文、英文、法文、俄文。「使用统计」可查看本机累计与近 7 天记录，并在本机清空。

[上手指南](docs/workbench.md)　·　[青屿河湾教程](docs/quickstart.md)　·　[格式范围](docs/formats.md)

## 4.3.0 · 当前稳定版

- 增加 GeoPackage 矢量、普通表和栅格读取，可独立设置栅格表的波段、拉伸和色带。
- 支持从 CSV / TXT 导入坐标点，选择编码、分隔符、表头、X/Y 字段与坐标系。保留原字段和来源行号。
- 改善部分数值栅格显示、影像读取错误提示和 Windows 文件关联状态读取。

[下载 4.3.0 与查看完整发布说明](https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000)
