# GeoPreviewer 5 宿主操作

[十二组操作索引](host-ops.md) · [图层与标注](scene-ops.md) · [数据处理](data-ops.md) · [交互与制图](map-ops.md)

在 permissions 中声明与 command 同名的权限。图层命令还需 layers.read。声明式按钮读取同一面板中各输入控件的 bind，托管插件通过 InvokeAsync 传入相同键名的对象。layer 可由 layerPicker 提供，值包含 path 和 tableId。未提供时采用图层菜单目标或当前目录选中节点。宿主只处理当前工作区中的图层。命令固定目标后再开始异步操作。

## 图层和属性

| command | 输入 | 行为 |
|---|---|---|
| layer.schema | layer | 查询 fields、field_count、row_count、spatial_reference |
| table.query | layer，选填 field、where、offset、limit | 属性分页，offset 从 0 开始，limit 默认 100，最大 1000 |
| table.summary | layer、field，选填 where | 查询字段统计 |
| table.open | layer | 打开属性表 |
| map.zoom | layer | 缩放至该图层 |
| layer.visibility | layer、visible 布尔值 | 调整图层显隐 |
| layer.opacity | layer、opacity 数值 | 调整当前地图的要素图层整体不透明度，范围 0 至 1 |
| layer.styleRead | layer | 读取当前图层符号 |
| layer.styleApply | layer, style | 应用符号 JSON，格式同 geopreviewer_apply_symbology 的 style |
| layer.symbology | layer，可选 style | 不传样式打开编辑器，传入样式直接应用 |
| layer.styleSchema | 无 | 读取样式参数，不需要 layers.read |
| layer.styleAnalyze | layer，可选 field | 分析图层样式 |
| layer.stylePreview | layer、style | 返回 image_base64 和 style，随后恢复 |
| layer.stylePatch | layer、style | 局部修改样式 |
| layer.styleRestore | layer，可选 redo | 撤销当前插件在本窗口的最近一次样式修改，redo 为 true 时重做 |
| selection.set | layer、ids | 按对象 ID 选择，空数组清空 |
| selection.sql | layer、where | 使用现有属性筛选表达式选择 |
| geometry.source | layer、ids | 通过源选择读取器获取二维几何和源坐标系，1 至 1000 个对象，不超过 10 万个顶点 |
| geometry.query | layer、extent | 源坐标系下的矩形查询，按返回的 match_mode 区分包围盒相交和索引候选 |
| geometry.measure | layer、ids | 用源几何逐一测量面积、长度和质心 |
| geometry.intersects | layer、ids、extent | 在给定 ID 集合中按源几何精确筛选与矩形相交的要素，包含边界接触 |
| raster.statistics | layer，选填 band、window | 读取本地 TIFF 的原始波段像素并计算统计值 |
| raster.calculate | layer、formula，选填 band、otherBand、window | 在同一 TIFF 内逐像素计算双波段公式并统计结果 |
| export.kml | layer、output，选填 selected | 内置支持的格式可导出至新的绝对 KML 或 KMZ 路径。仅导出选中项时还需 selection.read |

ids 和 extent 可用文本框传入 JSON 数组。extent 顺序为 minX、minY、maxX、maxY。数据提供者需实现对应读取能力。

## 空间分析

geometry.measure、geometry.intersects 与 geometry.source 共用读取限制。坐标系取源数据的 crs。返回 ids、count、records，每行包含 id、type、area、length、centroid_x、centroid_y。按二维平面计算，面积为源单位的平方，长度为源单位，面长度包含内环周长。地理坐标系结果为度及平方度。需要米制量算时使用投影数据。空几何、无效多边形或缺失对象会报告错误。

例如传入 {"ids":[0,1],"extent":[115,39,117,41]} 对两个对象做相交测试。可先调用 geometry.query 获取候选，注意其 is_complete、has_more 和 match_mode，精确测试只覆盖实际传入的 ids。

## 栅格计算

支持本地 .tif 和 .tiff，使用第一幅图的原始像素，数据类型为有符号或无符号 8、16、32 位整数及 32、64 位浮点数。支持左上原点的条带与瓦片，单个解码块上限为 64 MiB。忽略显示拉伸、调色板、比例偏移和外部掩膜。不会写入栅格文件。

- band 从 1 开始，默认 1。otherBand 默认 2。window 为 [列起点,行起点,宽度,高度]，起点从 0 开始，省略时扫描完整影像。
- formula 可为 sum、difference、product、ratio、normalizedDifference。A 为 band，B 为 otherBand。依次计算 A+B、A−B、A×B、A/B、(A−B)/(A+B)。
- 返回 count、excluded、minimum、maximum、mean 和总体标准差 stddev。两个参与计算的波段中任意一个为内嵌 GDAL_NODATA、非有限数，或运算结果非有限时，该像素计入 excluded。全部排除时统计值为 null。窗口最多 1000 个像素时，records 提供有效像素的 row、column 和 value。更大窗口仅返回统计，statistics_only 为 true。

例如用 {"band":4,"otherBand":3,"formula":"normalizedDifference","window":[0,0,20,20]} 计算左上角 400 个像素。波段号根据实际数据选择。

## 地图与布局

以下操作无需 layers.read。

| command | 输入 | 行为 |
|---|---|---|
| map.zoomSelection | 无 | 缩放至当前选择 |
| map.pan | dx、dy | 按屏幕像素平移 |
| map.scale | denominator | 按正比例尺分母设置视图 |
| viewport.get | 无 | 读取 extent、crs、width、height |
| viewport.set | extent | 按地图坐标系设置 [minX,minY,maxX,maxY] |
| viewport.zoom | factor | 按正数倍缩放，2 为放大一倍 |
| basemap.list | 无 | 列出预设与可用 id |
| basemap.get | 可选 id | 读取指定预设或已添加的底图 |
| basemap.set、map.basemap | id，可选 visible、opacity | 不传 visible 时独占切换，传入时只修改指定层。opacity 范围为 0 到 1 |
| geometry.transform | source、target、x、y | 二维坐标转换，例如 EPSG:4326 到 EPSG:3857 |
| geometry.transformBatch | source、target、points | 按数组顺序批量投影 1 到 10000 对坐标，如 [[116,40],[117,39]]。records 含 index、x、y，任一输入无效时整体报错 |
| layout.inspect | 无 | 返回布局 records、active_id、当前布局的 elements。元素位置和大小以毫米表示，包含 visible 和 locked |
| layout.open | id | 在布局模式按 layout.inspect 返回的记录 id 切换，沿用宿主切换和取消逻辑 |
| layout.create | name | 在布局模式新建 A4 纵向布局，沿用未保存更改确认 |
| layout.save | 无 | 在布局模式保存当前布局 |

## 读取结果

按钮完成后可通过 result. 加返回字段名绑定控件。查询返回 rows，元素包含 object_id、values。声明式面板另有 result.records，将 values 展开为表格。使用完整数据时要检查 total_rows、has_more 和分页范围。

```json
{
  "children": [
    {"type":"layerPicker","label":"图层","bind":"layer"},
    {"type":"number","label":"起始行","bind":"offset"},
    {"type":"button","text":"读取属性","command":"table.query"},
    {"type":"progress"},
    {"type":"dataGrid","bind":"result.records"}
  ]
}
```

自定义命令按钮可声明 fetch 先执行只读操作，如 `{"type":"button","text":"统计","command":"count","fetch":"table.query"}`。宿主将原始结果放在请求对象的 data 字段内。fetch 同样需要相应权限。切换输入或关闭面板后旧结果失效。

## Agent 验证

用 capabilities 的 readCommands 查询可测试的只读操作。先打开数据并在需要时使用 set_layer_visibility 显示图层。执行 reload 后调用 geopreviewer_plugin_dev，示例参数为 `{"action":"test","id":"example.layers","panel":"inspector","command":"table.query"}`。测试只接受面板已有的只读命令，读取当前表单值并返回结果字段。需要校验表格和图形时调用 capture_window。

## 地图联动

使用 SDK 的 commands 和 readCommands 检查宿主能力。旧版宿主不认识新增权限，发布前请确认最低宿主版本。已有插件沿用 API 1，无需升级清单。下列示例每行分别传给托管面板的 InvokeAsync，声明式按钮使用同名 command 与表单输入。

| 命令 | 参数 |
|---|---|
| layer.symbology | `{"style":{"fill":"transparent","stroke":"#00FFFF","strokeWidth":2}}` |
| basemap.set | `{"id":"builtin:esri-imagery","opacity":0.8}` |
| viewport.set | `{"extent":[100,20,110,30]}` |

底图命令返回 enabled、active_ids 和 layers。按 basemap.list 返回的实际 id 建立年份到预设的映射，选择年份时调用 basemap.set。map.basemap 是别名，权限也使用调用时的名称。单层叠加使用 visible=true，隐藏使用 false。命令更新当前画布，保存设置时可保留更改。

### 视口事件

声明 viewport.get 后，面板快照增加 viewport.extent、viewport.crs、viewport.width、viewport.height 四个平铺键。范围单位随地图坐标系，宽高为像素。地图不可用时范围为 null，先判断范围再查询。声明式控件可直接绑定，例如 `{"type":"value","bind":"viewport.extent"}`。

C# 面板订阅 ContextChanged 并检查 event 是否为 viewport.changed。Python 插件需同时声明 script.run 和 viewport.get，并在 contributes.panels 中的地图面板加入 `"onViewportChanged":true`。地图停止移动约 250 毫秒后，脚本收到 command 为 viewport.changed 的请求，在 context 中读取上述键。连续变化会合并，隐藏面板后停止监听。以下是脚本处理分支，返回值可绑定到 result.bounds。

```python
if request["command"] == "viewport.changed":
    bounds = request["context"].get("viewport.extent")
    print(json.dumps({"bounds": ", ".join(map(str, bounds)) if bounds else ""}))
```
