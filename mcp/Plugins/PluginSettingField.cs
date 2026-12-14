using System.Text.Json;
using System.Text.RegularExpressions;

namespace GeoPreviewer.Plugins;

internal sealed record PluginSettingField(string Type, string Bind, string Label, JsonElement Default,
    string[]? Options = null, decimal? Min = null, decimal? Max = null)
{
    public string Key(string id) => id + ":" + Bind;

    public bool Accepts(JsonElement value) => Type switch
    {
        "checkbox" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
        "text" => value.ValueKind == JsonValueKind.String && value.GetString()!.Length <= 1024,
        "number" => value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var n)
            && !(n < Min || n > Max),
        "select" => value.ValueKind == JsonValueKind.String && Options?.Contains(value.GetString()) == true,
        _ => false
    };

    public object Resolve(string id, IReadOnlyDictionary<string, JsonElement>? saved)
    {
        var value = saved != null && saved.TryGetValue(Key(id), out var item) && Accepts(item) ? item : Default;
        return Type switch
        {
            "checkbox" => value.GetBoolean(),
            "number" => value.GetDecimal(),
            _ => value.GetString()!
        };
    }

    public static void Validate(PluginSettingField[]? fields)
    {
        if (fields == null) return;
        PluginPackage.Require(fields.Length is >= 1 and <= 32, "Expected 1–32 settings");
        var seen = new HashSet<string>();
        foreach (var field in fields)
        {
            if (field == null) throw new InvalidDataException("Null setting");
            PluginPackage.Require(Regex.IsMatch(field.Bind, @"\A[a-z][a-z0-9_]{0,39}\z")
                && field.Bind != "value" && seen.Add(field.Bind), $"Invalid or duplicate setting: {field.Bind}");
            PluginPackage.Require(!string.IsNullOrWhiteSpace(field.Label) && field.Label.Length <= 60, "Invalid setting label");
            PluginPackage.Require(field.Type == "select"
                ? field.Options is { Length: >= 1 and <= 64 } choices
                  && choices.All(item => !string.IsNullOrWhiteSpace(item) && item.Length <= 128)
                  && choices.Distinct().Count() == choices.Length
                : field.Options == null, $"Invalid setting options: {field.Bind}");
            PluginPackage.Require(field.Type == "number" || (field.Min == null && field.Max == null),
                $"Only numeric settings support min/max: {field.Bind}");
            PluginPackage.Require(field.Accepts(field.Default), $"Invalid setting type or default: {field.Bind}");
        }
    }
}
