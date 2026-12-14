namespace GeoPreviewer.Automation.Contracts;

public enum AutomationExecutionMode
{
    HeadlessOnly,
    IsolatedDesktop
}

public enum AutomationEffect
{
    NotStarted,
    Applied,
    Unknown
}

public enum AutomationToolPermission
{
    ReadOnly,
    ExportNonSource,
    /// <summary>Reserved for future explicitly authorized plugins such as editing modules.</summary>
    WriteScoped
}

public sealed record AutomationHostOptions(
    string ProductRoot,
    string SessionRoot,
    string PackagingMode,
    string? ManifestPath = null,
    string? ServerVersion = null);

public sealed record AutomationToolDescriptor(
    string Operation,
    string Description,
    string InputSchemaJson,
    AutomationToolPermission Permission,
    bool RequiresDesktop,
    bool ReturnsImage);

public sealed record AutomationCallResult(
    string PayloadJson,
    bool IsError = false,
    string? ErrorCode = null,
    string? ErrorMessage = null,
    AutomationEffect Effect = AutomationEffect.Applied);

/// <summary>
/// Stable automation host boundary implemented by the GeoPreviewer product assembly
/// and consumed by GeoPreviewer.Mcp without coupling to Avalonia or ViewModels.
/// </summary>
public interface IAutomationHost : IAsyncDisposable
{
    AutomationContractVersion ContractVersion { get; }

    IReadOnlyList<AutomationToolDescriptor> GetTools();

    Task<AutomationCallResult> InvokeAsync(
        string operation,
        string argumentsJson,
        CancellationToken cancellationToken);

    /// <summary>
    /// Runs the protocol loop on a worker thread and keeps the calling STA main thread
    /// available for on-demand Avalonia startup only when a desktop operation requests it.
    /// </summary>
    int RunHostLoop(Func<CancellationToken, Task> protocolLoop);
}

public interface IAutomationHostFactory
{
    AutomationContractVersion ContractVersion { get; }

    IAutomationHost Create(AutomationHostOptions options);
}

/// <summary>
/// Marks the product assembly with its concrete <see cref="IAutomationHostFactory"/> type.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false)]
public sealed class AutomationHostFactoryAttribute(Type factoryType) : Attribute
{
    public Type FactoryType { get; } = factoryType ?? throw new ArgumentNullException(nameof(factoryType));
}
