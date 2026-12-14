using System.Text.Json;
using GeoPreviewer.Plugins;

namespace GeoPreviewer.Mcp;

// Portable plans carry tool names and arguments, never approval receipts, scripts or job state.
internal sealed class PluginWorkflow(PluginContributors plugins, PluginJobs jobs)
{
    internal const string Name = "geopreviewer_workflow";
    private const int MaxBytes = 256 * 1024;
    private static readonly string[] Actions = ["validate", "save", "list", "get", "run", "export", "import"];
    private sealed record Plan(int Version, Step[] Steps);
    private sealed record Step(string Id, string Tool, Dictionary<string, JsonElement> Arguments);

    internal static object Definition() => new
    {
        name = Name,
        description = "Build and run sequential workflows using approved gp_* tools. Plan: {version:1, steps:[{id,tool,arguments}]}. Bind arguments with {$input:'key'}, {$from:'step',path:'field'} or {$job:'step'}. Save by id. Export returns portable JSON; import never executes. See SDK workflow.",
        inputSchema = new
        {
            type = "object", required = new[] { "action" }, additionalProperties = false,
            properties = new
            {
                action = new { type = "string", @enum = Actions },
                id = new { type = "string", maxLength = 80 },
                workflow = new
                {
                    type = "object", required = new[] { "version", "steps" }, additionalProperties = false,
                    properties = new
                    {
                        version = new { type = "integer", @const = 1 },
                        steps = new
                        {
                            type = "array", minItems = 1, maxItems = 32,
                            items = new
                            {
                                type = "object", required = new[] { "id", "tool", "arguments" }, additionalProperties = false,
                                properties = new { id = new { type = "string" }, tool = new { type = "string" }, arguments = new { type = "object" } }
                            }
                        }
                    }
                },
                inputs = new { type = "object" },
                keep_jobs = new { type = "boolean", @default = false },
                overwrite = new { type = "boolean", @default = false },
                timeout_ms = new { type = "integer", minimum = 1, maximum = 600000, @default = 120000 }
            }
        }
    };

    internal static string? ValidateRequest(JsonElement args, out int timeout)
    {
        timeout = 120000;
        if (args.ValueKind != JsonValueKind.Object || System.Text.Encoding.UTF8.GetByteCount(args.GetRawText()) > MaxBytes)
            return "Expected a workflow request up to 256 KiB";
        if (!args.TryGetProperty("action", out var a) || a.ValueKind != JsonValueKind.String || !Actions.Contains(a.GetString()))
            return "Unknown workflow action";
        var action = a.GetString();
        var seen = new HashSet<string>();
        foreach (var p in args.EnumerateObject())
        {
            if (!seen.Add(p.Name)) return "Duplicate parameter";
            switch (p.Name)
            {
                case "action": break;
                case "id" when action != "list" && p.Value.ValueKind == JsonValueKind.String: break;
                case "workflow" when action is "save" or "import" or "validate" or "run" && p.Value.ValueKind == JsonValueKind.Object: break;
                case "inputs" when action == "run" && p.Value.ValueKind == JsonValueKind.Object: break;
                case "keep_jobs" when action == "run" && p.Value.ValueKind is JsonValueKind.True or JsonValueKind.False: break;
                case "overwrite" when action == "save" && p.Value.ValueKind is JsonValueKind.True or JsonValueKind.False: break;
                case "timeout_ms" when p.Value.ValueKind == JsonValueKind.Number &&
                    p.Value.TryGetInt32(out timeout) && timeout is >= 1 and <= 600000: break;
                default: return "Invalid workflow parameter: " + p.Name;
            }
        }
        if (action == "list") return null;
        if (action is "import" or "save")
            return seen.Contains("id") && seen.Contains("workflow") ? null : "Expected id and workflow";
        return seen.Contains("id") != seen.Contains("workflow") ? null : "Supply exactly one of id or workflow";
    }

    private static string Id(string? id) => PluginPackage.CheckId(id ?? "");

    internal async Task<object?> InvokeAsync(JsonElement args, CancellationToken token)
    {
        var root = plugins.WorkflowsRoot;
        if (Directory.Exists(root)) PluginPackage.PlainPath(root);
        var action = args.GetProperty("action").GetString();
        if (action == "list")
            return new { ids = Directory.Exists(root)
                ? Directory.EnumerateFiles(root, "*.json").Select(Path.GetFileNameWithoutExtension).Order().ToArray() : [] };
        var id = args.TryGetProperty("id", out var key) ? Id(key.GetString()) : null;
        var path = Path.Combine(root, id + ".json");
        Plan plan;
        if (args.TryGetProperty("workflow", out var body)) plan = body.Deserialize<Plan>(PluginPackage.Json)!;
        else
        {
            PluginPackage.PlainPath(path);
            if (new FileInfo(path).Length > MaxBytes) throw new InvalidDataException("Workflow exceeds 256 KiB");
            plan = JsonSerializer.Deserialize<Plan>(await File.ReadAllBytesAsync(path, token), PluginPackage.Json)
                ?? throw new InvalidDataException("Missing workflow");
        }
        if (plan.Version != 1 || plan.Steps.Length is < 1 or > 32) throw new InvalidDataException("Expected version 1 and 1–32 steps");
        var portable = JsonSerializer.SerializeToElement(plan, PluginPackage.Json);
        if (action is "get" or "export") return new { id, workflow = portable };
        var tools = plugins.Discover();
        var previous = new Dictionary<string, PluginContributors.Entry>();
        var needed = new HashSet<string>();
        foreach (var step in plan.Steps)
        {
            if (step == null || previous.ContainsKey(Id(step.Id))) throw new InvalidDataException("Duplicate or null step");
            if (!tools.TryGetValue(step.Tool, out var entry)) throw new InvalidDataException("Unavailable or unapproved tool: " + step.Tool);
            var remaining = 65536;
            foreach (var (name, value) in step.Arguments)
            {
                if (!entry.Tool.Inputs.TryGetValue(name, out var field)) throw new InvalidDataException($"Unknown argument: {step.Id}.{name}");
                if (Binding(value) is { } binding)
                {
                    if (binding.Kind == "$input") needed.Add(binding.Key);
                    else if (!previous.TryGetValue(binding.Key, out var source) ||
                             binding.Kind == "$job" && (!source.IsWorker || field.Type != "result"))
                        throw new InvalidDataException("Expected a compatible earlier step: " + binding.Key);
                }
                else if (field.Type == "result" || field.Check(value, name, ref remaining) != null)
                    throw new InvalidDataException($"Invalid argument: {step.Id}.{name}");
            }
            foreach (var (name, field) in entry.Tool.Inputs)
                if (field.Required && !step.Arguments.ContainsKey(name))
                    throw new InvalidDataException($"Missing argument: {step.Id}.{name}");
            previous.Add(step.Id, entry);
        }
        if (action is "save" or "import")
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(plan, PluginPackage.Json);
            if (bytes.Length > MaxBytes) throw new InvalidDataException("Workflow exceeds 256 KiB");
            Directory.CreateDirectory(root);
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await File.WriteAllBytesAsync(temporary, bytes, token);
                token.ThrowIfCancellationRequested();
                File.Move(temporary, path, args.TryGetProperty("overwrite", out var flag) && flag.GetBoolean());
            }
            finally { File.Delete(temporary); }
        }
        if (action != "run") return new { id, valid = true, steps = plan.Steps.Length, inputs = needed };
        var inputs = args.TryGetProperty("inputs", out var supplied) ? supplied : JsonSerializer.SerializeToElement(new { });
        if (!needed.SetEquals(inputs.EnumerateObject().Select(p => p.Name))) throw new ArgumentException("Expected inputs: " + string.Join(", ", needed));
        var results = new Dictionary<string, JsonElement>();
        var jobIds = new Dictionary<string, string>();
        var retain = false;
        try
        {
            foreach (var step in plan.Steps)
            {
                token.ThrowIfCancellationRequested();
                var entry = previous[step.Id];
                var values = new Dictionary<string, object>();
                foreach (var (name, value) in step.Arguments)
                {
                    var bind = Binding(value);
                    if (bind is not { } b) values[name] = value;
                    else if (b.Kind == "$input") values[name] = inputs.GetProperty(b.Key);
                    else if (b.Kind == "$job") values[name] = jobIds[b.Key];
                    else
                    {
                        var output = results[b.Key];
                        if (b.Path != null) foreach (var segment in b.Path.Split('.')) output = output.GetProperty(segment);
                        values[name] = output;
                    }
                }
                var arguments = JsonSerializer.SerializeToElement(values);
                if (entry.Tool.ValidateArguments(arguments) is { } problem) throw new ArgumentException($"{step.Id}: {problem}");
                results[step.Id] = entry.IsWorker
                    ? await jobs.RunWorkflowStepAsync(step.Tool, entry, arguments, jobId => jobIds.Add(step.Id, jobId), token)
                    : JsonSerializer.SerializeToElement(await plugins.InvokeAsync(step.Tool, entry, arguments, token));
            }
            retain = args.TryGetProperty("keep_jobs", out var keep) && keep.GetBoolean();
            return new { id, status = "succeeded", completed = results.Keys,
                job_ids = retain ? jobIds : null, result = results[plan.Steps[^1].Id] };
        }
        finally
        {
            if (!retain) foreach (var jobId in jobIds.Values.Reverse())
            {
                try { jobs.Dispatch(PluginJobs.Name, null, JsonSerializer.SerializeToElement(new { action = "release", job_id = jobId })); }
                catch (AutomationBackendException) { /* Already released by the session client. */ }
            }
        }
    }

    private static (string Kind, string Key, string? Path)? Binding(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object) return null;
        var keys = value.EnumerateObject().Where(p => p.Name.StartsWith('$')).ToArray();
        if (keys.Length == 0) return null;
        if (keys.Length != 1 || keys[0].Name is not ("$from" or "$input" or "$job") ||
            value.EnumerateObject().Any(p => p.Name != keys[0].Name && (keys[0].Name != "$from" || p.Name != "path")))
            throw new InvalidDataException("Invalid argument binding");
        return (keys[0].Name, Id(keys[0].Value.GetString()), value.TryGetProperty("path", out var path) ? path.GetString() : null);
    }
}
