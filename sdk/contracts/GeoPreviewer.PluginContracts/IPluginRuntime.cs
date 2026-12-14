namespace GeoPreviewer.PluginContracts;

public sealed record PluginMetric(string Name, long Runs, long Errors, long ElapsedMilliseconds, bool Running);

/// <summary>Optional capabilities of a trusted IPluginContext. Register tasks during Activate.</summary>
public interface IPluginRuntime
{
    void StartService(string name, Func<CancellationToken, Task> work);
    void Schedule(string name, TimeSpan interval, Func<CancellationToken, Task> work);
    void OnChange(string name, string kind, Func<string, CancellationToken, Task> work);
    void Log(string message);
    IReadOnlyList<PluginMetric> Metrics();
}
