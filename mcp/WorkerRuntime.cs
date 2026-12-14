using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace GeoPreviewer.Plugins;

internal sealed class WorkerFailure(string code, string message, string effect) : Exception(message)
{
    public string Code => code;
    public string Effect => effect;
}

// Calls are serialized by the plugin scheduler. Only shutdown and idle expiry can race a call.
internal sealed class WorkerRuntime : IDisposable
{
    private readonly object gate = new();
    private Session? session;
    private Timer? idle;
    private bool disposed;
    private bool busy;

    public async Task<JsonElement> RunAsync(string executable, string workspace, object payload,
        bool persistent, CancellationToken token, Action<JsonElement>? progress = null, string? pythonRoot = null)
    {
        token.ThrowIfCancellationRequested();
        var request = JsonSerializer.Serialize(payload);
        Session current;
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (busy) throw new InvalidOperationException("Worker is already processing a request");
            idle?.Dispose();
            idle = null;
            if (session != null && (!persistent || !session.Matches(executable, workspace)))
            {
                session.Dispose();
                session = null;
            }
            current = session ??= new Session(executable, workspace, pythonRoot);
            busy = true;
        }

        bool keep = false;
        try
        {
            using var cancel = token.Register(current.Kill);
            var result = await current.ExchangeAsync(request, persistent, token, progress);
            token.ThrowIfCancellationRequested();
            keep = persistent;
            return result;
        }
        catch (Exception) when (token.IsCancellationRequested)
        {
            throw new OperationCanceledException(token);
        }
        finally
        {
            lock (gate)
            {
                busy = false;
                if (keep && !disposed)
                {
                    // An already queued callback from an older timer must not expire a newer lease.
                    Timer? lease = null;
                    idle = lease = new Timer(_ =>
                    {
                        lock (gate)
                        {
                            if (idle != lease) return;
                            Close();
                        }
                    }, null, TimeSpan.FromMinutes(2), Timeout.InfiniteTimeSpan);
                }
                else Close();
            }
        }
    }

    private void Close()
    {
        idle?.Dispose();
        idle = null;
        session?.Dispose();
        session = null;
    }

    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            if (busy) session?.Kill();
            else Close();
        }
    }

    private sealed class Session : IDisposable
    {
        private const int Limit = 65536;
        private readonly Process process;
        private readonly Task drain;
        private readonly StringBuilder diagnostics = new();

        private readonly string entry;
        public Session(string executable, string workspace, string? pythonRoot)
        {
            if (!Path.IsPathFullyQualified(executable) || !Path.IsPathFullyQualified(workspace))
                throw new ArgumentException("Expected absolute worker and workspace paths");
            var utf8 = new UTF8Encoding(false, true);
            entry = executable;
            var start = new ProcessStartInfo(executable)
            {
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = workspace,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardInputEncoding = utf8, StandardOutputEncoding = utf8, StandardErrorEncoding = Encoding.UTF8
            };
            if (pythonRoot != null) PluginScript.ConfigureModule(start, pythonRoot, executable);
            try
            {
                process = Process.Start(start) ?? throw new InvalidOperationException("No process");
            }
            catch (Exception e) when (e is Win32Exception or InvalidOperationException)
            {
                throw new WorkerFailure("worker_start_failed", e.Message, "not_started");
            }
            drain = DrainAsync(process.StandardError);
        }

        public bool Matches(string executable, string workspace) =>
            entry == executable && process.StartInfo.WorkingDirectory == workspace && !process.HasExited;

        private async Task DrainAsync(StreamReader reader)
        {
            var buffer = new char[2048];
            try
            {
                while (await reader.ReadAsync(buffer.AsMemory()) is > 0 and var size)
                {
                    lock (diagnostics)
                    {
                        diagnostics.Append(buffer, 0, size);
                        if (diagnostics.Length > 4096) diagnostics.Remove(0, diagnostics.Length - 4096);
                    }
                }
            }
            catch (Exception e) when (e is IOException or ObjectDisposedException) { }
        }

        public async Task<JsonElement> ExchangeAsync(string request, bool persistent,
            CancellationToken token, Action<JsonElement>? progress)
        {
            lock (diagnostics) diagnostics.Clear();
            try
            {
                await process.StandardInput.WriteLineAsync(request.AsMemory(), token);
                if (!persistent) process.StandardInput.Close();
                var buffer = new char[4096];
                var line = new StringBuilder();
                JsonElement? result = null;
                while (true)
                {
                    var count = await process.StandardOutput.ReadAsync(buffer.AsMemory(), token);
                    if (count == 0)
                    {
                        if (line.Length != 0 || result == null) throw new InvalidDataException("Missing complete worker response");
                        await process.WaitForExitAsync(token);
                        if (process.ExitCode != 0) throw new IOException($"Worker exited with code {process.ExitCode}");
                        return result.Value;
                    }
                    for (int i = 0; i < count; i++)
                    {
                        if (result != null) throw new InvalidDataException("Unexpected output after worker response");
                        if (buffer[i] != '\n')
                        {
                            if (line.Length >= Limit && !(line.Length == Limit && buffer[i] == '\r'))
                                throw new InvalidDataException("Worker frame exceeds 64K characters");
                            line.Append(buffer[i]);
                            continue;
                        }
                        var frame = JsonSerializer.Deserialize<JsonElement>(line.ToString());
                        line.Clear();
                        if (frame.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Expected worker JSON object");
                        if (frame.TryGetProperty("event", out var type) && type.ValueKind == JsonValueKind.String &&
                            type.GetString() == "progress")
                        {
                            if (!frame.TryGetProperty("progress", out var value) || value.ValueKind != JsonValueKind.Number ||
                                !value.TryGetDouble(out var fraction) || fraction is < 0 or > 1)
                                throw new InvalidDataException("Expected progress between 0 and 1");
                            progress?.Invoke(frame);
                        }
                        else result = frame;
                    }
                    if (persistent && result != null) return result.Value;
                }
            }
            catch (Exception e) when (e is IOException or InvalidDataException or JsonException or DecoderFallbackException)
            {
                Kill();
                await Task.WhenAny(drain, Task.Delay(250));
                string detail;
                lock (diagnostics) detail = diagnostics.ToString().Trim();
                var message = detail.Length == 0 ? e.Message : $"{e.Message} ({detail})";
                throw new WorkerFailure(e is IOException ? "worker_io" : "worker_protocol", message, "unknown");
            }
        }

        public void Kill()
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (Exception e) when (e is InvalidOperationException or Win32Exception or AggregateException)
            {
                try { if (!process.HasExited) process.Kill(); }
                catch (Exception ex) when (ex is InvalidOperationException or Win32Exception) { }
            }
        }

        public void Dispose()
        {
            Kill();
            process.Dispose();
        }
    }
}
