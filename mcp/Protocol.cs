using GeoPreviewer.Plugins;
using System.Collections.Concurrent;
using System.Text.Json;

namespace GeoPreviewer.Mcp;

public interface IAutomationBackend
{
    Task<object?> InvokeAsync(string operation, JsonElement arguments, CancellationToken cancellationToken);
}

public sealed class AutomationBackendException(string code, string message, string effect) : Exception(message)
{
    public string Code { get; } = code;
    public string Effect { get; } = effect;
}

/// <summary>Independent, line-delimited MCP stdio transport. No desktop code is hosted here.</summary>
public sealed class McpServer(IAutomationBackend backend, TextReader input, TextWriter output, bool attached = false, bool pluginDevelopment = false)
{
    internal const string ProtocolVersion = "2025-06-18";
    internal static readonly string? BundleVersion = typeof(McpServer).Assembly
        .GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false)
        .OfType<System.Reflection.AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "GeoPreviewerBundle")?.Value;
    internal static readonly string ServerVersion = BundleVersion is null ? "1.0.0" : "1.0.0+gp." + BundleVersion;
    private const string Prefix = "geopreviewer_";
    internal static IReadOnlyList<string> ToolNames => Operations.Keys.Where(n => n != Prefix + "plugin_dev").ToArray();
    private readonly SemaphoreSlim _writeGate = new(1, 1);
    private readonly SemaphoreSlim _backendGate = new(1, 1);
    private readonly ConcurrentDictionary<string, PendingCall> _pending = new(StringComparer.Ordinal);
    private readonly HashSet<Task> _workers = [];
    private readonly object _workersGate = new();
    internal PluginContributors? Contributors { get; init; }
    internal string? SessionRoot { get; init; }
    private PluginJobs? jobs;
    internal PluginSdk? Sdk { get; init; }
    private bool _initialized;
    private volatile bool _ready;
    internal bool Ready => _ready;
    internal bool Busy => !_pending.IsEmpty || jobs?.Busy == true;

    private async Task<string?> ReadMessageAsync(CancellationToken token)
    {
        // Console.In uses synchronous pipe reads even for ReadLineAsync on Windows.
        // Keep the one outstanding read off the protocol loop so shutdown can still drain jobs.
        if (!token.CanBeCanceled) return await input.ReadLineAsync();
        token.ThrowIfCancellationRequested();
        return await Task.Run(input.ReadLine, token).WaitAsync(token);
    }

    public async Task RunAsync(CancellationToken token = default)
    {
        if (Contributors != null) jobs = new(Contributors, SessionRoot!, SnapshotAsync);
        try
        {
            while (await ReadMessageAsync(token) is { } line)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                JsonDocument document;
                try { document = JsonDocument.Parse(line); }
                catch (JsonException) { await ErrorAsync(null, -32700, "Parse error"); continue; }
                using (document)
                {
                    var message = document.RootElement;
                    if (message.ValueKind != JsonValueKind.Object
                        || !message.TryGetProperty("jsonrpc", out var version) || version.ValueKind != JsonValueKind.String || version.GetString() != "2.0"
                        || !message.TryGetProperty("method", out var methodElement) || methodElement.ValueKind != JsonValueKind.String)
                    { await ErrorAsync(null, -32600, "Invalid Request"); continue; }
                    var method = methodElement.GetString()!;
                    var hasId = message.TryGetProperty("id", out var suppliedId);
                    if (hasId && !ValidId(suppliedId)) { await ErrorAsync(null, -32600, "Request id must be a string or integer"); continue; }
                    JsonElement? id = hasId ? suppliedId.Clone() : null;
                    var parameters = message.TryGetProperty("params", out var suppliedParameters) ? suppliedParameters.Clone() : EmptyObject();
                    if (!hasId)
                    {
                        if (method == "notifications/initialized" && _initialized) _ready = true;
                        else if (method == "notifications/cancelled" && parameters.ValueKind == JsonValueKind.Object
                            && parameters.TryGetProperty("requestId", out var cancelledId) && ValidId(cancelledId)
                            && _pending.TryGetValue(IdKey(cancelledId), out var pending))
                            pending.CancelByClient();
                        // Unknown or malformed notifications have no response or effects.
                        continue;
                    }
                    if (method == "ping") { await ResultAsync(id!.Value, new { }); continue; }
                    if (method == "initialize")
                    {
                        if (_initialized) { await ErrorAsync(id, -32600, "Already initialized"); continue; }
                        if (parameters.ValueKind != JsonValueKind.Object
                            || !parameters.TryGetProperty("protocolVersion", out var requestedVersion) || requestedVersion.ValueKind != JsonValueKind.String
                            || !parameters.TryGetProperty("capabilities", out var capabilities) || capabilities.ValueKind != JsonValueKind.Object
                            || !parameters.TryGetProperty("clientInfo", out var clientInfo) || clientInfo.ValueKind != JsonValueKind.Object)
                        { await ErrorAsync(id, -32602, "Invalid initialize parameters"); continue; }
                        _initialized = true;
                        await ResultAsync(id!.Value, new
                        {
                            protocolVersion = ProtocolVersion,
                            capabilities = ServerCapabilities(),
                            instructions = Sdk == null ? "GeoPreviewer GIS tools" : PluginSdk.Instructions,
                            serverInfo = new { name = "geopreviewer-mcp", version = ServerVersion }
                        });
                        continue;
                    }
                    if (method == "tools/call" && StdioLifetime.Maintenance)
                    {
                        await ErrorAsync(id, -32000, "GeoPreviewer 正在维护");
                        continue;
                    }
                    if (!_ready) { await ErrorAsync(id, -32002, "Server not initialized"); continue; }
                    if (Sdk != null && method is "resources/list" or "resources/read" or "resources/templates/list")
                    {
                        if (method == "resources/templates/list") await ResultAsync(id!.Value, new { resourceTemplates = Array.Empty<object>() });
                        else if (method == "resources/list") await ResultAsync(id!.Value, Sdk.List());
                        else if (parameters.ValueKind != JsonValueKind.Object || !parameters.TryGetProperty("uri", out var uri) || uri.ValueKind != JsonValueKind.String)
                            await ErrorAsync(id, -32602, "Resource URI required");
                        else
                        {
                            try
                            {
                                if (Sdk.Resource(uri.GetString()!) is { } resource) await ResultAsync(id!.Value, resource);
                                else await ErrorAsync(id, -32002, "Unknown SDK resource");
                            }
                            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
                            { await ErrorAsync(id, -32603, "SDK resource unavailable"); }
                        }
                        continue;
                    }
                    if (method == "tools/list") { await ResultAsync(id!.Value, new { tools = Definitions() }); continue; }
                    if (method != "tools/call") { await ErrorAsync(id, -32601, "Method not found"); continue; }
                    if (parameters.ValueKind != JsonValueKind.Object
                        || !parameters.TryGetProperty("name", out var toolName) || toolName.ValueKind != JsonValueKind.String)
                    { await ErrorAsync(id, -32602, "Tool name is required"); continue; }
                    var name = toolName.GetString()!;
                    if (name == PluginSdk.Tool && Sdk != null)
                    {
                        await ReadSdkAsync(id!.Value, parameters, Sdk);
                        continue;
                    }
                    var plugin = name.StartsWith("gp_", StringComparison.Ordinal) ? Contributors?.Discover().GetValueOrDefault(name) : null;
                    var jobControl = name == PluginJobs.Name && jobs?.Available == true;
                    var workflow = name == PluginWorkflow.Name && Contributors != null;
                    if (!workflow && !jobControl && plugin == null && (!Operations.ContainsKey(name) || !Allowed(Operations[name]))) { await ErrorAsync(id, -32602, "Unknown tool"); continue; }
                    var arguments = parameters.TryGetProperty("arguments", out var suppliedArguments) ? suppliedArguments : EmptyObject();
                    var timeoutMilliseconds = 21000;
                    var validation = workflow ? PluginWorkflow.ValidateRequest(arguments, out timeoutMilliseconds)
                        : jobControl ? PluginJobs.Validate(arguments) : plugin != null ? plugin.Tool.ValidateArguments(arguments) : Validate(name, arguments, out timeoutMilliseconds);
                    if (validation is not null)
                    { await ToolErrorAsync(id!.Value, "invalid_arguments", validation, "not_started"); continue; }
                    var call = new PendingCall(id!.Value, timeoutMilliseconds, token);
                    if (!_pending.TryAdd(IdKey(id.Value), call))
                    { call.Dispose(); await ErrorAsync(id, -32600, "Request id is already in progress"); continue; }
                    var forwarded = JsonSerializer.SerializeToElement(arguments.EnumerateObject()
                        .Where(property => property.Name != "timeout_ms")
                        .ToDictionary(property => property.Name, property => property.Value.Clone(), StringComparer.Ordinal));
                    // Enqueue in input order; invocation itself is dispatched off the
                    // reader so a backend's synchronous prefix cannot block ping.
                    var worker = CallAsync(name, forwarded, call, token, plugin);
                    lock (_workersGate) _workers.Add(worker);
                    _ = worker.ContinueWith(completed =>
                    {
                        lock (_workersGate) _workers.Remove(completed);
                        _ = completed.Exception;
                    }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally
        {
            foreach (var call in _pending.Values) call.CancelForShutdown();
            Task[] workers;
            lock (_workersGate) workers = _workers.ToArray();
            try { await Task.WhenAll(workers); }
            finally { if (jobs != null) await jobs.DisposeAsync(); }
        }
    }

    private async Task<object?> SnapshotAsync(string operation, JsonElement args, CancellationToken token)
    {
        await _backendGate.WaitAsync(token);
        try { return await backend.InvokeAsync(operation, args, token); }
        finally { _backendGate.Release(); }
    }

    internal static string? ValidateSnapshot(string operation, JsonElement args) =>
        Validate(Prefix + operation, args, out _);

    private async Task CallAsync(string name, JsonElement arguments, PendingCall call, CancellationToken serverToken, PluginContributors.Entry? plugin)
    {
        bool gateHeld = false;
        Task<object?>? invocation = null;
        try
        {
            var background = plugin?.IsWorker == true || name == PluginJobs.Name;
            if (!background)
            {
                await _backendGate.WaitAsync(call.Token);
                gateHeld = true;
            }
            call.Token.ThrowIfCancellationRequested();
            invocation = background
                ? Task.FromResult<object?>(jobs!.Dispatch(name, plugin, arguments))
                : Task.Run(() => name == PluginWorkflow.Name
                ? new PluginWorkflow(Contributors!, jobs!).InvokeAsync(arguments, call.Token)
                : plugin == null
                ? backend.InvokeAsync(Operations[name], arguments, call.Token)
                : Contributors!.InvokeAsync(name, plugin, arguments, call.Token), CancellationToken.None);
            var value = await invocation.WaitAsync(call.Token);
            call.Token.ThrowIfCancellationRequested();
            var structured = JsonSerializer.SerializeToElement(value);
            var content = new List<object>();
            if ((name == Prefix + "preview_layout" || name == Prefix + "preview_symbology" || name == Prefix + "capture_viewport" || name == Prefix + "capture_window" || name == Prefix + "capture_layer_snapshot")
                && structured.ValueKind == JsonValueKind.Object
                && structured.TryGetProperty("image_base64", out var image) && image.ValueKind == JsonValueKind.String
                && structured.TryGetProperty("mimeType", out var mime) && mime.ValueKind == JsonValueKind.String)
            {
                content.Add(new { type = "image", data = image.GetString(), mimeType = mime.GetString() });
                structured = JsonSerializer.SerializeToElement(structured.EnumerateObject()
                    .Where(property => property.Name != "image_base64")
                    .ToDictionary(property => property.Name, property => property.Value.Clone(), StringComparer.Ordinal));
            }
            content.Add(new { type = "text", text = structured.GetRawText() });
            // structuredContent must be an object in MCP 2025-06-18.
            var resultObject = structured.ValueKind == JsonValueKind.Object ? structured : JsonSerializer.SerializeToElement(new { value = structured });
            await ResultAsync(call.Id, new { content, structuredContent = resultObject, isError = false });
        }
        catch (OperationCanceledException) when (call.Token.IsCancellationRequested)
        {
            var code = call.ClientCancelled ? "cancelled" : serverToken.IsCancellationRequested || call.ShutdownCancelled ? "server_shutdown" : "timeout";
            await ToolErrorAsync(call.Id, code, "The operation was interrupted. Its desktop effects may already have occurred; inspect current state before retrying.", "unknown");
        }
        catch (AutomationBackendException error)
        {
            await ToolErrorAsync(call.Id, error.Code, error.Message, error.Effect);
        }
        catch (Exception error)
        {
            await ToolErrorAsync(call.Id, "backend_error", error.Message, "unknown");
        }
        finally
        {
            if (gateHeld && invocation is { IsCompleted: false })
            {
                // A timeout is not proof that the backend stopped. Retain exclusive
                // ownership until its task actually completes; ping remains responsive.
                _ = ReleaseBackendWhenCompletedAsync(invocation);
            }
            else if (gateHeld) _backendGate.Release();
            _pending.TryRemove(IdKey(call.Id), out _);
            call.Dispose();
        }
    }

    private async Task ReleaseBackendWhenCompletedAsync(Task invocation)
    {
        try { await invocation; }
        catch { /* The caller already received an effect-unknown tool error. */ }
        finally { _backendGate.Release(); }
    }

    private Task ToolErrorAsync(JsonElement id, string code, string message, string effect)
    {
        var error = new { error = new { code, message }, effect };
        return ResultAsync(id, new { content = new[] { new { type = "text", text = JsonSerializer.Serialize(error) } }, structuredContent = error, isError = true });
    }
    private Task ResultAsync(JsonElement id, object result) => WriteAsync(new { jsonrpc = "2.0", id, result });
    private Task ErrorAsync(JsonElement? id, int code, string message) => WriteAsync(new { jsonrpc = "2.0", id, error = new { code, message } });
    private async Task WriteAsync(object message)
    {
        var line = JsonSerializer.Serialize(message);
        await _writeGate.WaitAsync();
        try { await output.WriteLineAsync(line); await output.FlushAsync(); }
        finally { _writeGate.Release(); }
    }

    private sealed class PendingCall(JsonElement id, int timeoutMilliseconds, CancellationToken serverToken) : IDisposable
    {
        private readonly CancellationTokenSource _cancellation = CreateCancellation(timeoutMilliseconds, serverToken);
        private int _clientCancelled;
        private int _shutdownCancelled;
        public JsonElement Id { get; } = id;
        public CancellationToken Token => _cancellation.Token;
        public bool ClientCancelled => Volatile.Read(ref _clientCancelled) != 0;
        public bool ShutdownCancelled => Volatile.Read(ref _shutdownCancelled) != 0;
        public void CancelByClient() { Interlocked.Exchange(ref _clientCancelled, 1); TryCancel(); }
        public void CancelForShutdown() { Interlocked.Exchange(ref _shutdownCancelled, 1); TryCancel(); }
        private void TryCancel() { try { _cancellation.Cancel(); } catch (ObjectDisposedException) { } }
        public void Dispose() => _cancellation.Dispose();
        private static CancellationTokenSource CreateCancellation(int milliseconds, CancellationToken token)
        { var source = CancellationTokenSource.CreateLinkedTokenSource(token); source.CancelAfter(milliseconds); return source; }
    }

    private static bool ValidId(JsonElement id) => id.ValueKind == JsonValueKind.String || id.ValueKind == JsonValueKind.Number && id.TryGetInt64(out _);
    private static string IdKey(JsonElement id) => id.ValueKind == JsonValueKind.String ? "s:" + id.GetString() : "n:" + id.GetInt64();
    private static JsonElement EmptyObject() => JsonSerializer.SerializeToElement(new { });

    private static readonly IReadOnlyDictionary<string, string> Operations = new Dictionary<string, string>(
        WorkbenchOperation.All.ToDictionary(x => Prefix + x.Name, x => x.Name), StringComparer.Ordinal)
    {
        [Prefix + "get_capabilities"] = "get_capabilities",
        [Prefix + "get_state"] = "get_state",
        [Prefix + "get_metrics"] = "get_metrics",
        [Prefix + "open_source"] = "open_source",
        [Prefix + "set_scale"] = "set_scale",
        [Prefix + "get_viewport"] = "get_viewport",
        [Prefix + "wait_viewport_change"] = "wait_viewport_change",
        [Prefix + "list_basemaps"] = "list_basemaps",
        [Prefix + "get_basemap"] = "get_basemap",
        [Prefix + "set_basemap"] = "set_basemap",
        [Prefix + "set_viewport"] = "set_viewport",
        [Prefix + "pan"] = "pan",
        [Prefix + "zoom"] = "zoom",
        [Prefix + "set_layer_visibility"] = "set_layer_visibility",
        [Prefix + "select_features"] = "select_features",
        [Prefix + "capture_viewport"] = "capture_viewport",
        [Prefix + "preview_icon"] = "preview_icon",
        [Prefix + "restore_icon"] = "restore_icon",
        [Prefix + "capture_window"] = "capture_window",
        [Prefix + "inspect_source"] = "inspect_source",
        [Prefix + "inspect_layer_schema"] = "inspect_layer_schema",
        [Prefix + "diagnose_source"] = "diagnose_source",
        [Prefix + "query_attributes"] = "query_attributes",
        [Prefix + "summarize_field"] = "summarize_field",
        [Prefix + "select_by_sql"] = "select_by_sql",
        [Prefix + "zoom_to_layer"] = "zoom_to_layer",
        [Prefix + "zoom_to_selection"] = "zoom_to_selection",
        [Prefix + "spatial_query"] = "spatial_query",
        [Prefix + "plugin_dev"] = "plugin_dev",
        [Prefix + "set_layer_opacity"] = "set_layer_opacity",
        [Prefix + "export_kml"] = "export_kml",
        [Prefix + "get_layout"] = "get_layout",
        [Prefix + "create_layout"] = "create_layout",
        [Prefix + "open_layout"] = "open_layout",
        [Prefix + "apply_layout_template"] = "apply_layout_template",
        [Prefix + "insert_layout_element"] = "insert_layout_element",
        [Prefix + "patch_layout"] = "patch_layout",
        [Prefix + "restore_layout"] = "restore_layout",
        [Prefix + "save_layout"] = "save_layout",
        [Prefix + "preview_layout"] = "preview_layout",
        [Prefix + "export_layout"] = "export_layout",
        [Prefix + "get_symbology_schema"] = "get_symbology_schema",
        [Prefix + "list_color_schemes"] = "list_color_schemes",
        [Prefix + "list_symbols"] = "list_symbols",
        [Prefix + "get_symbology"] = "get_symbology",
        [Prefix + "analyze_symbology"] = "analyze_symbology",
        [Prefix + "preview_symbology"] = "preview_symbology",
        [Prefix + "apply_symbology"] = "apply_symbology",
        [Prefix + "patch_symbology"] = "patch_symbology",
        [Prefix + "restore_symbology"] = "restore_symbology",
        [Prefix + "apply_symbology_batch"] = "apply_symbology_batch",
        [Prefix + "render_map_batch"] = "render_map_batch",
        [Prefix + "save_symbol"] = "save_symbol",
        [Prefix + "export_style"] = "export_style",
        [Prefix + "capture_layer_snapshot"] = "capture_layer_snapshot"
    };

    private static readonly HashSet<string> ValidDiagnosticChecks =
        new(["missing_crs", "empty_layers", "invalid_extent", "read_issues"], StringComparer.Ordinal);

    private static readonly HashSet<string> ValidSelectionModes =
        new(["new", "add", "remove", "subset"], StringComparer.Ordinal);

    private bool Allowed(string operation) => operation == "plugin_dev" ? pluginDevelopment && !attached : !attached || operation is not ("render_map_batch" or "preview_icon" or "restore_icon");

    private object ServerCapabilities()
    {
        var tools = new { listChanged = false };
        if (Sdk == null) return new { tools };
        return new { tools, resources = new { subscribe = false, listChanged = false } };
    }

    private async Task ReadSdkAsync(JsonElement id, JsonElement parameters, PluginSdk sdk)
    {
        var args = parameters.TryGetProperty("arguments", out var value) ? value : EmptyObject();
        if (args.ValueKind != JsonValueKind.Object || args.EnumerateObject().Any(p => p.Name != "topic" || p.Value.ValueKind != JsonValueKind.String))
        { await ToolErrorAsync(id, "invalid_arguments", "Expected optional topic string", "not_started"); return; }
        try
        {
            var data = sdk.Learn(args.TryGetProperty("topic", out var key) ? key.GetString()! : "guide");
            if (data == null)
            { await ToolErrorAsync(id, "invalid_arguments", "Unknown SDK topic", "not_started"); return; }
            await ResultAsync(id, new { content = new[] { new { type = "text", text = JsonSerializer.Serialize(data) } }, structuredContent = data, isError = false });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
        { await ToolErrorAsync(id, "sdk_unavailable", "SDK resource unavailable", "not_started"); }
    }

    private object[] Definitions() => Operations.Where(pair => Allowed(pair.Value)).Select(pair => new
    {
        name = pair.Key, description = attached ? Description(pair.Value).Replace("isolated", "attached") : Description(pair.Value), inputSchema = Schema(pair.Value)
    }).Cast<object>().Concat(Sdk == null ? [] : new[] { Sdk.Definition() })
        .Concat(jobs?.Available == true ? new[] { PluginJobs.Definition() } : [])
        .Concat(Contributors != null ? new[] { PluginWorkflow.Definition() } : [])
        .Concat(Contributors?.Discover().Values.Select(e => e.Definition()) ?? []).ToArray();

    private static string Description(string operation) => operation switch
    {
        _ when WorkbenchOperation.All.FirstOrDefault(x => x.Name == operation) is { } group => group.Description,
        "get_layout" => "Inspect layout records and active page elements in mm, with IDs, locks, title and edit history.",
        "create_layout" => "Create a saved layout from the visible map. Apply a template and patch elements next, then save.",
        "open_layout" => "Open a layout record by id from get_layout.",
        "apply_layout_template" => "Arrange visible unlocked elements using classic or sidebar in one undo step.",
        "insert_layout_element" => "Insert text, picture (PNG/JPEG image_base64), marker, neatline, date, source, crs or ratio. Read inserted_id then patch_layout.",
        "patch_layout" => "Edit elements by id in one undo step. Coordinates in mm from page top left. Text and font settings only for title or text.",
        "restore_layout" => "Undo one layout edit, or redo with redo=true.",
        "save_layout" => "Save current layout changes in this host workspace.",
        "preview_layout" => "Render the active page as a 96 DPI PNG including map and decorations.",
        "export_layout" => "Export a new PNG, JPEG, TIFF or BMP file by absolute output_path. Never overwrites.",
        "get_symbology_schema" => "Discover vector and raster JSON schema, design examples and batch workflow. Call first.",
        "list_color_schemes" => "List palette IDs and colors for thematic mapping.",
        "list_symbols" => "List saved vector styles in this host library. Optional name filter.",
        "get_symbology" => "Read current style for a loaded layer.",
        "analyze_symbology" => "Inspect fields and optionally summarize a classification field.",
        "preview_symbology" => "Render a temporary style on a visible layer, capture PNG and restore without saving.",
        "apply_symbology" => "Apply a style or full spec to a loaded layer in this host. Read get_symbology_schema first.",
        "patch_symbology" => "Edit selected symbol properties, optionally one rule by ruleIndex.",
        "restore_symbology" => "Undo the last style change on a layer in this session, or redo with redo=true.",
        "apply_symbology_batch" => "Preflight and apply styles to multiple loaded layers. Restores earlier changes on failure.",
        "render_map_batch" => "Render separate PNG maps from jobs in an isolated host. Auto-opens layers. Returns paths, no style persistence.",
        "save_symbol" => "Save a named vector style from a loaded layer in this host library.",
        "export_style" => "Return reusable vector .prestyle content or raster style JSON.",
        "plugin_dev" => "Develop declarative panels in an isolated workspace. Use id for create, validate, reload or unload. Test requires id and panel after open_source. Optional command tests a declared read-only action using current form values. Reload replaces the session copy only. Python activation is unavailable.",
        "preview_icon" => "Temporarily set a local ICO or PNG as this isolated host window icon; no executable or shortcut is modified.",
        "restore_icon" => "Restore the original icon of this isolated host window.",
        "capture_window" => "Capture this host window with Win32 PrintWindow including title bar; excludes taskbar and shortcuts.",
        "get_capabilities" => "Inspect supported operations of the connected GeoPreviewer desktop.",
        "get_state" => "Read current sources, layers, selection and viewport.",
        "get_metrics" => "Read performance log lines; clear advances the read cursor without deleting the log.",
        "open_source" => "Open an existing local GIS data source by path.",
        "get_viewport" => "Read the current map extent [minX,minY,maxX,maxY], CRS and pixel dimensions.",
        "wait_viewport_change" => "Wait for the next map viewport change, up to wait_ms (1..30000, default 10000). Returns changed and viewport.",
        "list_basemaps" => "List available basemap IDs and their visibility and opacity.",
        "get_basemap" => "Read current basemap layers or one by id.",
        "set_basemap" => "Switch to one basemap by id. With visible, toggle only that layer. Optional opacity 0..1.",
        "set_viewport" => "Set the viewport extent [minX,minY,maxX,maxY] in the current map coordinate system.",
        "pan" => "Pan the viewport by dx and dy screen pixels.",
        "zoom" => "Zoom by a positive multiplicative factor.",
        "set_scale" => "Set a scale denominator through the normal map scale control and await its complete UI Draw.",
        "set_layer_visibility" => "Set visibility for a source path and table id.",
        "select_features" => "Select source object ids for a source path and table id.",
        "inspect_source" => "Inspect a local GIS data source catalog, layers, geometry types, row counts, CRS, extents, and issues without opening a window.",
        "inspect_layer_schema" => "Inspect complete field definitions (including aliases), OID field, geometry, CRS, and extent of a layer without opening a window.",
        "diagnose_source" => "Run read-only health diagnostics on a local GIS data source (missing CRS, empty layers, invalid extents, read issues) without opening a window.",
        "query_attributes" => "Query paginated attribute rows with optional bounded SQL WHERE filtering and field projection without opening a window.",
        "summarize_field" => "Compute null/empty counts, distinct count, numeric/date/text summaries, and Top-N frequencies for a field without opening a window.",
        "select_by_sql" => "Select features on a visible desktop layer using the bounded SQL WHERE engine and await complete UI Draw.",
        "zoom_to_layer" => "Zoom the isolated desktop viewport to a visible layer's full extent with optional padding and await complete UI Draw.",
        "zoom_to_selection" => "Zoom the isolated desktop viewport to the currently selected features' extent and await complete UI Draw.",
        "spatial_query" => "Query features intersecting a map-coordinate bounding extent [minX,minY,maxX,maxY] without opening a window.",
        "set_layer_opacity" => "Set feature layer opacity (0..1) on the isolated desktop scene and await complete UI Draw.",
        "export_kml" => "Export one or more GIS layers (all or selected features) to a non-source KML/KMZ file using WGS84 transformation and atomic replacement.",
        "capture_layer_snapshot" => "Atomically open/show a target layer, optionally position by extent or scale, await complete UI Draw, and capture a matching PNG snapshot.",
        _ => "Capture the currently presented viewport as an image."
    };

    private static object Schema(string operation)
    {
        if (WorkbenchOperation.All.FirstOrDefault(x => x.Name == operation) is { } group) return group.Schema();
        var properties = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["timeout_ms"] = new { type = "integer", minimum = 1, maximum = 120000, @default = 60000 }
        };
        string[] required = operation switch
        {
            "create_layout" => ["name"],
            "open_layout" => ["id"],
            "apply_layout_template" => ["template"],
            "insert_layout_element" => ["kind"],
            "patch_layout" => ["elements"],
            "export_layout" => ["output_path"],
            "get_symbology" or "restore_symbology" or "export_style" or "analyze_symbology" => ["source_path", "table_id"],
            "preview_symbology" or "apply_symbology" or "patch_symbology" => ["source_path", "table_id", "style"],
            "apply_symbology_batch" or "render_map_batch" => ["jobs"],
            "save_symbol" => ["source_path", "table_id", "name"],
            "plugin_dev" => ["action"],
            "open_source" or "preview_icon" or "inspect_source" or "diagnose_source" => ["path"],
            "set_basemap" => ["id"],
            "set_viewport" => ["extent"],
            "pan" => ["dx", "dy"],
            "zoom" => ["factor"],
            "set_scale" => ["denominator"],
            "set_layer_visibility" => ["source_path", "table_id", "visible"],
            "select_features" => ["source_path", "table_id", "object_ids"],
            "inspect_layer_schema" or "query_attributes" or "zoom_to_layer" or "capture_layer_snapshot" => ["source_path", "table_id"],
            "summarize_field" => ["source_path", "table_id", "field"],
            "select_by_sql" => ["source_path", "table_id", "where"],
            "spatial_query" => ["source_path", "table_id", "extent"],
            "set_layer_opacity" => ["source_path", "table_id", "opacity"],
            "export_kml" => ["layers", "output_path"],
            _ => []
        };
        foreach (var name in required)
            properties[name] = name switch
            {
                "id" => new { type = "string", minLength = 1 },
                "template" => new { type = "string", @enum = new[] { "classic", "sidebar" } },
                "kind" => new { type = "string", @enum = new[] { "text", "picture", "marker", "neatline", "date", "source", "crs", "ratio" } },
                "elements" => new { type = "array", minItems = 1, maxItems = 64, items = new {
                    type = "object", required = new[] { "id" }, additionalProperties = false,
                    properties = new {
                        id = new { type = "string" }, visible = new { type = "boolean" },
                        x_mm = new { type = "number" }, y_mm = new { type = "number" },
                        width_mm = new { type = "number" }, height_mm = new { type = "number" },
                        text = new { type = "string" }, font_size = new { type = "number" },
                        legend_title = new { type = "string", description = "Empty hides heading" },
                        legend_labels = new { type = "array", items = new { type = "string" }, description = "All entries in get_layout order" },
                        map_fit = new { type = "string", @enum = new[] { "fit", "fill" } },
                        text_color = new { type = "string", description = "#RRGGBB" }
                    }
                } },
                "style" => new { type = "object", description = "Compact design (fill, stroke, strokeWidth; colors #RRGGBB or transparent) or {spec:...}. See get_symbology_schema." },
                "jobs" => new { type = "array", minItems = 1, maxItems = 32, items = new { type = "object", required = new[]{"source_path","table_id","style"}, properties = new { source_path = new { type="string" }, table_id = new { type="integer" }, style = new { type="object" } }, additionalProperties=false } },
                "name" or "path" or "source_path" or "field" or "where" or "output_path" => new { type = "string", minLength = 1 },
                "table_id" => new { type = "integer" },
                "visible" => new { type = "boolean" },
                "extent" => new { type = "array", items = new { type = "number" }, minItems = 4, maxItems = 4 },
                "object_ids" => new { type = "array", items = new { type = "integer" } },
                "layers" => new
                {
                    type = "array",
                    minItems = 1,
                    items = new
                    {
                        type = "object",
                        properties = new Dictionary<string, object>(StringComparer.Ordinal)
                        {
                            ["source_path"] = new { type = "string", minLength = 1 },
                            ["table_id"] = new { type = "integer" },
                            ["output_name"] = new { type = "string", minLength = 1 }
                        },
                        required = new[] { "source_path", "table_id" },
                        additionalProperties = false
                    }
                },
                "opacity" => new { type = "number", minimum = 0, maximum = 1 },
                "factor" or "denominator" => new { type = "number", exclusiveMinimum = 0 },
                _ => new { type = "number" }
            };
        switch (operation)
        {
            case "plugin_dev":
                properties["action"] = new { type = "string", @enum = new[] { "capabilities", "create", "validate", "list", "reload", "test", "unload" } };
                properties["command"] = properties["id"] = properties["panel"] = new { type = "string" };
                break;
            case "get_metrics":
                properties["clear"] = new { type = "boolean", @default = false };
                break;
            case "inspect_source":
                properties["include_fields"] = new { type = "boolean", @default = false };
                break;
            case "diagnose_source":
                properties["checks"] = new
                {
                    type = "array",
                    items = new { type = "string", @enum = new[] { "missing_crs", "empty_layers", "invalid_extent", "read_issues" } }
                };
                break;
            case "query_attributes":
                properties["where"] = new { type = "string", minLength = 1 };
                properties["fields"] = new { type = "array", items = new { type = "string", minLength = 1 } };
                properties["offset"] = new { type = "integer", minimum = 0, @default = 0 };
                properties["limit"] = new { type = "integer", minimum = 1, maximum = 1000, @default = 100 };
                break;
            case "summarize_field":
                properties["where"] = new { type = "string", minLength = 1 };
                properties["top_n"] = new { type = "integer", minimum = 1, maximum = 100, @default = 20 };
                break;
            case "select_by_sql":
                properties["mode"] = new { type = "string", @enum = new[] { "new", "add", "remove", "subset" }, @default = "new" };
                break;
            case "zoom_to_layer":
                properties["padding_ratio"] = new { type = "number", minimum = 0, maximum = 2, @default = 0.05 };
                break;
            case "zoom_to_selection":
                properties["padding_ratio"] = new { type = "number", minimum = 0, maximum = 2, @default = 0.1 };
                break;
            case "spatial_query":
                properties["limit"] = new { type = "integer", minimum = 1, maximum = 1000, @default = 100 };
                break;
            case "export_kml":
                properties["selected_only"] = new { type = "boolean", @default = false };
                properties["name_field"] = new { type = "string", minLength = 1 };
                properties["source_prj_path"] = new { type = "string", minLength = 1 };
                properties["overwrite"] = new { type = "boolean", @default = false };
                break;
            case "capture_layer_snapshot":
                properties["extent"] = new { type = "array", items = new { type = "number" }, minItems = 4, maxItems = 4 };
                properties["scale"] = new { type = "number", exclusiveMinimum = 0 };
                properties["output_path"] = new { type = "string", minLength = 1 };
                break;
        }
        if (operation == "insert_layout_element")
        {
            properties["text"] = new { type = "string", maxLength = 4096 };
            properties["image_base64"] = new { type = "string", description = "PNG/JPEG, at most 4 MiB before base64" };
        }
        if (operation == "create_layout")
        {
            properties["include_basemap"] = new { type = "boolean", description = "Set false for a thematic page without online basemap tiles" };
            properties["size"] = new { type = "string", @enum = new[] { "A4", "A3" } };
            properties["orientation"] = new { type = "string", @enum = new[] { "portrait", "landscape" } };
        }
        if (operation == "export_layout")
        {
            properties["dpi"] = new { type = "integer", @enum = new[] { 96, 150, 300, 600 } };
            properties["transparent"] = new { type = "boolean", description = "PNG or TIFF only" };
        }
        if (operation == "get_basemap") properties["id"] = new { type = "string", minLength = 1 };
        if (operation == "set_basemap")
        {
            properties["visible"] = new { type = "boolean" };
            properties["opacity"] = new { type = "number", minimum = 0, maximum = 1 };
        }
        if (operation == "wait_viewport_change") properties["wait_ms"] = new { type = "integer", minimum = 1, maximum = 30000, @default = 10000 };
        if (operation == "restore_layout") properties["redo"] = new { type = "boolean" };
        if (operation == "restore_symbology") properties["redo"] = new { type = "boolean" };
        if (operation == "analyze_symbology") properties["field"] = new { type = "string" };
        if (operation == "list_symbols") properties["name"] = new { type = "string" };
        return new { type = "object", properties, required, additionalProperties = false };
    }

    private static string? Validate(string toolName, JsonElement arguments, out int timeoutMilliseconds)
    {
        timeoutMilliseconds = 60000;
        if (arguments.ValueKind != JsonValueKind.Object) return "arguments must be an object";
        var operation = Operations[toolName];
        var schema = JsonSerializer.SerializeToElement(Schema(operation));
        var properties = schema.GetProperty("properties");
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in arguments.EnumerateObject())
        {
            if (!names.Add(property.Name)) return "Duplicate argument: " + property.Name;
            if (!properties.TryGetProperty(property.Name, out var rule)) return "Unknown argument: " + property.Name;
            var value = property.Value;
            bool valid = rule.GetProperty("type").GetString() switch
            {
                "string" => value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()),
                "integer" => value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out _),
                "number" => Finite(value),
                "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
                "object" => value.ValueKind == JsonValueKind.Object,
                "array" => value.ValueKind == JsonValueKind.Array && property.Name switch
                {
                    "elements" => value.GetArrayLength() is > 0 and <= 64 && value.EnumerateArray().All(e =>
                        e.ValueKind == JsonValueKind.Object && e.TryGetProperty("id", out var key) && key.ValueKind == JsonValueKind.String &&
                        e.EnumerateObject().Select(p => p.Name).Distinct().Count() == e.EnumerateObject().Count()),
                    "jobs" => value.GetArrayLength() is > 0 and <= 32 && value.EnumerateArray().All(j =>
                        j.ValueKind == JsonValueKind.Object && j.EnumerateObject().Count() == 3 &&
                        j.TryGetProperty("source_path", out var path) && path.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(path.GetString()) &&
                        j.TryGetProperty("table_id", out var id) && id.ValueKind == JsonValueKind.Number && id.TryGetInt32(out _) &&
                        j.TryGetProperty("style", out var style) && style.ValueKind == JsonValueKind.Object),
                    "extent" => value.GetArrayLength() == 4 && value.EnumerateArray().All(Finite),
                    "object_ids" => value.EnumerateArray().All(item => item.ValueKind == JsonValueKind.Number && item.TryGetInt64(out _)),
                    "fields" => value.EnumerateArray().All(item => item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString())),
                    "checks" => value.EnumerateArray().All(item => item.ValueKind == JsonValueKind.String && ValidDiagnosticChecks.Contains(item.GetString()!)),
                    "layers" => value.GetArrayLength() > 0 && value.EnumerateArray().All(ValidKmlLayerEntry),
                    _ => false
                },
                _ => false
            };
            if (!valid) return "Invalid type or value: " + property.Name;
            if (property.Name == "timeout_ms")
            {
                var milliseconds = value.GetInt64();
                if (milliseconds is < 1 or > 120000) return "timeout_ms must be between 1 and 120000";
                timeoutMilliseconds = (int)milliseconds;
            }
            if (property.Name is "factor" or "denominator" or "scale" && value.GetDouble() <= 0) return property.Name + " must be positive";
            if (property.Name == "wait_ms" && value.GetInt64() is < 1 or > 30000) return "wait_ms must be between 1 and 30000";
            if (property.Name == "opacity")
            {
                var opacity = value.GetDouble();
                if (opacity is < 0 or > 1) return "opacity must be between 0 and 1";
            }
            if (property.Name == "padding_ratio")
            {
                var padding = value.GetDouble();
                if (padding is < 0 or > 2) return "padding_ratio must be between 0 and 2";
            }
            if (property.Name == "offset")
            {
                if (!value.TryGetInt32(out var offset) || offset < 0) return "offset must be a non-negative Int32";
            }
            if (property.Name == "limit")
            {
                var limit = value.GetInt64();
                if (limit is < 1 or > 1000) return "limit must be between 1 and 1000";
            }
            if (property.Name == "top_n")
            {
                var topN = value.GetInt64();
                if (topN is < 1 or > 100) return "top_n must be between 1 and 100";
            }
            if (property.Name == "mode" && !ValidSelectionModes.Contains(value.GetString()!))
                return "mode must be one of: new, add, remove, subset";
        }
        foreach (var required in schema.GetProperty("required").EnumerateArray())
            if (!names.Contains(required.GetString()!)) return "Missing argument: " + required.GetString();
        if (WorkbenchOperation.All.FirstOrDefault(x => x.Name == operation) is { } group)
        {
            try { group.Validate(arguments); }
            catch (ArgumentException ex) { return ex.Message; }
        }
        if (arguments.TryGetProperty("extent", out var extentEl))
        {
            var extent = extentEl.EnumerateArray().Select(value => value.GetDouble()).ToArray();
            if (extent[0] >= extent[2] || extent[1] >= extent[3]) return "extent must have minX < maxX and minY < maxY";
        }
        if (arguments.TryGetProperty("table_id", out var tableId) && !tableId.TryGetInt32(out _)) return "table_id must fit an Int32";
        return null;
    }

    private static bool ValidKmlLayerEntry(JsonElement entry)
    {
        if (entry.ValueKind != JsonValueKind.Object) return false;
        bool hasSource = false, hasTable = false;
        foreach (var prop in entry.EnumerateObject())
        {
            switch (prop.Name)
            {
                case "source_path":
                    if (prop.Value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(prop.Value.GetString())) return false;
                    hasSource = true;
                    break;
                case "table_id":
                    if (prop.Value.ValueKind != JsonValueKind.Number || !prop.Value.TryGetInt32(out _)) return false;
                    hasTable = true;
                    break;
                case "output_name":
                    if (prop.Value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(prop.Value.GetString())) return false;
                    break;
                default:
                    return false;
            }
        }
        return hasSource && hasTable;
    }
    private static bool Finite(JsonElement value) => value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number) && double.IsFinite(number);
}
