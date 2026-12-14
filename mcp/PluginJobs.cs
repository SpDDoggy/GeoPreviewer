using GeoPreviewer.Plugins;
using System.Text.Json;

namespace GeoPreviewer.Mcp;

// Session-local control plane. Large snapshots stay on disk; only IDs travel over MCP.
internal sealed class PluginJobs(PluginContributors plugins, string sessionRoot,
    Func<string, JsonElement, CancellationToken, Task<object?>> read) : IAsyncDisposable
{
    public const string Name = "geopreviewer_plugin_job";
    private static readonly string[] Actions = ["snapshot", "list", "status", "result", "cancel", "release"];
    private static readonly string[] Sources = ["inspect_source", "inspect_layer_schema", "query_attributes", "spatial_query", "source_geometry", "raster_window", "transform_batch"];
    private readonly object gate = new();
    private readonly Dictionary<string, Job> jobs = [];
    private readonly Dictionary<string, Lane> lanes = [];
    private readonly string root = Path.Combine(sessionRoot, "workers-" + Guid.NewGuid().ToString("N"));
    private readonly CancellationTokenSource shutdown = new();
    private Task? monitor;
    private readonly SemaphoreSlim capacity = new(Math.Clamp(Environment.ProcessorCount / 2, 2, 8));

    private sealed class Lane
    {
        public readonly SemaphoreSlim Queue = new(1);
        public WorkerRuntime Runtime = new();
        public string? Digest;
        public string? Tool;
    }

    private sealed class Job(string tool, string[] dependencies)
    {
        public readonly string Id = Guid.NewGuid().ToString("N");
        public readonly string Tool = tool;
        public readonly string[] Dependencies = dependencies;
        public readonly CancellationTokenSource Stop = new();
        public Task Work = Task.CompletedTask;
        public string State = "queued";
        public bool Terminal => State is "succeeded" or "cancelled" or "failed";
        public JsonElement? Progress;
        public object? Error;
        public object? Output;
        public object View(bool include = false) => new
        {
            job_id = Id, tool = Tool, status = State, progress = Progress, error = Error,
            result_id = State == "succeeded" ? Id : null, result = include ? Output : null
        };
    }

    internal bool Busy { get { lock (gate) return jobs.Values.Any(job => !job.Work.IsCompleted); } }

    public bool Available
    {
        get
        {
            lock (gate) if (jobs.Count > 0) return true;
            return plugins.Discover().Values.Any(x => x.IsWorker);
        }
    }

    public static object Definition() => new
    {
        name = Name,
        description = "Manage worker jobs. Snapshot reads a host data page into a result ID. source_geometry takes source_path, table_id and 1–1000 object_ids. raster_window takes source_path, band, window [x,y,width,height] up to 1000 pixels. transform_batch takes source, target, points [[x,y]]. Pass successful result_id to worker inputs of type result. Release after use.",
        inputSchema = new
        {
            type = "object", required = new[] { "action" }, additionalProperties = false,
            properties = new
            {
                action = new { type = "string", @enum = Actions },
                job_id = new { type = "string" },
                operation = new { type = "string", @enum = Sources },
                arguments = new { type = "object" }
            }
        }
    };

    private static string? Text(JsonElement args, string key) =>
        args.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public static string? Validate(JsonElement args)
    {
        if (args.ValueKind != JsonValueKind.Object || args.GetRawText().Length > 65536) return "Expected an object under 64K";
        var action = Text(args, "action");
        if (!Actions.Contains(action)) return "Unknown job action";
        var names = args.EnumerateObject().Select(x => x.Name).ToArray();
        string[] allowed = action switch
        {
            "snapshot" => ["action", "operation", "arguments"],
            "list" => ["action"],
            _ => ["action", "job_id"]
        };
        if (names.Length != allowed.Length || allowed.Except(names).Any()) return "Expected " + string.Join(", ", allowed);
        if (action == "list") return null;
        if (action != "snapshot") return Guid.TryParseExact(Text(args, "job_id"), "N", out _) ? null : "Invalid job_id";
        var op = Text(args, "operation");
        if (!Sources.Contains(op)) return "Unsupported snapshot operation";
        var input = args.GetProperty("arguments");
        if (input.ValueKind != JsonValueKind.Object || input.TryGetProperty("timeout_ms", out _))
            return "Expected snapshot arguments without timeout_ms";
        if (op is "raster_window" or "transform_batch")
        {
            if (input.EnumerateObject().Count() != 3) return "Expected three arguments";
            if (op == "transform_batch")
                return !string.IsNullOrWhiteSpace(Text(input, "source")) && !string.IsNullOrWhiteSpace(Text(input, "target")) &&
                    input.TryGetProperty("points", out var points) && points.ValueKind == JsonValueKind.Array &&
                    points.GetArrayLength() is > 0 and <= 1000 && points.EnumerateArray().All(pair =>
                        pair.ValueKind == JsonValueKind.Array && pair.GetArrayLength() == 2 &&
                        pair.EnumerateArray().All(n => n.ValueKind == JsonValueKind.Number && double.IsFinite(n.GetDouble())))
                    ? null : "Expected source, target and 1–1000 finite XY pairs";
            if (Text(input, "source_path") is not { } path || !Path.IsPathFullyQualified(path) ||
                Path.GetExtension(path).ToLowerInvariant() is not (".tif" or ".tiff") ||
                !input.TryGetProperty("band", out var band) || band.ValueKind != JsonValueKind.Number ||
                !band.TryGetInt32(out var index) || index < 1 ||
                !input.TryGetProperty("window", out var w) || w.ValueKind != JsonValueKind.Array || w.GetArrayLength() != 4 ||
                w.EnumerateArray().Any(n => n.ValueKind != JsonValueKind.Number || !n.TryGetInt32(out var v) || v < 0))
                return "Expected absolute TIFF source_path, band and window";
            return (long)w[2].GetInt32() * w[3].GetInt32() is > 0 and <= 1000 ? null : "Expected 1–1000 pixels";
        }
        if (op != "source_geometry") return McpServer.ValidateSnapshot(op!, input);
        var error = McpServer.ValidateSnapshot("select_features", input);
        if (error != null) return error;
        return input.GetProperty("object_ids").GetArrayLength() is < 1 or > 1000 ? "Expected 1–1000 IDs" : null;
    }

    private static AutomationBackendException Reject(string message) => new("invalid_job", message, "not_started");

    public object Dispatch(string name, PluginContributors.Entry? entry, JsonElement args)
    {
        var action = entry == null ? Text(args, "action") : "submit";
        if (action == "snapshot" && !plugins.Discover().Values.Any(x => x.IsWorker))
            throw Reject("No active worker");
        lock (gate)
        {
            if (action == "list") return new { jobs = jobs.Values.Select(j => j.View()).ToArray() };
            if (action is not ("submit" or "snapshot"))
            {
                if (!jobs.TryGetValue(Text(args, "job_id")!, out var job)) throw Reject("Unknown job_id");
                if (action == "cancel" && !job.Terminal)
                {
                    job.State = "cancelling";
                    _ = job.Stop.CancelAsync();
                }
                if (action == "release")
                {
                    if (!job.Terminal || jobs.Values.Any(j => !j.Terminal && j.Dependencies.Contains(job.Id)))
                        throw Reject("Job still active or in use");
                    var dir = Path.Combine(root, job.Id);
                    if (Directory.Exists(dir)) Directory.Delete(dir, true);
                    jobs.Remove(job.Id);
                    job.Stop.Dispose();
                    return new { job_id = job.Id, released = true };
                }
                return job.View(action == "result");
            }

            if (jobs.Count >= 256) throw Reject("Release old jobs first");
            if (entry != null) args = entry.Tool.ApplyDefaults(args);
            var refs = entry?.Tool.ResultIds(args).Distinct().ToArray() ?? [];
            foreach (var id in refs)
                if (!jobs.TryGetValue(id, out var input) || input.State != "succeeded")
                    throw Reject("Expected a successful session result_id");
            var next = new Job(entry == null ? Text(args, "operation")! : name, refs);
            jobs.Add(next.Id, next);
            var key = entry?.ContributorId ?? "";
            if (!lanes.TryGetValue(key, out var lane)) lanes.Add(key, lane = new());
            next.Work = Task.Run(() => RunAsync(next, lane, entry, args));
            monitor ??= Task.Run(MonitorAsync);
            return next.View();
        }
    }

    internal async Task<JsonElement> RunWorkflowStepAsync(string name, PluginContributors.Entry entry,
        JsonElement args, Action<string> remember, CancellationToken token)
    {
        var id = JsonSerializer.SerializeToElement(Dispatch(name, entry, args)).GetProperty("job_id").GetString()!;
        Job job;
        lock (gate) job = jobs[id];
        remember(id);
        try { await job.Work.WaitAsync(token); }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            lock (gate) if (!job.Terminal) _ = job.Stop.CancelAsync();
            await job.Work;
            throw;
        }
        if (job.State != "succeeded") throw new InvalidOperationException($"{name}: {JsonSerializer.Serialize(job.Error)}");
        return JsonSerializer.SerializeToElement(job.Output);
    }

    private async Task RunAsync(Job job, Lane lane, PluginContributors.Entry? entry, JsonElement args)
    {
        var token = job.Stop.Token;
        try
        {
            await lane.Queue.WaitAsync(token);
            try
            {
                await capacity.WaitAsync(token);
                try
                {
                    token.ThrowIfCancellationRequested();
                    lock (gate) if (job.State == "queued") job.State = "running";
                    var dir = Directory.CreateDirectory(Path.Combine(root, job.Id)).FullName;
                    object? result = entry == null
                        ? await read(job.Tool is "source_geometry" or "raster_window" or "transform_batch" ? "worker_" + job.Tool : job.Tool, args.GetProperty("arguments"), token)
                        : await ExecuteAsync(job, entry, lane, dir, args, token);
                    var path = Path.Combine(dir, "result.json");
                    await using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        await JsonSerializer.SerializeAsync(file, result, cancellationToken: token);
                    lock (gate)
                    {
                        job.Output = entry == null ? new { operation = job.Tool, bytes = new FileInfo(path).Length } : result;
                        if (token.IsCancellationRequested) job.Output = null;
                        job.State = token.IsCancellationRequested ? "cancelled" : "succeeded";
                    }
                }
                finally { capacity.Release(); }
            }
            finally { lane.Queue.Release(); }
        }
        catch (Exception ex)
        {
            lock (gate)
            {
                job.State = token.IsCancellationRequested ? "cancelled" : "failed";
                job.Error ??= token.IsCancellationRequested ? null : new
                {
                    code = (ex as AutomationBackendException)?.Code ?? (ex as WorkerFailure)?.Code ?? "job_failed", message = ex.Message,
                    effect = (ex as AutomationBackendException)?.Effect ?? (ex as WorkerFailure)?.Effect ?? "unknown"
                };
            }
        }
    }

    private async Task<JsonElement> ExecuteAsync(Job job, PluginContributors.Entry expected, Lane lane,
        string dir, JsonElement args, CancellationToken token)
    {
        if (!plugins.Discover(true).TryGetValue(job.Tool, out var current) || current.Digest != expected.Digest)
            throw new AutomationBackendException("plugin_disabled", "Worker changed or disabled", "not_started");

        WorkerRuntime worker;
        lock (gate)
        {
            if (lane.Digest != current.Digest)
            {
                lane.Runtime.Dispose();
                lane.Runtime = new();
                lane.Digest = current.Digest;
            }
            lane.Tool = job.Tool;
            worker = lane.Runtime;
        }
        var inputs = job.Dependencies.ToDictionary(id => id, id => Path.Combine(root, id, "result.json"));
        var workspace = Directory.CreateDirectory(Path.Combine(root, "runtime-" + current.ContributorId)).FullName;
        var response = await worker.RunAsync(current.Executable(plugins.Root), workspace, new
        {
            protocol = 1, command = current.Tool.Name, source = "mcp", job_id = job.Id,
            values = args, context = current.Settings, inputs, output_directory = dir
        }, current.Persistent, token, frame => { lock (gate) job.Progress = frame.Clone(); }, current.PythonRoot(plugins.Root));
        if (response.TryGetProperty("error", out var error) && error.ValueKind != JsonValueKind.Null)
        {
            lock (gate) job.Error = error.Clone();
            throw new AutomationBackendException("worker_error", "Worker reported failure", "unknown");
        }
        return response;
    }

    private async Task MonitorAsync()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        try
        {
            while (await timer.WaitForNextTickAsync(shutdown.Token))
            {
                lock (gate) if (lanes.Values.All(lane => lane.Tool == null)) continue;
                var active = plugins.Discover();
                lock (gate)
                {
                    foreach (var lane in lanes.Values)
                    {
                        if (lane.Tool == null || active.TryGetValue(lane.Tool, out var tool) && tool.Digest == lane.Digest)
                            continue;
                        lane.Runtime.Dispose();
                        lane.Digest = lane.Tool = null;
                    }
                }
            }
        }
        catch (OperationCanceledException) when (shutdown.IsCancellationRequested) { }
    }

    public async ValueTask DisposeAsync()
    {
        shutdown.Cancel();
        if (monitor != null) await monitor;
        foreach (var job in jobs.Values) await job.Stop.CancelAsync();
        await Task.WhenAll(jobs.Values.Select(j => j.Work));
        foreach (var lane in lanes.Values)
        {
            lane.Runtime.Dispose();
            lane.Queue.Dispose();
        }
        foreach (var job in jobs.Values) job.Stop.Dispose();
        shutdown.Dispose();
        capacity.Dispose();
        try { if (Directory.Exists(root)) Directory.Delete(root, true); }
        catch (Exception ex) { Console.Error.WriteLine("Worker cleanup: " + ex.Message); }
    }
}
