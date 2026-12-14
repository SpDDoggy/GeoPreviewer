using System.Text.Json;
using GeoPreviewer.Plugins;

namespace GeoPreviewer.Mcp;

internal static class PluginCli
{
    public static int Run(string[] args, string? app, TextWriter writer)
    {
        try
        {
            string Arg(int i) => i < args.Length ? args[i] : throw new ArgumentException("Missing plugin argument");
            PluginStore Store()
            {
                var location = ProductHostLoader.ResolveProduct(app);
                return PluginStore.ForInstallation(location.InstallRoot ?? location.AppRoot);
            }
            var op = Arg(1);
            object result;
            switch (op)
            {
                case "sdk":
                    var sdk = PluginSdk.Find(ProductHostLoader.ResolveProduct(app).InstallRoot)
                        ?? throw new InvalidDataException("Plugin SDK unavailable");
                    result = sdk.Learn(args.Length > 2 && !args[2].StartsWith("--") ? args[2] : "guide")
                        ?? throw new ArgumentException("Unknown SDK topic");
                    break;
                case "capabilities":
                    result = Capabilities();
                    break;
                case "create":
                    result = Create(Arg(2), Arg(3));
                    break;
                case "pack":
                    var source = PluginPackage.Read(Arg(2));
                    var path = PluginArchive.Pack(source, Arg(3));
                    result = new
                    {
                        path, source.Manifest.Id, source.Manifest.Version, source.Digest, source.Compatibility,
                        files = source.FileNames.Order(), agentNextStep = PluginSdk.SharingPrompt
                    };
                    break;
                case "mcp-enable":
                    new PluginToolApproval(Store()).Approve(Arg(2), Arg(3));
                    result = new { mcpEnabled = Arg(2) };
                    break;
                case "mcp-disable":
                    new PluginToolApproval(Store()).Revoke(Arg(2));
                    result = new { mcpDisabled = Arg(2) };
                    break;
                case "mcp-list":
                    result = new { tools = new PluginContributors(Store()).Discover().Values.Select(e => e.Definition()) };
                    break;
                case "validate":
                case "install":
                case "update":
                    var package = PluginArchive.Open(Arg(2));
                    if (op == "install") Store().Install(package);
                    if (op == "update")
                    {
                        var store = Store();
                        var backup = store.Apply(package, store.Inspect(package.Manifest.Id).Digest, false, false, false, false);
                        result = new { package.Manifest, package.Digest, package.Compatibility, backup };
                        break;
                    }
                    result = new { package.Manifest, package.Digest, package.Compatibility };
                    break;
                case "list":
                    result = Store().List();
                    break;
                case "enable":
                    Store().Enable(Arg(2), Arg(3), args.Contains("--trust-python"), args.Contains("--trust-managed"), args.Contains("--trust-worker"));
                    result = new { enabled = Arg(2) };
                    break;
                case "disable":
                    Store().Disable(Arg(2));
                    new PluginToolApproval(Store()).Revoke(Arg(2));
                    result = new { disabled = Arg(2) };
                    break;
                case "uninstall":
                    result = new { backup = Store().Uninstall(Arg(2)) };
                    break;
                default: throw new ArgumentException("Unknown plugin command");
            }
            writer.WriteLine(JsonSerializer.Serialize(result, PluginPackage.Json));
            return 0;
        }
        catch (Exception error)
        {
            writer.WriteLine(JsonSerializer.Serialize(new { error = error.Message }));
            return 1;
        }
    }

    internal static object Capabilities() => new
    {
        bundledPython = PluginScript.BundledExecutable,
        apiVersion = "1", hostApiVersion = PluginCompatibility.Current, capabilities = PluginCompatibility.Supported,
        distribution = ".gpplugin", mcpTools = true, pythonWorker = true, types = PluginPackage.Types, permissions = PluginPackage.Permissions,
        icons = PluginPackage.Icons, modes = PluginPackage.Modes, positions = PluginPackage.Positions,
        menus = PluginPackage.Menus, bindings = PluginPackage.ContextKeys,
        commands = PluginPackage.Commands, readCommands = PluginPackage.ReadCommands, runtime = "python", runtimes = new[] { "python", "managed", "worker" }, trustRequired = true
    };

    internal static object Create(string directory, string id)
    {
        PluginPackage.CheckId(id);
        var panel = new PanelSpec("inspector", "Layer summary", "right", ["map"], "panel.json", "Properties", ["layer"]);
        var manifest = new PluginManifest(id, id, "1.0.0", "1", new([panel]), ["layers.read", "selection.read"]);
        var view = new PanelView([new("value", "Layer", Bind: "layer.name"), new("value", "Selection", Bind: "selection.count")]);
        var json = new JsonSerializerOptions(PluginPackage.Json)
        {
            WriteIndented = true,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };
        PluginPackage.Require(!Directory.Exists(directory), "Destination already exists");
        Directory.CreateDirectory(directory);
        void Write(string name, object data)
        {
            using var stream = new FileStream(Path.Combine(directory, name), FileMode.CreateNew);
            JsonSerializer.Serialize(stream, data, json);
        }
        Write("plugin.json", manifest);
        Write("panel.json", view);
        var package = PluginPackage.Read(directory);
        return new { directory, package.Digest };
    }
}
