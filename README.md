<p align="center">
  <img src="assets/banner/hero.svg" width="100%" alt="GeoPreviewer 5.0 · 让地理数据触手可及">
</p>

<p align="center"><strong>让地理数据触手可及</strong></p>

<p align="center">
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000"><img src="assets/banner/windows.svg" alt="Windows x64 · 4.3.0"></a>
  <a href="CHANGELOG.md"><img src="assets/banner/preview.svg" alt="5.0 Preview"></a>
  <a href="plugins/"><img src="assets/banner/plugins.svg" alt="Plugins · 86 + 18"></a>
  <a href="NOTICE.md"><img src="assets/banner/license.svg" alt="SDK + MCP · MIT"></a>
</p>

<p align="center">
  <a href="https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000">下载 4.3.0</a> · <a href="docs/">使用指南</a> · <a href="CHANGELOG.md">更新日志</a> · <a href="sdk/">开发者中心</a> · <a href="docs/sponsor.md">支持旺财</a> · <a href="README.en.md">English</a>
</p>

**GeoPreviewer** 是一款 Windows 桌面 GIS。打开地理数据库，核对地图和属性，整理要交付的数据，或者直接把当前地图排成一张可以打印的专题图。

**地理数据，能不能像图片一样，双击就能打开？**

收到一份调查成果，有时你只想知道里面有哪些图层。看到一块地的面积不太对，你想点一下那行记录，看看它在地图上的位置。等到同事要这几块地的边界，你又希望只把选中的部分发给他。

从最早的 GDB Previewer 到今天的 GeoPreviewer，这些日常工作一直是我们设计软件的起点。现在，数据目录、地图、属性表和布局在同一个工作台里，查到的要素可以接着用来分析和制图。

以下是 **5.0 功能预览**。5.0 尚未发布，当前公开下载的是 [4.3.0 稳定版](https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000)。

[![实机操作，查看青屿用地、选择六块公园、放大核对单块属性](assets/showcase/workbench.gif)](assets/showcase/workbench.gif)

<p align="center">
  <a href="assets/screenshots/wide.png">全图</a> · <a href="assets/screenshots/close.png">查看选区</a> · <a href="assets/screenshots/one.png">单块属性</a> · <a href="docs/quickstart.md">跟着做一次</a>
</p>

<p align="center">
  <a href="#从双击打开开始">打开数据</a> · <a href="#深入地理数据库">查库</a> · <a href="#属性表">查表</a> · <a href="#在地图上核对要素">看图</a> · <a href="#影像与地形">栅格</a> · <a href="#地图符号与样式库">符号</a> · <a href="#布局制图">制图</a>
</p>
<p align="center">
  <a href="#空间分析">空间分析</a> · <a href="#网络分析">路网</a> · <a href="#你的工作习惯">设置</a> · <a href="#让-ai-操作地图">AI</a> · <a href="#扩展超市与开发者中心">插件</a> · <a href="#大图层性能">性能</a>
</p>

## 从双击打开开始

在 Windows 资源管理器中，地理数据库看起来像一个装满文件的文件夹。打开整个 `.gdb` 目录，GeoPreviewer 会把它还原成数据集、要素类和表。需要经常查看时，在「设置 → 文件关联」勾选 GDB 目录的「默认打开」，以后双击就能进库。

**打开、追加、再回来**　从首页打开数据库或文件。要把另一份调查成果叠上去，可以直接拖入工作区。常用数据可以固定在最近打开列表，按需只看固定项，也能从记录回到文件所在位置。

<p align="center">
  <a href="assets/screenshots/associations.png"><img src="assets/screenshots/associations.png" width="49%" alt="按格式分别设置打开方式、右键菜单和默认打开"></a>
  <a href="assets/screenshots/csv.png"><img src="assets/screenshots/csv.png" width="49%" alt="六个调查点的坐标文本导入预览"></a>
</p>

**手里只有一张坐标表？**　打开[六个调查点的 CSV](examples/atlas/stations.csv)，预览编码、分隔符和表头。X 选「经度」，Y 选「纬度」，为这个样例指定 WGS 1984，六行记录就能作为点图层查看。

### 从数据库到离线瓦片

| 数据类型 | 可打开的数据 |
| --- | --- |
| 地理数据库 | File Geodatabase (.gdb), Personal Geodatabase (.mdb), GeoPackage, SQLite |
| 矢量与属性 | Shapefile, DBF, GeoJSON, GeoJSONSeq, TopoJSON, KML / KMZ, FlatGeobuf, MapInfo TAB / MIF, OSM PBF |
| CAD | DXF, DWG 试验性二维预览, DGN v7 |
| 行业交换 | ArcInfo E00, S-57 (.000) |
| 影像与栅格 | GeoTIFF, TIFF, IMG, JPEG, PNG, BMP, 本地 VRT、FileGDB 与 GeoPackage 栅格 |
| 地形与网格 | ASCII Grid, ArcGIS GRID, SRTM HGT, ENVI DAT, BIL / BIP / BSQ, Surfer GRD, SAGA SDAT, XYZ |
| 地图瓦片 | MBTiles, 矢量 PMTiles、MVT、栅格 TPKX |
| 坐标表与压缩包 | CSV, TXT, ZIP, 7z, RAR |

压缩包里有多份数据时，可以先选要看的内容。SHP 等多文件格式要保留配套文件。不同来源的浏览、编辑与导出范围见[格式说明](docs/formats.md)。

## 深入地理数据库

打开一份区县调查库，先按名称找到目标数据集，再只看面图层，按要素数量从多到少排列。搜索时目录会展开命中路径，清空关键词后恢复折叠状态。**整理目录不会改变地图的绘制顺序。**

[![青屿河湾 FileGDB 的八个要素类叠加](assets/screenshots/database.png)](assets/screenshots/database.png)

在[青屿河湾示例库](examples/atlas/)里，825 个图斑分成八个要素类。居住用地有 412 条，公园有 57 条。勾选水域、林地和公园，放大到一处河湾，再逐层比较岸线。

<p align="center">
  <a href="assets/screenshots/fields.png"><img src="assets/screenshots/fields.png" width="49%" alt="字段名称、类型、长度与精度"></a>
  <a href="assets/screenshots/crs.png"><img src="assets/screenshots/crs.png" width="49%" alt="源数据的空间参考、范围和原始定义"></a>
</p>

- **查结构**　按点、线、面、注记、栅格或表筛选。多选图层，可一起定位、复制路径或导出。
- **查定义**　查看图层的几何类型、记录数和存储信息。字段页列出名称、别名、类型、长度、精度、可空性与默认值。空间参考页可以复制坐标系、范围和原始定义。
- **整理成果**　对可写的 FileGDB 要素类修改名称和别名。选中多个数据源，使用「汇集到新 GDB」，先检查同名对象的改名方案和待确认项，再创建新库。汇集计划会跳过栅格数据集。

## 属性表

**从一行记录找到一块地，也能从一块地查回整行记录。** 把属性表停靠在地图下方，点一行就能看到对应图形和右侧属性。多选时可以查看共同属性。需要在第二块屏幕上看表时，切回浮动窗口，使用独立图形预览。

[![从全图打开属性表，缩放并只显示选中的六块公园](assets/showcase/attributes.gif)](assets/showcase/attributes.gif)

<p align="center">
  <a href="assets/screenshots/table.png">停靠属性表</a> · <a href="assets/screenshots/focused.png">只看选区</a> · <a href="assets/screenshots/sql.png">SQL 查询</a>
</p>

多张表用页签切换。字段很多时只保留关心的列，按需切换字段名和别名。可以选中行、列或单元格复制，按升序、降序或最多三个排序条件整理当前页。大表可自动分页、始终分页或尽量一次读取，分页时搜索和排序作用于已加载页。

### 从 825 个图斑里选出 6 块公园

打开 [Qingyu.geojson](examples/Qingyu.geojson)，在「按属性选择」中逐行构建条件，或切换至 SQL 输入下方表达式。两个模式各自保留草稿。可以按字段名或别名查找字段，检查语法并预览匹配数量。

~~~sql
"片区" = '青屿' AND "用地" = '公园'
~~~

[![六块公园面积合计 16.51 公顷，最大一块 6.84 公顷](assets/showcase/selection.svg)](assets/showcase/selection.svg)

6 条记录的「公顷」字段合计 **16.51 公顷**。选择可以新建、追加、移除，也能在已有选区中再次筛选。想核对最大的一块，用 `"编号" = 'QY-0051'` 定位到 6.84 公顷的地块。

### 一列数据，先看质量，再看分布

<p align="center">
  <a href="assets/screenshots/classes.png"><img src="assets/screenshots/classes.png" width="49%" alt="用地类别与高频值，居住用地 412 条"></a>
  <a href="assets/screenshots/stats.png"><img src="assets/screenshots/stats.png" width="49%" alt="公顷字段的范围、均值、合计和高频值"></a>
</p>

右键列头，打开「浏览统计数据」。选中记录时优先统计选中行，清除选择后统计当前显示行。上图使用全部 825 条记录。「用地」有 8 个类别，其中居住用地占记录数的 49.9%。换到「公顷」，可以看最小值、最大值、均值与合计。

编码字段可以检查空值、重复和唯一率，文本字段可以查看长度，日期字段可以核对时间跨度。

### 发现错误，当场修正

在允许写回的 FileGDB、Shapefile 和 MDB 中，可编辑支持的属性字段，粘贴多格内容，保存或撤销未保存修改。切换时会提示处理未保存内容，检测到可恢复的编辑记录时可选择恢复。青屿 GeoJSON 样例以只读方式打开。

## 在地图上核对要素

同一段河岸，在两份调查成果中画得一样吗？放大到目标位置，切换同源、同坐标系图层时可以保持视野。把上层调淡，再对照下层的边界。

<p align="center">
  <a href="assets/screenshots/close.png"><img src="assets/screenshots/close.png" width="49%" alt="六块公园与共同属性"></a>
  <a href="assets/screenshots/one.png"><img src="assets/screenshots/one.png" width="49%" alt="定位到最大公园，核对字段"></a>
</p>

- **看范围**　滚轮缩放，Alt + 滚轮精细缩放，Ctrl + 滚轮调整要素透明度。按 F 回到图层范围，Esc 清除选择。
- **选要素**　点选、框选、追加或跨图层选择。可以只选中，也可以同时打开属性。坐标、字段值和字段名与值都可复制。
- **突出重点**　保留选中要素原色、加轮廓、使用点选符号或半透明显示。其余要素可以淡化、降低饱和度或隐藏。
- **控制比例**　输入比例尺分母、锁定比例尺、设置和返回参考比例尺，按需显示线段比例尺。

### 坐标系统与底图

<p align="center">
  <a href="assets/screenshots/basemaps.png"><img src="assets/screenshots/basemaps.png" width="49%" alt="底图配置、连接与参数"></a>
  <a href="assets/screenshots/set-spatialpreview.png"><img src="assets/screenshots/set-spatialpreview.png" width="49%" alt="地图滚轮、平移与点击偏好"></a>
</p>

按名称、EPSG 代码或带号搜索坐标系。青屿数据原本使用 WGS 84 经纬度，切换到 EPSG:32651 后，地图以米显示，源文件仍保留经纬度。

可以叠加影像、地形、矢量底图或本地瓦片。自定义 XYZ 和 WMTS 服务可测试连接、设置图层、矩阵集与缩放范围，解析地址参数，配置请求头和密钥，并检查请求预览。

## 影像与地形

多波段影像可以指定红、绿、蓝波段，单波段数据可以显示为灰度或伪彩色。亮部和暗部细节不清时，可调整最小最大值、百分比截断或直方图均衡。

[![同一幅云岭高程从灰度、分级、连续色带到地形阴影](assets/showcase/relief.gif)](assets/showcase/relief.gif)

<p align="center">
  <a href="assets/showcase/gray.png">灰度</a> · <a href="assets/showcase/steps.png">八级设色</a> · <a href="assets/showcase/land.png">连续色带</a> · <a href="assets/showcase/shade.png">叠加阴影</a>
</p>

同一幅 30 米像元的模拟高程，分级色彩便于分辨不同海拔区间，连续色带和阴影则更容易看出山脊与沟谷。色带可反转，阴影强度可调整。[生成这幅 GeoTIFF](examples/atlas/)

## 地图符号与样式库

**同一片街区，换一个问题，就换一种表达。** 下面的 393 个模拟网格同时记录了住户数和绿地率。暖色标出住户集中的位置，蓝绿色突出绿地率较高的街区，最后用自然断点重新划分住户数。

[![从单色网格切换到住户数、绿地率和自然断点分级](assets/showcase/themes.gif)](assets/showcase/themes.gif)

<p align="center">
  <a href="assets/showcase/homes.png">住户数</a> · <a href="assets/showcase/parks.png">绿地率</a> · <a href="assets/showcase/viridis.png">自然断点</a> · <a href="examples/atlas/README.md#河谷街区的-393-个网格">生成网格</a>
</p>

### 八种矢量渲染方式

| 渲染方式 | 适合表达什么 | 例子 |
| --- | --- | --- |
| 单一符号 | 同一类要素的位置与轮廓 | 研究区边界 |
| 唯一值 | 各类别之间的差别 | 土地利用类型 |
| 分级色彩 | 数值所在的区间 | 人口密度 |
| 二元色彩 | 两个指标的组合 | 住户多、绿地少的街区 |
| 未分类色彩 | 数值的连续变化 | 植被覆盖率 |
| 分级符号 | 不同数量等级 | 分级客流站点 |
| 比例符号 | 数量的相对大小 | 设施服务人数 |
| 规则渲染 | 多个条件指定的类别 | 需要优先复核的地块 |

数值字段可使用自然断点、等间距、分位数、标准差或自定义区间。符号编辑器支持点的形状和大小、线条的宽度与虚线序列、偏移和端点，以及面的实心、影线与渐变填充。符号图层可以复制、增删、调整次序，分类标注与颜色也能批量修改。

### 把已有的 ArcGIS 样式用到新成果上

<p align="center">
  <a href="assets/screenshots/symbols.png"><img src="assets/screenshots/symbols.png" width="32%" alt="青屿河湾按用地分类的符号编辑器"></a>
  <a href="assets/screenshots/styles.png"><img src="assets/screenshots/styles.png" width="65%" alt="样式库中的符号、连续色带与二元色组"></a>
</p>

拿到新一批土地调查数据，如果分类编码沿用原来的体系，就可以用编码连接数据与图式。

1. **浏览**　读取 ArcGIS `.style` 或 ArcGIS Pro `.stylx`，按名称、分类和编码查找资源。查看缺失字体、近似显示和不支持的项目。
2. **匹配**　选择分类字段，查看精确匹配、近似匹配和多个候选。遇到未匹配的编码，可以手工指定符号。
3. **复核**　对比应用前后的效果，再把确认的方案应用到图层。常用符号、颜色组与分类方案可以收藏、分组或保存，供其他项目使用。

## 把需要的部分交给同事

同样是六块公园，核对清单的同事需要一张表，做叠加分析的同事需要边界，外业人员可能希望在地球浏览器中直接定位。从目录、属性表或地图选区进入导出，按用途选择格式。

| 交付内容 | 格式 | 可选范围与处理 |
| --- | --- | --- |
| 属性清单 | Excel (.xlsx)、CSV | 全部记录或当前选择 |
| GIS 数据 | FileGDB、GeoPackage、Shapefile | 按入口选择图层或所选要素，核对输出坐标系 |
| CAD 图形 | DXF、DWG | 单个要素类，支持导出选中要素 |
| 地球浏览器 | KML、KMZ | 多层按文件夹组织，指定名称字段，转换到 WGS 84 |
| 整页地图 | PNG、TIFF、JPEG、BMP | 设定纸张、像素尺寸与分辨率 |

CAD 图纸可按点、线、面和注记核查。缺少坐标系时，先与数据提供方确认，按导出窗口提示指定 PRJ 或 WKT 定义。KML 和 KMZ 保留可转换的基本样式。

## 布局制图

[![GeoPreviewer 实际导出的青屿河湾用地分布图，横向 A4](assets/showcase/qingyu-map.png)](assets/showcase/qingyu-map.png)

**从当前地图新建布局。** 这张图使用横向 A4 纸，地图框为 237 × 157 毫米，比例尺 1∶40,000。右侧放八类用地图例、指北针和数字比例尺。按原尺寸打印，地图框覆盖约 9.48 × 6.28 千米。

<p align="center">
  <a href="assets/showcase/layout.gif"><img src="assets/showcase/layout.gif" width="49%" alt="实机布局过程，选择模板、编辑图例和文字"></a>
  <a href="assets/showcase/district-map.png"><img src="assets/showcase/district-map.png" width="49%" alt="第二张成图，河谷街区住户分布"></a>
</p>

<p align="center">
  <a href="assets/showcase/layout.gif">放大看排版</a> · <a href="assets/screenshots/layout.png">布局静态图</a> · <a href="assets/showcase/district-map.png">街区成图</a> · <a href="docs/quickstart.md#输出-a4-地图">青屿制图教程</a>
</p>

- **纸张与地图框**　选择 A4、A3 和横纵方向，套用底部或侧栏图例。激活地图框调整范围，同步当前视图，旋转、裁剪或锁定范围。
- **地图整饰**　图例可调整列数、图样、标题和间距。图形比例尺与数字比例尺可跟随地图框，指北针支持角度校准。
- **版面设计**　插入标题、图片、标记、图廓、线段、箭头、多边形、数据来源、坐标系和制图日期。按毫米定位，使用对齐、等距分布、等尺寸、分组、锁定、排序与翻转整理元素。
- **保存与输出**　可撤销、重做、保存、复制和重开布局。导出前核对 DPI、背景、JPEG 质量或 TIFF 压缩。

## 空间分析

**17 组，86 个工具。** 在扩展超市安装「空间分析」后，从地图右侧打开工具箱。可以按名称搜索、收藏工具、查看参数帮助，把结果加回地图或另存。

离六块公园边界 300 米内的区域有多大？用所选要素建立缓冲区，融合重叠部分，覆盖约 **2.25 平方千米**。这片范围包括公园和部分河面。要统计其中的居住用地，再与居住图斑相交。

<p align="center">
  <a href="assets/showcase/hillshade.png"><img src="assets/showcase/hillshade.png" width="32%" alt="山体阴影"></a>
  <a href="assets/showcase/slope.png"><img src="assets/showcase/slope.png" width="32%" alt="坡度"></a>
  <a href="assets/showcase/aspect.png"><img src="assets/showcase/aspect.png" width="32%" alt="坡向"></a>
</p>

从左到右为插件用同一幅模拟高程算出的**山体阴影、坡度、坡向**。还可以[查看 160 米间隔的等高线](assets/showcase/contours.png)。

| 工具组 | 功能 |
| --- | --- |
| **邻近分析** (5) | 缓冲区、多环缓冲区、最近要素、邻近表、距离矩阵 |
| **叠加分析** (7) | 裁剪、相交、联合、擦除、标识、更新、对称差 |
| **空间连接** (3) | 空间连接、最近邻连接、空间汇总 |
| **提取分析** (4) | 按属性提取、按位置提取、按范围提取、分割 |
| **几何处理** (6) | 融合、简化、平滑、加密、捕捉、多部件拆分 |
| **几何转换** (5) | 点转线、线转面、面转线、要素转点、顶点提取 |
| **几何构建** (6) | 凸包、最小外接矩形、最小包围圆、凹包、泰森多边形、三角网 |
| **几何计算** (6) | 几何量算、面积、长度、质心、坐标、方位角 |
| **采样分析** (4) | 随机点、沿线采样、规则格网、六边形格网 |
| **数据管理** (5) | 合并、追加、投影转换、按字段排序、字段计算 |
| **拓扑检查** (6) | 查询重复要素、删除重复要素、重叠检查、缝隙检查、无效几何检查、几何修复 |
| **空间统计** (8) | 平均中心、标准距离、标准差椭圆、密度聚类、全局莫兰指数、局部莫兰指数、热点分析、K 均值聚类 |
| **密度分析** (3) | 核密度、点密度、线密度 |
| **空间插值** (3) | 反距离权重插值、自然邻域插值、普通克里金插值 |
| **栅格分析** (5) | 栅格计算器、重分类、掩膜提取、分区统计、重采样 |
| **地形分析** (5) | 坡度、坡向、起伏度、山体阴影、等高线 |
| **水文分析** (5) | 填洼、流向、汇流量、流域划分、河网提取 |

## 网络分析

**6 组，18 个工具。** 直线缓冲区可以跨河，沿路到达对岸得找到桥。考虑速度、单行道和障碍点之后，往返走的路也可能不同。

[![左图为公园缓冲区，右图为独立街区的往返路线](assets/showcase/analysis.svg)](assets/showcase/analysis.svg)

右图使用另一份[街区路网](plugins/NetworkAnalysis/demo/)。两段道路只能向西通行，A 到 B 需要绕行 **1,036.09 米**，B 到 A 可以直行 **769.62 米**。

| 工具组 | 功能 |
| --- | --- |
| **可达性** (3) | 累积机会、重力可达性、两步移动搜索法 |
| **路径分析** (4) | 最短路径、最快路径、途经点路径、备选路径 |
| **路网构建** (4) | 构建路网、路网节点、悬挂端点检查、连通分量 |
| **设施与服务区** (4) | 最近设施、可达路段、等时圈 / 等距圈、OD 成本矩阵 |
| **选址与配送** (2) | 最小总成本选址、最优往返路线 |
| **中断与绕行** (1) | 道路中断影响 |

<p align="center">
  <a href="plugins/SpatialAnalysis/">空间分析源码</a> · <a href="plugins/NetworkAnalysis/">网络分析源码</a> · <a href="plugins/NetworkAnalysis/docs/network-result.png">路径分析实机图</a> · <a href="docs/quickstart.md#空间分析与网络分析">复现两个案例</a>
</p>

## 你的工作习惯

<p align="center">
  <a href="assets/showcase/preferences.gif"><img src="assets/showcase/preferences.gif" width="49%" alt="空间预览、符号、属性表与布局设置"></a>
  <a href="assets/screenshots/set-symbology.png"><img src="assets/screenshots/set-symbology.png" width="49%" alt="点、线、面的默认与点选符号"></a>
</p>

习惯向上滚动缩小地图，或用空格加左键平移？这些都可以在设置里调整。点选方式、默认符号、图层名与别名顺序、数字千分位、表格标题、分页阈值和布局快捷键也可以分别设置。

**本机使用统计**　查看累计和近 7 天的使用天数、启动次数、数据源打开次数、前台时长、常用格式、工作区时长、常用操作和活跃时段。记录可在本机清空。

**存储与维护**　设置默认导出目录，查看和清理图例、注记、预览与符号缓存，调整缓存、配置与日志目录，按需启用诊断或性能日志，查看更新说明并检查版本。

**语言**　跟随系统、简体中文、English、Français、Русский。

<p align="center">
  <a href="assets/screenshots/set-spatialpreview.png">地图偏好</a> · <a href="assets/screenshots/set-attributetable.png">分页设置</a> · <a href="assets/screenshots/set-layout.png">快捷键</a>
</p>

## 让 AI 操作地图

GeoPreviewer 5.0 提供本地 MCP 服务。普通独立会话有 **70 个内置工具**，连接支持 MCP 的客户端后，可以从一个能核对结果的任务开始。

> 打开 Qingyu.geojson，先查字段，按 land-use.json 配色。选出青屿片区的公园，按面积列出编号，缩放到选区并给我看地图。不要修改源文件。

把结果和上面的 6 块公园对照。还可以继续交给客户端完成这些工作。

| 工作 | 可以怎样提要求 |
| --- | --- |
| 数据核查 | 列出每个图层的几何类型、要素数和坐标系，检查指定字段的空值与重复值。 |
| 符号设计 | 保留道路和河流颜色，只调整居住用地的填充与轮廓，先返回预览。 |
| 空间分析 | 用授权的空间分析插件对服务设施做缓冲，融合后与居住地块相交。 |
| 系列制图 | 为几份同结构数据应用相同配色和布局，先检查第一张，再逐张导出。 |

工具还覆盖工作区快照与书签、字段标注、空间查询、地图量测、坐标转换、数据编辑事务与跨插件工作流。默认会话有独立工作区。要操作打开的地图，先在目标窗口启用「MCP 连接当前窗口」。插件调用需另行授权。连接外部模型前，请核对允许分享的属性、路径和截图。

<p align="center">
  <a href="docs/developers.md">连接客户端</a> · <a href="sdk/symbology.md">批量制图</a> · <a href="sdk/workflow.md">工作流</a> · <a href="mcp/">MCP 服务源码</a>
</p>

## 扩展超市与开发者中心

在「设置 → 扩展超市」浏览、收藏和安装插件，也可以打开 `.gpplugin` 或从本地目录安装。核对作者、版本和权限，授权启用后重启。后续可在设置中更新、停用、卸载或打包扩展。

**想让同事一打开地图就能查询常用字段？** 下面的速查面板由两个 JSON 文件定义。[plugin.json](examples/qingyu.lookup/plugin.json) 声明权限和入口，[panel.json](examples/qingyu.lookup/panel.json) 组织控件。表格返回 825 条记录时，地图仍可保留刚才的 6 个选中要素。

[![地图右侧自定义图层速查面板](assets/screenshots/plugin.png)](assets/screenshots/plugin.png)

| 开放项目 | 可以开发什么 |
| --- | --- |
| [插件 SDK](sdk/) | [公共契约](sdk/contracts/)与 [JSON Schema](sdk/schemas/)，注册工具栏、菜单、面板、快捷键与设置 |
| [UI Kit](sdk/ui-kit/) | 28 种控件与可直接修改的声明式模板 |
| [Python](examples/python-worker/) | 脚本、算法和独立计算进程，给[空间分析增加一个工具](examples/spatial-extension/) |
| [.NET](examples/managed/) | 托管控件、地图工具、自定义绘制层与[新数据格式](examples/providers/) |
| [官方插件](plugins/) | 查看空间分析、网络分析的算法、参数和测试 |
| [自动化](mcp/) | 自定义 MCP 工具、事件订阅、插件服务和工作流 |

在仓库根目录使用 .NET 10 SDK 和 PowerShell，即可编译 MCP 服务并校验这个面板。加载实际 GIS 数据需要配套的 5.0 桌面宿主。

~~~powershell
$panel = 'examples/qingyu.lookup'
dotnet run --project mcp -- `
  --plugin validate $panel
~~~

GeoPreviewer 采用部分开源模式。以上自有代码遵循 [MIT](LICENSE)，允许商用、修改与再分发，请保留版权和许可声明。桌面核心保持闭源，品牌、截图、赞助码和第三方资源见[许可范围](NOTICE.md)。

## 大图层性能

[![500 万点首次准备 27.281 秒，返回全幅 0.484 秒](assets/showcase/rendering.svg)](assets/showcase/rendering.svg)

第一次显示整个点图层和放大后返回全图，要等多久？上图比较 5.0 开发期间优化前后的同源构建。使用相同的 500 万个均匀分布的 SHP 点与 QIX 索引，在 1280 × 720 固定视口下交替测试五轮。首次和返回全幅取中位数，计时到后台像素准备完成，排除启动、目录读取与桌面显示。570 帧对照的完整像素和要素数量一致。

| FileGDB 受测操作 | 优化前 | 优化后 |
| --- | ---: | ---: |
| 约 346 万点首次完整显示，中位数 | 6.95 s | 5.57 s |
| 同一图层进程峰值工作集，中位数 | 1.73 GiB | 1.48 GiB |
| 约 19.6 万面三次比例尺切换 | 674 / 318 / 291 ms | 121 / 112 / 132 ms |

[测试范围、计时条件及更多数据](docs/performance.md)

## 获取 GeoPreviewer

**[下载 Windows x64 稳定版 4.3.0](https://github.com/SpDDoggy/GeoPreviewer/releases/tag/v4.3.0-stable.20261109002000)**

首次安装建议选择 `self-contained`。已有对应 .NET 桌面运行时可选 `framework-dependent`。**5.0 尚未发布。** 本页使用虚构的青屿河湾、河谷街区、云岭高程和示例路网演示 5.0 功能。

<p align="center">
  <a href="examples/">示例数据</a> · <a href="https://github.com/SpDDoggy/GeoPreviewer/issues/new/choose">问题与建议</a> · <a href="CONTRIBUTING.md">参与贡献</a> · <a href="SECURITY.md">安全报告</a>
</p>

## 支持 GeoPreviewer

大家好，我是旺财，GeoPreviewer 的开发者。

最初，我只是想让打开一份地理数据库像打开图片一样方便。后来，从核对一行属性，到整理一批成果，再到把地图排好版交给同事，这些每天都要做的小事，一点点变成了今天的 GeoPreviewer。

如果它帮你节省了时间，欢迎请我喝杯咖啡。你的支持会帮助我继续适配数据格式、测试大图层、维护桌面端和开源插件。微信和支付宝都支持单次赞助，金额自定。

一份能重现问题的脱敏样例、一条使用建议，或把 GeoPreviewer 推荐给身边的同事，也都是很实在的帮助。谢谢你！

<p align="center">
  <a href="assets/sponsors/wechat.png"><img src="assets/sponsors/wechat.png" width="164" alt="微信赞赏"></a>　
  <a href="assets/sponsors/alipay.png"><img src="assets/sponsors/alipay.png" width="164" alt="支付宝"></a>
</p>
<p align="center">
  <a href="assets/sponsors/wechat.png">微信赞赏</a>　 · 　<a href="assets/sponsors/alipay.png">支付宝</a>
</p>

<p align="center">
  <a href="docs/sponsor.md">赞助详情</a> · <a href="https://spddoggy.github.io/products/gdb-previewer/">产品主页</a> · <a href="https://github.com/SpDDoggy/GeoPreviewer/releases">历史版本</a> · <a href="README.en.md">English</a>
</p>

### 更多作品

[DEMStudio](https://spddoggy.github.io/products/dem-studio/) · 数字地形可视化与渲染　 / 　[DvStudio](https://spddoggy.github.io/products/dvstudio/) · ArcGIS Pro 扩展工具
