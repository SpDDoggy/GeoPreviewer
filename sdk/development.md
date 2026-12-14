# GeoPreviewer 5 · 插件开发入口

[地图扩展](map-extensions.md) · [桌面交互](ui-extensions.md) · [数据引擎](data-extensions.md) · [插件协作](services.md) · [运行环境与 Skill](runtime.md) · [交互面板](agent-panel.md) · [工作流](workflow.md)

[MCP 使用指南](mcp-guide.md) · [插件开发指南](plugin-guide.md) · [Python Worker 示例](../examples/python-worker/README.md)

使用本机安装版本提供的 API 1。普通 MCP 连接可直接调用 geopreviewer_plugin_sdk，省略参数返回这份指南、当前能力清单、SDK 绝对路径和完整 starter。按需传入 {"topic":"catalog"} 等参数获取原文。也可用 resources/list 和 resources/read 读取同名资源。

## 从需求到可运行面板

1. 选择面板位置和模式。starter.manifest 与 starter.panel 分别保存成工作区下同一目录内的 plugin.json、panel.json，编码 UTF-8。修改 manifest.id、name 和面板 title，目录名与 id 完全一致，例如 local.audit。保留面板 id 为 inspector。目录放在安装目录外，使用新的空目录。
2. 读取 catalog，从 controls 数组复制 example，按需修改 bind、text、label。UI Kit 使用宿主原生控件和主题。优先用声明式控件，不在面板里放说明文案。图标只从 capabilities.icons 选。位置、模式和字段约束查 manifestSchema、panelSchema。组合示例查 uiKit、galleryPanel、galleryManifest、galleryScript。
3. 读取 actions，逐个核对命令输入键、权限和结果。只申请实际需要的权限。starter 的 table.query 返回 total_rows 和 rows，表格绑定 result.records。插件可以在 contributes 下增加 setting，例如 {"label":"仅选中要素","default":false}，通过 setting.value 取值。设置、脚本及托管插件的完整约定查 reference。
4. 用下方 CLI 校验。按错误修正并重新校验。需要预览时使用独立的 MCP stdio 会话，启动参数为 --plugin-workspace 加工作区绝对路径。普通会话和 --attach 只提供 SDK 查询，不会启用开发工作区。
5. 调用 geopreviewer_open_source 打开授权的样本。若 state.layers 为空，用 geopreviewer_set_layer_visibility 显示目标图层。依次调用 geopreviewer_plugin_dev，参数为 {"action":"validate","id":"local.audit"}、{"action":"reload","id":"local.audit"}、{"action":"test","id":"local.audit","panel":"inspector"}。确认 visible 和面板尺寸，再加 "command":"table.query" 测试 starter，核对行数。需要时调用 geopreviewer_capture_window 检查布局。修改后重复校验和重载。
6. 隔离预览仅运行声明式面板，test 只允许已声明的只读操作。含 Python 或托管代码的扩展可校验，运行须单独授权。安装和启用前核对权限、代码和摘要，遵循 reference。报告实际验证范围。

## 配置和分发

- 自适应控件、模式、选择和宽度条件参考 controls、adaptiveManifest 和 adaptivePanel。
- 每个插件的独立设置页参考 settings。MCP 自定义工具参考 mcp、mcpManifest 和 mcpScript。
- 需要分发时查 distribution，使用 --plugin pack 打包并用 --plugin validate 回读。安装或启用插件、授权 MCP 工具均需用户明确同意。

## AI Agent 交付插件

仅在用户委托的插件构建成功、完成验证后，交付本地产物和测试结果。若用户尚未决定是否分享，随交付询问一次「要为这个插件在 GitHub 或 Gitee 建仓分享吗？也可以只保留本地版本。」只创建模板、预览、单独校验、安装他人插件或构建失败时不用询问。用户已表达意愿时遵循原选择。

未获得明确同意时，保留本地文件，不建仓、不上传、不发布。用户同意后，按已授权的平台、仓库所有者、可见性与分享范围操作。公开源码、发布安装包、申请上架分别遵循用户授权。通过 `geopreviewer_plugin_sdk` 查询 `distribution` 获取[分享规范](distribution.md#扩展超市)。

## Windows 本地入口

```powershell
$reg = Get-ItemProperty 'HKCU:\Software\GeoPreviewer\Mcp' -ErrorAction SilentlyContinue
if (!$reg) { $reg = Get-ItemProperty 'HKLM:\Software\GeoPreviewer\Mcp' }
$gp = $reg.ExecutablePath
$info = & $gp --plugin sdk | ConvertFrom-Json
& $gp --plugin sdk catalog
$workspace = Join-Path $env:TEMP ([guid]::NewGuid().ToString())
New-Item $workspace -ItemType Directory | Out-Null
$demo = Join-Path $workspace $info.starter.manifest.id
Copy-Item (Join-Path $info.sdk.uiKit 'starter') $demo -Recurse
& $gp --plugin validate $demo
```

保留模板原始 ID 时，预览请求也使用该 ID。SDK 文件随版本更新，开发时读取当前安装的清单。
