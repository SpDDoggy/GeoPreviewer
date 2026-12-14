# GeoPreviewer UI Kit · API 1

[starter](starter/) 是可直接复制的只读属性面板。[gallery](gallery/) 在同一面板中组合首批 19 种控件，使用 Python 3 标准库统计真实数据。[adaptive](adaptive/) 演示表单联动、SQL 筛选与另外 9 种输入控件。查询按钮只使用图层和 SQL 条件。高级选项演示可复用输入，接入自定义命令后可从 values 读取。[catalog.json](catalog.json) 提供全部 28 种控件的实例。

## 首次预览

从安装版的 Windows 注册表读取位置。在 PowerShell 中复制模板至新的独立工作区。

```powershell
$gp = Get-ItemProperty 'HKCU:\Software\GeoPreviewer\Mcp','HKLM:\Software\GeoPreviewer\Mcp' -ErrorAction SilentlyContinue |
    Where-Object { Test-Path -LiteralPath $_.ExecutablePath } | Select-Object -First 1 -ExpandProperty ExecutablePath
if (!$gp) { throw '未找到 GeoPreviewer MCP' }
$kit = Join-Path (Split-Path (Split-Path $gp)) 'resources\plugin-sdk\ui-kit'
$workspace = Join-Path $env:TEMP ('gp-' + [guid]::NewGuid())
New-Item -ItemType Directory -Path $workspace | Out-Null
$demo = Join-Path $workspace 'uikit.starter'
Copy-Item -LiteralPath (Join-Path $kit 'starter') -Destination $demo -Recurse
& $gp --plugin validate $demo
```

将 MCP stdio 客户端指向 `$gp`，参数为 `--plugin-workspace` 和 `$workspace` 的绝对路径。调用 `geopreviewer_open_source` 打开有属性字段的矢量样本，必要时用 `geopreviewer_set_layer_visibility` 显示图层。在同一会话依次调用 `geopreviewer_plugin_dev`，每行对应一次调用。

```jsonl
{"action":"reload","id":"uikit.starter"}
{"action":"test","id":"uikit.starter","panel":"inspector","command":"table.query"}
```

检查返回的 rows 和 total_rows，调用 `geopreviewer_capture_window` 查看结果。开发自己的插件时同步替换目录名和清单 id，修改名称与面板标题。每次修改都先 validate，再 reload 和 test。

## 组合控件

1. 按 type 查找 catalog.json 的 controls 条目。将 example 对象插入 panel.json 的 children 数组。主题、间距、交互和图标由宿主提供。
2. 同一面板的输入 bind 必须唯一。fieldPicker 引用先声明的 layerPicker，改名时同步替换 layer 中的引用。tabs 的直接子项必须是带 label 的 group。
3. permissions 列出示例直接使用的权限。结果控件还需提供产生结果的命令及相应权限。resultExample 是输出形状示例，仅用于开发验证。自定义命令返回的键名不带 result. 前缀。
4. 按 [面板结构](../schemas/panel.schema.json)、[清单结构](../schemas/plugin.schema.json)、[宿主命令](../actions.md) 和 [结果约束](../controls.md) 核对。以当前安装版的 `--plugin capabilities` 和 `--plugin validate` 为准。

## 全控件示例

[属性统计](gallery/panel.json) 的按钮先调用 table.query，再把当前页交给 [main.py](gallery/main.py)。统计范围为指定起始行起最多 100 行，字段值按显示文本分组，升序采用文本顺序。长标签最多展示 64 个字符。报表标签页显示颜色值与参考文件名，脚本不读取参考文件。地图标记使用当前选择中前 100 个预览要素的首个可用顶点，独立于属性分页。在设置中可关闭标记。

工作区只校验脚本插件。完整交互需按 [SDK 信任流程](../README.md) 审阅代码、核对摘要并获得用户批准后，在桌面端启用 Python 插件。仅需宿主按钮和表格时使用 starter，无需 Python。
