using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace GeoPreviewer.Mcp;

// One stdio stream belongs to one client. Never share protocol or job state across streams.
internal sealed class StdioLifetime : IDisposable
{
    private readonly Process? owner;
    private readonly Mutex? slot;
    private static readonly string Marker = Path.Combine(
        Path.GetDirectoryName(Environment.ProcessPath!)!, ".gp-maintenance");
    internal static bool Maintenance => File.Exists(Marker);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetStdHandle(int id);
    [DllImport("kernel32.dll")]
    private static extern bool GetNamedPipeServerProcessId(IntPtr pipe, out uint id);
    [DllImport("kernel32.dll")]
    private static extern bool GetNamedPipeClientProcessId(IntPtr pipe, out uint id);

    private static Process? PipeOwner()
    {
        if (!OperatingSystem.IsWindows() || !Console.IsInputRedirected) return null;
        var pipe = GetStdHandle(-10);
        // An inherited pipe may have been created by a launcher, not the immediate parent.
        if (!GetNamedPipeServerProcessId(pipe, out var pid) || pid == Environment.ProcessId)
            if (!GetNamedPipeClientProcessId(pipe, out pid)) return null;
        if (pid == 0 || pid == Environment.ProcessId) return null;
        try
        {
            var process = Process.GetProcessById((int)pid);
            try
            {
                _ = process.Handle; // Pin the process identity even if Windows later reuses the PID.
                using var self = Process.GetCurrentProcess();
                if (process.StartTime <= self.StartTime) return process;
            }
            catch { process.Dispose(); throw; }
            process.Dispose();
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) { }
        return null;
    }

    internal StdioLifetime()
    {
        if (Maintenance) throw new InvalidOperationException("GeoPreviewer 正在维护，暂不接受 MCP 连接。");
        owner = PipeOwner();
        if (owner == null) return;
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Environment.ProcessPath!.ToUpperInvariant())));
        for (var i = 0; i < 8; i++)
        {
            var candidate = new Mutex(false, $@"Local\GeoPreviewer.Mcp.{key}.{owner.Id}.{i}", out var created);
            if (created) { slot = candidate; return; }
            candidate.Dispose();
        }
        owner.Dispose();
        throw new InvalidOperationException("该客户端已达到 8 个并发 MCP 会话上限。");
    }

    internal async Task RunAsync(McpServer server, CancellationToken token = default)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(token);
        var run = server.RunAsync(stop.Token);
        var start = Stopwatch.GetTimestamp();
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(500));
        while (!run.IsCompleted)
        {
            var tick = timer.WaitForNextTickAsync().AsTask();
            if (await Task.WhenAny(run, tick) == run) break;
            if (owner?.HasExited == true || (Maintenance && !server.Busy) ||
                (!server.Ready && Stopwatch.GetElapsedTime(start) >= TimeSpan.FromSeconds(60)))
            {
                await stop.CancelAsync();
                break;
            }
        }
        await run;
    }

    public void Dispose()
    {
        slot?.Dispose();
        owner?.Dispose();
    }
}
