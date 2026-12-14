# GeoPreviewer 5 插件 SDK

[.NET 契约](contracts/) · [JSON Schema](schemas/) · [示例项目](../examples/) · [官方插件](../plugins/) · [MCP 服务源码](../mcp/)

| 开发任务 | 入口 |
| --- | --- |
| 给地图加一个面板 | [只读速查](../examples/qingyu.lookup/) · [28 种控件](ui-kit/) · [命令与授权](actions.md) |
| 接入分析算法 | [Python Worker](../examples/python-worker/) · [扩展工具箱](toolbox.md) · [调用插件服务](services.md) |
| 做自定义控件或读取新格式 | [.NET 面板](../examples/managed/) · [数据提供者](../examples/providers/) |
| 让 AI 修改地图或批量出图 | [符号](symbology.md) · [版式](layout.md) · [MCP](mcp-guide.md) |

## 声明式面板 API 1

[地图扩展](map-extensions.md) · [桌面交互](ui-extensions.md) · [数据引擎](data-extensions.md) · [插件协作](services.md) · [运行环境与 Skill](runtime.md) · [交互面板](agent-panel.md) · [工作流](workflow.md)

[十二组操作索引](host-ops.md) · [图层与标注](scene-ops.md) · [数据处理](data-ops.md) · [交互与制图](map-ops.md)

[MCP 使用指南](mcp-guide.md) · [插件开发指南](plugin-guide.md) · [Python Worker 示例](../examples/python-worker/README.md)

[Agent 开发指南](development.md) · [UI Kit](ui-kit/README.md) · [控件目录](ui-kit/catalog.json)

在 Windows 安装根目录启动 PowerShell。以下示例新建一个只读面板，显示当前图层和选中要素数量。首次开发可全程使用工作区，无需改写产品文件。

```powershell
$gp = (Resolve-Path .\app\GeoPreviewer.Mcp.exe).Path
$workspace = Join-Path $env:TEMP 'gp-dev'
$demo = Join-Path $workspace 'example.layers'
& $gp --plugin capabilities
& $gp --plugin create $demo example.layers
& $gp --plugin validate $demo
```

[自定义设置页](settings.md) · [自定义 MCP 工具](mcp.md) · [打包与分发](distribution.md)

## 在 Agent 里预览

使用上面的可执行文件作为 MCP stdio 服务，参数为 `--plugin-workspace` 加工作区的绝对路径。工作区应独立于安装目录。普通 MCP 和连接现有窗口的 `--attach` 模式提供只读 SDK 查询，不能加载临时插件。

调用 `geopreviewer_plugin_dev`，传入下表中的 action 与参数。插件文件位于工作区的同名 id 目录，Agent 用本地文件工具编辑。每次修改后先校验再重载。

| action | 参数 | 结果 |
|---|---|---|
| capabilities | 无 | 当前版本允许的控件、图标、权限、绑定和命令 |
| create | id | 新建模板，已有目录会拒绝覆盖 |
| validate | id | 校验后的清单和摘要，错误在工具响应中返回 |
| reload | id | 在独立窗口中加载或替换临时副本，依赖需先加载 |
| list | 无 | 会话内已加载的 ID 和摘要 |
| test | id、panel | 打开面板并返回可见性和尺寸 |
| unload | id | 移除临时副本，保留源文件 |

先用 `geopreviewer_open_source` 打开本地样本，再执行 `{"action":"test","id":"example.layers","panel":"inspector"}`。可用 `geopreviewer_capture_window` 核对外观。会话结束后临时加载状态消失。开发工具可校验 Python 插件，禁止加载脚本。

## 面板与上下文

* plugin.json 与视图均为 UTF-8，结构见同目录的两份 JSON Schema。以 validate 的权限、依赖、嵌套和字段引用检查为准。只复制清单引用的同目录文件，每个文件最大 1 MiB。ID 最长 80 个字符，使用小写字母开头，允许数字、下划线、短横线和点分段。
* contributes.panels 支持 1 至 32 个面板，纯 MCP 工具或数据提供者可声明空数组。position 为 left、right 或 inspectorTab。modes 可包含 map 和 layout，属性页签仅支持 map。menus 可选 map、layer，点击菜单打开面板，图层菜单传入目标节点。icon 使用 capabilities 列出的内置图标。
* children 按顺序排版，最多 6 层、256 个控件。label 显示 text，group 嵌套 children，value 显示 bind 对应的只读值。text、number、checkbox、select 通过唯一的 bind 返回表单值。select 使用 options。layerPicker 返回当前预览图层的 name、path、tableId，可选 geometry 过滤。fieldPicker 用 layer 引用先前的图层选择器，例如 "$layer"，可选 filter 为 numeric。
* mode 始终可用。layers.read 开放 layer.name、layer.type、layer.path、layer.count 与图层及字段选择器。selection.read 开放 selection.count、selection.ids 和脚本的 selection.features 数组。跨图层时按 layer 和 id 区分要素，读取 layer 还需 layers.read。
* button 的 command 可为 map.zoom 或 table.open，需要同名权限和 layers.read。作用于图层菜单目标或目录选中节点。完整命令、权限和参数见 [宿主操作](actions.md)，新增控件见 [控件参考](controls.md)。自定义命令交由 Python 或托管插件处理。切换模式关闭已打开的插件面板，切换输入或选择会取消过期脚本并清空旧结果。

## 设置

安装后每个插件在“设置 → 扩展功能”占一行。左侧为当前用户的启用开关，右侧是可选的自定义开关和版本。没有安装插件时不显示扩展页。未授权、包内容已变或依赖未通过检查的插件不能在此处启用。CLI enable 授予安装目录中指定摘要的运行资格，桌面启动时还会检查用户开关。CLI list 显示安装授权状态。保存后重启生效，取消不写入。

在 contributes 里与 panels 并列声明 `"setting":{"label":"仅选中要素","default":false}`。视图可用 value 绑定 setting.value。脚本从 context["setting.value"] 读取布尔值，托管插件从 Snapshot 读取。多个面板共享本插件的一项设置。

## 安装与信任

确认清单、文件与权限后，在有安装目录写权限的终端执行。只有用户批准的摘要才能启用。正常桌面程序在下一次启动时读取插件。依赖按 ID 声明，先启用依赖，停用时顺序相反。

```powershell
$approved = (& $gp --plugin validate $demo | ConvertFrom-Json).digest
& $gp --plugin install $demo
& $gp --plugin enable example.layers $approved
& $gp --plugin list
```

停用用 `--plugin disable example.layers`，移除用 `--plugin uninstall example.layers`。移除会将原目录移至 plugins 下的隐藏备份路径。更新用 `--plugin update <包路径>`，再核对新摘要并启用。桌面安装与打包见[分发说明](distribution.md)。内容有变时原授权失效。

## 托管插件和数据提供者

安装包的 resources/managed 与 resources/providers 分别提供 .NET 10 原生面板和独立数据格式示例，包含项目、清单和说明。托管清单使用 managed 指定单个 DLL，申请 managed.run。只读数据提供者还需声明 extensions。创建 Avalonia 内容时使用 view 为 @managed 的面板。Python 和托管运行时互斥。托管 DLL 在桌面进程内运行，权限与用户相同。仅在人工核对代码、摘要和依赖之后，向 enable 追加 `--trust-managed`。开发工作区拒绝执行 DLL。

## Python

多文件插件、独立依赖、异步任务和面板共用算法见 [Python Worker 示例](../examples/python-worker/README.md)。MCP 可通过 pythonSdk 主题读取 SDK 源码。

单次调用见 examples/selection。声明 script 和 script.run。Windows x64 安装版自带隔离的 CPython 3.14.11，按需启动，桌面和 MCP 共用。通过 --plugin capabilities 的 bundledPython 查看路径。默认提供嵌入版标准库，不含 pip、NumPy 等第三方包。需要第三方库时可通过 GEOPREVIEWER_PYTHON 指定可信解释器的绝对路径，重启宿主和 MCP 后使用。不要向安装目录写入依赖。脚本拥有当前用户的系统权限，独立进程不提供安全沙箱。仅在人工审阅并明确同意后为 enable 追加 `--trust-python`。禁止替用户自动授信。

脚本在点击按钮后从标准输入读取 JSON 对象，包含 command、panel、values、context、data 和 paths。托管接口使用 IPluginContext.Paths。package 是安装目录，data 和 cache 分别位于当前配置和缓存根下的 plugins/<id>。按需创建自己的数据及缓存目录。context 使用带点的完整键名。标准输出只写一个 JSON 对象，键名对应 result. 后缀。标准错误用于失败诊断。执行上限 20 秒，标准输出和错误各限 65536 字符。

geometry.read 还需要 layers.read、selection.read 和 script.run。context["selection.preview"] 含 spatialReference 和 features，每条记录含 layer、id、type、parts，每部分含 coordinates 与 isClosed。只传当前可绘制的预览几何，可能经过投影、抽稀或缺失。坐标系不明确时不要推断单位。超过 10 万个顶点将报错。精确测量应使用原始数据。

[插件兼容性与能力协商](compatibility.md)
