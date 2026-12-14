[GeoPreviewer](../README.md)　/　5.0 功能预览　/　青屿河湾

# 把一份用地数据做成专题地图

[下载 Qingyu.geojson](https://github.com/SpDDoggy/GeoPreviewer/raw/refs/heads/main/examples/Qingyu.geojson)　·　[查看八类配色](../examples/land-use.json)　·　[查看制图成果](../assets/readme/qingyu-map.png)

青屿河湾是虚构的教学样例。文件使用 WGS 84 经纬度，包含 **825 个面要素**。编号、片区和用地均为示例属性，不对应真实地籍或规划资料。以下操作使用 GeoPreviewer 5.0。

## 打开河湾

1. 将 `Qingyu.geojson` 拖入工作台，勾选左侧的「青屿河湾」。GeoJSON 属性以只读方式打开，不影响查询和选择。
2. 关闭底图，在地图上方选择 `WGS 84 / UTM zone 51N`（EPSG:32651）。地图以米显示，原文件仍然保留经纬度。
3. 打开图层的符号设置，按「用地」字段做唯一值分类。用蓝色表示水域，绿色表示公园和林地。若通过 MCP 设置配色，把 [land-use.json](../examples/land-use.json) 的内容作为 `style` 参数传入。

[![青屿河湾的用地分类与地图视图](../assets/readme/wide.png)](../assets/readme/wide.png)

## 找出六块公园

右键图层打开属性表。使用新建选择，查询范围选全部记录，再输入条件。

```sql
"片区" = '青屿' AND "用地" = '公园'
```

缩放到所选要素。公园保留绿色，其余地块变成灰色。右侧共同属性应显示「青屿」和「公园」。

[![六块公园及其共同属性](../assets/readme/close.png)](../assets/readme/close.png)

| 编号 | 面积（公顷） | 编号 | 面积（公顷） |
| --- | ---: | --- | ---: |
| QY-0051 | 6.84 | QY-0093 | 2.42 |
| QY-0082 | 3.17 | QY-0097 | 1.24 |
| QY-0092 | 2.43 | QY-0103 | 0.41 |

按表中「公顷」字段求和，合计 **16.51 公顷**。要定位最大的一块，可以用 `"编号" = 'QY-0051'` 重新选择，并[对照单个图斑的属性](../assets/readme/one.png)。

## 空间分析与网络分析

在「设置 → 扩展超市」中按需安装对应插件，核对发布者和权限，启用后重启。两个例子分别使用河湾地块和街区路网。

![公园缓冲区与单行道路绕行](../assets/readme/analysis.svg)

### 公园周边 300 米

在[空间分析](https://github.com/SpDDoggy/GPPlugins-official-SpatialAnalysis)中打开「缓冲区」。重新按片区和用地选择 6 块公园，用所选要素作为输入，距离填 `300`，单位选「米」，启用融合。

输出为一个多部件面，包含两片不相连的区域。按 WGS 84 椭球计算，融合后约 **2.25 平方千米**，包括公园本身以及缓冲范围内的水面。若只想了解周边的居住用地，可用缓冲区与居住图斑做相交。

### 同一条街，往返为何不同

从[网络分析的示例目录](https://github.com/SpDDoggy/GPPlugins-official-NetworkAnalysis/tree/main/demo)打开「街区路网」「出发地」「目的地」三个 GeoJSON。它们是独立的路网示例，与青屿的地块没有空间对应关系。

在「网络分析 → 路径分析 → 最短路径」指定道路、起点和终点。方向字段选 `direction`，速度字段选 `speed`，交换起终点再算一次。查看输出的 `meters` 字段。

| 方向 | 最短路径 | 通行条件 |
| --- | ---: | --- |
| A → B | 1,036.09 米 | 向东需要绕开两段单行道 |
| B → A | 769.62 米 | 向西可以直行 |

## 输出 A4 地图

回到青屿河湾，清除选择，只显示用地层。切换至「布局」，建立横向 A4 图纸。将地图放在左侧，右侧分别放置指北针、八类用地图例和数字比例尺。

![GeoPreviewer 布局编辑器](../assets/readme/layout.png)

示例地图框为 237 × 157 毫米，采用等比裁切。以 1∶40,000 输出时，框内范围约为 9.48 × 6.28 千米。保存布局，选择 PNG、150 DPI，导出整页。按原尺寸打印可保留数字比例尺。

[![青屿河湾用地分布图](../assets/readme/qingyu-map.png)](../assets/readme/qingyu-map.png)

[返回主页](../README.md)　·　[格式与导出](formats.md)　·　[用 MCP 完成同一项查询](developers.md)
