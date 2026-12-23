[GeoPreviewer](../README.zh-CN.md)　/　5.0　/　开发者指南

# MCP 查询与图层面板

想把几步重复操作交给 AI，可以连接本地 MCP 服务。想让同事每次打开地图都能使用相同的查询界面，可以写一个声明式插件。下面两条路径使用同一份 [青屿河湾数据](../examples/Qingyu.geojson)。

[编译开源 MCP 服务](../mcp/)　·　[SDK](../sdk/)　·　[UI Kit](../sdk/ui-kit/)　·　[开发示例](../examples/)

## 连接 MCP

以下命令使用 5.0 Windows 安装目录中的程序。请在安装根目录打开 PowerShell。

```powershell
$exe = '.\app\GeoPreviewer.Mcp.exe'
$gp = (Resolve-Path $exe).Path
& $gp --describe
& $gp --print-config generic
```

把打印出的服务配置合并到客户端的 MCP 设置中。若客户端支持单独填写，选择本地 stdio，将启动命令设为 `$gp` 指向的完整路径，参数留空。重连后先调用 `geopreviewer_get_capabilities` 和 `geopreviewer_get_state`。

普通会话有独立工作区。要操作已有窗口，在目标窗口的「设置 → 常规」中勾选「MCP 连接当前窗口」，启动参数改为 `--attach`，确认目标窗口后再操作。结束时关闭该开关。AI 客户端如何处理工具返回的属性与截图取决于客户端配置，请使用允许共享的数据。

### 在独立会话中查找公园

可以把下面的要求交给已连接的客户端，将文件路径换成自己保存的位置。

> 打开本地 Qingyu.geojson，先确认图层、坐标系和字段。按“用地”分类，读取 land-use.json 作为样式。选出片区为青屿、用地为公园的面，列出编号和公顷数，缩放到选区并截图。不要改动源文件。

如果逐步调用工具，按以下顺序传参。每一步都使用实际读取的图层编号。

| 工具 | 关键参数 |
| --- | --- |
| `geopreviewer_inspect_source` | `path` 为文件绝对路径，`include_fields` 为 true |
| `geopreviewer_open_source` | 同一 `path` |
| `geopreviewer_set_layer_visibility` | `source_path`、`table_id`、`visible: true` |
| `geopreviewer_apply_symbology` | 同一图层，`style` 为[配色文件](../examples/land-use.json)内的 JSON 对象 |
| `geopreviewer_select_by_sql` | 同一图层，`where` 使用下面的条件 |
| `geopreviewer_zoom_to_selection` | 空对象 `{}` |
| `geopreviewer_capture_window` | 空对象 `{}` |

```sql
"片区" = '青屿' AND "用地" = '公园'
```

选择结果应为 6 个要素。要返回记录内容，可调用 `geopreviewer_query_attributes`，使用同一图层和条件，指定 `fields` 为 `["编号","公顷"]`。

## 图层速查面板

[plugin.json](../examples/qingyu.lookup/plugin.json) 定义右侧面板、图层菜单和权限。[panel.json](../examples/qingyu.lookup/panel.json) 绑定图层、查询条件、结果表格与已选数量。示例只读取图层、选区和属性，不包含脚本或 DLL。

[![青屿查询面板，结果表返回 825 条记录，当前地图选中 6 个要素](../assets/screenshots/plugin.png)](../assets/screenshots/plugin.png)

**查询结果与地图选区分别计数。** 示例中未填写筛选条件，所以面板查到全部 825 条记录。地图中仍选中 6 块公园。

### 本地校验

将示例的两个 JSON 文件放在同一目录，目录名保持为 `qingyu.lookup`。在公开仓库根目录打开 PowerShell，运行下面的命令。在新窗口中运行时需先设置 `$gp` 为安装目录中 MCP 程序的绝对路径。

```powershell
$work = "$PWD\examples"
$panel = "$work\qingyu.lookup"
& $gp --plugin capabilities
& $gp --plugin validate $panel
```

### 预览面板

在客户端新建一个独立的开发会话。启动命令仍为 `$gp` 的实际路径，参数依次为 `--plugin-workspace` 和 `$work` 的完整路径。打开青屿数据并显示图层后，将下面四个对象依次作为 `geopreviewer_plugin_dev` 的参数。

```json
{
  "action": "validate",
  "id": "qingyu.lookup"
}
```

```json
{
  "action": "reload",
  "id": "qingyu.lookup"
}
```

```json
{
  "action": "test",
  "id": "qingyu.lookup",
  "panel": "inspector"
}
```

```json
{
  "action": "test",
  "id": "qingyu.lookup",
  "panel": "inspector",
  "command": "table.query"
}
```

最后一步返回 `total_rows` 和记录。修改面板后重新校验、加载即可，无需替换主程序文件。

## 继续开发

- **声明式界面**　运行 `& $gp --plugin sdk catalog` 查看控件，运行 `& $gp --plugin sdk actions` 查看宿主命令和权限。
- **Python Worker**　随包的 `resources\plugin-sdk\examples\python-worker` 包含独立计算示例，适合较长的分析任务。
- **托管扩展**　可通过 .NET 扩展控件与数据提供者。开发资料放在安装目录的 `resources\plugin-sdk`。
- **调用分析插件**　桌面启用和 MCP 授权分开管理。确认插件来源、权限后，在普通独立会话重新连接。异步工具返回任务编号后，用 `geopreviewer_plugin_job` 查询，状态为 `succeeded` 时读取结果。

[青屿河湾教程](quickstart.md)　·　[空间分析](../plugins/SpatialAnalysis)　·　[网络分析](../plugins/NetworkAnalysis)
