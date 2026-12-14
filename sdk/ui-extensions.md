# 托管插件的桌面界面

在 `IGeoPlugin.Activate` 内检查 `context is IUiExtensions`。旧宿主未提供此能力时，插件仍可注册原有面板。插件需要 `managed.run` 和实际使用的入口权限。以下注册函数都接受插件内唯一的局部 ID。

| 方法 | 权限 | 入口 |
|---|---|---|
| `RegisterToolbarButton` | `ui.toolbar` | 空间预览工具栏，随主工具栏进入紧凑菜单 |
| `RegisterContextMenu` | `ui.contextMenu` | `map`、`layer`、`table`、`*` 或 `control:名称`。仅 `layer` 另需 `layers.read` |
| `RegisterShortcut` | `ui.shortcut` | 主工作区快捷键，含 Control、Alt 或 Meta 修饰键。文本框和下拉框优先 |
| `RegisterBottomPanel` | `ui.bottomPanel` | 工具栏按钮切换底部面板。多个面板共用位置，各自保留内容 |
| `RegisterWindow` | `ui.window` | 工具栏按钮打开独立窗口，再次单击激活同一窗口 |
| `RegisterStatusBar` | `ui.statusBar` | 主窗口底部状态栏右侧 |
| `RegisterFileDrop` | `ui.drop` 和 `data.files` | 接收指定扩展名的本地文件。宿主可打开数据源和安装包时优先走内置流程 |
| `RegisterSettingsPage` | `ui.settings` | 设置 → 扩展功能 → 注册的页面标题。仅在保存时读取页面值，取消时不写入 |

## 右键菜单范围

| target | 注入位置 |
|---|---|
| `map` | 主地图 |
| `layer` | 目录中单个图层，回调附带 `UiLayerTarget` |
| `table` | 停靠或浮动的属性表，包括行、列、单元格和图形预览菜单 |
| `*` | 当前工作区及所属浮动属性表内的所有现有 Avalonia ContextMenu |
| `control:AttributeCellContextMenu` | 菜单、触发控件或其祖先的 Name 或 AutomationId 等于指定值的菜单。区分大小写 |

除 `layer` 外，回调目标均为空。宿主保留原始菜单项，菜单关闭或插件卸载时撤销临时注入。通配范围不包括其他工作区、独立设置对话框和操作系统菜单。注册到没有右键菜单的控件时，宿主不会额外创建菜单。

```csharp
ui.RegisterContextMenu("cell", "检查单元格", "control:AttributeCellContextMenu",
    (_, token) => CheckCellAsync(token));
```

## 示例

将文件命名为 `plugin.json`，以 .NET 10 编译以下代码，程序集名使用 `UiProbe`。引用与当前 GeoPreviewer 匹配的 Avalonia 和 GeoPreviewer.PluginContracts，项目启用隐式 using 和可空类型。

```json
{
  "id": "example.uitest",
  "name": "统计",
  "version": "1.0.0",
  "apiVersion": "1",
  "managed": "UiProbe.dll",
  "permissions": ["managed.run", "layers.read", "data.files", "ui.toolbar", "ui.contextMenu", "ui.shortcut", "ui.bottomPanel", "ui.window", "ui.statusBar", "ui.drop", "ui.settings"],
  "contributes": { "panels": [] }
}
```

```csharp
using Avalonia.Controls;
using GeoPreviewer.PluginContracts;
using System.Text.Json;

public sealed class UiProbe : IGeoPlugin
{
    private readonly TextBlock _state = new() { Text = "Ready" };
    public void Activate(IPluginContext context)
    {
        if (context is not IUiExtensions ui) return;
        Task Set(string text) { _state.Text = text; return Task.CompletedTask; }
        ui.RegisterToolbarButton("start", "统计", _ => Set("toolbar"));
        ui.RegisterContextMenu("menu", "统计", "map", (_, _) => Set("menu"));
        ui.RegisterContextMenu("layer", "统计", "layer", (layer, _) => Set(layer!.Name));
        ui.RegisterShortcut("shortcut", "Ctrl+Alt+G", _ => Set("shortcut"));
        ui.RegisterStatusBar("status", () => _state);
        ui.RegisterBottomPanel("bottom", "结果", () => new TextBlock { Text = "bottom" });
        ui.RegisterWindow("window", "预览", () => new TextBlock { Text = "window" });
        ui.RegisterFileDrop("drop", ".uip", (paths, _) => Set(Path.GetFileName(paths[0])));
        ui.RegisterSettingsPage("settings", "统计设置", initial =>
        {
            var name = new TextBox { Text = initial.TryGetProperty("name", out var value) ? value.GetString() : "" };
            return new UiSettingsPage(name, () => JsonSerializer.SerializeToElement(new Dictionary<string, string?> { ["name"] = name.Text }));
        });
    }
    public void Dispose() { }
}
```

所有回调在 UI 线程开始执行。耗时操作应异步运行并响应取消令牌。工厂返回未挂载的控件，独立窗口的外框由宿主创建。右键回调中的 `UiLayerTarget` 保存打开菜单时的图层路径、表 ID 和显示名，地图菜单返回空值。快捷键或文件后缀已被其他插件注册时，后加载的注册会失败。

设置页的初始值为 JSON 对象，首次打开为空对象。编辑后返回的值保存在当前插件与页面 ID 对应的设置项中。自定义控件应在读取时校验输入。不要在设置中存放口令或令牌。

卸载和重新加载会撤销注册，关闭插件浮窗，并取消未完成的回调。插件自行创建的资源仍由插件的 `Dispose` 释放。
