# GeoPreviewer 符号与批量制图

通过 MCP 工具 geopreviewer_get_symbology_schema 获取当前版本的字段、枚举和示例。以下工具名都加 geopreviewer_ 前缀。

## 选择目标

1. 用 inspect_source 读取图层清单，保留 source_path 和实际 table_id。不要猜测图层编号。
2. 用 analyze_symbology 读取字段，指定 field 可统计频数和数值分布。用 list_color_schemes 查看色带 ID。
3. 用 open_source 加载数据，必要时用 set_layer_visibility 显示图层。get_symbology 返回当前 style。独立 MCP 在隔离会话中运行，连接现有窗口时应用操作会保存到用户配置。

## 设计与修改

preview_symbology、apply_symbology 和 patch_symbology 共用 source_path、table_id 和 style。预览返回当前视口 PNG，随后自动恢复。应用前检查分类字段、范围和图例。修改后用 get_symbology 读回，并用 capture_viewport 检查地图。restore_symbology 撤销此会话中该图层的最近一次操作，redo 为 true 时重做。手动编辑后需重新读取。

| 目标 | style |
| --- | --- |
| 面状符号 | {"single":true,"color":"#659C72","outline":"#FFFFFF","width":0.6,"opacity":0.8} |
| 点径 | {"size":9} |
| 线条 | {"color":"#91463B","width":2} |
| 自动分类 | {"field":"AREA","method":"NaturalBreaks","classes":5,"scheme":"gp.science.viridis"} |
| 唯一值 | {"field":"DLMC","method":"UniqueValue","scheme":"gp.land.cover"} |
| 手工匹配 | {"field":"DLMC","values":["林地","水域"],"colors":["#438252","#477FB8"]} |
| 分级 | {"field":"POP","breaks":[0,10,50,100],"colors":["#DEEAF7","#6CA2CE","#305D91"]} |
| 第一条规则 | {"ruleIndex":0,"color":"#CA6442"} |
| 地形 | {"mode":"Pseudocolor","stretch":"PercentClip","clipPercent":2,"colorRamp":"Terrain","classCount":8,"relief":0.3} |

自动分级还支持 Quantile、EqualInterval、StandardDeviation。分类可使用 reverse 反转配色。自动唯一值按类别顺序配色，有明确语义时请用手工匹配。手工分级按左闭右开处理，最后一档包括上限。栅格波段从 1 开始，classCount 为 0 时显示连续色带。阴影用于显示。

完整矢量样式使用 {"spec": ...}，内容遵循 nativeVectorSpec，几何类型须与目标一致。导入的 ArcGIS 样式请使用局部修改。save_symbol 接收源、图层编号和 name。使用 list_symbols 检索已保存的符号，通过 {"symbolName":"名称"} 应用。export_style 返回可保存的 prestyle 文本或栅格 JSON。

## 批量操作

apply_symbology_batch 对已加载图层执行批量应用，目标不可重复。render_map_batch 在独立会话中自动追加数据源，为每个任务单独缩放并输出一张不含底图的 PNG，允许同一图层比较不同方案。返回 maps 数组包含本地文件路径。两者接受 1 至 32 个 jobs，可选 timeout_ms 上限 120000。示例请求如下。

```json
{"jobs":[
  {"source_path":"D:/GIS/test.gdb","table_id":3,"style":{"single":true,"color":"#319269"}},
  {"source_path":"D:/GIS/test.gdb","table_id":5,"style":{"field":"POP","method":"Quantile","classes":5}}
]}
```

## 插件

声明 layers.read 和对应动作权限。layer.styleRead 读取当前图层符号，layer.styleApply 接收 style 对象或 JSON 字符串。layer.symbology 省略 style 时打开手动编辑窗口，传入 style 时直接应用。

## 快捷样式

面图层亮色空心边框可传 `{"style":{"fill":"transparent","stroke":"#00FFFF","strokeWidth":2}}`。MCP 的 preview_symbology、apply_symbology、patch_symbology 还需传 source_path 和 table_id。插件使用当前图层或指定 layer。

fill 设置点面填充，stroke 设置点面轮廓或线色，颜色使用 #RRGGBB 或 transparent。strokeWidth 范围为 0 到 100。点面填充和线条使用 opacity，点面边线使用 outlineOpacity。保留旧参数，同一属性只用一种写法。插件动作详见[宿主操作](actions.md)。
