using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text.Json;
using GeoPreviewer.Automation.Contracts;
using Microsoft.Win32.SafeHandles;

namespace GeoPreviewer.Mcp;

internal sealed class AttachedBackend(int? target) : IAutomationBackend
{
    private int? _pid = target;

    [DllImport("kernel32.dll")]
    private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint pid);

    private static int Discover()
    {
        var endpoints = Directory.EnumerateFiles(@"\\.\pipe\", AttachmentRequest.Prefix + "*")
            .Select(path => Path.GetFileName(path)[AttachmentRequest.Prefix.Length..])
            .Select(s => int.TryParse(s, out var pid) ? pid : 0).Where(pid => pid > 0).ToArray();
        return endpoints.Length switch
        {
            1 => endpoints[0],
            0 => throw new AutomationBackendException("attach_unavailable", "No enabled GeoPreviewer window.", "not_started"),
            _ => throw new AutomationBackendException("attach_ambiguous", "Specify --attach <pid>.", "not_started")
        };
    }

    public async Task<object?> InvokeAsync(string operation, JsonElement arguments, CancellationToken cancellationToken)
    {
        var sent = false;
        try
        {
            var pid = _pid ?? Discover();
            using var pipe = new NamedPipeClientStream(".", AttachmentRequest.Prefix + pid,
                PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly,
                System.Security.Principal.TokenImpersonationLevel.Identification);
            await pipe.ConnectAsync(1500, cancellationToken);
            if (!GetNamedPipeServerProcessId(pipe.SafePipeHandle, out var actual) || actual != pid)
                throw new IOException("Unexpected attachment server.");
            _pid = pid;
            await AttachmentRequest.WriteAsync(pipe, new AttachmentRequest(operation, arguments.GetRawText()),
                AttachmentRequest.MaxRequest, cancellationToken);
            sent = true;
            var result = await AttachmentRequest.ReadAsync<AutomationCallResult>(pipe, AttachmentRequest.MaxResponse, cancellationToken);
            return Program.Decode(result);
        }
        catch (Exception error) when (error is TimeoutException or IOException or UnauthorizedAccessException)
        {
            throw new AutomationBackendException(sent ? "attach_disconnected" : "attach_unavailable",
                error.Message, sent ? "unknown" : "not_started");
        }
    }
}
