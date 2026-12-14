using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using GeoPreviewer.Automation.Contracts;

namespace GeoPreviewer.Mcp;

internal sealed record ProductLocation(
    string AppRoot,
    string ManagedRoot,
    string? InstallRoot,
    string PackagingMode,
    string? ManifestPath,
    string ExecutablePath);

internal static class ProductHostLoader
{
    public static ProductLocation ResolveProduct(string? explicitAppRoot)
    {
        var executablePath = ResolveExecutablePath();

        if (!string.IsNullOrWhiteSpace(explicitAppRoot))
        {
            var fullAppRoot = Path.GetFullPath(explicitAppRoot);
            return BuildLocation(fullAppRoot, executablePath, explicitOverride: true);
        }

        // 1. Companion exe located directly inside <InstallRoot>/app/
        var exeDir = Path.GetDirectoryName(executablePath);
        if (!string.IsNullOrEmpty(exeDir) && TryBuildBundledLocation(exeDir, executablePath, out var fromExe))
            return fromExe;

        // 2. Managed assembly running from <InstallRoot>/app/libraries/
        var baseDir = Path.GetFullPath(AppContext.BaseDirectory);
        var baseDirInfo = new DirectoryInfo(Path.TrimEndingDirectorySeparator(baseDir));
        if (baseDirInfo.Name.Equals("libraries", StringComparison.OrdinalIgnoreCase)
            && baseDirInfo.Parent is { } parentApp
            && TryBuildBundledLocation(parentApp.FullName, executablePath, out var fromLibraries))
            return fromLibraries;

        // 3. Flat local development/build output directory containing GeoPreviewer.dll
        if (File.Exists(Path.Combine(baseDir, "GeoPreviewer.dll")))
        {
            return new ProductLocation(
                AppRoot: baseDir,
                ManagedRoot: baseDir,
                InstallRoot: baseDir,
                PackagingMode: "local_flat",
                ManifestPath: FindExistingManifest(baseDir),
                ExecutablePath: executablePath);
        }

        throw new ArgumentException(
            "Unable to auto-discover GeoPreviewer app directory. Pass --app-root <GeoPreviewer app directory> or run the bundled app/GeoPreviewer.Mcp.exe.");
    }

    public static bool TryResolveProduct(string? explicitAppRoot, out ProductLocation? location, out string? error)
    {
        try
        {
            location = ResolveProduct(explicitAppRoot);
            error = null;
            return true;
        }
        catch (Exception ex)
        {
            location = null;
            error = ex.Message;
            return false;
        }
    }

    public static void ConfigureAssemblyResolution(ProductLocation location)
    {
        // Existing product path resolution remains identical to an ordinary grouped install.
        AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY",
            Path.TrimEndingDirectorySeparator(location.ManagedRoot) + Path.DirectorySeparatorChar);

        AssemblyLoadContext.Default.Resolving += (_, name) =>
        {
            if (string.Equals(name.Name, "GeoPreviewer.Automation.Contracts", StringComparison.OrdinalIgnoreCase))
                return typeof(IAutomationHost).Assembly;

            var path = Path.Combine(location.ManagedRoot, name.Name + ".dll");
            return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
        };

        AssemblyLoadContext.Default.ResolvingUnmanagedDll += (_, name) =>
        {
            var filename = name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ? name : name + ".dll";
            foreach (var directory in new[]
            {
                Path.Combine(location.AppRoot, "native"),
                location.ManagedRoot,
                Path.Combine(location.AppRoot, "runtime")
            })
            {
                var candidate = Path.Combine(directory, filename);
                if (File.Exists(candidate))
                    return NativeLibrary.Load(candidate);
            }

            return IntPtr.Zero;
        };
    }

    public static IAutomationHostFactory LoadHostFactory(ProductLocation location)
    {
        var entryAssemblyPath = Path.Combine(location.ManagedRoot, "GeoPreviewer.dll");
        if (!File.Exists(entryAssemblyPath))
            throw new FileNotFoundException($"GeoPreviewer entry assembly missing: {entryAssemblyPath}", entryAssemblyPath);

        var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(entryAssemblyPath);
        var attribute = assembly.GetCustomAttribute<AutomationHostFactoryAttribute>()
            ?? throw new InvalidOperationException(
                "GeoPreviewer.dll does not expose AutomationHostFactoryAttribute. Ensure product build matches M1+ automation contracts.");

        if (Activator.CreateInstance(attribute.FactoryType) is not IAutomationHostFactory factory)
            throw new InvalidOperationException(
                $"Type '{attribute.FactoryType.FullName}' does not implement IAutomationHostFactory.");

        var required = AutomationContractVersion.Current;
        if (!factory.ContractVersion.IsCompatibleWith(required))
            throw new InvalidOperationException(
                $"Incompatible automation contract version: product provides {factory.ContractVersion}, MCP requires {required.Major}.x (>= {required}).");

        return factory;
    }

    public static string? ComputeFileSha256(string path) =>
        File.Exists(path) ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))) : null;

    private static ProductLocation BuildLocation(string fullAppRoot, string executablePath, bool explicitOverride)
    {
        var groupedManaged = Path.Combine(fullAppRoot, "libraries");
        if (File.Exists(Path.Combine(groupedManaged, "GeoPreviewer.dll")))
        {
            var installRoot = Directory.GetParent(Path.TrimEndingDirectorySeparator(fullAppRoot))?.FullName;
            var isSelfBundled = !explicitOverride || IsInsideDirectory(executablePath, fullAppRoot);
            return new ProductLocation(
                AppRoot: fullAppRoot,
                ManagedRoot: groupedManaged,
                InstallRoot: installRoot,
                PackagingMode: isSelfBundled ? "bundled_companion" : "external_app_root",
                ManifestPath: installRoot is null ? null : FindExistingManifest(installRoot),
                ExecutablePath: executablePath);
        }

        if (File.Exists(Path.Combine(fullAppRoot, "GeoPreviewer.dll")))
        {
            return new ProductLocation(
                AppRoot: fullAppRoot,
                ManagedRoot: fullAppRoot,
                InstallRoot: fullAppRoot,
                PackagingMode: explicitOverride ? "external_flat_root" : "local_flat",
                ManifestPath: FindExistingManifest(fullAppRoot),
                ExecutablePath: executablePath);
        }

        throw new FileNotFoundException($"GeoPreviewer.dll not found under '{fullAppRoot}' or '{groupedManaged}'.");
    }

    private static bool TryBuildBundledLocation(string appDir, string executablePath, out ProductLocation location)
    {
        var fullAppDir = Path.GetFullPath(appDir);
        var managed = Path.Combine(fullAppDir, "libraries");
        if (File.Exists(Path.Combine(managed, "GeoPreviewer.dll")))
        {
            var installRoot = Directory.GetParent(Path.TrimEndingDirectorySeparator(fullAppDir))?.FullName;
            var companionExe = Path.Combine(fullAppDir, OperatingSystem.IsWindows() ? "GeoPreviewer.Mcp.exe" : "GeoPreviewer.Mcp");
            location = new ProductLocation(
                AppRoot: fullAppDir,
                ManagedRoot: managed,
                InstallRoot: installRoot,
                PackagingMode: "bundled_companion",
                ManifestPath: installRoot is null ? null : FindExistingManifest(installRoot),
                ExecutablePath: File.Exists(companionExe) ? companionExe : executablePath);
            return true;
        }

        location = null!;
        return false;
    }

    private static string ResolveExecutablePath()
    {
        var processPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(processPath))
            return Path.GetFullPath(processPath);
        return Path.Combine(Path.GetFullPath(AppContext.BaseDirectory), "GeoPreviewer.Mcp.dll");
    }

    private static string? FindExistingManifest(string installRoot)
    {
        var candidate = Path.Combine(installRoot, "resources", "mcp", "mcp-manifest.json");
        return File.Exists(candidate) ? candidate : null;
    }

    private static bool IsInsideDirectory(string path, string directory)
    {
        var fullPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        var fullDir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory));
        return fullPath.Equals(fullDir, StringComparison.OrdinalIgnoreCase)
            || fullPath.StartsWith(fullDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
