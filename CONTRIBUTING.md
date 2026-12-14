# 参与 GeoPreviewer

可以提交 [SDK](sdk/)、[MCP 服务](mcp/)、[官方插件](plugins/)、[开发示例](examples/)及[文档](docs/)的改进。桌面端问题请提交可复现的现象和数据类型。[许可范围](NOTICE.md) · [安全问题](SECURITY.md)

## 反馈问题

在[反馈表](https://github.com/SpDDoggy/GeoPreviewer/issues/new/choose)中说明版本、Windows 版本、输入格式、操作顺序、期望和实际结果。空间问题请附坐标系、选择方式、所在比例尺。性能问题请区分打开目录、首次绘制、平移缩放和字段读取。

优先使用 [Qingyu.geojson](examples/Qingyu.geojson) 或[街区路网](plugins/NetworkAnalysis/demo/)复现。提交自己的数据前请清除真实坐标、人员信息、机器路径和密钥，并确认有权公开。

## 在仓库根目录检查修改

使用 .NET 10 SDK 和 Python 3.12。校验插件清单和协议无需安装桌面程序。

~~~powershell
dotnet build mcp -c Release
dotnet build examples/managed -c Release
dotnet build examples/providers -c Release
$server = 'mcp/bin/Release/net10.0/GeoPreviewer.Mcp.dll'
dotnet $server --plugin validate examples/qingyu.lookup
python -B mcp/tests/test_protocol.py --command dotnet $server --protocol-test
python -B -m unittest discover -s mcp/tests -p test_agent_setup.py
python -m pip install jsonschema
python -B .github/scripts/check.py
~~~

- 改面板时，校验对应目录，并在有 5.0 的机器上[预览面板](docs/developers.md#预览面板)。
- 改分析算法时，安装[插件的固定版本依赖](plugins/README.md#本地验证)，补上输入、坐标系、预期数值及容差。
- 改文档或截图时，同时检查中英文入口、相对路径以及手机宽度下的可读性。

## 提交改动

从最新的 `main` 建立功能分支。让一次 Pull Request 聚焦一项改进，说明用户可见的变化、验证命令、结果以及还需桌面环境核实的部分。请保留第三方声明，不提交安装包、构建目录、用户配置、真实业务数据或凭据。桌面更新清单由正式发布流程维护。
