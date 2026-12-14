using System.Text.Json;
using System.Text.RegularExpressions;
using static GeoPreviewer.Plugins.PluginPackage;

namespace GeoPreviewer.Plugins;

// Only presentation hints may be ignored. Permissions, tool schemas and worker protocol are checked independently.
internal sealed record PanelCapabilities(string Id, string Icon, string[] Pick, bool AcceptsTools);
internal sealed record PluginCompatibility(string HostApiVersion, string MinApiVersion, string[] Requires,
    string[] Optional, string[] Enabled, string[] Unavailable, string[] Notes, PanelCapabilities[] Panels)
{
    internal const string Current = "1.1";
    internal const string UiFile = "toolbox.ui.json";
    internal static readonly string[] Supported =
    [
        "marketplace.dialog", "panel.icons", "panel.presentation", "controls.fallback", "toolbox.v1", "toolbox.help",
        "toolbox.extensions", "toolbox.optional-layers", "map.pick", "worker.python", "worker.v1", "mcp.tools",
        .. ManagedExtensions, .. Commands.Select(name => "command." + name), .. Types.Select(name => "control." + name)
    ];

    private sealed record ExtraLayer(string Key, string Label, string[] Tools);
    private sealed record Enhancement(string? Icon = null, string[]? Pick = null, ExtraLayer[]? OptionalLayers = null,
        Dictionary<string, JsonElement>? Presentation = null);
    private sealed record Ui(string[] Optional, Dictionary<string, Enhancement> Panels,
        Dictionary<string, JsonElement>? Presentation = null);

    private static void ValidateNames(string[] names)
    {
        Require(names.Length <= 256 && names.All(n => n is { Length: > 0 and <= 96 } &&
            Regex.IsMatch(n, @"\A[a-z][a-zA-Z0-9_-]*(?:\.[a-zA-Z0-9_-]+)*\z")) && names.Distinct().Count()==names.Length,
            "插件能力名称无效或重复");
    }

    internal static void Check(PluginManifest manifest)
    {
        Require(manifest.ApiVersion == "1", $"插件使用 API {manifest.ApiVersion}，当前宿主支持 API 1.x。请更新宿主或选择兼容的插件版本。");
        var min = manifest.MinApiVersion ?? "1.0";
        Require(Regex.IsMatch(min, @"\A1\.(0|[1-9][0-9]{0,8})\z") && Version.Parse(min) <= Version.Parse(Current),
            $"插件要求 API {min}，当前宿主为 {Current}。请更新宿主或选择兼容的插件版本。");
        var required = manifest.Requires ?? [];
        var optional = manifest.Optional ?? [];
        ValidateNames(required);
        ValidateNames(optional);
        Require(!required.Intersect(optional).Any(), "同一能力不能同时声明为必需和可选");
        var missing = required.Except(Supported).ToArray();
        Require(missing.Length == 0, $"宿主缺少插件必需能力 {string.Join("、",missing)}，请更新宿主或选择兼容的插件版本。");
    }

    internal static PluginCompatibility Resolve(PluginManifest manifest, Dictionary<string,PanelView> views,
        List<string> notes, byte[]? content)
    {
        var required = manifest.Requires ?? [];
        Ui ui;
        try
        {
            ui = content == null ? new([], new()) :
            JsonSerializer.Deserialize<Ui>(content.AsSpan().StartsWith(System.Text.Encoding.UTF8.Preamble)
                ? content.AsSpan(3) : content.AsSpan(), Json) ?? throw new InvalidDataException("工具箱增强配置为空");
        }
        catch (JsonException e) { throw new JsonException($"插件文件 {UiFile} 的字段 {e.Path} 无法识别或格式错误。", e); }
        Require(ui.Optional != null && ui.Panels != null, "增强配置缺少 optional 或 panels");
        ValidateNames(ui.Optional!);
        var optional = (manifest.Optional ?? []).Union(ui.Optional!).ToArray();
        Require(!optional.Intersect(required).Any(), "可选界面增强不能覆盖必需能力");
        var enabled = required.Union(optional.Intersect(Supported)).ToArray();
        var unavailable = optional.Except(Supported).ToArray();
        if (unavailable.Length > 0) notes.Add($"未启用的可选能力 {string.Join("、",unavailable)}");
        var panels = manifest.Contributes.Panels;
        foreach (var id in ui.Panels!.Keys)
            Require(views.TryGetValue(id, out var v) && v.Toolbox != null && ui.Panels[id] != null, $"增强配置引用了不存在的工具箱 {id}");
        var resolved = new List<PanelCapabilities>();
        for (int i=0; i<panels.Length; i++)
        {
            var panel = panels[i];
            var view = views[panel.Id];
            var icon = panel.Icon;
            if (ui.Panels.TryGetValue(panel.Id, out var extra))
            {
                var tools = view.Toolbox!;
                if (extra.Icon != null && enabled.Contains("panel.icons")) icon = extra.Icon;
                if (enabled.Contains("toolbox.optional-layers"))
                {
                    foreach (var layer in extra.OptionalLayers ?? [])
                    {
                        Require(layer != null && !string.IsNullOrWhiteSpace(layer.Key) && !string.IsNullOrWhiteSpace(layer.Label) && layer.Tools is { Length: > 0 } &&
                            layer.Tools.All(id => tools.Any(t => t.Id == id)), "可选图层引用了无效工具");
                        for (int j=0; j<tools.Length; j++)
                        {
                            var t = tools[j];
                            if (!layer!.Tools.Contains(t.Id)) continue;
                            var command = manifest.McpTools!.Single(c => c.Name == t.Command);
                            Require(command.Inputs.TryGetValue(layer.Key, out var arg) && arg.Type == "object" &&
                                !arg.Required && !t.Parameters.Any(p => p.Key==layer.Key) &&
                                arg.Properties?.GetValueOrDefault("path")?.Type == "string",
                                $"工具 {t.Id} 的可选图层 {layer.Key} 必须对应未占用的可选图层对象");
                            var args = t.Parameters.ToList();
                            var at = args.FindIndex(p => p.Advanced);
                            args.Insert(at<0 ? args.Count : at, new(layer.Key,layer.Label,"layer",Advanced:true));
                            tools[j] = t with { Parameters = args.ToArray() };
                        }
                    }
                }
                if (enabled.Contains("map.pick") && extra.Pick is { } pick)
                {
                    foreach (var tool in tools)
                        for (int j=0; j<tool.Parameters.Length; j++)
                        {
                            var p = tool.Parameters[j];
                            if (p.Type=="layer" && pick.Contains(p.Key))
                                tool.Parameters[j] = p with { Pick = true };
                        }
                }
                ToolboxItem.Validate(tools, manifest, panel);
            }
            Require(!string.IsNullOrWhiteSpace(icon) && icon.Length<=96, $"面板 {panel.Id} 的图标名称无效");
            if (!Icons.Contains(icon))
            {
                notes.Add($"面板 {panel.Id} 的图标 {icon} 已回退");
                icon = Icons.Contains(panel.Icon) ? panel.Icon : "Extensions";
            }
            panels[i] = panel with { Icon = icon };
            resolved.Add(new(panel.Id, icon, (view.Toolbox ?? []).SelectMany(t => t.Parameters)
                .Where(p => p.Pick).Select(p => p.Key).Distinct().ToArray(),panel.AcceptsTools));
        }
        return new(Current,manifest.MinApiVersion ?? "1.0",required,optional,enabled,unavailable,notes.ToArray(),resolved.ToArray());
    }
}
