using System.Security.Cryptography;
using System.Text;

namespace GeoPreviewer.Plugins;

internal sealed record PluginProblem(string Id, string Error);
internal sealed record PluginCatalog(IReadOnlyList<PluginPackage> Active, IReadOnlyList<PluginProblem> Problems);

internal sealed class PluginStore(string root)
{
    public string Root { get; } = Path.GetFullPath(root);
    private string Folder(string id) => Path.Combine(Root, PluginPackage.CheckId(id));
    private string Approval(string id) => Path.Combine(Root, "." + PluginPackage.CheckId(id) + ".enabled");

    public static PluginStore ForInstallation(string installRoot)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(installRoot));
        var legacy = Path.Combine(root, "plugins");
        // Portable layouts and installations with existing packages retain their original store.
        if (!File.Exists(Path.Combine(root, "unins000.exe")) || File.Exists(Path.Combine(legacy, ".change.lock")) ||
            Directory.Exists(legacy) && Directory.EnumerateDirectories(legacy).Any(d => !Path.GetFileName(d).StartsWith('.')))
            return new(legacy);
        var local = Environment.GetEnvironmentVariable("GEOPREVIEWER_LOCAL_STATE_ROOT")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeoPreviewer");
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(root.ToUpperInvariant())))[..16];
        return new(Path.Combine(local, "plugins", key));
    }

    // Only tool listing may reuse a snapshot. Execution and approval always hash the files.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string,
        (PluginPackage Package, Dictionary<string, (long, long)> Snapshot)> _workerCache = new();

    public PluginPackage Inspect(string id)
    {
        var package = PluginPackage.Read(Folder(id));
        PluginPackage.Require(package.Manifest.Id == id, $"Plugin folder must match id: {id}");
        if (package.Manifest.Worker is { } worker)
            _workerCache[id] = (package, WorkerPayload.Snapshot(Folder(id), package));
        else _workerCache.TryRemove(id, out _);
        return package;
    }

    private PluginPackage InspectForListing(string id, string digest)
    {
        if (_workerCache.TryGetValue(id, out var cached) && cached.Package.Digest == digest)
        {
            var current = WorkerPayload.Snapshot(Folder(id), cached.Package);
            if (current.Count == cached.Snapshot.Count &&
                current.All(item => cached.Snapshot.TryGetValue(item.Key, out var old) && old == item.Value))
                return cached.Package;
        }
        return Inspect(id);
    }

    public PluginCatalog Discover(bool verifyWorker = true)
    {
        var problems = new List<PluginProblem>();
        if (!Directory.Exists(Root)) return new([], problems);
        var pending = new SortedDictionary<string, PluginPackage>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(Root, ".*.enabled", SearchOption.TopDirectoryOnly))
        {
            var id = Path.GetFileNameWithoutExtension(file).TrimStart('.');
            try
            {
                PluginPackage.Require(Path.GetFileName(file) == Path.GetFileName(Approval(id)), "Invalid activation file");
                PluginPackage.PlainPath(file);
                PluginPackage.Require(new FileInfo(file).Length == 64, "Invalid activation digest");
                var approved = File.ReadAllText(file);
                var package = verifyWorker ? Inspect(id) : InspectForListing(id, approved);
                PluginPackage.Require(approved == package.Digest,
                    "Package changed; validate and enable again");
                pending.Add(id, package);
            }
            catch (Exception ex) { problems.Add(new(id, ex.Message)); }
        }

        return Resolve(pending, problems);
    }

    public static PluginCatalog Resolve(SortedDictionary<string, PluginPackage> pending, List<PluginProblem> problems)
    {
        var active = new List<PluginPackage>();
        var ready = new HashSet<string>();
        var versions = pending.ToDictionary(x => x.Key, x => x.Value.Manifest);
        foreach (var (id, package) in pending.ToArray())
            foreach (var dep in package.Manifest.Dependencies ?? [])
                if (versions.TryGetValue(dep, out var provider) && PluginDependencyVersions.Error(package.Manifest, provider) is { } error)
                {
                    problems.Add(new(id, error));
                    pending.Remove(id);
                    break;
                }
        while (pending.Count > 0)
        {
            var before = pending.Count;
            foreach (var (id, package) in pending.ToArray())
            {
                if (!(package.Manifest.Dependencies ?? []).All(ready.Contains)) continue;
                active.Add(package);
                pending.Remove(id);
                ready.Add(id);
            }
            if (before == pending.Count) break;
        }
        foreach (var (id, package) in pending)
            problems.Add(new(id, "Missing, disabled or cyclic dependencies: " +
                string.Join(", ", package.Manifest.Dependencies!.Where(key => !ready.Contains(key)))));
        return new(active, problems);
    }

    public void Install(PluginPackage package) => Apply(package, null, false, false, false, false);

    private FileStream Lock()
    {
        Directory.CreateDirectory(Root);
        PluginPackage.PlainPath(Root);
        return new FileStream(Path.Combine(Root, ".change.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    public string? Apply(PluginPackage package, string? previousDigest, bool enable, bool trustScript,
        bool trustManaged, bool allowMcp, bool enableOnly = false, bool trustWorker = false)
    {
        using var guard = Lock();
        var id = package.Manifest.Id;
        var target = Folder(id);
        if (previousDigest == null && Directory.Exists(target)) throw new IOException($"Already installed: {id}");
        if (previousDigest != null) PluginPackage.Require(Inspect(id).Digest == previousDigest, "Installed plugin changed");
        PluginPackage.Require(!enableOnly || enable && previousDigest == package.Digest, "Invalid activation");
        PluginPackage.Require(!allowMcp || enable && package.Manifest.McpTools != null, "Invalid MCP approval");
        if (!enable) CheckDependents(id);
        else if (previousDigest != null)
            foreach (var consumer in Discover().Active)
                if (PluginDependencyVersions.Error(consumer.Manifest, package.Manifest) is { } error)
                    throw new InvalidDataException(error);
        var tools = new PluginToolApproval(this);
        var backup = Path.Combine(Root, ".removed-" + id + "-" + Guid.NewGuid().ToString("N"));
        var marker = Approval(id);
        var saved = marker + ".bak-" + Guid.NewGuid().ToString("N");
        if (File.Exists(marker)) File.Move(marker, saved);
        var moved = false;
        var installed = false;
        try
        {
            if (!enableOnly)
            {
                if (previousDigest != null)
                {
                    Directory.Move(target, backup);
                    moved = true;
                }
                Stage(package);
                installed = true;
            }
            if (enable) EnableCore(id, package.Digest, trustScript, trustManaged, trustWorker);
            if (allowMcp) tools.Approve(id, package.Digest);
            else tools.Revoke(id);
        }
        catch
        {
            File.Delete(marker);
            if (installed) Directory.Move(target, Path.Combine(Root, ".failed-" + Guid.NewGuid().ToString("N")));
            if (moved) Directory.Move(backup, target);
            if (File.Exists(saved)) File.Move(saved, marker);
            throw;
        }
        File.Delete(saved);
        return moved ? backup : null;
    }

    private void Stage(PluginPackage package)
    {
        string target = Folder(package.Manifest.Id);
        var staging = Path.Combine(Root, ".staging-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        try
        {
            foreach (var (file, bytes) in package.Files)
                File.WriteAllBytes(Path.Combine(staging, file), bytes);
            if (package.Manifest.Worker is { } worker)
            {
                package.Payload!.Visit(worker, destination: name =>
                {
                    var path = Path.Combine(staging, name);
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                });
                if (!OperatingSystem.IsWindows() && !worker.IsPython)
                {
                    var entry = WorkerPayload.Resolve(staging, worker.Entry());
                    File.SetUnixFileMode(entry, File.GetUnixFileMode(entry) | UnixFileMode.UserExecute);
                }
            }
            PluginPackage.Require(PluginPackage.Read(staging).Digest == package.Digest, "Invalid staged package");
            Directory.Move(staging, target);
        }
        finally
        {
            if (Directory.Exists(staging)) Directory.Delete(staging, true);
        }
    }

    public void Enable(string id, string approvedDigest, bool trustScript, bool trustManaged = false, bool trustWorker = false)
    {
        using var guard = Lock();
        EnableCore(id, approvedDigest, trustScript, trustManaged, trustWorker);
    }

    private void EnableCore(string id, string approvedDigest, bool trustScript, bool trustManaged, bool trustWorker)
    {
        var package = Inspect(id);
        PluginPackage.Require(package.Digest == approvedDigest, "Check the current digest with validate before enabling");
        PluginPackage.Require(!package.Manifest.UsesPython() || trustScript, "Python runs with your OS permissions; explicit trust required");
        PluginPackage.Require(package.Manifest.Managed == null || trustManaged, "Managed code runs in this process; explicit trust required");
        PluginPackage.Require(package.Manifest.Worker == null || trustWorker, "Worker runs with your OS permissions; --trust-worker required");
        if (package.Manifest.Worker != null) _ = package.WorkerPath(Root);
        var active = Discover().Active.ToDictionary(p => p.Manifest.Id, p => p.Manifest);
        foreach (var dependency in package.Manifest.Dependencies ?? [])
        {
            if (!active.TryGetValue(dependency, out var provider)) throw new InvalidDataException("Enable dependencies first");
            if (PluginDependencyVersions.Error(package.Manifest, provider) is { } error) throw new InvalidDataException(error);
        }
        var file = Approval(id);
        var temp = file + "." + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllText(temp, package.Digest);
            File.Move(temp, file, true);
        }
        finally { File.Delete(temp); }
    }

    private void CheckDependents(string id)
    {
        var dependents = Discover().Active.Where(p => p.Manifest.Dependencies?.Contains(id) == true).ToArray();
        PluginPackage.Require(dependents.Length == 0, "Disable dependents first: " + string.Join(", ", dependents.Select(p => p.Manifest.Id)));
    }

    public void Disable(string id) => Disable(id, null);

    public void Disable(string id, string? digest)
    {
        using var guard = Lock();
        if (digest != null) PluginPackage.Require(Inspect(id).Digest == digest, "Installed plugin changed");
        CheckDependents(id);
        new PluginToolApproval(this).Revoke(id);
        File.Delete(Approval(id));
    }

    public string Uninstall(string id)
    {
        using var guard = Lock();
        var source = Folder(id);
        PluginPackage.PlainPath(source);
        CheckDependents(id);
        var backup = Path.Combine(Root, ".removed-" + id + "-" + Guid.NewGuid().ToString("N"));
        Directory.Move(source, backup);
        try
        {
            new PluginToolApproval(this).Revoke(id);
            File.Delete(Approval(id));
        }
        catch
        {
            Directory.Move(backup, source);
            throw;
        }
        return backup;
    }

    public object List()
    {
        var catalog = Discover();
        var items = new List<object>();
        if (Directory.Exists(Root))
            foreach (var path in Directory.EnumerateDirectories(Root).Order(StringComparer.Ordinal))
            {
                var id = Path.GetFileName(path);
                if (id.StartsWith('.') || !File.Exists(Path.Combine(path, "plugin.json"))) continue;
                try
                {
                    var package = Inspect(id);
                    items.Add(new { id, package.Manifest.Name, package.Manifest.Version, package.Digest,
                        enabled = catalog.Active.Any(p => p.Manifest.Id == id), package.Manifest.Permissions });
                }
                catch (Exception ex) { items.Add(new { id, enabled = false, error = ex.Message }); }
            }
        return new { plugins = items, catalog.Problems, root = Root };
    }
}
