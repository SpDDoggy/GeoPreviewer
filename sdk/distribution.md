# 制作与接收 GeoPreviewer 插件包

## 桌面安装与打包

双击 `.gpplugin`、拖入 GeoPreviewer 主窗口，或在「设置 → 扩展功能」选择「安装插件」。源目录可用「从文件夹安装」。安装窗口展示版本、作者、运行环境、权限和 MCP 工具。清单的可选字段 `author` 最长 100 个字符，由作者填写，未经身份认证。

默认只安装。需要启用时勾选「安装后启用」，或以后在扩展功能中选择「授权启用」。Python 和 .NET 代码需要明确信任，MCP 工具另行授权。重启桌面应用后加载面板。更新时核对插件 ID 和前后版本，重新选择授权。卸载会保留备份。

「打包插件」选择包含 `plugin.json` 的目录，再指定新的 `.gpplugin` 文件。「打开插件目录」可查看当前实际路径。Windows 安装版默认按用户、安装路径分开保存。便携版及已经装有旧插件的安装目录沿用原 plugins 目录。

## 作者

双击安装目录下的 `resources/plugin-sdk/Pack.cmd`，选择插件目录里的 plugin.json，再选择新的保存位置。文件名默认包含插件 ID 和版本号。打包不需要管理员权限、源码仓库或 .NET SDK。文件选择器依赖 Windows PowerShell 和本机脚本策略。

也可以直接使用 PowerShell。以下命令在安装根目录运行。

```powershell
$gp = (Resolve-Path .\app\GeoPreviewer.Mcp.exe).Path
$src = (Resolve-Path .\resources\plugin-sdk\ui-kit\starter).Path
$out = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'uikit.starter-1.0.0.gpplugin'
& $gp --plugin pack $src $out
& $gp --plugin validate $out
Get-FileHash $out -Algorithm SHA256
```

打包器校验输入，按固定次序写入 plugin.json、清单引用的面板文件、脚本或托管程序集和 package.sha256，再回读验证。相同版本打包器对相同输入生成相同字节。已有文件不会被覆盖。清单、面板、脚本和托管入口单文件最多 1 MiB。独立计算插件的 worker.files 支持多级目录，单包压缩后最多 1 GiB，计算文件展开后合计最多 2 GiB，详见 [MCP 计算插件](mcp.md)。不要将凭据或私人数据写在代码和清单中。宿主设置、缓存、启用状态、外部依赖插件和 Python 运行环境独立于分发包。Windows x64 安装版已自带嵌入式 Python，使用标准库的示例无需另装解释器。一个包只包含一个插件，依赖插件需单独分发。

## 扩展超市

本地使用和直接分享 `.gpplugin` 均可沿用原流程。旧版开发包无需补充仓库资料。希望在扩展超市中展示插件时，再准备以下内容。

1. 在 GitHub 或 Gitee 创建 `GPPlugins-<Name>` 仓库，例如 `GPPlugins-ParcelAudit`。添加主题 `geopreviewer-plugin`。官方仓库使用 `GPPlugins-official-<Name>`，官方身份由目录核验。仓库更名时保留原 `plugin.json` 的 `id`。
2. 在仓库根目录保留 `plugin.json`，添加 `marketplace.json`、`README.md` 和 `CHANGELOG.md`。将分类、标签、图标路径及语言写入 `marketplace.json`。详情页使用 README，建议提供功能、截图、使用方法、运行环境与许可。上传前排除凭据、本地配置、私人样本和无分发许可的文件。
3. 按清单版本建立发布标签，例如 `v1.2.0`。核对包内 ID 和版本，随 Release 提供 `.gpplugin`、`release.json` 和 `SHA256SUMS`。`release.json` 中的 `sha256` 使用整个安装包文件的 SHA-256。打包结果的 `digest` 供宿主验证启用授权，两者用途不同。

AI Agent 在成功构建并验证插件后，按照 [交付流程](development.md#ai-agent-交付插件)询问是否建仓分享。`--plugin pack` 成功返回的 `agentNextStep` 提供这一提示。打包命令保持非交互，不创建仓库或上传文件。

## 接收方

1. 从可信渠道核对整个分发文件的 SHA-256。包内摘要用于检查文件一致性，无法证明作者身份。可使用 ZIP 阅读器检查源码和权限。
2. 使用 validate 检查 API 版本、清单、控件、可执行内容和摘要。使用 `--plugin list` 查看实际路径。`--plugin install <包路径>` 仅安装新插件。`--plugin update <包路径>` 按 ID 更新并保留备份，更新前须停用依赖此插件的其他插件。两条命令均不会自动启用插件。
3. 根据当前 validate 输出手动核对并授权，先启用所依赖的插件。Python、托管和独立计算插件分别需要 --trust-python、--trust-managed、--trust-worker，Python Worker 同时需要 --trust-python 和 --trust-worker。运行时具有当前用户的操作系统权限。MCP 工具需[单独授权](mcp.md)。重启桌面应用后查看面板和设置。

```powershell
& $gp --plugin validate $out
& $gp --plugin install $out
& $gp --plugin list
& $gp --plugin enable uikit.starter '<已核对的插件摘要>'
```

停用和卸载使用 `--plugin disable <id>` 和 `--plugin uninstall <id>`。启停影响该安装目录中的插件。每个用户的设置与 MCP 授权分别保留。
