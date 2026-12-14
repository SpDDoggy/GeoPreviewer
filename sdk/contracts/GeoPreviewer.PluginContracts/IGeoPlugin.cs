using System.Text.Json;
using Avalonia.Controls;
using GeoPreviewer.Contracts.DataSources;

namespace GeoPreviewer.PluginContracts;

/// <summary>One public implementation with a parameterless constructor per managed package.</summary>
public interface IGeoPlugin : IDisposable
{
    void Activate(IPluginContext context);
}

/// <summary>Registrations are only valid during Activate. Factories are called on demand.</summary>
public interface IPluginContext
{
    PluginPaths Paths { get; }
    string Id { get; }
    CancellationToken Stopping { get; }
    JsonElement Snapshot { get; }
    event Action<JsonElement>? ContextChanged;

    void RegisterPanel(string id, Func<Control> create);
    void RegisterCommand(string id, Func<JsonElement, CancellationToken, Task<IReadOnlyDictionary<string, string>>> execute);
    void RegisterProvider(string extension, Func<IDataProvider> create);

    /// <summary>Executes a granted host command for the active workspace.</summary>
    Task<JsonElement> InvokeAsync(string command, JsonElement arguments, CancellationToken cancellationToken = default);
}

public sealed record PluginPaths(string Package, string Data, string Cache);
