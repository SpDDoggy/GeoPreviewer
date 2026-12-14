namespace GeoPreviewer.Plugins;

internal sealed record ToolboxItem(string Id, string Title, string Group, string Keywords,
    ToolboxParameter[] Parameters, string Command = "execute", string Icon = "", string Help = "",
    Dictionary<string, System.Text.Json.JsonElement>? Presentation = null)
{
    internal string? ProviderId { get; init; }
    internal string? LocalId { get; init; }

    internal static void Validate(ToolboxItem[] items, PluginManifest manifest, PanelSpec panel)
    {
        PluginPackage.Require(items.Length is > 0 and <= 512 && panel.Position == "right" &&
            manifest.Worker?.IsPython == true && manifest.McpTools != null &&
            new[] { "layers.read", "selection.read", "toolbox.results" }.All(manifest.Permissions.Contains),
            "Expected right-hand Python toolbox with layer, selection and result permissions");
        var ids = new HashSet<string>();
        foreach (var item in items)
        {
            PluginPackage.Require(item.Icon is { Length: <= 96 } && item.Help is { Length: <= 8192 } &&
                !string.IsNullOrWhiteSpace(item.Id) && !item.Id.Contains("::"), "Invalid toolbox metadata");
            var tool = manifest.McpTools!.SingleOrDefault(t => t.Name == item.Command);
            PluginPackage.Require(tool != null && ids.Add(item.Id) && !string.IsNullOrWhiteSpace(item.Title) &&
                !string.IsNullOrWhiteSpace(item.Group) && !string.IsNullOrWhiteSpace(item.Id) &&
                tool.Inputs.ContainsKey("algorithm") && tool.Inputs.ContainsKey("output_name"), "Invalid toolbox item");
            var keys = new HashSet<string>();
            foreach (var p in item.Parameters)
            {
                PluginPackage.Require(keys.Add(p.Key) && p.Key is not ("algorithm" or "output_name") &&
                    tool!.Inputs.ContainsKey(p.Key) && !string.IsNullOrWhiteSpace(p.Label) &&
                    p.Type is "layer" or "layers" or "field" or "number" or "integer" or "text" or "bool" or "choice" or "distance" or "raster",
                    $"Invalid parameter {item.Id}.{p.Key}");
                PluginPackage.Require(!p.Pick || p.Type == "layer", "Point picking requires a layer parameter");
                if (p.Type is "choice" or "distance") PluginPackage.Require(p.Options.Length > 0, "Missing toolbox options");
                if (p.Type == "field") PluginPackage.Require(item.Parameters.Any(q => q.Key == p.Source && q.Type == "layer"), "Missing field source");
            }
        }
    }
}

internal sealed record ToolboxParameter(string Key, string Label, string Type, bool Required = false,
    string Value = "", string[] Options = null!, bool Advanced = false, string Source = "input", bool Pick = false,
    Dictionary<string, System.Text.Json.JsonElement>? Presentation = null)
{
    public string[] Options { get; init; } = Options ?? [];
}
