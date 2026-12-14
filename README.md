<p align="center">
  <a href="docs/"><img src="assets/banner/hero.svg" width="100%" alt="GeoPreviewer 5.0 · 地理数据浏览、空间分析与制图"></a>
</p>

<p align="center">
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000"><img src="assets/banner/windows.svg" alt="Windows x64 · 4.3.0"></a>
  <a href="CHANGELOG.md"><img src="assets/banner/preview.svg" alt="5.0 Preview"></a>
  <a href="plugins/"><img src="assets/banner/plugins.svg" alt="Plugins · 86 + 18"></a>
  <a href="NOTICE.md"><img src="assets/banner/license.svg" alt="SDK + MCP · MIT"></a>
</p>

<p align="center">
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000"><strong>下载稳定版</strong></a>　·　<a href="docs/">使用文档</a>　·　<a href="examples/">示例数据</a>　·　<a href="sdk/">SDK</a> · <a href="mcp/">MCP</a>　·　<a href="docs/sponsor.md">赞助</a>　·　<a href="README.en.md">English</a>
</p>

**GeoPreviewer** 是一款 Windows 桌面 GIS。设置好文件关联后，双击一个 `.gdb` 文件夹，从上百个要素类里搜出地块，点一行属性定位到地图，再把选中的边界发给同事，或排成一张带图例和比例尺的专题图。

下方展示 **5.0 功能预览**。当前可下载的是 [4.3.0 稳定版](https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000)，5.0 尚未发布。[查看版本变化 →](CHANGELOG.md)

[![实机演示，按用地分类、选中六块公园、缩放至选区并核对单块属性](assets/showcase/workbench.gif)](assets/screenshots/wide.png)

<p align="center">
  <a href="assets/screenshots/wide.png">全图</a> · <a href="assets/screenshots/close.png">选区</a> · <a href="assets/screenshots/one.png">属性</a> · <a href="docs/quickstart.md">青屿教程</a>
</p>

## 打开地理数据库，找准一块地

同一处河岸，规划图上是绿地，现状图上是什么？在目录中搜索图层，勾选显隐，地图可以留在刚才的比例尺和位置。按名称、类型或要素数整理目录，也不会打乱地图的叠放顺序。

<p align="center">
  <a href="assets/screenshots/database.png"><img src="assets/screenshots/database.png" width="49%" alt="青屿河湾 FileGDB 的八个要素类，左侧切换图层"></a>
  <a href="assets/screenshots/terrain.png"><img src="assets/screenshots/terrain.png" width="49%" alt="为单波段 GeoTIFF 高程叠加地形色带和阴影"></a>
</p>

<p align="center">
  <a href="docs/workbench.md">FileGDB · 八类用地叠加</a>　 / 　<a href="examples/atlas/">GeoTIFF · 地形设色与阴影</a>
</p>

| 手上的资料 | 常用操作 |
| --- | --- |
| FileGDB、MDB、GeoPackage、SQLite | 在树状目录搜索表和要素类，核对空间参考、字段与别名。FileGDB 和 GeoPackage 还可叠加栅格 |
| SHP、GeoJSON、KML / KMZ、DXF | 地图和多张属性表联动，按记录定位几何，按选区导出边界 |
| CSV、TXT、独立 DBF | 浏览记录。为坐标文本指定编码、X/Y 字段和坐标系，把调查点落到图上 |
| GeoTIFF、IMG、VRT、GRID、HGT | 切换波段、拉伸和色带，查看影像与高程 |
| MBTiles、PMTiles、TPKX、在线底图 | 加载本地瓦片，或配置带参数和请求头的自定义底图 |
| ZIP、7z、RAR | 从压缩包识别可打开的数据源，按需选择 |

[全部格式与读写范围](docs/formats.md)　·　[生成图中的 GDB 和栅格](examples/atlas/)　·　[双击打开 GDB](docs/workbench.md)

### 先按条件查，再回到地图核实

把属性表停靠在地图下方，单击一行就能高亮对应地块。条件构建器和 SQL 各自保留草稿。对 [青屿河湾的 825 个图斑](examples/Qingyu.geojson) 输入下面的条件，结果是 **6 块公园，合计 16.51 公顷**。

~~~sql
"片区" = '青屿' AND "用地" = '公园'
~~~

[![六块公园的实际轮廓和面积，最大的 QY-0051 为 6.84 公顷](assets/showcase/selection.svg)](docs/quickstart.md#找出六块公园)

把选区交给 GIS 同事，可以导出 GeoPackage。给只需要查看位置的人，可以把多个图层存进同一份 KMZ，指定名称字段，按文件夹组织。KML / KMZ 导出会转换到 WGS 84。[查看坐标系和符号转换规则](docs/formats.md#输出给谁)

## 大图层的首次显示与缩放耗时

[![500 万个均匀分布的 SHP 点，首次画面准备 53.433 到 27.281 秒，返回全幅 24.062 到 0.484 秒，平移缩放 P95 从 15.601 到 0.384 秒](assets/showcase/rendering.svg)](docs/performance.md)

上图比较 **5.0 开发期间**同源构建优化前后的表现。固定视口交替测量五轮，计时到后台像素准备完成。首次和返回全幅取中位数，均不含程序启动、目录读取和桌面显示。570 帧对照的像素和要素数量一致。

在另一组 **FileGDB** 测试中，约 346 万点的首次完整显示从 6.95 秒降到 5.57 秒，进程峰值工作集从 1.73 GiB 降到 1.48 GiB。[查看百万点、聚集分布与 19.6 万面测试 →](docs/performance.md)

## 空间分析与路网分析

[![左图展示六座公园的 300 米缓冲区，右图展示单行路网下两条不同的往返路线](assets/showcase/analysis.svg)](docs/quickstart.md#空间分析与网络分析)

**[空间分析](plugins/SpatialAnalysis/)　17 组 · 86 个工具**

离公园 300 米内的区域有多大？对六块公园做缓冲并融合，得到约 **2.25 平方千米**。边界可以跨过河道。若要算覆盖了多少住宅，再与居住用地相交。工具箱还提供最近要素、几何修复、坡度、密度与分区统计。

**[网络分析](plugins/NetworkAnalysis/)　18 个工具**

步行或行车能走多远，还要看路网。换一份[示例街区](plugins/NetworkAnalysis/demo/)，两段路只允许向西通行。A 到 B 要绕行 **1,036.09 米**，B 到 A 只用 **769.62 米**。还可以比较服务区、最近设施和道路中断影响。

两款插件均可在「设置 → 扩展超市」中按需安装。重启后从地图右侧打开工具箱，搜索或收藏常用工具，把结果加回地图或另存。[复现两个案例](docs/quickstart.md#空间分析与网络分析)　·　[查看算法与测试](plugins/)

## 从配色到一张可打印的地图

按「用地」给八类地块指定颜色，或对数值字段使用自然断点、分位数、等距分级。已有 ArcGIS `.style`、`.stylx` 样式库时，可以浏览和导入符号，核对字体与图案后再用于地图。

<p align="center">
  <a href="assets/screenshots/layout.png"><img src="assets/showcase/layout.gif" width="49%" alt="实机演示，从地图进入布局、更换图例模板并调整标题"></a>
  <a href="assets/showcase/qingyu-map.png"><img src="assets/showcase/qingyu-map.png" width="49%" alt="实际导出的青屿河湾用地分布图，A4 横向，比例尺一比四万"></a>
</p>

<p align="center">
  <a href="assets/showcase/layout.gif">放大观看制图过程</a>　·　<a href="assets/screenshots/layout.png">布局静态图</a>　·　<a href="assets/showcase/qingyu-map.png">下载 A4 原图</a>　·　<a href="examples/land-use.json">八类配色</a>
</p>

选择 A4 或 A3，套用底部或侧栏图例。地图框可以完整显示或等比裁切，文字、指北针、比例尺、图片和数据来源可独立调整。整页支持 PNG、TIFF、JPEG 和 BMP。[按 1∶40,000 重做这张图 →](docs/quickstart.md#输出-a4-地图)

## 把重复操作交给 AI

5.0 的本地 MCP 服务在普通独立会话中提供 **70 个内置工具**。连接支持 MCP 的客户端后，可以用一份数据先试一个有明确答案的任务。

> 打开 Qingyu.geojson，核对字段，用 land-use.json 配色。查出青屿的公园，按面积列出编号，缩放到选区。先给我看地图，不要改动源数据。

先比对上面的六个图斑，再让客户端预览另一套配色、批量出图或调整布局。默认工作区与桌面窗口分开。要操作现有地图，需在目标窗口启用「MCP 连接当前窗口」。插件调用单独授权。使用外部模型前，请核对可分享的属性和截图。

[配置客户端](docs/developers.md#连接-mcp)　·　[批量制图](sdk/symbology.md)　·　[布局 API](sdk/layout.md)　·　[工作流](sdk/workflow.md)　·　[MCP 源码](mcp/)

## 开发你的第一个扩展

[![右侧的只读面板显示 825 条查询记录，地图仍然选中六块公园](assets/screenshots/plugin.png)](docs/developers.md#图层速查面板)

这个面板只用 [plugin.json](examples/qingyu.lookup/plugin.json) 声明权限、用 [panel.json](examples/qingyu.lookup/panel.json) 组织控件。查询结果有 825 条，地图选区仍是 6 条。克隆仓库后，在根目录用 .NET 10 SDK 即可编译服务并校验面板。实际打开地图需要 5.0 桌面宿主。

~~~powershell
$panel = 'examples/qingyu.lookup'
dotnet run --project mcp -- `
  --plugin validate $panel
~~~

| 开源项目 | 可以从这里动手 |
| --- | --- |
| [SDK](sdk/) | [.NET 契约](sdk/contracts/) · [JSON Schema](sdk/schemas/) · [UI Kit 的 28 种控件](sdk/ui-kit/) |
| [开发示例](examples/) | [选区统计](examples/selection/) · [Python Worker](examples/python-worker/) · [托管面板](examples/managed/) · [读取新格式](examples/providers/) |
| [官方插件](plugins/) | [空间分析](plugins/SpatialAnalysis/) · [网络分析](plugins/NetworkAnalysis/) · [为工具箱增加建点功能](examples/spatial-extension/) |
| [MCP 服务](mcp/) | [工具协议](mcp/Protocol.cs) · [自动化接口](sdk/contracts/GeoPreviewer.Automation.Contracts/) · [协议测试](mcp/tests/) |

以上自有代码按 [MIT](LICENSE) 开放，允许商用、修改和再分发，请保留版权及许可声明。桌面核心保持闭源。品牌、产品展示图、赞助码与第三方资源的使用范围见[许可说明](NOTICE.md)。

## 下载、反馈与赞助

- **[下载 Windows x64 版 4.3.0](https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000)**　首次安装建议选 `self-contained`。已有对应 .NET 桌面运行时可选 `framework-dependent`。
- **[反馈问题或提出需求](https://github.com/SpDDoggy/GeoPreviewer/issues/new/choose)**　告诉我们数据格式、版本和复现步骤。能用青屿示例重现时，给出图斑编号或查询条件即可。
- **[参与开发](CONTRIBUTING.md)**　欢迎贡献数据格式样例、插件、工具测试和文档。[安全问题请私下报告](SECURITY.md)。

如果 GeoPreviewer 帮你省下了翻找数据、反复核对或出图的时间，欢迎请作者旺财喝杯咖啡。赞助将用于持续维护、格式适配和测试。

<p align="center">
  <a href="assets/sponsors/wechat.png"><img src="assets/sponsors/wechat.png" width="164" alt="微信赞赏"></a>　
  <a href="assets/sponsors/alipay.png"><img src="assets/sponsors/alipay.png" width="164" alt="支付宝"></a>
</p>
<p align="center">
  <a href="assets/sponsors/wechat.png">微信赞赏</a>　 · 　<a href="assets/sponsors/alipay.png">支付宝</a>
</p>

<p align="center">
  <a href="docs/sponsor.md">支持旺财</a>　·　<a href="https://spddoggy.github.io/products/gdb-previewer/">产品主页</a>　·　<a href="CHANGELOG.md">更新日志</a>　·　<a href="https://github.com/SpDDoggy/GeoPreviewer/releases">历史版本</a>　·　<a href="README.en.md">English</a>
</p>
<p align="center">
  <a href="https://spddoggy.github.io/products/dem-studio/">DEMStudio</a>　 / 　<a href="https://spddoggy.github.io/products/dvstudio/">DvStudio</a>
</p>
