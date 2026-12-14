using System.IO.Compression;
using System.Text;

namespace GeoPreviewer.Plugins;

internal static class PluginArchive
{
    private const string Signature = "package.sha256";
    private const int MaxFiles = 35; // manifest, up to 32 views, one runtime, one digest
    private const int MaxArchiveBytes = 36 * 1024 * 1024;

    public static PluginPackage Open(string path)
    {
        if (Directory.Exists(path)) return PluginPackage.Read(path);
        PluginPackage.PlainPath(path);
        using var file = File.OpenRead(path);
        return Open(file, path);
    }

    internal static PluginPackage Open(Stream file, string path)
    {
        PluginPackage.Require(file.Length <= WorkerPayload.MaxArchiveBytes, "Oversized plugin archive");
        using var zip = new ZipArchive(file, ZipArchiveMode.Read);
        PluginPackage.Require(zip.Entries.Count is >= 2 and <= WorkerPayload.MaxFiles + MaxFiles, "Invalid package entry count");
        var entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
        foreach (var entry in zip.Entries)
            PluginPackage.Require(entries.TryAdd(entry.FullName, entry), "Duplicate entry: " + entry.FullName);

        // Only load filenames approved by the same manifest parser used for source directories.
        byte[] Read(string name)
        {
            if (!entries.Remove(name, out var entry)) throw new InvalidDataException($"Missing package file: {name}");
            using var stream = entry.Open();
            return PluginPackage.ReadFile(stream, entry.Length, name);
        }
        var package = PluginPackage.Parse(Read, new WorkerPayload(Path.GetFullPath(path), true));
        if (package.Manifest.Worker is { } worker)
        {
            foreach (var name in worker.Files)
                PluginPackage.Require(entries.Remove(name), "Missing worker file: " + name);
        }
        else PluginPackage.Require(file.Length <= MaxArchiveBytes && zip.Entries.Count <= MaxFiles, "Oversized plugin archive");
        PluginPackage.Require(Encoding.ASCII.GetString(Read(Signature)) == package.Digest, "Package digest mismatch");
        PluginPackage.Require(entries.Count == 0, "Unreferenced or unsafe entries in package");
        return package;
    }

    public static string Pack(PluginPackage package, string destination)
    {
        var path = Path.GetFullPath(destination);
        PluginPackage.Require(path.EndsWith(".gpplugin", StringComparison.OrdinalIgnoreCase), "Expected .gpplugin destination");
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var zip = new ZipArchive(output, ZipArchiveMode.Create))
            {
                Stream Create(string name)
                {
                    var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
                    entry.LastWriteTime = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
                    return entry.Open();
                }
                void Add(string name, byte[] bytes)
                {
                    using var target = Create(name);
                    target.Write(bytes);
                }
                foreach (var (name, bytes) in package.Files.OrderBy(item => item.Key, StringComparer.Ordinal))
                    Add(name, bytes);
                package.Payload?.Visit(package.Manifest.Worker!, destination: Create);
                Add(Signature, Encoding.ASCII.GetBytes(package.Digest));
            }
            PluginPackage.Require(Open(temp).Digest == package.Digest, "Pack verification failed");
            File.Move(temp, path);
            return path;
        }
        finally { File.Delete(temp); }
    }
}
