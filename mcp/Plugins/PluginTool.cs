using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace GeoPreviewer.Plugins;

internal sealed record PluginArgument(string Type, string Description, bool Required = false,
    Dictionary<string, PluginArgument>? Properties = null, PluginArgument? Items = null,
    int? MinItems = null, int? MaxItems = null, decimal? Minimum = null, decimal? Maximum = null,
    JsonElement[]? Enum = null, JsonElement? Default = null)
{
    public void ValidateDefinition(string path, bool item = false)
    {
        var scalar = Type is "number" or "integer" or "boolean" or "string";
        var numeric = Type is "number" or "integer";
        PluginPackage.Require((scalar || Type is "array" or "object" or "result") &&
            PluginTool.ValidDescription(Description) &&
            (Type == "object") == (Properties != null) && (Type == "array") == (Items != null) &&
            (Type == "array" || (MinItems == null && MaxItems == null)) &&
            !(MinItems < 0 || MaxItems < 0 || MinItems > MaxItems) &&
            (numeric || (Minimum == null && Maximum == null)) && !(Minimum > Maximum) &&
            (scalar || (Enum == null && Default == null)) && (!item || (!Required && Default == null)),
            $"Invalid MCP parameter {path}");
        if (Properties != null) PluginTool.ValidateFields(Properties, path + ".");
        Items?.ValidateDefinition(path + "[]", true);
        if (Enum != null)
        {
            PluginPackage.Require(Enum.Length is > 0 and <= 64, $"Invalid enum: {path}");
            for (int i = 0; i < Enum.Length; i++)
                PluginPackage.Require(ValidScalar(Enum[i]) &&
                    !Enum.Take(i).Any(previous => JsonElement.DeepEquals(previous, Enum[i])), $"Invalid enum: {path}");
        }
        if (Default is { } value)
            PluginPackage.Require(!Required && ValidScalar(value) && Allowed(value), $"Invalid default: {path}");
    }

    private bool Allowed(JsonElement value) => Enum == null || Enum.Any(v => JsonElement.DeepEquals(v, value));

    private bool ValidScalar(JsonElement value)
    {
        if (Type == "boolean") return value.ValueKind is JsonValueKind.True or JsonValueKind.False;
        if (Type == "string") return value.ValueKind == JsonValueKind.String;
        if (Type == "result") return value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString());
        if (value.ValueKind != JsonValueKind.Number || !double.IsFinite(value.GetDouble()) ||
            (Type == "integer" && !value.TryGetInt64(out _))) return false;
        if (Minimum == null && Maximum == null) return true;
        return value.TryGetDecimal(out var number) && !(number < Minimum || number > Maximum);
    }

    public Dictionary<string, object> Schema()
    {
        var schema = Properties == null ? new Dictionary<string, object> { ["type"] = Type == "result" ? "string" : Type }
                                        : PluginTool.ObjectSchema(Properties);
        schema["description"] = Description;
        if (Type == "result") schema["pattern"] = @"\S";
        if (Items != null) schema["items"] = Items.Schema();
        if (MinItems != null) schema["minItems"] = MinItems;
        if (MaxItems != null) schema["maxItems"] = MaxItems;
        if (Minimum != null) schema["minimum"] = Minimum;
        if (Maximum != null) schema["maximum"] = Maximum;
        if (Enum != null) schema["enum"] = Enum;
        if (Default != null) schema["default"] = Default;
        return schema;
    }

    public string? Check(JsonElement value, string path, ref int remaining)
    {
        if (Properties != null && value.ValueKind == JsonValueKind.Object)
            return PluginTool.CheckFields(Properties, value, path + ".", ref remaining);
        if (Items != null && value.ValueKind == JsonValueKind.Array)
        {
            int count = value.GetArrayLength();
            if (!(count < MinItems || count > MaxItems))
            {
                int index = 0;
                foreach (var child in value.EnumerateArray())
                    if (Items.Check(child, $"{path}[{index++}]", ref remaining) is { } error) return error;
                return null;
            }
        }
        else if (Items == null && Properties == null && ValidScalar(value) && Allowed(value)) return null;
        return "Invalid parameter: " + path;
    }

    internal bool HasDefault => Default != null || Items?.HasDefault == true || Properties?.Values.Any(a => a.HasDefault) == true;

    public IEnumerable<string> ResultIds(JsonElement value)
    {
        if (Type == "result") yield return value.GetString()!;
        if (Items != null)
            foreach (var child in value.EnumerateArray())
                foreach (var id in Items.ResultIds(child)) yield return id;
        if (Properties != null)
            foreach (var field in value.EnumerateObject())
                foreach (var id in Properties[field.Name].ResultIds(field.Value)) yield return id;
    }

    public void Fill(JsonNode node)
    {
        if (Properties != null) PluginTool.FillFields(Properties, node.AsObject());
        if (Items != null)
            foreach (var item in node.AsArray()) Items.Fill(item!);
    }
}

internal sealed record PluginTool(string Name, string Description, Dictionary<string, PluginArgument> Inputs)
{
    public static string ToolName(string id, string name) => $"gp_{id.Replace('.', '_')}_{name}";

    public static void Validate(PluginManifest manifest)
    {
        var tools = manifest.McpTools;
        PluginPackage.Require((tools != null) == manifest.Permissions.Contains("mcp.tools"),
            "Declare mcp.tools and mcpTools together");
        if (tools == null) return;
        PluginPackage.Require((manifest.Script != null || manifest.Worker != null) && tools.Length is >= 1 and <= 32,
            "MCP tools require a Python script or worker and 1–32 tools");
        var names = new HashSet<string>();
        foreach (var tool in tools)
        {
            PluginPackage.Require(tool != null && ValidName(tool.Name) && names.Add(tool.Name) &&
                ToolName(manifest.Id, tool.Name).Length <= 64 && ValidDescription(tool.Description), "Invalid or duplicate MCP tool");
            ValidateFields(tool!.Inputs, "");
        }
    }

    internal static void ValidateFields(Dictionary<string, PluginArgument> fields, string path)
    {
        PluginPackage.Require(fields.Count <= 32, "Too many MCP parameters");
        foreach (var (key, arg) in fields)
        {
            PluginPackage.Require(ValidName(key) && key != "timeout_ms" && arg != null, $"Invalid MCP parameter {path}{key}");
            arg!.ValidateDefinition(path + key);
        }
    }

    private static bool ValidName(string value) => Regex.IsMatch(value, @"\A[a-z][a-z0-9_]{0,39}\z");
    internal static bool ValidDescription(string value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 512;

    public object Schema() => ObjectSchema(Inputs);
    public IEnumerable<string> ResultIds(JsonElement values) =>
        values.EnumerateObject().SelectMany(field => Inputs[field.Name].ResultIds(field.Value));
    internal static Dictionary<string, object> ObjectSchema(Dictionary<string, PluginArgument> fields) => new()
    {
        ["type"] = "object",
        ["properties"] = fields.ToDictionary(i => i.Key, i => i.Value.Schema()),
        ["required"] = fields.Where(i => i.Value.Required).Select(i => i.Key).ToArray(),
        ["additionalProperties"] = false
    };

    public string? ValidateArguments(JsonElement arguments)
    {
        if (arguments.ValueKind != JsonValueKind.Object) return "Expected an object under 64K";
        int remaining = 65536 - arguments.GetRawText().Length;
        return remaining < 0 ? "Expected an object under 64K" : CheckFields(Inputs, arguments, "", ref remaining);
    }

    internal static string? CheckFields(Dictionary<string, PluginArgument> fields, JsonElement arguments, string path, ref int remaining)
    {
        var seen = new HashSet<string>();
        foreach (var property in arguments.EnumerateObject())
        {
            if (!seen.Add(property.Name) || !fields.TryGetValue(property.Name, out var arg))
                return "Unknown or duplicate parameter: " + path + property.Name;
            if (arg.Check(property.Value, path + property.Name, ref remaining) is { } error) return error;
        }
        foreach (var (key, arg) in fields)
        {
            if (seen.Contains(key)) continue;
            if (arg.Required) return "Missing parameter: " + path + key;
            // Bound expansion before materializing repeated defaults in arrays of objects.
            if (arg.Default is { } value && (remaining -= key.Length + 4 + value.GetRawText().Length) < 0)
                return "Parameters including defaults exceed 64K";
        }
        return null;
    }

    // Only called after ValidateArguments. Preserve the original Python payload when no defaults are declared.
    public JsonElement ApplyDefaults(JsonElement arguments)
    {
        if (!Inputs.Values.Any(arg => arg.HasDefault)) return arguments;
        var node = JsonObject.Create(arguments)!;
        FillFields(Inputs, node);
        return JsonSerializer.SerializeToElement(node);
    }

    internal static void FillFields(Dictionary<string, PluginArgument> fields, JsonObject node)
    {
        foreach (var (name, arg) in fields)
            if (node[name] is { } child) arg.Fill(child);
            else if (arg.Default is { } value) node[name] = JsonValue.Create(value);
    }
}
