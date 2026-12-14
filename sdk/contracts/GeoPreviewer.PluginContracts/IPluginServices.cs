using System.Text.Json;

namespace GeoPreviewer.PluginContracts;

/// <summary>Optional companion to IPluginContext. Available in an attached desktop workspace.</summary>
public interface IPluginServices
{
    IPluginServiceClient? Services { get; }
}

public sealed record PluginServiceInfo(string Provider, string Name, string Version);
public sealed record PluginServiceRequest(string Caller, JsonElement Input);
public sealed record PluginMessage(string Publisher, string Topic, JsonElement Payload);

public interface IPluginServiceClient
{
    IDisposable Register(string name, string version, Func<PluginServiceRequest, CancellationToken, Task<JsonElement>> handler,
        IReadOnlyCollection<string>? allowedCallers = null);
    IReadOnlyList<PluginServiceInfo> Discover();
    Task<JsonElement> CallAsync(string provider, string name, JsonElement input, string? versionRange = null,
        CancellationToken token = default);
    IDisposable Subscribe(string publisher, string topic, Action<PluginMessage> receive);
    void Publish(string topic, JsonElement payload);
    void Share(string key, JsonElement value, IReadOnlyCollection<string> readers);
    void Revoke(string key);
    JsonElement Read(string owner, string key);
    Task<JsonElement> DispatchAsync(string command, JsonElement args, CancellationToken token = default);
}
