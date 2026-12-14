using System.Globalization;
using System.Text.Json;
using static GeoPreviewer.Plugins.PluginPackage;

namespace GeoPreviewer.Plugins;

internal sealed record ControlCondition(string? Mode = null, string? Geometry = null,
    bool? HasSelection = null, bool? HasCrs = null, string? Permission = null, double? MinWidth = null,
    double? MaxWidth = null, string? Input = null, JsonElement? Is = null)
{
    internal bool Matches(string mode, string? geometry, bool selected, bool hasCrs, string[] permissions,
        double width, IReadOnlyDictionary<string, Func<object?>> inputs)
    {
        if (Mode != null && Mode != mode || HasSelection != null && HasSelection != selected ||
            HasCrs != null && HasCrs != hasCrs || width < MinWidth || width > MaxWidth ||
            Permission != null && !permissions.Contains(Permission)) return false;
        if (Geometry != null && Geometry != NormalizeGeometry(geometry)) return false;
        if (Input == null) return true;
        var value = inputs[Input]();
        var expected = Is!.Value;
        return expected.ValueKind switch
        {
            JsonValueKind.True or JsonValueKind.False => value is bool b && b == expected.GetBoolean(),
            JsonValueKind.Number => value is decimal or double && Convert.ToDouble(value) == expected.GetDouble(),
            _ => value is string[] list ? list.Contains(expected.GetString()) : value as string == expected.GetString()
        };
    }

    internal static string? NormalizeGeometry(string? type) => type?.ToLowerInvariant() switch
    {
        "multipoint" or "point" or "点" or "多点" => "point",
        "line" or "linestring" or "multilinestring" or "polyline" or "线" => "polyline",
        "polygon" or "multipolygon" or "面" => "polygon",
        "raster" or "栅格" => "raster",
        "table" or "表" => "table",
        _ => null
    };

    internal static void Validate(ControlSpec c, Dictionary<string, string> inputs, string[] permissions)
    {
        if (c.Type == "slider")
        {
            double min = c.Min ?? 0, max = c.Max ?? 100, step = c.Step ?? 1;
            Require(min < max && step > 0 && step <= max - min && double.IsFinite((max - min) / step), "Invalid slider bounds");
            Require(c.Text == null || double.TryParse(c.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                && number >= min && number <= max, "Invalid slider value");
        }
        else Require(c.Min == null && c.Max == null && c.Step == null, "Expected slider");
        if (c.Type is "multiSelect" or "editableGrid")
            Require(c.Options is { Length: > 0 } && c.Options.Length <= (c.Type == "editableGrid" ? 16 : 128)
                && c.Options.All(o => !string.IsNullOrWhiteSpace(o)) && c.Options.Distinct().Count() == c.Options.Length, "Invalid options");
        if (c.Type == "sqlEditor" && c.Layer != null)
            Require(inputs.GetValueOrDefault(c.Layer.TrimStart('$')) == "layerPicker", "Invalid SQL layer");
        if (c.Type == "symbolPicker")
            Require(c.Geometry is null or "point" or "polyline" or "polygon", "Invalid symbol geometry");
        if (c.Type == "dateTimePicker" && c.Text != null)
            Require(DateTime.TryParseExact(c.Text, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _), "Invalid date and time");
        Check(c.VisibleWhen);
        Check(c.EnabledWhen);

        void Check(ControlCondition? condition)
        {
            if (condition == null) return;
            Require(condition != new ControlCondition(), "Empty condition");
            Require(condition.Mode == null || Modes.Contains(condition.Mode), "Unknown mode");
            if (condition.Geometry != null || condition.HasCrs != null)
                Require(permissions.Contains("layers.read") && condition.Geometry == NormalizeGeometry(condition.Geometry), "Invalid layer condition or missing layers.read");
            if (condition.HasSelection != null) Require(permissions.Contains("selection.read"), "Missing selection.read");
            Require(condition.Permission == null || Permissions.Contains(condition.Permission), "Unknown permission");
            Require(!(condition.MinWidth < 0 || condition.MaxWidth < 0 || condition.MinWidth > condition.MaxWidth), "Invalid width range");
            if (condition.Input == null) Require(condition.Is == null, "Missing condition input");
            else
            {
                var expected = condition.Is?.ValueKind;
                Require(inputs.GetValueOrDefault(condition.Input) switch
                {
                    "checkbox" => expected is JsonValueKind.True or JsonValueKind.False,
                    "number" or "slider" => expected == JsonValueKind.Number && condition.Is!.Value.TryGetDouble(out var number) && double.IsFinite(number),
                    "text" or "select" or "multiSelect" or "dateTimePicker" or "sqlEditor" or "colorPicker"
                        or "fieldPicker" or "crsPicker" or "filePicker" or "folderPicker" => expected == JsonValueKind.String,
                    _ => false
                }, "Expected a previous input and a matching is value");
            }
        }
    }
}
