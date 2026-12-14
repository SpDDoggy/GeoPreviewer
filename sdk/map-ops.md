# 地图交互、坐标系统与制图

三组工具都在已连接的桌面窗口中执行。MCP 的工具名前缀为 `geopreviewer_`。插件需要 `layers.read` 和对应的组权限。导出文件另需 data.files 权限。

| MCP | 插件命令和权限 | 操作 |
| --- | --- | --- |
| `geopreviewer_map_interaction` | `map.interaction` | `pick`、`select_point`、`select_box`、`select_polygon`、`measure` |
| `geopreviewer_map_crs` | `map.crs` | `identify`、`transform`、`set` |
| `geopreviewer_map_cartography` | `map.cartography` | `north`、`scale`、`legend`、`grid`、`export_batch` |

调用时使用顶层 `action` 和 `options` 对象。下文每个 JSON 对象对应一次调用。插件指定图层时传 `layer: {path, tableId}`，空间选择也可以使用当前选中图层。MCP 指定图层时传顶层 `source_path` 和 `table_id`。

## 地图交互

`pick` 使用当前视口的物理像素坐标，原点位于地图左上角，向右、向下为正。用 `geopreviewer_get_viewport` 查询像素宽高。返回当前地图坐标 `x`、`y` 和 `crs`。

```json
{"action":"pick","options":{"x":400,"y":300}}
```

空间选择使用可见图层的**源坐标系**，投影不同时先转换。每次选择替换当前选择集，无命中时清空。点选返回距离不超过 `tolerance` 的对象，默认容差为 0，单位与源坐标相同。框选和多边形选择按几何相交判断，包含边界。多边形自动闭合，不允许自相交。候选超过 1,000 个、源几何超过 100,000 个顶点或读取不完整时，请缩小范围后重试。

```json
{"action":"select_point","source_path":"D:\\GIS\\roads.shp","table_id":1,"options":{"x":345000,"y":2850000,"tolerance":2}}
```
```json
{"action":"select_box","source_path":"D:\\GIS\\roads.shp","table_id":1,"options":{"extent":[345000,2850000,345100,2850100]}}
```
```json
{"action":"select_polygon","source_path":"D:\\GIS\\roads.shp","table_id":1,"options":{"points":[[345000,2850000],[345100,2850000],[345100,2850100]]}}
```

`measure` 以输入坐标作平面量测。折线至少两个点，闭合多边形至少三个点，最多 10,000 个点。返回长度和面积，闭合时长度包含闭合边。需要米和平方米时，请先转换到合适的米制投影。

```json
{"action":"measure","options":{"points":[[0,0],[3,0],[3,4]],"closed":true}}
```

## 坐标系统

`identify` 依次使用显式 `crs`、指定图层的源定义或当前地图坐标系。支持 EPSG、ESRI 编号及 WKT。无法可靠识别 EPSG 编号时 `epsg` 为空。

```json
{"action":"identify","options":{"crs":"EPSG:4490"}}
```

`transform` 接受 1 至 10,000 个坐标对，顺序为 X、Y，经纬度输入时经度在前。每个结果带原始序号。

```json
{"action":"transform","options":{"source_crs":"EPSG:4326","target_crs":"EPSG:3857","points":[[110,30],[111,31]]}}
```

`set` 调整当前地图的显示投影，保留源文件。传 `auto` 恢复自动选择。切换前确保图层具有完整的原始坐标范围。

```json
{"action":"set","options":{"target_crs":"EPSG:3857"}}
```

## 地图制图

先创建或打开布局。使用 `north`、`scale`、`legend` 编辑现有指北针、比例尺、图例。默认显示，传 `visible:false` 隐藏。位置和尺寸在纸面上以毫米计，原点为左上角。图例可传 `legend_title` 和与条目一一对应的 `legend_labels`。布局编辑后可用 `geopreviewer_save_layout` 保存。

```json
{"action":"north","options":{"visible":true,"x_mm":15,"y_mm":20}}
```
```json
{"action":"scale","options":{"visible":true}}
```
```json
{"action":"legend","options":{"legend_title":"用地类型"}}
```

`grid` 在无旋转的矩形地图框上生成静态等分格网，每条线都是可编辑的布局对象。行、列分别为 1 至 32，至少有一条内部线。默认 4 × 4。重复调用替换上次生成的线，传 `visible:false` 移除。调整地图框位置或大小后重新生成。该格网按纸面位置等分，无经纬度标注。

```json
{"action":"grid","options":{"columns":6,"rows":4}}
```

`export_batch` 按顺序导出 1 至 32 个文件。可选 `layout_id`，省略时使用当前布局。切换前保存布局。文件路径必须唯一且尚不存在。支持 PNG、JPEG、TIFF、BMP，分辨率可选 96、150、300、600 DPI，默认 300。透明背景仅支持 PNG、TIFF。单文件导出也可直接传顶层 `output_path`。导出中断时保留已写成的文件。

```json
{"action":"export_batch","options":{"items":[{"output_path":"D:\\GIS\\preview.png","dpi":96},{"output_path":"D:\\GIS\\print.tif","dpi":300}]}}
```
