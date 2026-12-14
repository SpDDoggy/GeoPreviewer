using System.Text;
using System.Text.Json;
using GeoPreviewer.Automation.Contracts;

namespace GeoPreviewer.Mcp;

/// <summary>
/// Discovery is read-only. Only --agents sync/remove manages current-user connections.
/// </summary>
internal static class SelfExposureCli
{
    private static readonly JsonSerializerOptions PrettyJson = new() { WriteIndented = true };

    private static readonly string[] SupportedFormats =
        ["gdb", "shp", "mdb", "gpkg", "geojson", "kml", "kmz", "dwg", "dxf", "tif", "img", "zip"];

    public static int RunAgents(string[] args)
    {
        if (args.Length is not (2 or 4) || args[1] is not ("status" or "sync" or "remove")
            || (args.Length == 4 && args[2] != "--client")) return 2;
        var location = ProductHostLoader.ResolveProduct(null);
        if (location.PackagingMode != "bundled_companion" || location.InstallRoot is null) return 2;
        var script = Path.Combine(location.InstallRoot, "resources", "mcp", "agent_setup.py");
        var start = new System.Diagnostics.ProcessStartInfo
        {
            FileName = Path.Combine(location.AppRoot, "runtime", "python", "python.exe"),
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true,
            ArgumentList = { "-I", "-B", "-X", "utf8", script }
        };
        foreach (var arg in args.Skip(1)) start.ArgumentList.Add(arg);
        using var process = System.Diagnostics.Process.Start(start) ?? throw new IOException("Cannot start agent setup");
        var response = process.StandardOutput.ReadToEndAsync();
        if (!process.WaitForExit(30000))
        {
            process.Kill(true);
            return 1;
        }
        using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false));
        output.Write(response.GetAwaiter().GetResult());
        return process.ExitCode;
    }

    public static int RunDescribe(string? explicitAppRoot, TextWriter output)
    {
        ProductHostLoader.TryResolveProduct(explicitAppRoot, out var location, out var error);
        var manifest = BuildManifestObject(location, error);
        output.WriteLine(JsonSerializer.Serialize(manifest, PrettyJson));
        return location is not null ? 0 : 1;
    }

    public static int RunPrintConfig(string target, string? explicitAppRoot, TextWriter output)
    {
        var normalized = string.IsNullOrWhiteSpace(target) ? "generic" : target.Trim().ToLowerInvariant();
        if (normalized is not ("claude" or "codex" or "cursor" or "vscode" or "generic"))
        {
            Console.Error.WriteLine($"Unsupported --print-config target '{target}'. Use one of: claude, codex, cursor, vscode, generic.");
            return 2;
        }

        var location = ProductHostLoader.ResolveProduct(explicitAppRoot);
        var (command, args) = ResolveClientInvocation(location);

        switch (normalized)
        {
            case "codex":
                output.WriteLine(BuildCodexToml(command, args));
                break;
            case "vscode":
                output.WriteLine(JsonSerializer.Serialize(new
                {
                    servers = new Dictionary<string, object>
                    {
                        ["geopreviewer"] = new { type = "stdio", command, args }
                    }
                }, PrettyJson));
                break;
            default:
                output.WriteLine(JsonSerializer.Serialize(new
                {
                    mcpServers = new Dictionary<string, object>
                    {
                        ["geopreviewer"] = new { command, args }
                    }
                }, PrettyJson));
                break;
        }

        return 0;
    }

    /// <summary>
    /// Internal installer self-check and manifest stamper. Strictly restricted to writing
    /// <InstallRoot>/resources/mcp/mcp-manifest.json derived from this executable's own bundled install root.
    /// </summary>
    public static int RunUpdateInstallManifest()
    {
        var location = ProductHostLoader.ResolveProduct(explicitAppRoot: null);
        if (!string.Equals(location.PackagingMode, "bundled_companion", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(location.InstallRoot))
        {
            Console.Error.WriteLine("--update-install-manifest is only allowed for a bundled grouped GeoPreviewer installation.");
            return 2;
        }

        ProductHostLoader.ConfigureAssemblyResolution(location);
        var factory = ProductHostLoader.LoadHostFactory(location);
        var targetDirectory = Path.Combine(location.InstallRoot, "resources", "mcp");
        var targetPath = Path.Combine(targetDirectory, "mcp-manifest.json");
        Directory.CreateDirectory(targetDirectory);

        if (PluginSdk.Find(location.InstallRoot) is null)
            throw new InvalidDataException("Incomplete plugin SDK or UI Kit.");
        var updatedLocation = location with { ManifestPath = targetPath };
        var manifest = BuildManifestObject(updatedLocation, resolutionError: null, verifiedContractVersion: factory.ContractVersion.ToString());
        var json = JsonSerializer.Serialize(manifest, PrettyJson);
        var tempPath = targetPath + ".tmp";
        File.WriteAllText(tempPath, json, new UTF8Encoding(false));
        File.Move(tempPath, targetPath, overwrite: true);
        return 0;
    }

    internal static object BuildManifestObject(
        ProductLocation? location,
        string? resolutionError = null,
        string? verifiedContractVersion = null)
    {
        string command;
        string[] args;
        if (location is not null)
            (command, args) = ResolveClientInvocation(location);
        else
            (command, args) = (Environment.ProcessPath ?? "GeoPreviewer.Mcp.exe", []);

        var entryAssemblyPath = location is null ? null : Path.Combine(location.ManagedRoot, "GeoPreviewer.dll");
        var entrySha = entryAssemblyPath is null ? null : ProductHostLoader.ComputeFileSha256(entryAssemblyPath);
        var productVersion = entryAssemblyPath is not null && File.Exists(entryAssemblyPath)
            ? System.Diagnostics.FileVersionInfo.GetVersionInfo(entryAssemblyPath).ProductVersion
            : null;

        var sdk = PluginSdk.Find(location?.InstallRoot);
        return new
        {
            schemaVersion = 1,
            server = new
            {
                name = "geopreviewer",
                displayName = "GeoPreviewer 5 MCP",
                version = McpServer.ServerVersion,
                protocolVersion = McpServer.ProtocolVersion,
                contractVersion = verifiedContractVersion ?? AutomationContractVersion.Current.ToString(),
                transport = "stdio",
                command,
                args
            },
            product = new
            {
                name = "GeoPreviewer",
                version = productVersion,
                bundleVersion = McpServer.BundleVersion,
                appRoot = location?.AppRoot,
                installRoot = location?.InstallRoot,
                packagingMode = location?.PackagingMode ?? "unresolved",
                manifestPath = location?.ManifestPath,
                entryAssemblyPath,
                entryAssemblySha256 = entrySha,
                resolutionError
            },
            capabilities = new
            {
                headlessDataTools = true,
                windowlessDiagnostics = true,
                isolatedDesktopRender = true,
                windowAttachment = new { supported = OperatingSystem.IsWindows(), enabledByDefault = false,
                    arguments = "--attach [pid]", desktopFlag = "--enable-mcp-attach" },
                writeMode = "export_only_non_source",
                supportsPluginContributors = true,
                supportsPluginWorkflows = true,
                passiveDiscoveryOnly = false,
                touchesThirdPartyClientConfigs = true,
                agentRegistration = "current_user",
                supportedFormats = SupportedFormats
            },
            pluginSdk = sdk?.Describe(),
            tools = (sdk == null ? McpServer.ToolNames : McpServer.ToolNames.Append(PluginSdk.Tool))
                .Append(PluginWorkflow.Name),

            cli = new
            {
                agents = new[] { "--agents", "<status|sync|remove>", "[--client <name>]" },
                pack = new[] { "--plugin", "pack", "<directory>", "<output.gpplugin>" },
                pluginTools = new[] { "--plugin", "mcp-list" },
                pluginSdk = new[] { "--plugin", "sdk" },
                describe = new[] { "--describe" },
                printConfig = new[] { "--print-config", "<claude|codex|cursor|vscode|generic>" }
            }
        };
    }

    private static (string Command, string[] Args) ResolveClientInvocation(ProductLocation location)
    {
        var isDotNetHost = Path.GetFileNameWithoutExtension(location.ExecutablePath)
            .Equals("dotnet", StringComparison.OrdinalIgnoreCase);

        if (isDotNetHost)
        {
            var dllPath = typeof(SelfExposureCli).Assembly.Location;
            return location.PackagingMode == "bundled_companion"
                ? (location.ExecutablePath, [dllPath])
                : (location.ExecutablePath, [dllPath, "--app-root", location.AppRoot]);
        }

        return location.PackagingMode == "bundled_companion"
            ? (location.ExecutablePath, [])
            : (location.ExecutablePath, ["--app-root", location.AppRoot]);
    }

    private static string BuildCodexToml(string command, string[] args)
    {
        var sb = new StringBuilder();
        sb.AppendLine("[mcp_servers.geopreviewer]");
        sb.AppendLine($"command = {JsonSerializer.Serialize(command)}");
        sb.Append("args = [");
        sb.Append(string.Join(", ", args.Select(a => JsonSerializer.Serialize(a))));
        sb.AppendLine("]");
        sb.AppendLine("tool_timeout_sec = 130");
        return sb.ToString().TrimEnd();
    }
}
