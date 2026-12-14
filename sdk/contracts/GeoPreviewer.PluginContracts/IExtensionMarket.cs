using Avalonia.Controls;

namespace GeoPreviewer.PluginContracts;

// Optional companion contract. Existing IGeoPlugin and IPluginContext stay unchanged.
public interface IExtensionMarket
{
    Task ShowAsync(Window owner, IMarketHost host);
}

public sealed record InstalledExtension(string Id, string Name, string Version, bool Enabled, bool Approved)
{
    public string? Author { get; init; }
}

public interface IMarketHost
{
    string Language { get; }
    string HostVersion { get; }
    string StateDirectory { get; }
    string OfflineDirectory { get; }
    IReadOnlyList<InstalledExtension> Installed();
    Control Icon(string semantic, double size);
    Task<bool> InstallAsync(Window owner, string path, string id, string version, string sha256);
    Task<bool> ManageAsync(Window owner, string action, string? id = null);
}
