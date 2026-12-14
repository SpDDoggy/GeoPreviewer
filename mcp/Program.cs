using System.Text;
using System.Text.Json;
using GeoPreviewer.Automation.Contracts;

namespace GeoPreviewer.Mcp;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        Console.InputEncoding = new UTF8Encoding(false);
        Console.OutputEncoding = new UTF8Encoding(false);
        var wire = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true };
        Console.SetOut(Console.Error); // Product/library diagnostics must never corrupt MCP stdout.

        if (args.Contains("--protocol-test"))
        {
            new McpServer(new EchoBackend(), Console.In, wire).RunAsync().GetAwaiter().GetResult();
            return 0;
        }

        try
        {
            var explicitAppRoot = Value(args, "--app-root");

            if (args.FirstOrDefault() == "--agents")
                return SelfExposureCli.RunAgents(args);

            if (args.FirstOrDefault() == "--plugin") return PluginCli.Run(args, explicitAppRoot, wire);

            if (args.Contains("--describe"))
                return SelfExposureCli.RunDescribe(explicitAppRoot, wire);

            var printConfigIndex = Array.IndexOf(args, "--print-config");
            if (printConfigIndex >= 0)
            {
                var target = printConfigIndex + 1 < args.Length && !args[printConfigIndex + 1].StartsWith("--", StringComparison.Ordinal)
                    ? args[printConfigIndex + 1]
                    : "generic";
                return SelfExposureCli.RunPrintConfig(target, explicitAppRoot, wire);
            }

            if (args.Contains("--update-install-manifest"))
                return SelfExposureCli.RunUpdateInstallManifest();

            using var lifetime = new StdioLifetime();
            if (args.Contains("--attach"))
            {
                if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
                int? pid = null;
                var value = Value(args, "--attach");
                if (value != null && !value.StartsWith("--", StringComparison.Ordinal))
                    pid = int.TryParse(value, out var n) && n > 0 ? n : throw new ArgumentException("Expected --attach [pid].");
                ProductHostLoader.TryResolveProduct(explicitAppRoot, out var product, out _);
                lifetime.RunAsync(new McpServer(new AttachedBackend(pid), Console.In, wire, attached: true)
                    { Sdk = PluginSdk.Find(product?.InstallRoot) }).GetAwaiter().GetResult();
                return 0;
            }

            var location = ProductHostLoader.ResolveProduct(explicitAppRoot);
            var sessionRoot = Path.GetFullPath(Value(args, "--state-root")
                ?? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeoPreviewer.Mcp",
                    "sessions",
                    Guid.NewGuid().ToString("N")));

            EnsureOutsideDirectory(sessionRoot, location.AppRoot, "State root must be outside product app directory.");
            if (!string.IsNullOrWhiteSpace(location.InstallRoot))
                EnsureOutsideDirectory(sessionRoot, location.InstallRoot, "State root must be outside product installation.");

            var workspace = Value(args, "--plugin-workspace");
            if (workspace != null)
            {
                if (!Path.IsPathFullyQualified(workspace)) throw new ArgumentException("Expected absolute plugin workspace");
                EnsureOutsideDirectory(workspace, location.InstallRoot ?? location.AppRoot, "Use a separate workspace");
                Directory.CreateDirectory(workspace);
                GeoPreviewer.Plugins.PluginPackage.PlainPath(workspace);
            }
            var contributors = workspace == null
                ? new PluginContributors(GeoPreviewer.Plugins.PluginStore.ForInstallation(location.InstallRoot ?? location.AppRoot))
                : null;
            Environment.SetEnvironmentVariable("GEOPREVIEWER_ISOLATED_MCP", "1");
            Environment.SetEnvironmentVariable("GEOPREVIEWER_PLUGIN_WORKSPACE", workspace);
            InitializeIsolatedSession(sessionRoot);
            ProductHostLoader.ConfigureAssemblyResolution(location);

            var factory = ProductHostLoader.LoadHostFactory(location);
            var hostOptions = new AutomationHostOptions(
                ProductRoot: location.AppRoot,
                SessionRoot: sessionRoot,
                PackagingMode: location.PackagingMode,
                ManifestPath: location.ManifestPath,
                ServerVersion: McpServer.ServerVersion);

            using var hostHandle = new AsyncDisposableSyncWrapper(factory.Create(hostOptions));
            var host = hostHandle.Host;
            var backend = new ContractAutomationBackend(host, workspace);
            var server = new McpServer(backend, Console.In, wire, pluginDevelopment: workspace != null)
                { Sdk = PluginSdk.Find(location.InstallRoot), Contributors = contributors, SessionRoot = sessionRoot };
            if (server.Sdk != null) server.Sdk.Contributors = contributors;
            return host.RunHostLoop(token => lifetime.RunAsync(server, token));
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static void InitializeIsolatedSession(string sessionRoot)
    {
        Directory.CreateDirectory(sessionRoot);
        var configuration = Path.Combine(sessionRoot, "configuration");
        Directory.CreateDirectory(configuration);
        var settings = Path.Combine(configuration, "settings.json");
        if (!File.Exists(settings))
        {
            File.WriteAllText(settings, JsonSerializer.Serialize(new
            {
                SettingsSchemaVersion = 11,
                AutomaticallyCheckForUpdates = false,
                MainSpatialViewMode = "spatial",
                MainPreviewOpen = true,
                MainWindowWidth = 1500,
                MainPreviewWindowWidth = 1500,
                MainWindowHeight = 950,
                MainNavigationWidth = 280,
                DiagnosticLoggingEnabled = true,
                PerformanceLoggingEnabled = true,
                PreviewCacheDirectory = Path.Combine(sessionRoot, "cache"),
                LogDirectory = Path.Combine(sessionRoot, "logs"),
                BasemapEnabled = false,
                CreateRenderCacheAfterDisplay = false
            }));
        }

        Environment.SetEnvironmentVariable("GEOPREVIEWER_CONFIGURATION_ROOT", configuration);
        Environment.SetEnvironmentVariable("GEOPREVIEWER_LOCAL_STATE_ROOT", Path.Combine(sessionRoot, "local-state"));
        Environment.SetEnvironmentVariable("GEOPREVIEWER_LAYOUT_STORAGE_ROOT", Path.Combine(sessionRoot, "layouts"));
    }

    private static void EnsureOutsideDirectory(string candidatePath, string forbiddenRoot, string message)
    {
        var candidate = Path.TrimEndingDirectorySeparator(Path.GetFullPath(candidatePath));
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(forbiddenRoot));
        if (candidate.Equals(root, StringComparison.OrdinalIgnoreCase)
            || candidate.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException(message);
    }

    private static string? Value(string[] args, string name)
    {
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    private sealed class ContractAutomationBackend(IAutomationHost host, string? workspace) : IAutomationBackend
    {
        public async Task<object?> InvokeAsync(string operation, JsonElement arguments, CancellationToken cancellationToken)
        {
            if (operation == "plugin_dev" && workspace != null)
            {
                var action = arguments.GetProperty("action").GetString();
                if (action == "capabilities") return PluginCli.Capabilities();
                if (action is "validate" or "create")
                {
                    GeoPreviewer.Plugins.PluginPackage.PlainPath(workspace);
                    var id = GeoPreviewer.Plugins.PluginPackage.CheckId(arguments.GetProperty("id").GetString()!);
                    if (action == "create") return PluginCli.Create(Path.Combine(workspace, id), id);
                    var package = new GeoPreviewer.Plugins.PluginStore(workspace).Inspect(id);
                    return JsonSerializer.SerializeToElement(new { package.Digest, package.Manifest }, GeoPreviewer.Plugins.PluginPackage.Json);
                }
            }
            var result = await host.InvokeAsync(operation, arguments.GetRawText(), cancellationToken);
            return Decode(result);
        }
    }

    internal static object Decode(AutomationCallResult result)
    {
        if (result.IsError)
        {
            var effect = result.Effect switch
            {
                AutomationEffect.NotStarted => "not_started",
                AutomationEffect.Applied => "applied",
                _ => "unknown"
            };
            throw new AutomationBackendException(
                result.ErrorCode ?? "backend_error",
                result.ErrorMessage ?? result.ErrorCode ?? "Host returned error.",
                effect);
        }
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(result.PayloadJson) ? "{}" : result.PayloadJson);
        return doc.RootElement.Clone();
    }

    private sealed class AsyncDisposableSyncWrapper(IAutomationHost host) : IDisposable
    {
        public IAutomationHost Host { get; } = host;
        public void Dispose() => Host.DisposeAsync().AsTask().GetAwaiter().GetResult();
    }

    private sealed class EchoBackend : IAutomationBackend
    {
        public Task<object?> InvokeAsync(string operation, JsonElement arguments, CancellationToken cancellationToken)
        {
            if (Environment.GetEnvironmentVariable("GEOPREVIEWER_MCP_TEST_THROW") == "1")
                throw new InvalidOperationException("controlled test failure");
            if (int.TryParse(Environment.GetEnvironmentVariable("GEOPREVIEWER_MCP_TEST_DELAY_MS"), out var delay) && delay > 0)
            {
                return Delay(operation, delay,
                    Environment.GetEnvironmentVariable("GEOPREVIEWER_MCP_TEST_IGNORE_CANCEL") == "1"
                        ? CancellationToken.None
                        : cancellationToken);
            }

            return Task.FromResult<object?>(operation is "preview_layout" or "capture_viewport" or "capture_window" or "capture_layer_snapshot"
                ? new { image_base64 = "iVBORw0KGgo=", mimeType = "image/png" }
                : (object)new { operation, args = arguments });
        }

        private static async Task<object?> Delay(string operation, int delay, CancellationToken token)
        {
            await Task.Delay(delay, token);
            return new { operation };
        }
    }
}
