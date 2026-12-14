using System.Text.Json;
using GeoPreviewer.Contracts.Rendering;

namespace GeoPreviewer.PluginContracts;

/// <summary>Optional workspace registry. Existing file handlers still use IPluginContext.RegisterProvider.</summary>
public interface IDataExtensions
{
    IDataExtensionClient? Data { get; }
}

public enum PluginDataKind { Format, Database, VirtualLayer, Dynamic, Online }
public sealed record PluginDataEndpoint(string Provider, string Name, string Kind, bool Writable = false, bool Streaming = false);
public sealed record PluginDataRequest(string Caller, JsonElement Options);
public sealed record PluginDataAccess(string Provider, string Name, string Caller, string Stage, JsonElement Options, JsonElement Value);
public sealed record PluginSpatialQuery(string Caller, SpatialEnvelope Extent, JsonElement Options);

public interface IDataExtensionClient
{
    IDisposable RegisterSource(string name, PluginDataKind kind,
        Func<PluginDataRequest, CancellationToken, Task<JsonElement>> read,
        Func<PluginDataRequest, JsonElement, CancellationToken, Task<JsonElement>>? write = null,
        Func<PluginDataRequest, CancellationToken, IAsyncEnumerable<JsonElement>>? stream = null,
        IReadOnlyCollection<string>? allowedCallers = null);
    IDisposable RegisterIndex(string name, Func<PluginSpatialQuery, CancellationToken, Task<IReadOnlyList<long>>> query);
    IDisposable RegisterFieldFunction(string name, Func<JsonElement, JsonElement> evaluate);
    IDisposable RegisterSqlFunction(string name, Func<object?[], object?> evaluate);
    IDisposable Intercept(Func<PluginDataAccess, CancellationToken, Task> validate);
    IReadOnlyList<PluginDataEndpoint> Discover();
    Task<JsonElement> DispatchAsync(string command, JsonElement args, CancellationToken token = default);
    IAsyncEnumerable<JsonElement> StreamAsync(string provider, string name, JsonElement options, CancellationToken token = default);
}
