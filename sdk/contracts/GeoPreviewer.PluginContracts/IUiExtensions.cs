using System.Text.Json;
using Avalonia.Controls;

namespace GeoPreviewer.PluginContracts;

/// <summary>Optional capability of IPluginContext. Register only during Activate. Handlers run on the UI thread.</summary>
public interface IUiExtensions
{
    void RegisterToolbarButton(string id, string title, Func<CancellationToken, Task> execute);
    void RegisterContextMenu(string id, string title, string target, Func<UiLayerTarget?, CancellationToken, Task> execute);
    void RegisterShortcut(string id, string gesture, Func<CancellationToken, Task> execute);
    void RegisterBottomPanel(string id, string title, Func<Control> create);
    void RegisterWindow(string id, string title, Func<Control> create);
    void RegisterStatusBar(string id, Func<Control> create);
    void RegisterFileDrop(string id, string extension, Func<IReadOnlyList<string>, CancellationToken, Task> execute);
    void RegisterSettingsPage(string id, string title, Func<JsonElement, UiSettingsPage> create);
}

public sealed record UiLayerTarget(string Path, int TableId, string Name);
public sealed record UiSettingsPage(Control Content, Func<JsonElement> ReadValue);
