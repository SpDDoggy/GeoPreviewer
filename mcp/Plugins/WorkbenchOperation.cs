using System.Text.Json;

namespace GeoPreviewer.Plugins;

// Linked into both host and MCP so discovery, input validation and plugin commands stay in sync.
internal sealed record WorkbenchOperation(string Name, string Command, string[] Actions, string Summary, string Topic)
{
    internal static readonly WorkbenchOperation[] All =
    [
        new("layer_manage", "layer.manage", ["list","group","sort","rename","copy","remove","batch"],
            "Manage map layers, not source files. options: name, by, descending, index, instance_id or items[].", "sceneOps"),
        new("workspace_manage", "workspace.manage", ["snapshot","save","restore","bookmark","list","goto","remove"],
            "Session scenes and bookmarks. options.name identifies entries. Optional output_path for scene JSON. Open sources before restore.", "sceneOps"),
        new("label_manage", "label.manage", ["get","set","clear"],
            "Layer labels. options: field, font, size, color, position (center/top/bottom/left/right), avoid_overlap.", "sceneOps"),
        new("attribute_table", "table.analyze", ["sort","filter","statistics","unique","calculate"],
            "Read table and calculate expressions without changing the source. Use data_edit for persistent results.", "dataOps"),
        new("data_edit", "data.edit", ["begin","insert","update","delete","calculate","undo","rollback","commit","status"],
            "Transactional edits. Use options.transaction_id from begin. Commit to a NEW output_path, never the source.", "dataOps"),
        new("data_convert", "data.convert", ["convert"],
            "Convert one source layer to a NEW SHP, GDB, GeoJSON or CSV at output_path.", "dataOps"),
        new("data_quality", "data.quality", ["topology","duplicates","geometry","nulls"],
            "Inspect a layer for topology issues, duplicate features, invalid geometry or nulls.", "dataOps"),
        new("map_interaction", "map.interaction", ["pick","select_point","select_box","select_polygon","measure"],
            "Map coordinates, point, box and polygon selections, and measurement. Selection needs source_path and table_id.", "mapOps"),
        new("map_crs", "map.crs", ["identify","transform","set"],
            "Inspect spatial reference, transform coordinates or change map projection.", "mapOps"),
        new("map_cartography", "map.cartography", ["north","scale","legend","grid","export_batch"],
            "Configure north arrow, scale bar, legend and grid, or export map pages to new files.", "mapOps"),
        new("workspace_events", "events.read", ["snapshot","poll","wait"],
            "Read recent layer, selection, data and window events. options: after (cursor), kind, wait_ms (1..30000).", "hostOps"),
        new("plugin_manage", "plugin.manage", ["search","inspect","install","enable","disable","update","dependencies"],
            "Manage local plugins. options: id, path, query, directory, digest, previous_digest. Isolated sessions use a private store. Attached changes require desktop confirmation.", "hostOps"),
        new("agent_panel", "agent.panel", ["create","read","close"],
            "Temporary input panel. options: id, title, fields[]. Read submitted values or close by id.", "agentPanel"),
        new("plugin_runtime", "plugin.runtime", ["metrics","reload"],
            "Read per-plugin task metrics or request desktop confirmation to reload approved plugins in the attached window.", "runtime"),
    ];

    internal bool McpOnly => Name is "agent_panel" or "plugin_runtime";
    internal string Description => $"{Summary} Actions: {string.Join(", ", Actions)}. See geopreviewer_plugin_sdk topic {Topic}.";
    internal bool NeedsSource => Topic == "dataOps" || Name == "label_manage";
    internal bool ReadsLayers => Topic is "dataOps" or "sceneOps" or "mapOps";
    internal bool ReadOnly => Name is "attribute_table" or "data_quality" or "workspace_events";
    internal bool SupportsOutput => Name is "data_edit" or "data_convert" or "workspace_manage" or "map_cartography";
    internal object Schema()
    {
        var properties = new Dictionary<string, object>
        {
            ["action"] = new { type = "string", @enum = Actions },
            ["options"] = new { type = "object", description = Summary },
            ["timeout_ms"] = new { type = "integer", minimum = 1, maximum = 120000, @default = 60000 }
        };
        var required = new List<string> { "action" };
        if (ReadsLayers)
        {
            properties["source_path"] = new { type = "string", minLength = 1 };
            properties["table_id"] = new { type = "integer" };
        }
        if (NeedsSource) required.AddRange(["source_path", "table_id"]);
        if (SupportsOutput) properties["output_path"] = new { type = "string", minLength = 1 };
        if (Name == "data_convert") required.Add("output_path");
        return new { type = "object", properties, required, additionalProperties = false };
    }

    internal string Validate(JsonElement input)
    {
        if (!input.TryGetProperty("action", out var value) || value.ValueKind != JsonValueKind.String ||
            value.GetString() is not string action || !Actions.Contains(action))
            throw new ArgumentException($"Expected action: {string.Join(", ", Actions)}");
        if (input.TryGetProperty("options", out var opts) && opts.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("options must be an object");
        if (NeedsSource || action is "select_point" or "select_box" or "select_polygon")
        {
            if (!input.TryGetProperty("source_path", out var path) || string.IsNullOrWhiteSpace(path.GetString()) ||
                !input.TryGetProperty("table_id", out var id) || !id.TryGetInt32(out _))
                throw new ArgumentException("Expected source_path and table_id");
        }
        if (action is "commit" or "convert" && (!input.TryGetProperty("output_path", out var output) ||
            string.IsNullOrWhiteSpace(output.GetString()))) throw new ArgumentException("Expected output_path");
        return action;
    }
}
