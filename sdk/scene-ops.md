# 图层、工作空间与标注

| MCP 工具 | 插件命令 | 操作 |
|---|---|---|
| `geopreviewer_layer_manage` | `layer.manage` | 图层列表、分组、排序、改名、复制、移除、批量更新 |
| `geopreviewer_workspace_manage` | `workspace.manage` | 场景快照、保存、恢复、书签 |
| `geopreviewer_label_manage` | `label.manage` | 查看、应用、清除字段标注 |

插件在 `permissions` 中声明相应命令和 `layers.read`。读写场景文件时另声明 `data.files`。MCP 单图层调用使用 `source_path` 和 `table_id`。插件单图层调用用 `layer` 传入 `layerPicker` 的值，如 `{"path":"D:\\GIS\\demo.gdb","tableId":3}`。两种接口共用 `action` 和 `options`。

## 图层管理

`list` 返回当前数据源中的空间图层，按从底到顶的绘制顺序排列。读取 `layers` 中的 `source_path`、`table_id` 和 `instance_id` 定位图层。原图层的 `instance_id` 为空字符串。副本另有独立的标识、显示名、分组和可见性，同一数据表共用几何、符号与选择集，同时显示多个副本时只绘制一次。

| action | options |
|---|---|
| `rename` | `name` 为目录显示名，保留数据表原名 |
| `group` | `name` 为当前数据源下的组名。空字符串恢复原目录 |
| `copy` | 可用 `name` 指定副本名 |
| `remove` | 从当前场景移除，保留源文件 |
| `sort` | `by` 可取 `default`、`name`、`type`、`count`，可加 `descending`。此方式只调整目录排序 |
| `sort` | 指定图层和 `index` 修改绘制顺序，0 为底层。插件可用 `layer` 或当前选中图层 |
| `batch` | `items` 为修改数组。先校验全部图层，再统一应用 |

对副本操作时，在 `options` 内填入 `instance_id`。批量操作按项填写标识，可同时修改可见性、显示名与分组。

```json
{
  "action": "batch",
  "options": {
    "items": [
      {"source_path":"D:\\GIS\\demo.gdb","table_id":3,"group":"水系","name":"主河道","visible":true},
      {"source_path":"D:\\GIS\\demo.gdb","table_id":4,"group":"水系","visible":false}
    ]
  }
}
```

## 工作空间

`snapshot` 返回结构化场景，包含数据源路径、空间图层及其绘制顺序、分组与显隐、当前底图和不透明度、要素整体不透明度、地图视口与可见图层的标注样式。场景不包含源数据、完整符号库、服务密钥或要素文本。

- `save`、`restore` 使用 `options.name` 在当前窗口保存或恢复场景。
- `bookmark` 保存当前视口，`goto` 跳转至同坐标系的书签。两者使用 `options.name`。
- `list` 列出本窗口的场景和书签。两者共用名称空间，同名保存将更新已有条目。`remove` 按名称移除内存条目。
- 关闭窗口后内存条目失效。跨会话使用时，`save` 和 `restore` 改用顶层 `output_path`，值为绝对路径。保存只新建 JSON 文件。恢复前打开相同的数据源，并确认坐标系、底图和图层仍可用。

```json
{"action":"save","output_path":"D:\\GIS\\河道巡查.json"}
```

```json
{"action":"goto","options":{"name":"上游入口"}}
```

## 标注系统

先在主画布显示图层，再调用 `set`。下例使用插件命令 `label.manage`。

```json
{
  "action":"set",
  "layer":{"path":"D:\\GIS\\demo.gdb","tableId":3},
  "options":{
    "field":"NAME",
    "font":"Microsoft YaHei UI",
    "size":14,
    "color":"#14599C",
    "position":"top",
    "avoid_overlap":true
  }
}
```

`field` 是实际字段名。字号范围为 4 至 120，默认 12。位置可以是 `center`、`top`、`bottom`、`left`、`right`。默认居中并避让已绘制的字段标注。点、线、面分别使用点位、线中点和面质心定位。缩放或平移后重新计算屏幕位置和避让。

`get` 返回标注样式和锚点数量，`clear` 清除当前图层的字段标注。单层上限为 10,000 条记录，数据源需支持按对象 ID 读取几何。空值不生成标注。切换坐标系或更换数据版本后请重新应用样式。
