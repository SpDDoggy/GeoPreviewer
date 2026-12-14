using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace GeoPreviewer.Plugins;

internal sealed record PluginManifest(string Id, string Name, string Version, string ApiVersion,
    Contributions Contributes, string[] Permissions, string[]? Dependencies = null, string? Script = null,
    string? Managed = null, string[]? Extensions = null, PluginTool[]? McpTools = null, string? Author = null,
    PluginWorker? Worker = null, string? MinApiVersion = null, string[]? Requires = null, string[]? Optional = null,
    Dictionary<string, JsonElement>? Presentation = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Dictionary<string, string>? DependencyVersions = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PluginAgent? Agent = null)
{
    internal bool UsesPython() => Script != null || Worker?.IsPython == true;
}

internal sealed record AgentExample(string Tool, JsonElement Arguments);
internal sealed record PluginAgent(string? Skill = null, AgentExample[]? Examples = null,
    Dictionary<string,string>? EnabledWhen = null)
{
    internal void Validate(PluginManifest manifest)
    {
        var tools = (manifest.McpTools ?? []).ToDictionary(t => t.Name);
        PluginPackage.Require(tools.Count > 0 && (Skill == null || Skill.Length is > 0 and <= 16384)
            && Examples is null or { Length: <= 32 }, "Invalid agent metadata");
        foreach (var example in Examples ?? [])
            PluginPackage.Require(example != null && tools.TryGetValue(example.Tool, out var tool)
                && tool.ValidateArguments(example.Arguments) == null, "Invalid agent example");
        foreach (var (name, bind) in EnabledWhen ?? [])
            PluginPackage.Require(tools.ContainsKey(name) && (manifest.Contributes.Settings ?? [])
                .Any(f => f.Bind == bind && f.Type == "checkbox"), "Expected tool and checkbox for agent.enabledWhen");
    }
}

internal sealed record Contributions(PanelSpec[] Panels, PluginSetting? Setting = null, PluginSettingField[]? Settings = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Marketplace = false);
internal sealed record PluginSetting(string Label, bool Default = false);
internal sealed record PanelSpec(string Id, string Title, string Position, string[] Modes, string View,
    string Icon = "Extensions", string[]? Menus = null, bool AcceptsTools = false, string? ExtendsToolbox = null,
    Dictionary<string, JsonElement>? Presentation = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool OnViewportChanged = false);
internal sealed record PanelView(ControlSpec[] Children, ToolboxItem[]? Toolbox = null, Dictionary<string, JsonElement>? Presentation = null);
internal sealed record ControlSpec(string Type, string? Label = null, string? Text = null, string? Bind = null,
    string? Command = null, string[]? Options = null, string? Variant = null, string? Layer = null,
    string? Geometry = null, string? Filter = null, ControlSpec[]? Children = null, string? Fetch = null,
    double? Min = null, double? Max = null, double? Step = null,
    ControlCondition? VisibleWhen = null, ControlCondition? EnabledWhen = null, string? Fallback = null,
    Dictionary<string, JsonElement>? Presentation = null);

internal sealed record PluginPackage(PluginManifest Manifest, Dictionary<string, PanelView> Views,
    Dictionary<string, byte[]> Files, string Digest)
{
    internal PluginCompatibility Compatibility { get; init; } = null!;
    internal long WorkerBytes { get; init; }
    internal WorkerPayload? Payload { get; init; }
    internal IEnumerable<string> FileNames => Files.Keys.Concat(Manifest.Worker?.Files ?? []);
    public string WorkerPath(string root)
    {
        var worker = Manifest.Worker ?? throw new InvalidDataException("Not a worker plugin");
        return WorkerPayload.Resolve(Path.Combine(root, Manifest.Id), worker.Entry());
    }

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        MaxDepth = 32
    };

    public static readonly string[] Commands = [.. WorkbenchOperation.All.Where(x => !x.McpOnly).Select(x => x.Command), "viewport.get", "viewport.set", "viewport.zoom", "basemap.get", "basemap.list", "basemap.set", "map.basemap", "layer.styleSchema", "layer.stylePatch", "layer.styleRestore", "layer.styleAnalyze", "layer.stylePreview",
        "map.zoom", "table.open", "map.zoomSelection", "map.pan", "map.scale",
        "layer.opacity", "layer.visibility", "layer.symbology", "layer.styleRead", "layer.styleApply", "selection.set", "selection.sql", "table.query", "table.summary",
        "geometry.query", "layer.schema", "layout.create", "layout.save", "export.kml", "geometry.transform", "geometry.source",
        "geometry.measure", "geometry.intersects", "geometry.transformBatch", "raster.statistics", "raster.calculate", "layout.inspect", "layout.open"];
    public static readonly string[] ReadCommands = [.. WorkbenchOperation.All.Where(x => x.ReadOnly).Select(x => x.Command), "viewport.get", "basemap.get", "basemap.list", "layer.styleSchema", "layer.styleAnalyze", "layer.stylePreview",
        "layer.styleRead", "layer.schema", "table.query", "table.summary", "geometry.source", "geometry.query", "geometry.transform",
        "geometry.measure", "geometry.intersects", "geometry.transformBatch", "raster.statistics", "raster.calculate", "layout.inspect"];
    public static readonly string[] ManagedExtensions =
    [
        "ui.toolbar", "ui.contextMenu", "ui.shortcut", "ui.bottomPanel",
        "ui.window", "ui.statusBar", "ui.drop", "ui.settings",
        "map.draw", "map.renderer", "map.tool", "map.temporary",
        "map.customBasemap", "map.animate", "map.canvas", "map.labels",
        "services.provide", "services.call", "events.publish", "events.subscribe",
        "shared.write", "shared.read", "runtime.background", "runtime.schedule",
        "runtime.metrics", "runtime.logging",
        "data.provide", "data.functions", "data.intercept", "data.consume", "data.write",
    ];
    public static readonly string[] Permissions = [.. ManagedExtensions, "data.files", "layers.read", "selection.read", "geometry.read", "map.overlay",
        "script.run", "managed.run", "worker.run", "mcp.tools", "toolbox.results", .. Commands];
    public static bool CanProduceResults(PluginManifest manifest) => manifest.Script != null || manifest.Managed != null ||
        manifest.Permissions.Any(Commands.Contains);
    public static readonly string[] Icons = ["NetworkAnalysis", "SpatialAnalysis", "Extensions", "Properties", "Diagnostics", "OpenFolder", "Advanced", "Refresh", "Export"];
    public static readonly string[] Types = ["label", "value", "text", "number", "checkbox", "select", "layerPicker", "fieldPicker", "button", "group",
        "dataGrid", "treeView", "chart", "tabs", "filePicker", "colorPicker", "progress", "dialog", "mapOverlay",
        "editableGrid", "multiSelect", "dateTimePicker", "slider", "folderPicker", "colorRampPicker", "sqlEditor", "crsPicker", "symbolPicker"];
    public static readonly string[] Positions = ["left", "right", "inspectorTab"];
    public static readonly string[] Modes = ["map", "layout"];
    public static readonly string[] Menus = ["map", "layer"];
    public static readonly string[] ContextKeys = ["viewport.extent", "viewport.crs", "viewport.width", "viewport.height", "layer.name", "layer.type", "layer.path", "layer.count", "selection.count", "selection.ids", "mode", "setting.value"];

    public static bool RequiresLayer(string command) => WorkbenchOperation.All.FirstOrDefault(x => x.Command == command)?.ReadsLayers ?? command is not
        ("viewport.get" or "viewport.set" or "viewport.zoom" or "basemap.get" or "basemap.list" or "basemap.set" or "map.basemap" or "layer.styleSchema"
         or "map.zoomSelection" or "map.pan" or "map.scale" or "layout.create" or "layout.save" or "layout.inspect" or "layout.open"
         or "geometry.transform" or "geometry.transformBatch");

    public static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidDataException(message);
    }

    public static string CheckId(string id)
    {
        Require(!string.IsNullOrWhiteSpace(id) && Regex.IsMatch(id, @"\A[a-z][a-z0-9_-]*(?:\.[a-z0-9_-]+)*\z")
            && id.Length <= 80 && !Regex.IsMatch(id, @"^(con|prn|aux|nul|com[1-9]|lpt[1-9])(\.|$)"), $"Invalid id: {id}");
        return id;
    }

    public static void PlainPath(string path) =>
        Require(!File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint), $"Linked files are unsupported: {path}");

    public static PluginPackage Read(string directory)
    {
        PlainPath(directory);
        return Parse(file =>
        {
            var path = Path.Combine(directory, file);
            PlainPath(path);
            using var stream = File.OpenRead(path);
            return ReadFile(stream, stream.Length, file);
        }, new WorkerPayload(Path.GetFullPath(directory), false));
    }

    internal static byte[] ReadFile(Stream stream, long length, string file)
    {
        Require(length is > 0 and <= 1048576, $"Invalid file size: {file}");
        var bytes = new byte[length];
        stream.ReadExactly(bytes);
        Require(stream.ReadByte() == -1, $"Incorrect file size: {file}");
        return bytes;
    }

    internal static PluginPackage Parse(Func<string, byte[]> read, WorkerPayload payload)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        byte[] Load(string file, string ext)
        {
            Require(!string.IsNullOrEmpty(file) && file.EndsWith(ext, StringComparison.Ordinal) &&
                file.Length <= 96 && Regex.IsMatch(file, @"\A[a-zA-Z0-9_-]+(?:\.[a-zA-Z0-9_-]+)*\.[a-z]+\z"), $"Invalid file name: {file}");
            if (files.TryGetValue(file, out var cached)) return cached;
            var bytes = read(file);
            files.Add(file, bytes);
            return bytes;
        }
        T Parse<T>(string file) where T : class
        {
            ReadOnlySpan<byte> data = Load(file, ".json");
            if (data.StartsWith(System.Text.Encoding.UTF8.Preamble)) data = data[3..];
            try { return JsonSerializer.Deserialize<T>(data, Json) ?? throw new InvalidDataException(file); }
            catch (JsonException e) { throw new JsonException($"插件文件 {file} 的字段 {e.Path} 无法识别或格式错误。", e); }
        }

        var manifest = Parse<PluginManifest>("plugin.json");
        CheckId(manifest.Id);
        PluginCompatibility.Check(manifest);
        var notes = new List<string>();
        Require(manifest.Author == null || (manifest.Author.Length <= 100 && !string.IsNullOrWhiteSpace(manifest.Author)), "Invalid author");
        Require(!string.IsNullOrWhiteSpace(manifest.Name) && Version.TryParse(manifest.Version, out _), "Invalid name or version");
        CheckSet(manifest.Permissions, Permissions, "permissions");
        Require(manifest.Permissions.Contains("worker.run") == (manifest.Worker != null), "worker and worker.run must be declared together");
        if (manifest.Worker is { } worker)
        {
            worker.Validate();
            Require(manifest.Managed == null && manifest.McpTools != null, "Expected MCP worker without managed runtime");
            var panels = manifest.Contributes.Panels;
            Require(worker.IsPython
                ? panels.Length > 0 || manifest.Script == null
                : panels.Length == 0 && manifest.Script == null,
                "Only Python workers can include panels and a separate panel script");
        }
        PluginTool.Validate(manifest);
        var deps = manifest.Dependencies ?? [];
        Require(deps.Select(CheckId).Distinct().Count() == deps.Length && !deps.Contains(manifest.Id), "Invalid dependencies");
        PluginDependencyVersions.Validate(manifest);
        Require(manifest.Permissions.Contains("script.run") == manifest.UsesPython(), "Python requires script.run");
        Require(manifest.Permissions.Contains("managed.run") == (manifest.Managed != null), "managed and managed.run must be declared together");
        Require(manifest.Managed == null || manifest.Script == null, "Only one execution runtime allowed");
        foreach (var capability in manifest.Permissions.Intersect(ManagedExtensions))
        {
            Require(manifest.Managed != null, $"{capability} requires managed.run");
            if (capability.StartsWith("map.", StringComparison.Ordinal))
                Require(manifest.Permissions.Contains("viewport.get"), $"{capability} requires viewport.get");
            if (capability is "map.renderer" or "map.labels")
                Require(manifest.Permissions.Contains("geometry.read"), $"{capability} requires geometry.read");
            if (capability == "ui.drop") Require(manifest.Permissions.Contains("data.files"), "ui.drop requires data.files");
        }
        if (manifest.Managed != null) Load(manifest.Managed, ".dll");
        if (manifest.Extensions is { } extensions)
            Require(manifest.Managed != null && extensions.Length > 0 && extensions.All(e => Regex.IsMatch(e, @"\A\.[a-z0-9]{1,24}\z")) &&
                extensions.Distinct().Count() == extensions.Length, "Invalid managed extensions");
        PluginSettingField.Validate(manifest.Contributes.Settings);
        manifest.Agent?.Validate(manifest);
        if (manifest.Contributes.Setting is { } setting)
            Require(!string.IsNullOrWhiteSpace(setting.Label) && setting.Label.Length <= 60, "Invalid setting label");
        if (manifest.Permissions.Contains("geometry.read"))
            Require((manifest.Script != null || manifest.Managed != null) && manifest.Permissions.Contains("selection.read") && manifest.Permissions.Contains("layers.read"),
                "geometry.read requires selection.read, layers.read and an executable runtime");
        if (manifest.Script != null) Load(manifest.Script, ".py");
        var views = new Dictionary<string, PanelView>();
        if (manifest.Contributes.Marketplace)
            Require(manifest.Id == "geo.market" && manifest.Managed != null && manifest.Contributes.Panels is { Length: 0 },
                "Expected a managed GeoMarket dialog");
        Require(manifest.Contributes.Panels is { Length: <= 32 } && (manifest.Contributes.Panels.Length > 0 || manifest.Extensions != null || manifest.McpTools != null || manifest.Contributes.Marketplace || manifest.Permissions.Any(ManagedExtensions.Contains)), "Expected panels, data extensions or MCP tools");
        foreach (var panel in manifest.Contributes.Panels)
        {
            Require(panel is not null, "Invalid panel");
            CheckId(panel!.Id);
            Require(!string.IsNullOrWhiteSpace(panel.Title), $"面板 {panel.Id} 缺少标题");
            Require(Positions.Contains(panel.Position), $"面板 {panel.Id} 的位置 {panel.Position} 不受支持");
            CheckSet(panel.Modes, Modes, "modes");
            Require(panel.Modes.Length > 0 && (panel.Position != "inspectorTab" || panel.Modes.SequenceEqual(["map"])), "Invalid modes for panel");
            CheckSet(panel.Menus ?? [], Menus, "menus");
            Require(panel.Menus is not { Length: > 0 } || panel.Modes.Contains("map"), "Menus require map mode");
            if (panel.OnViewportChanged)
                Require(panel.View != "@managed" && panel.Modes.Contains("map") && manifest.Script != null &&
                    manifest.Permissions.Contains("script.run") && manifest.Permissions.Contains("viewport.get"),
                    "onViewportChanged requires a Python map panel, script.run and viewport.get");
            if (panel.AcceptsTools || panel.ExtendsToolbox != null)
            {
                Require(panel.View != "@managed" && panel.Modes.SequenceEqual(["map"]), "Toolbox extensions require a map panel");
                if (panel.ExtendsToolbox is { } target)
                {
                    var parts = target.Split("::");
                    Require(!panel.AcceptsTools && panel.Menus is not { Length: > 0 } && parts.Length == 2 &&
                        deps.Contains(parts[0]) && CheckId(parts[1]) == parts[1], "Expected a toolbox dependency and panel ID");
                }
            }
            if (panel.View == "@managed")
            {
                Require(manifest.Managed != null && views.TryAdd(panel.Id, new PanelView([])), "Invalid managed panel");
                continue;
            }
            var view = Parse<PanelView>(panel.View);
            Require(views.TryAdd(panel.Id, view), $"Duplicate panel: {panel.Id}");
            if (view.Toolbox is { } toolbox)
            {
                Require(view.Children.Length == 0 && manifest.Script == null, "Toolbox uses worker commands only");
                ToolboxItem.Validate(toolbox, manifest, panel);
            }
            else
            {
                Require(!panel.AcceptsTools && panel.ExtendsToolbox == null, "Expected a toolbox view");
                Require(manifest.Worker == null || manifest.Script != null, "Missing Python panel script");
                view = view with { Children = ControlFallback.Resolve(view.Children, notes) };
                ValidateControls(view, manifest);
                views[panel.Id] = view;
            }
        }
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var (key, bytes) in files.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            hash.AppendData(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key)));
            hash.AppendData(SHA256.HashData(bytes));
        }
        long workerBytes = 0;
        MemoryStream? ui = null;
        if (manifest.Worker is { } runtime)
        {
            Require(!runtime.Files.Any(files.ContainsKey), "Panel files must not also be worker files");
            workerBytes = payload.Visit(runtime, hash, name =>
                name == PluginCompatibility.UiFile ? ui = new MemoryStream() : null);
        }
        return new(manifest, views, files, Convert.ToHexString(hash.GetHashAndReset()))
        {
            Compatibility = PluginCompatibility.Resolve(manifest, views, notes, ui?.ToArray()),
            WorkerBytes = workerBytes,
            Payload = manifest.Worker == null ? null : payload
        };
    }

    private static void CheckSet(string[] values, string[] allowed, string name) =>
        Require(values.All(allowed.Contains) && values.Distinct().Count() == values.Length, $"Invalid {name}");

    private static void ValidateControls(PanelView view, PluginManifest manifest)
    {
        var inputs = new Dictionary<string, string>();
        int count = 0;
        void Permission(string value) => Require(manifest.Permissions.Contains(value), $"Missing permission: {value}");
        void Walk(ControlSpec[] children, int depth)
        {
            Require(depth <= 6 && children.Length > 0, "Invalid panel depth or empty group");
            foreach (var c in children)
            {
                Require(++count <= 256 && c != null && Types.Contains(c.Type), "Invalid control or too many controls");
                ControlCondition.Validate(c!, inputs, manifest.Permissions);
                if (c!.Fetch != null)
                {
                    Require(c.Type == "button" && !Commands.Contains(c.Command) && ReadCommands.Contains(c.Fetch), "Expected read-only fetch on a custom command");
                    Permission(c.Fetch);
                    if (RequiresLayer(c.Fetch)) Permission("layers.read");
                }
                if (c.Type is not ("group" or "tabs" or "dialog")) Require(c.Children == null, "Unexpected children");
                bool ResultBinding() => c.Bind is { Length: > 7 } && c.Bind.StartsWith("result.", StringComparison.Ordinal)
                    && CanProduceResults(manifest);
                switch (c.Type)
                {
                    case "tabs":
                        Require(c.Children != null && c.Children.All(t => t?.Type == "group" && !string.IsNullOrWhiteSpace(t.Label)), "Tabs require named groups");
                        Walk(c.Children!, depth + 1);
                        break;
                    case "dialog":
                        Require(!string.IsNullOrWhiteSpace(c.Text), "Missing dialog title");
                        Walk(c.Children ?? [], depth + 1);
                        break;
                    case "progress" when c.Bind == null:
                        break;
                    case "progress":
                    case "dataGrid":
                    case "treeView":
                    case "chart":
                    case "mapOverlay":
                        Require(ResultBinding(), $"Expected result binding for {c.Type}");
                        if (c.Type == "mapOverlay")
                        {
                            Permission("map.overlay");
                            Require(!string.IsNullOrWhiteSpace(c.Label), "Missing overlay label");
                        }
                        break;
                    case "group":
                        Walk(c.Children ?? [], depth + 1);
                        break;
                    case "label":
                        Require(!string.IsNullOrWhiteSpace(c.Text), "Missing label text");
                        break;
                    case "value":
                        Require(ContextKeys.Contains(c.Bind) || ResultBinding() ||
                            manifest.Contributes.Settings?.Any(field => c.Bind == "setting." + field.Bind) == true, $"Invalid binding: {c.Bind}");
                        if (c.Bind!.StartsWith("layer.")) Permission("layers.read");
                        if (c.Bind.StartsWith("viewport.")) Permission("viewport.get");
                        if (c.Bind.StartsWith("selection.")) Permission("selection.read");
                        break;
                    case "button":
                        Require(!string.IsNullOrWhiteSpace(c.Text) && c.Variant is null or "primary", "Invalid button");
                        if (c.Command != null && Commands.Contains(c.Command))
                        {
                            Permission(c.Command);
                            if (RequiresLayer(c.Command)) Permission("layers.read");
                        }
                        else
                        {
                            CheckId(c.Command ?? "");
                            Permission(manifest.Managed == null ? "script.run" : "managed.run");
                        }
                        break;
                    default:
                        Require(inputs.TryAdd(CheckId(c.Bind ?? ""), c.Type), $"Duplicate binding: {c.Bind}");
                        if (c.Type == "colorPicker" && c.Text != null)
                            Require(Regex.IsMatch(c.Text, @"\A#[a-fA-F0-9]{6}\z"), "Expected #RRGGBB color");
                        if (c.Type == "select") Require(c.Options is { Length: > 0 } && c.Options.All(o => !string.IsNullOrWhiteSpace(o)), "Missing options");
                        if (c.Type is "layerPicker" or "fieldPicker") Permission("layers.read");
                        if (c.Type == "fieldPicker")
                            Require(c.Layer != null && inputs.GetValueOrDefault(c.Layer.TrimStart('$')) == "layerPicker" && c.Filter is null or "numeric", "Invalid fieldPicker layer or filter");
                        if (c.Type == "layerPicker")
                            Require(c.Geometry is null or "point" or "polyline" or "polygon" or "raster", "Unknown geometry");
                        break;
                }
            }
        }
        Walk(view.Children, 1);
    }
}
