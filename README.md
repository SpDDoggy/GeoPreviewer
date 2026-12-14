<p align="center">
  <img src="assets/readme/hero.svg" width="100%" alt="GeoPreviewer 5.0 · 地理数据浏览、空间分析与制图">
</p>

<p align="center">
  <strong>5.0 功能预览</strong>　·　<a href="https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000"><strong>下载 4.3.0</strong></a>　·　<a href="README.en.md">English</a>
</p>

<p align="center">
  <a href="docs/quickstart.md">河湾教程</a> · <a href="docs/formats.md">格式表</a> · <a href="docs/developers.md">MCP 与插件</a> · <a href="https://github.com/SpDDoggy/GeoPreviewer/issues">反馈</a>
</p>

**GeoPreviewer** 把数据目录、地图、属性表和布局放在同一个桌面工作台里。打开一份地理数据库，找到要核对的地块，查清属性，再把选区交给同事，或导出一张可以打印的专题地图。

下方为 **Windows x64 实机演示**。5.0 尚未发布，当前下载版本为 4.3.0。

[![GeoPreviewer 5 实机演示：按用地类型着色，选中青屿的六块公园用地，缩放到选区并查看属性](assets/readme/workbench.gif)](assets/readme/wide.png)

<p align="center">
  <a href="assets/readme/wide.png">静态图</a> · <a href="assets/readme/close.png">选区</a> · <a href="assets/readme/one.png">属性</a> · <a href="examples/Qingyu.geojson">示例数据</a>
</p>

## 筛出青屿的 6 块公园用地

这份虚构的河湾用地数据有 825 个图斑。打开 [Qingyu.geojson](examples/Qingyu.geojson)，勾选「青屿河湾」，按「用地」分色。在属性表中输入下面的条件，就能重现动图中的选区。

```sql
"片区" = '青屿' AND "用地" = '公园'
```

**地图与表格联动**　 把属性表停靠在地图下方，点一行就能看到对应图斑。多选时，右侧列出共同属性。只看编号 `QY-0051`，就能读到它的面积为 **6.84 公顷**。

**保留当前范围**　 放大到河岸后，在同一数据源、同一坐标系下切换图层，视野仍停在原处。目录按名称排序，也不会改变地图的绘制顺序。

[跟着示例做一次查询与制图 →](docs/quickstart.md)

## 导出选区，或制作一张专题图

只交付公园边界，可以把选中要素导出为 GeoPackage 或 KMZ。需要展示它们与河流、街区的关系，可以清除选择、恢复全图，切换到「布局」，调整图例、标题、指北针和比例尺。

<p align="center">
  <a href="assets/readme/layout.png"><img src="assets/readme/layout.png" width="49%" alt="GeoPreviewer 5 布局工作区与右侧元素编辑面板"></a>
  <a href="assets/readme/qingyu-map.png"><img src="assets/readme/qingyu-map.png" width="49%" alt="从 GeoPreviewer 导出的青屿河湾用地分布图，含八类用地和数字比例尺"></a>
</p>

<p align="center">
  <a href="assets/readme/layout.png">布局工作区</a> · <a href="assets/readme/qingyu-map.png">A4 原图</a> · <a href="examples/land-use.json">用地配色</a>
</p>

<details>
<summary><strong>常用数据格式与导出选择</strong></summary>

| 手里的数据 | 从哪里开始 |
| --- | --- |
| FileGDB、MDB、GeoPackage | 打开整个 `.gdb` 文件夹或数据库文件，搜索要素类 |
| SHP、GeoJSON、KML、KMZ、DXF | 打开矢量数据，在地图和属性表之间交叉检查 |
| CSV、TXT | 指定 X、Y 字段与坐标系，把调查记录放到地图上 |
| GeoTIFF、IMG、MBTiles、PMTiles | 叠加影像或瓦片，对照边界和地物 |
| ZIP、7z、RAR | 识别包内支持的数据源，多项时选择要打开的内容 |

[查看完整格式表、配套文件与读写限制](docs/formats.md)

</details>

## 空间与网络分析

![左图是青屿六块公园的合并缓冲区，右图是另一份街区路网中往返两条最短路径](assets/readme/analysis.svg)

**[空间分析](https://github.com/SpDDoggy/GPPlugins-official-SpatialAnalysis) · 86 个工具**

离公园边界 300 米以内的区域有多大？选中 6 块公园，按 300 米生成缓冲区，融合后总面积约为 **2.25 平方千米**。左图中，浅黄色是公园，青色轮廓内是缓冲范围。它可以越过河道，不能直接当成步行可达区。

**[网络分析](https://github.com/SpDDoggy/GPPlugins-official-NetworkAnalysis) · 18 个工具**

换用[示例街区路网](https://github.com/SpDDoggy/GPPlugins-official-NetworkAnalysis/tree/main/demo)，其中两段道路只允许向西通行。A 到 B 要绕行 **1,036.09 米**，B 到 A 可以直行 **769.62 米**。

两个插件按需独立安装。浏览数据、查属性和布局制图可以直接使用主程序。[复现两组分析 →](docs/quickstart.md#空间分析与网络分析)

## MCP 与自定义面板

5.0 随附本地 MCP 服务。连接支持 MCP 的客户端后，可以把上面的查询交给它。

> 打开 Qingyu.geojson，先核对字段。选中青屿片区的公园，列出每块地的编号和公顷数，缩放到选区。不要修改源数据。

[![青屿六块公园面积汇总，合计 16.51 公顷，最大一块为 QY-0051](assets/readme/selection.svg)](docs/quickstart.md)

按返回的「公顷」字段汇总，6 块公园共 **16.51 公顷**。图中每个编号左侧都是对应地块的实际轮廓。

默认会话使用独立工作区。要操作正在使用的地图，需要在该窗口开启「MCP 连接当前窗口」。

经常核对同一批字段？用两个 JSON 文件就能做一个只读查询面板，查看图层、查询记录和已选数量。[看面板实机图](assets/readme/plugin.png)

[连接 MCP](docs/developers.md#连接-mcp)　·　[面板教程](docs/developers.md#图层速查面板)　·　[示例文件](examples/qingyu.lookup)

<details>
<summary><strong>5.0 能扩展哪些功能？</strong></summary>

声明式面板适合字段核查等交互。需要运行自定义计算时，可用 Python Worker 执行长任务，用 .NET 开发自定义控件或数据提供者。5.0 的开发资料随 Windows 版提供，位于安装目录下的 `resources\plugin-sdk`。

本仓库提供产品文档、示例数据和面板配置。桌面端核心源码未公开。

</details>

## 下载与支持

- **[下载 Windows x64 版 4.3.0](https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000)**　首次安装建议选择 `self-contained`。已有对应 .NET 桌面运行时可选 `framework-dependent`。
- **[反馈问题](https://github.com/SpDDoggy/GeoPreviewer/issues/new)**　请附上版本、数据格式、复现步骤和脱敏截图。能用青屿示例复现时，直接提供查询条件或图斑编号即可。
- **支持开发**　如果 GeoPreviewer 帮你节省了时间，欢迎在「设置 → 关于作者」中支持旺财。

[产品主页](https://spddoggy.github.io/products/gdb-previewer/)　·　[历史版本](https://github.com/SpDDoggy/GeoPreviewer/releases)　·　[English](README.en.md)

更多工具　[DEMStudio](https://spddoggy.github.io/products/dem-studio/)　·　[DvStudio](https://spddoggy.github.io/products/dvstudio/)
