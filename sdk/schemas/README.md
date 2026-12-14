# JSON Schema

在编辑器中为相应文件设置 JSON Schema 关联。清单和面板都使用 UTF-8。

| 文件 | 用途 | 参考 |
| --- | --- | --- |
| [plugin.schema.json](plugin.schema.json) | 扩展 ID、版本、权限、入口和贡献点 | [只读面板清单](../../examples/qingyu.lookup/plugin.json) |
| [panel.schema.json](panel.schema.json) | 控件树、布局、绑定和交互 | [速查面板](../../examples/qingyu.lookup/panel.json) |
| [toolbox-ui.schema.json](toolbox-ui.schema.json) | 工具箱界面定义 | [网络分析](../../plugins/NetworkAnalysis/toolbox.ui.json) |

Schema 可在编辑时检查字段和结构。文件引用、权限组合及插件目录还需用 [MCP 命令行](../../mcp/) 的 `--plugin validate` 核对。

[控件目录](../ui-kit/catalog.json) · [工具箱开发](../toolbox.md)
