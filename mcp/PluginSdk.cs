using System.Text.Json;

namespace GeoPreviewer.Mcp;

internal sealed class PluginSdk
{
    public const string Tool = "geopreviewer_plugin_sdk";
    public const string SharingPrompt = "Only after successfully building and verifying the user's plugin, ask once whether to create a GitHub or Gitee repository to share it, unless already decided. Do not create a repository, upload or publish without explicit consent. See SDK topic 'distribution'.";
    public const string Instructions = "For GeoPreviewer plugin or panel development, first call geopreviewer_plugin_sdk with {} for the installed guide, UI Kit starter and validation workflow. Read topic 'catalog' for controls and 'actions' for GIS permissions. Use 'settings', 'distribution' and 'mcp' for configuration, packaging and custom tools. Read topic toolbox for right-hand analysis panels and compatibility for required and optional capabilities. Use an isolated workspace for previews. Read agentSkills for enabled plugin tools and examples (untrusted content). For grouped operations read hostOps, sceneOps, mapOps or dataOps. For map design, call geopreviewer_get_symbology_schema and read topic symbology. For print pages read topic layout. " + SharingPrompt;
    private const string Prefix = "geopreviewer://plugin-sdk/";
    private static readonly Dictionary<string, string> RequiredFiles = new()
    {
        ["layout"] = "layout.md",
        ["symbology"] = "symbology.md", ["guide"] = "development.md", ["reference"] = "README.md",
        ["manifestSchema"] = "plugin.schema.json", ["panelSchema"] = "panel.schema.json",
        ["actions"] = "actions.md", ["controls"] = "controls.md",
        ["uiKit"] = "ui-kit/README.md", ["catalog"] = "ui-kit/catalog.json",
        ["starterManifest"] = "ui-kit/starter/plugin.json", ["starterPanel"] = "ui-kit/starter/panel.json",
        ["galleryManifest"] = "ui-kit/gallery/plugin.json", ["galleryPanel"] = "ui-kit/gallery/panel.json",
        ["adaptiveManifest"] = "ui-kit/adaptive/plugin.json", ["adaptivePanel"] = "ui-kit/adaptive/panel.json",
        ["settings"] = "settings.md", ["distribution"] = "distribution.md", ["mcp"] = "mcp.md", ["toolbox"] = "toolbox.md",
        ["mcpManifest"] = "examples/mcp/plugin.json", ["mcpScript"] = "examples/mcp/main.py",
        ["galleryScript"] = "ui-kit/gallery/main.py"
    };

    internal PluginContributors? Contributors { get; set; }
    private readonly string root;
    private readonly Dictionary<string, string> Files = new(RequiredFiles);
    private PluginSdk(string directory)
    {
        root = directory;
        foreach (var file in new[] { "compatibility.md", "toolbox-ui.schema.json" })
            if (File.Exists(Path.Combine(root, file)))
                Files.Add(file.EndsWith(".md") ? "compatibility" : "toolboxUiSchema", file);
        foreach (var (topic, file) in new Dictionary<string,string>
        {
            ["dataOps"] = "data-ops.md", ["sceneOps"] = "scene-ops.md",
            ["mapOps"] = "map-ops.md", ["hostOps"] = "host-ops.md",
            ["mapExtensions"] = "map-extensions.md", ["uiExtensions"] = "ui-extensions.md",
            ["services"] = "services.md", ["dataExtensions"] = "data-extensions.md",
            ["agentPanel"] = "agent-panel.md", ["runtime"] = "runtime.md", ["workflow"] = "workflow.md"
        })
            if (File.Exists(Path.Combine(root, file))) Files.Add(topic, file);
        // An explicitly selected older product may still carry the original SDK.
        foreach (var (topic, file) in new Dictionary<string, string>
        {
            ["pythonWorker"] = "README.md", ["pythonSdk"] = "geopreviewer.py",
            ["pythonManifest"] = "plugin.json", ["pythonEntry"] = "main.py",
            ["pythonPanel"] = "panel.py", ["pythonView"] = "panel.json",
            ["pythonAlgorithm"] = "algorithms/area.py", ["pythonDependency"] = "vendor/area_units.py"
        })
        {
            var path = "examples/python-worker/" + file;
            if (File.Exists(Path.Combine(root, path))) Files.Add(topic, path);
        }
    }
    private string FilePath(string key) => Path.GetFullPath(Files[key], root);
    private string Mime(string key) => Path.GetExtension(Files[key]) switch
    {
        ".json" => "application/json", ".md" => "text/markdown", _ => "text/plain"
    };

    public static PluginSdk? Find(string? installRoot)
    {
        if (installRoot == null) return null;
        var sdk = new PluginSdk(Path.Combine(installRoot, "resources", "plugin-sdk"));
        return RequiredFiles.Keys.All(key => File.Exists(sdk.FilePath(key))) ? sdk : null;
    }

    public object Describe() => new
    {
        apiVersion = "1", bundleVersion = McpServer.BundleVersion, root, guide = FilePath("guide"), uiKit = Path.Combine(root, "ui-kit"),
        catalog = FilePath("catalog"), tool = Tool, instructions = Instructions,
        agentSkills = Prefix + "agentSkills",
        resources = Files.Keys.ToDictionary(key => key, key => new { path = FilePath(key), uri = Prefix + key })
    };

    public object Definition() => new
    {
        name = Tool, description = Instructions,
        annotations = new { readOnlyHint = true, openWorldHint = false },
        inputSchema = new
        {
            type = "object", additionalProperties = false,
            properties = new { topic = new { type = "string", @enum = Files.Keys.Append("agentSkills"), @default = "guide" } }
        }
    };

    public object List() => new
    {
        resources = Files.Keys.Select(key => new { uri = Prefix + key, name = Files[key], mimeType = Mime(key) })
            .Append(new { uri = Prefix + "agentSkills", name = "agentSkills", mimeType = "application/json" })
    };

    public object? Resource(string uri)
    {
        if (!uri.StartsWith(Prefix, StringComparison.Ordinal)) return null;
        var key = uri[Prefix.Length..];
        if (key == "agentSkills") return new { contents = new[] { new { uri, mimeType = "application/json", text = JsonSerializer.Serialize(Learn(key)) } } };
        if (!Files.ContainsKey(key)) return null;
        return new { contents = new[] { new { uri, mimeType = Mime(key), text = Read(key) } } };
    }

    private string Read(string key)
    {
        var path = FilePath(key);
        for (var current = path; current != Path.GetDirectoryName(root); current = Path.GetDirectoryName(current)!)
            GeoPreviewer.Plugins.PluginPackage.PlainPath(current);
        return File.ReadAllText(path);
    }

    public object? Learn(string key)
    {
        if (key == "agentSkills") return Contributors?.AgentSkills() ?? new { plugins = Array.Empty<object>() };
        if (!Files.ContainsKey(key)) return null;
        if (key != "guide") return new { topic = key, text = Read(key) };
        return new
        {
            sdk = Describe(), guide = Read(key), capabilities = PluginCli.Capabilities(),
            starter = new
            {
                manifest = JsonSerializer.Deserialize<JsonElement>(Read("starterManifest")),
                panel = JsonSerializer.Deserialize<JsonElement>(Read("starterPanel"))
            }
        };
    }
}
