using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace GeoPreviewer.Plugins;

internal sealed record PluginWorker(Dictionary<string, string> Entries, string[] Files, string Lifetime = "session")
{
    internal bool IsPython => Entries.ContainsKey("python");

    public string Entry()
    {
        if (IsPython) return Entries["python"];
        var os = OperatingSystem.IsWindows() ? "win" : OperatingSystem.IsMacOS() ? "osx" :
            OperatingSystem.IsLinux() ? "linux" : throw new PlatformNotSupportedException();
        var rid = $"{os}-{RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant()}";
        return Entries.TryGetValue(rid, out var entry) ? entry : throw new InvalidDataException($"No worker entry for {rid}");
    }

    public void Validate()
    {
        PluginPackage.Require(Lifetime is "session" or "once" && Files.Length is > 0 and <= WorkerPayload.MaxFiles &&
            Entries.Count > 0, "Invalid worker lifetime or files");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "plugin.json", "package.sha256" };
        foreach (var name in Files)
        {
            PluginPackage.Require(!string.IsNullOrEmpty(name) && name.Length <= 240 && names.Add(name) &&
                name.Split('/').All(part => part.Length is > 0 and <= 96 && part[0] != '.' && part[^1] != '.' &&
                    Regex.IsMatch(part, @"\A[A-Za-z0-9_+.-]+\z") &&
                    !Regex.IsMatch(part.ToLowerInvariant(), @"^(con|prn|aux|nul|com[1-9]|lpt[1-9])(\.|$)")),
                $"Unsafe or duplicate worker file: {name}");
        }
        if (IsPython)
        {
            PluginPackage.Require(Entries.Count == 1 && Files.Contains(Entry()) &&
                Entry().EndsWith(".py", StringComparison.Ordinal), "Expected one Python .py entry in worker.files");
            return;
        }
        foreach (var (rid, path) in Entries)
            PluginPackage.Require(Regex.IsMatch(rid, @"\A(win|linux|osx)-(x64|arm64|x86|arm)\z") &&
                Files.Contains(path) && (!rid.StartsWith("win-") || path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)),
                $"Invalid worker entry for {rid}");
    }
}

// Large dependencies never enter PluginPackage.Files. Reopen the source and enforce
// actual decompressed byte counts on every pass, including staging and repacking.
internal sealed class WorkerPayload(string source, bool archive)
{
    internal const int MaxFiles = 4096;
    internal const long MaxArchiveBytes = 1024L * 1024 * 1024;
    private const long MaxExpandedBytes = 2 * MaxArchiveBytes;

    internal string DirectoryPath => !archive ? source : throw new InvalidOperationException("Install the package before running it");

    internal static string Resolve(string directory, string name)
    {
        PluginPackage.PlainPath(directory);
        var path = directory;
        foreach (var part in name.Split('/'))
        {
            path = Path.Combine(path, part);
            PluginPackage.PlainPath(path);
        }
        return path;
    }

    internal long Visit(PluginWorker worker, IncrementalHash? digest = null, Func<string, Stream?>? destination = null)
    {
        PluginPackage.PlainPath(source);
        using var input = archive ? File.OpenRead(source) : null;
        if (input != null) PluginPackage.Require(input.Length <= MaxArchiveBytes, "Oversized plugin archive");
        using var zip = input == null ? null : new ZipArchive(input, ZipArchiveMode.Read);
        var buffer = new byte[65536];
        long remaining = MaxExpandedBytes;
        foreach (var name in worker.Files.Order(StringComparer.Ordinal))
        {
            var entry = zip == null ? null : zip.GetEntry(name) ?? throw new InvalidDataException("Missing worker file: " + name);
            using var stream = entry != null ? entry.Open() : File.OpenRead(Resolve(source, name));
            long length = entry?.Length ?? stream.Length;
            PluginPackage.Require(length >= 0 && length <= remaining, "Oversized worker payload");
            if (name == PluginCompatibility.UiFile)
                PluginPackage.Require(length is > 0 and <= 1048576, "工具箱增强配置必须在 1 MiB 以内");
            remaining -= length;
            using var output = destination?.Invoke(name);
            using var hash = digest == null ? null : IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            while (length > 0)
            {
                int count = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, length));
                if (count == 0) throw new EndOfStreamException(name);
                hash?.AppendData(buffer, 0, count);
                output?.Write(buffer, 0, count);
                length -= count;
            }
            PluginPackage.Require(stream.ReadByte() == -1, "Incorrect worker file size: " + name);
            digest?.AppendData(SHA256.HashData(Encoding.UTF8.GetBytes(name)));
            digest?.AppendData(hash!.GetHashAndReset());
        }
        return MaxExpandedBytes - remaining;
    }

    // An unlisted library in an installed directory could affect native dependency resolution.
    internal static Dictionary<string, (long Size, long Modified)> Snapshot(string root, PluginPackage package)
    {
        var files = new HashSet<string>(package.FileNames, StringComparer.Ordinal);
        var snapshot = new Dictionary<string, (long, long)>(StringComparer.Ordinal);
        void VisitDirectory(string path)
        {
            PluginPackage.PlainPath(path);
            foreach (var child in Directory.EnumerateFileSystemEntries(path))
            {
                PluginPackage.PlainPath(child);
                var relative = Path.GetRelativePath(root, child).Replace(Path.DirectorySeparatorChar, '/');
                if (Directory.Exists(child))
                {
                    PluginPackage.Require(relative.Length <= 240, "Invalid worker directory");
                    VisitDirectory(child);
                }
                else
                {
                    PluginPackage.Require(files.Remove(relative), "Unexpected worker file: " + relative);
                    var info = new FileInfo(child);
                    snapshot.Add(relative, (info.Length, info.LastWriteTimeUtc.Ticks));
                }
            }
        }
        VisitDirectory(root);
        PluginPackage.Require(files.Count == 0, "Incomplete worker installation");
        return snapshot;
    }
}
