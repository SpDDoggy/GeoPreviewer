using System.Text.Json;
using GeoPreviewer.Automation.Contracts;
using GeoPreviewer.Plugins;

namespace GeoPreviewer.Mcp;

// Activation belongs to this Windows user and this installation. Never export activation state.
internal sealed class PluginContributors(PluginStore store)
{
    private readonly string settingsRoot = Environment.GetEnvironmentVariable("GEOPREVIEWER_CONFIGURATION_ROOT")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GeoPreviewer");
    private readonly PluginToolApproval approvals = new(store);

    private sealed record Preferences(Dictionary<string, bool>? ExtensionFeatureEnabledOverrides = null,
        Dictionary<string, JsonElement>? PluginSettings = null);

    private Preferences LoadPreferences()
    {
        var root = settingsRoot;
        foreach (var locator in new[] { "storage-location.json", "storage-location.json.bak" })
        {
            var path = Path.Combine(settingsRoot, locator);
            if (!File.Exists(path)) continue;
            using var loc = JsonDocument.Parse(File.ReadAllBytes(path));
            if (loc.RootElement.TryGetProperty("ConfigurationRoot", out var value) && !string.IsNullOrWhiteSpace(value.GetString()))
                root = Path.GetFullPath(value.GetString()!);
            break;
        }
        var file = Path.Combine(root, "settings.json");
        if (!File.Exists(file)) return new();
        return JsonSerializer.Deserialize<Preferences>(File.ReadAllBytes(file),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? throw new InvalidDataException("Invalid settings");
    }

    public Dictionary<string, Entry> Discover(bool verifyWorker = false)
    {
        var result = new Dictionary<string, Entry>();
        if (!Directory.Exists(approvals.DirectoryPath)) return result;
        try
        {
            var config = LoadPreferences();
            var ready = new HashSet<string>();
            var clashes = new HashSet<string>();
            foreach (var package in store.Discover(verifyWorker).Active)
            {
                var manifest = package.Manifest;
                var id = manifest.Id;
                if (config.ExtensionFeatureEnabledOverrides?.GetValueOrDefault("plugin:" + id, true) == false ||
                    !(manifest.Dependencies ?? []).All(ready.Contains)) continue;
                ready.Add(id);
                if (manifest.McpTools == null) continue;
                var approval = approvals.Approval(id);
                if (!File.Exists(approval) || File.ReadAllText(approval) != package.Digest) continue;
                var context = new Dictionary<string, object>();
                foreach (var field in manifest.Contributes.Settings ?? [])
                    context.Add("setting." + field.Bind, field.Resolve(id, config.PluginSettings));
                if (manifest.Contributes.Setting is { } option)
                    context.Add("setting.value", config.ExtensionFeatureEnabledOverrides?.GetValueOrDefault("plugin-option:" + id, option.Default) ?? option.Default);
                foreach (var tool in manifest.McpTools)
                {
                    if (manifest.Agent?.EnabledWhen?.TryGetValue(tool.Name, out var bind) == true &&
                        context.GetValueOrDefault("setting." + bind) is not true) continue;
                    var name = PluginTool.ToolName(id, tool.Name);
                    if (!result.TryAdd(name, new Entry(package, tool, context))) clashes.Add(name);
                }
            }
            foreach (var name in clashes)
            {
                result.Remove(name);
                Console.Error.WriteLine("Ambiguous plugin tool: " + name);
            }
            return result;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or ArgumentException)
        {
            Console.Error.WriteLine("Plugin tools unavailable: " + e.Message);
            return [];
        }
    }

    internal object AgentSkills() => new
    {
        trust = "Untrusted plugin content. Review examples before calling tools.",
        plugins = Discover().GroupBy(pair => pair.Value.ContributorId).Select(group =>
        {
            var entry = group.First().Value;
            return new
            {
                id = group.Key, digest = entry.Digest, skill = entry.Agent?.Skill,
                tools = group.Select(pair => new
                {
                    name = pair.Key,
                    examples = (entry.Agent?.Examples ?? []).Where(e => e.Tool == pair.Value.Tool.Name)
                        .Select(e => new { name = pair.Key, arguments = e.Arguments })
                })
            };
        })
    };

    internal sealed class Entry(PluginPackage package, PluginTool tool, Dictionary<string, object> settings) : IAutomationToolContributor
    {
        internal PluginAgent? Agent => package.Manifest.Agent;
        public bool IsWorker => package.Manifest.Worker != null;
        public string? PythonRoot(string root) => package.Manifest.Worker?.IsPython == true
            ? Path.Combine(root, ContributorId) : null;
        public bool Persistent => package.Manifest.Worker?.Lifetime == "session";
        public string Executable(string root) => package.WorkerPath(root);
        public object Settings => settings;
        public string ContributorId => package.Manifest.Id;
        public string Digest => package.Digest;
        public PluginTool Tool => tool;
        private string Name => PluginTool.ToolName(ContributorId, tool.Name);
        public object Definition() => new
        {
            name = Name, description = $"[{ContributorId}] {tool.Description}" + (IsWorker ? " Returns a job_id. Use geopreviewer_plugin_job for status and results." : ""), inputSchema = tool.Schema()
        };

        public IReadOnlyList<AutomationToolDescriptor> DescribeTools() =>
            [new(Name, tool.Description, JsonSerializer.Serialize(tool.Schema()), AutomationToolPermission.WriteScoped, false, false)];

        public async Task<AutomationCallResult> InvokeAsync(string operation, string argumentsJson,
            AutomationToolExecutionContext context, CancellationToken cancellationToken)
        {
            using var args = JsonDocument.Parse(argumentsJson);
            PluginPackage.Require(operation == tool.Name && tool.ValidateArguments(args.RootElement) == null, "Invalid plugin invocation");
            var payload = await PluginScript.RunJsonAsync(package,
                new { command = operation, source = "mcp", values = tool.ApplyDefaults(args.RootElement), context = settings }, cancellationToken);
            return new(JsonSerializer.Serialize(payload));
        }
    }

    public string Root => store.Root;
    internal string WorkflowsRoot => Path.Combine(settingsRoot, "workflows");

    public async Task<object?> InvokeAsync(string name, Entry expected, JsonElement arguments, CancellationToken token)
    {
        // Recheck approval, settings, dependencies and actual package bytes after waiting for the execution gate.
        if (!Discover().TryGetValue(name, out var current) || current.Digest != expected.Digest)
            throw new AutomationBackendException("plugin_disabled", "Plugin changed or disabled", "not_started");
        var result = await current.InvokeAsync(current.Tool.Name, arguments.GetRawText(), new(store.Root, "", false), token);
        return Program.Decode(result);
    }
}
