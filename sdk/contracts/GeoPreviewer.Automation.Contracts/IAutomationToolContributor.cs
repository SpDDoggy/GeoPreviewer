namespace GeoPreviewer.Automation.Contracts;

public sealed record AutomationToolExecutionContext(
    string ProductRoot,
    string SessionRoot,
    bool DesktopStarted);

/// <summary>
/// Reserved extension contract allowing future plugins (e.g., editing or QA modules)
/// to contribute declarative MCP tools without depending on the stdio transport layer.
/// </summary>
public interface IAutomationToolContributor
{
    string ContributorId { get; }

    IReadOnlyList<AutomationToolDescriptor> DescribeTools();

    Task<AutomationCallResult> InvokeAsync(
        string operation,
        string argumentsJson,
        AutomationToolExecutionContext context,
        CancellationToken cancellationToken);
}
