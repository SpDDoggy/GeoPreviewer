<p align="right"><a href="README.md">English</a> · <strong>简体中文</strong></p>

<p align="center">
  <img src="assets/readme/logo.png" width="96" alt="GeoPreviewer"><br>
  <img src="assets/readme/wordmark.svg" width="384" alt="GeoPreviewer"><br>
  <strong>一款快速、轻量的地理数据浏览器</strong>
</p>

<p align="center">
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/latest"><img src="https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fraw.githubusercontent.com%2FSpDDoggy%2FGeoPreviewer%2Fmain%2Fupdate-manifest.json&amp;query=%24.version&amp;labelColor=455569&amp;color=527BA7&amp;label=Release" alt="最新版本"></a>
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases"><img src="https://img.shields.io/github/downloads/SpDDoggy/GeoPreviewer/total?style=flat&amp;labelColor=455569&amp;color=527BA7&amp;label=Downloads" alt="下载量"></a>
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/latest"><img src="https://img.shields.io/badge/Windows-x64-405978?style=flat&amp;labelColor=455569&amp;color=527BA7&amp;label=Windows" alt="Windows"></a>
  <a href="https://github.com/SpDDoggy/GeoPreviewer/stargazers"><img src="https://img.shields.io/github/stars/SpDDoggy/GeoPreviewer?style=flat&amp;labelColor=455569&amp;color=527BA7&amp;label=Stars" alt="Stars"></a>
</p>

<p align="center">
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/latest"><strong>立即下载</strong></a> · <a href="docs/">使用文档</a> · <a href="CHANGELOG.md">更新日志</a> · <a href="sdk/">开发者中心</a>
</p>

<h2 align="center">让地理数据触手可及</h2>

**打开一个地理数据库，能不能像打开一张图片一样简单？**

这正是 GeoPreviewer 诞生的初衷。打开数据，浏览图层，在属性表里选中一条记录，就能在地图上找到它。

核对完数据，还可以导出选中的要素，通过插件进行空间分析，或把当前地图排成一张可以打印的专题图。

<table>
  <tr>
    <td width="50%" valign="top"><strong>轻量高效</strong><br>将文件拖入工作台，即可浏览数据。</td>
    <td width="50%" valign="top"><strong>多格式支持</strong><br>打开地理数据库、矢量文件、栅格影像和 CAD 图纸。</td>
  </tr>
  <tr>
    <td width="50%" valign="top"><strong>图表联动</strong><br>在地图上点选要素，或在属性表中选中记录，两处同步高亮。</td>
    <td width="50%" valign="top"><strong>自由扩展</strong><br>通过插件添加工具，或通过 MCP 连接 AI 助手。</td>
  </tr>
</table>

## 核心功能

### 地理数据库浏览

**像浏览文件夹一样浏览地理数据库。**

打开 File Geodatabase（.gdb）或 Personal Geodatabase（.mdb），按原有层级浏览要素数据集、要素类和独立表。按名称搜索图层，勾选多个图层叠加查看，也可以按要素数量排序。

[![CityAtlas.gdb 实机演示，叠加图层、搜索 Park 并按要素数量排序](assets/readme/zh-CN-catalog.gif)](assets/readme/zh-CN-catalog.gif)

<table>
  <tr>
    <td width="33%" align="center"><a href="assets/readme/zh-CN-tree.png"><img src="assets/readme/zh-CN-tree.png" width="100%" alt="层级目录"></a><br><strong>层级目录</strong></td>
    <td width="33%" align="center"><a href="assets/readme/zh-CN-search.png"><img src="assets/readme/zh-CN-search.png" width="100%" alt="快速检索"></a><br><strong>快速检索</strong></td>
    <td width="33%" align="center"><a href="assets/readme/zh-CN-sort.png"><img src="assets/readme/zh-CN-sort.png" width="100%" alt="灵活排序"></a><br><strong>灵活排序</strong></td>
  </tr>
</table>

### 地图浏览

**从城市全貌到一栋建筑。**

放大摩纳哥的赫尔克里港，向西平移到康达米讷街区。开关建筑图层，调整透明度，对照道路走向和建筑轮廓。框选街区内的建筑，再点选市场大厅，查看名称、用途和占地面积。

[![摩纳哥港区地图浏览与康达米讷市场建筑属性查询](assets/readme/zh-CN-map.gif)](assets/readme/zh-CN-map.gif)

摩纳哥 · [© OpenStreetMap contributors](https://www.openstreetmap.org/copyright) · [Geofabrik](https://download.geofabrik.de/europe/monaco.html)

<table>
  <tr>
    <td width="33%" align="center"><a href="assets/readme/zh-CN-navigation.png"><img src="assets/readme/zh-CN-navigation.png" width="100%" alt="地图导航"></a><br><strong>地图导航</strong></td>
    <td width="33%" align="center"><a href="assets/readme/zh-CN-layers.png"><img src="assets/readme/zh-CN-layers.png" width="100%" alt="图层控制"></a><br><strong>图层控制</strong></td>
    <td width="33%" align="center"><a href="assets/readme/zh-CN-identify.png"><img src="assets/readme/zh-CN-identify.png" width="100%" alt="要素识别"></a><br><strong>要素识别</strong></td>
  </tr>
</table>

### 属性表

**从一行记录找到一栋建筑，也能从地图上查回它的属性。**

摩纳哥样例中，哪些建筑的占地面积超过 1,000 平方米？按面积降序排列，执行 `"Area_m2" > 1000`，再切换到仅显示选中记录。1,382 栋建筑中有 **160 栋**符合条件，占地面积合计 **385,505.8 平方米**。

[![筛选建筑、统计面积并定位到 Espace Saint-Antoine](assets/readme/zh-CN-table.gif)](assets/readme/zh-CN-table.gif)

<table>
  <tr>
    <td width="33%" align="center"><a href="assets/readme/zh-CN-linked.png"><img src="assets/readme/zh-CN-linked.png" width="100%" alt="图表联动"></a><br><strong>图表联动</strong></td>
    <td width="33%" align="center"><a href="assets/readme/zh-CN-query.png"><img src="assets/readme/zh-CN-query.png" width="100%" alt="SQL 查询"></a><br><strong>SQL 查询</strong></td>
    <td width="33%" align="center"><a href="assets/readme/zh-CN-summary.png"><img src="assets/readme/zh-CN-summary.png" width="100%" alt="字段统计"></a><br><strong>字段统计</strong></td>
  </tr>
</table>

<details>
<summary><strong>属性编辑</strong></summary>

在可编辑的字段中直接修改内容，或向多个单元格粘贴数据。修改后可以保存，也可以撤销。下图演示在数据副本中修改建筑名称，再恢复原值。

![修改并撤销建筑名称](assets/readme/zh-CN-edit.gif)

</details>

摩纳哥 · [© OpenStreetMap contributors](https://www.openstreetmap.org/copyright) · [Geofabrik](https://download.geofabrik.de/europe/monaco.html)

<table>
  <tr>
    <td width="50%" valign="top">
      <strong>符号与样式</strong><br><br>
      <a href="assets/readme/zh-CN-style.gif"><img src="assets/readme/zh-CN-style.gif" width="100%" alt="符号与样式"></a><br><br>
      按占地面积用自然断点法将建筑分成五级，颜色越深，建筑占地越大。常用符号和色带可以存入样式库。
    </td>
    <td width="50%" valign="top">
      <strong>数据管理与导出</strong><br><br>
      <a href="assets/readme/zh-CN-export.png"><img src="assets/readme/zh-CN-export.png" width="100%" alt="数据管理与导出"></a><br><br>
      固定常用数据源，拖入文件追加图层。需要边界时，将选中要素导出为 GeoPackage 或 Shapefile。只要属性清单时，选 CSV 或 Excel。
    </td>
  </tr>
</table>

[样式库](assets/screenshots/styles.png) · [八种渲染方式](TOUR.md#地图符号与样式库) · [导出格式](docs/formats.md)

### 布局制图

从当前地图新建布局。在横向 A4 页面上把地图框设为 1∶40,000，排好图例、比例尺和指北针，再将整页导出为 PNG 或 TIFF。

[![选择布局模板，调整图例和文字](assets/showcase/layout.gif)](assets/showcase/layout.gif)

[青屿河湾成图](assets/showcase/qingyu-map.png) · [河谷街区成图](assets/showcase/district-map.png) · [布局教程](docs/quickstart.md#输出-a4-地图)

<table>
  <tr>
    <td width="50%" valign="top">
      <strong>ArcGIS 兼容</strong><br><br>
      <a href="assets/screenshots/styles.png"><img src="assets/screenshots/styles.png" width="100%" alt="ArcGIS 兼容"></a><br><br>
      使用内置 GeoBridge 打开 MXD、LYR 和 LYRX，修复断链图层，导入 MXD 布局。样式库可浏览 STYLE 和 STYLX 资源。
    </td>
    <td width="50%" valign="top">
      <strong>个性化设置</strong><br><br>
      <a href="assets/showcase/preferences.gif"><img src="assets/showcase/preferences.gif" width="100%" alt="个性化设置"></a><br><br>
      设置滚轮缩放方向、点选方式和属性表分页规则。界面支持简体中文、英语、法语和俄语。
    </td>
  </tr>
</table>

## AI 与 GIS

通过 MCP 连接 GeoPreviewer，使用[青屿河湾样例](examples/Qingyu.geojson)和[用地配色](examples/land-use.json)试试这条指令。

> 打开 Qingyu.geojson，按 land-use.json 配色。选出片区为青屿、用地为公园的地块，缩放到选区，汇总“公顷”字段。保留源文件不变。

样例中应选中 **6 块公园，合计 16.51 公顷**。[连接客户端](docs/developers.md) · [MCP 工具](sdk/mcp-guide.md) · [工作流](sdk/workflow.md)

## 性能表现

缩放后返回 500 万点 Shapefile 的全图需要多久？在 5.0 开发期的两组构建中，交替测试五轮，耗时中位数从 **24.062 秒降至 0.484 秒**。

[![Shapefile 绘制优化前后耗时](assets/showcase/rendering.svg)](assets/showcase/rendering.svg)

测试使用相同的均匀分布点、QIX 索引和 1280 × 720 视口。计时到后台像素准备完成，不含应用启动和桌面显示。[测试条件与 FileGDB 结果](docs/performance.md)

## 支持的数据格式

| 数据类型 | 格式 |
| --- | --- |
| 地理数据库 | FileGDB · Personal GDB · GeoPackage · SQLite |
| 矢量与表格 | SHP · DBF · GeoJSON · KML/KMZ · FlatGeobuf · MapInfo · OSM PBF · CSV · TXT |
| CAD 与交换格式 | DXF · DGN v7 · E00 · S-57 · DWG （试验性二维预览） |
| 影像与格网 | GeoTIFF · IMG · VRT · HGT · ASCII Grid · ENVI DAT |
| 瓦片与服务 | MBTiles · PMTiles · MVT · TPKX · WMTS |
| 工程与样式 | MXD · LYR · LYRX · STYLE · STYLX |
| 压缩包 | ZIP · 7z · RAR |

[查看输入限制、配套文件与输出格式](docs/formats.md)

## 插件生态

在**设置 → 扩展超市**浏览和安装插件。核对作者和权限，授权启用后重启 GeoPreviewer。

- [空间分析](plugins/SpatialAnalysis/) · 为六块公园建立 300 米缓冲区，与居住地块相交。
- [网络分析](plugins/NetworkAnalysis/) · 在有单行道的街区比较去程与返程路线。

[![公园缓冲范围与单行路网往返路线](assets/showcase/analysis.svg)](assets/showcase/analysis.svg)

[官方插件](plugins/) · [社区插件目录](https://github.com/SpDDoggy/GeoPreviewer-PluginRegistry) · [开发插件](sdk/)

## 下载与安装

**[下载 Windows x64 稳定版](https://github.com/SpDDoggy/GeoPreviewer/releases/latest)** · [Gitee 镜像](https://gitee.com/springdoogy/GeoPreviewer-Releases/releases) · [历史版本](https://github.com/SpDDoggy/GeoPreviewer/releases) · [更新日志](CHANGELOG.md)

下载文件名以 `win-x64-self-contained-setup.exe` 结尾的安装包，运行安装程序。该安装包已包含运行时，后续可在设置中检查更新。

## 文档与资源

[完整功能导览](TOUR.md) · [快速入门](docs/quickstart.md) · [示例数据](examples/) · [使用指南](docs/)

## 开发者中心

从[图层速查面板](examples/qingyu.lookup/)开始，用两个 JSON 文件定义权限、入口和控件。用 Python 添加算法，或用 .NET 开发地图工具和数据提供程序。

[SDK](sdk/) · [UI Kit](sdk/ui-kit/) · [Python](examples/python-worker/) · [.NET](examples/managed/) · [数据提供程序](examples/providers/) · [MCP](mcp/) · [API](sdk/contracts/)

## 社区与支持

[报告问题或提出建议](https://github.com/SpDDoggy/GeoPreviewer/issues/new/choose) · [参与贡献](CONTRIBUTING.md) · [安全报告](SECURITY.md) · [支持旺财](docs/sponsor.md)

旺财的其他作品 · [DEMStudio](https://spddoggy.github.io/products/dem-studio/) · [DvStudio](https://spddoggy.github.io/products/dvstudio/)

## 许可声明

[MIT 许可](LICENSE)适用于本仓库自有的 SDK、MCP、插件和示例代码。桌面应用、安装包、品牌标识、截图及文档正文不在该授权范围内。[许可范围与第三方声明](NOTICE.md)
