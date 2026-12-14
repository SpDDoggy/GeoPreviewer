using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace GeoPreviewer.Plugins;

// A separate process protects the UI from script failures. It is not a security sandbox.
internal static class PluginScript
{
    // Resolve relative to the running product assembly, never a workspace or an MCP client's app-root.
    internal static string? BundledExecutable
    {
        get
        {
            if (!OperatingSystem.IsWindows()) return null;
            var libraries = new FileInfo(typeof(PluginScript).Assembly.Location).Directory;
            return libraries?.Name.Equals("libraries", StringComparison.OrdinalIgnoreCase) == true && libraries.Parent is { } app
                ? Path.Combine(app.FullName, "runtime", "python", "python.exe") : null;
        }
    }

    internal static string ResolveInterpreter(string? configured, string? bundled)
    {
        if (!string.IsNullOrWhiteSpace(configured))
        {
            if (!Path.IsPathFullyQualified(configured) || !File.Exists(configured))
                throw new FileNotFoundException("GEOPREVIEWER_PYTHON must point to an existing absolute executable path", configured);
            return configured;
        }
        if (bundled == null) return OperatingSystem.IsWindows() ? "python.exe" : "python3";
        if (!File.Exists(bundled)) throw new FileNotFoundException("Embedded Python missing. Repair the GeoPreviewer installation.", bundled);
        return bundled;
    }

    // Keep stdlib first. Never load cwd, user site packages or execute .pth files from vendor.
    internal static void ConfigureModule(ProcessStartInfo start, string root, string entry)
    {
        start.FileName = ResolveInterpreter(Environment.GetEnvironmentVariable("GEOPREVIEWER_PYTHON"), BundledExecutable);
        start.ArgumentList.Clear();
        foreach (var argument in new[] { "-I", "-B", "-S", "-u", "-X", "utf8", "-c",
            """
            import os, sys, runpy
            root, entry = sys.argv[1:]
            sys.dont_write_bytecode = True
            sys.path.extend([root, os.path.dirname(entry), os.path.join(root, 'vendor')])
            sys.argv = [entry]
            runpy.run_path(entry, run_name='__main__')
            """, root, entry })
            start.ArgumentList.Add(argument);
    }

    public static async Task<Dictionary<string, string>> RunAsync(PluginPackage package, object input, CancellationToken token)
    {
        var values = await RunJsonAsync(package, input, token).ConfigureAwait(false);
        return values.ToDictionary(kv => kv.Key, kv => kv.Value.ToString());
    }

    internal static async Task<Dictionary<string, JsonElement>> RunJsonAsync(PluginPackage package, object input, CancellationToken token)
    {
        var file = package.Manifest.Script ?? throw new InvalidOperationException("Missing script");
        var source = new UTF8Encoding(false, true).GetString(package.Files[file]).TrimStart('\uFEFF');
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        var ct = timeout.Token;
        ct.ThrowIfCancellationRequested();
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = ResolveInterpreter(Environment.GetEnvironmentVariable("GEOPREVIEWER_PYTHON"), BundledExecutable),
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = Path.GetTempPath(),
                ArgumentList = { "-I", "-X", "utf8", "-c",
                    "import sys,json,io; p=json.loads(sys.stdin.read()); sys.stdin=io.StringIO(json.dumps(p['input'])); exec(compile(p['source'],'plugin.py','exec'),{'__name__':'__main__'})" }
            }
        };
        var multiFile = package.Manifest.Worker?.IsPython == true;
        if (multiFile)
        {
            var root = package.Payload!.DirectoryPath;
            await Task.Run(() =>
            {
                var installed = PluginPackage.Read(root);
                PluginPackage.Require(installed.Digest == package.Digest, "Python plugin changed; review and enable it again");
                WorkerPayload.Snapshot(root, installed);
            }, ct).ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            ConfigureModule(process.StartInfo, root, WorkerPayload.Resolve(root, file));
        }
        process.Start();
        using var registration = ct.Register(() =>
        {
            try { if (!process.HasExited) process.Kill(true); }
            catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        });
        async Task<string> ReadAsync(StreamReader stream)
        {
            var data = new char[65537];
            var length = await stream.ReadBlockAsync(data, ct).ConfigureAwait(false);
            if (length == data.Length)
            {
                timeout.Cancel();
                throw new InvalidDataException("Plugin output exceeds 64K characters");
            }
            return new string(data, 0, length);
        }
        try
        {
            var stdout = ReadAsync(process.StandardOutput);
            var stderr = ReadAsync(process.StandardError);
            var request = multiFile ? JsonSerializer.Serialize(input, PluginPackage.Json)
                : JsonSerializer.Serialize(new { source, input }, PluginPackage.Json);
            await process.StandardInput.WriteAsync(request.AsMemory(), ct).ConfigureAwait(false);
            process.StandardInput.Close();
            await Task.WhenAll(stdout, stderr, process.WaitForExitAsync(ct)).ConfigureAwait(false);
            if (process.ExitCode != 0) throw new InvalidDataException((await stderr).Trim());
            var values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(await stdout, PluginPackage.Json)
                ?? throw new InvalidDataException("Expected a JSON object");
            return values;
        }
        finally { if (!process.HasExited) timeout.Cancel(); }
    }
}
