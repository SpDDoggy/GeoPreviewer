# 声明式面板控件

`panel.schema.json` 描述控件结构。每个面板共用一组输入键。即使控件放在不同页签或弹窗中，输入控件的 `bind` 也要唯一。未声明新控件时，宿主不会为面板创建对应的视图或地图订阅。

## 输入与分组

| type | 必填项 | 行为 |
|---|---|---|
| `filePicker` | bind | 用系统选择器选择一个本地文件，返回路径。取消保留此前的值。text 指定按钮名。 |
| `colorPicker` | bind | 打开宿主颜色选择器，返回 `#RRGGBB`。text 可指定初始颜色，默认 `#0063D1`。 |
| `tabs` | children | 子节点均为带 label 的 group，每组呈现为一个页签。 |
| `dialog` | text、children | text 为按钮名称和窗口标题，children 共享该面板的输入和结果。关窗保留输入。 |

```json
{
  "children": [
    {"type":"filePicker","label":"源文件","bind":"file"},
    {"type":"dialog","text":"样式","children":[
      {"type":"colorPicker","label":"填充色","bind":"fill","text":"#0078D4"}
    ]},
    {"type":"button","command":"summarize","text":"统计","variant":"primary"},
    {"type":"progress"},
    {"type":"tabs","children":[
      {"type":"group","label":"数据","children":[{"type":"dataGrid","bind":"result.rows"}]},
      {"type":"group","label":"分布","children":[{"type":"chart","bind":"result.bars"}]},
      {"type":"group","label":"分类","children":[{"type":"treeView","bind":"result.nodes"}]}
    ]},
    {"type":"mapOverlay","label":"显示标记","bind":"result.markers"}
  ]
}
```

以上自定义命令需要在清单声明脚本和 `script.run`，或声明托管程序集与 `managed.run`。显示地图标记还需 `map.overlay`。

## 结果

通过 `result.<键名>` 绑定命令返回的数据。以下为上例对应的 Python 标准输出。

```json
{
  "rows": [{"分区":"甲","总数":12},{"分区":"乙","总数":18}],
  "bars": [{"label":"甲","value":12},{"label":"乙","value":18}],
  "nodes": [{"label":"分区","children":[{"label":"甲"},{"label":"乙"}]}],
  "markers": [{"type":"point","coordinates":[{"x":116.2,"y":39.8}]}]
}
```

| type | 数据格式 |
|---|---|
| `dataGrid` | 只读对象数组，按键首次出现顺序排列各列。最多 2,000 行、64 列。 |
| `chart` | 最多 128 个包含 label 和有限数值 value 的对象，水平条形图支持正负值。 |
| `treeView` | 节点数组，每个节点有 label 和可选 children。合计最多 512 个节点。 |
| `progress` | 无 bind 时在命令运行中显示不确定进度。绑定结果时显示返回的 0 至 100 数值。 |
| `mapOverlay` | 图形数组，每项含 type 和 coordinates。point 需 1 个点，line 至少 2 个点，polygon 至少 3 个点。每个点包含数值 x、y。label 为显隐复选框名称。 |

坐标必须已经处于当前地图的显示坐标系，示例经纬度仅适用于地图显示坐标系为经纬度时。叠加图形仅供预览，不会进入源数据、要素选择或缓存。修改面板输入、改变选择或关闭面板时撤销临时结果。

## 自适应输入

[控件目录](ui-kit/catalog.json) 的 example 可复制到 children 数组。以下输入控件均须指定唯一的 bind。自定义命令在 values 中读取绑定值。[属性筛查模板](ui-kit/adaptive/panel.json) 可在开发工作区直接加载。

| type | 声明 | 输入值 |
|---|---|---|
| editableGrid | options 为 1 至 16 个不重复的列名 | 最多 128 行，按列名存储字符串的对象数组。初始一行，可增删，编辑不会修改数据源。 |
| multiSelect | options 为 1 至 128 个不重复的选项 | 按声明顺序返回选中的字符串数组。 |
| dateTimePicker | text 可选，例如 2026-12-01T08:30，默认当天零点 | 本地时间字符串，精确到分钟。 |
| slider | min、max、step 默认分别为 0、100、1，text 可指定初始数字字符串 | 数字。 |
| folderPicker | text 可指定按钮名 | 本地目录绝对路径，未选择时为 null。 |
| colorRampPicker | 使用宿主多色色带目录 | 包含 id、name 和 colors 的对象，colors 为色值数组。 |
| sqlEditor | layer 可指向前面的 layerPicker，例如 "$layer"，text 可设置初始条件 | WHERE 后面的表达式。绑定 where 即可与 table.query、selection.sql 等命令配合。插入字段需要图层选择器和 layers.read。 |
| crsPicker | 采用宿主坐标系目录和搜索框 | 例如 EPSG:4326。配合 geometry.transform 时绑定 source 或 target。 |
| symbolPicker | geometry 可选 point、polyline、polygon，默认 polygon | 使用宿主符号编辑器，返回 geometry、strokeColor、fillColor、strokeWidth、pointSize、layers。 |

## 条件与事件

任意控件或组可设置 visibleWhen 控制显示，enabledWhen 控制启用。每个条件对象内的各字段须同时满足。面板打开期间，图层、选择、预览模式、面板宽度和输入变化会触发重新判断。隐藏或禁用控件保留值并参与提交。条件只影响界面，命令仍须单独声明权限。

```json
{
  "children": [
    {"type":"checkbox","bind":"advanced","label":"高级选项"},
    {"type":"sqlEditor","bind":"where","visibleWhen":{"input":"advanced","is":true}},
    {"type":"button","command":"table.query","text":"查询","enabledWhen":{"mode":"map","permission":"table.query","minWidth":240}}
  ]
}
```

| 条件字段 | 约定 |
|---|---|
| mode | map 或 layout。 |
| geometry | 当前目标图层的 point、polyline、polygon、raster 或 table 类型，需 layers.read。 |
| hasCrs | 当前预览图层是否有非空的源坐标系元数据，需 layers.read。 |
| hasSelection | 是否有选中要素，需 selection.read。 |
| permission | 本插件 permissions 中是否已声明该权限。 |
| minWidth、maxWidth | 面板宽度区间，含边界，使用逻辑像素。 |
| input、is | 引用前置输入的 bind 并比较值。checkbox 用布尔值，number、slider 用数字，multiSelect 判断是否包含指定字符串，其余文本型输入按字符串精确匹配。 |
