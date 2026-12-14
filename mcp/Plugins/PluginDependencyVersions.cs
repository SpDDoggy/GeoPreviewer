namespace GeoPreviewer.Plugins;

internal static class PluginDependencyVersions
{
    internal static void Validate(PluginManifest manifest)
    {
        if (manifest.DependencyVersions == null) return;
        foreach (var (id, range) in manifest.DependencyVersions)
        {
            PluginPackage.Require(manifest.Dependencies?.Contains(id) == true, $"Undeclared dependency: {id}");
            _ = Matches("0.0", range);
        }
    }

    private static Version Parse(string value)
    {
        if (!Version.TryParse(value, out var v)) throw new InvalidDataException($"Invalid version: {value}");
        return new Version(v.Major, v.Minor, Math.Max(0, v.Build), Math.Max(0, v.Revision));
    }

    internal static bool Matches(string current, string range)
    {
        var actual = Parse(current);
        if (string.IsNullOrWhiteSpace(range) || range.Length > 128)
            throw new InvalidDataException("Expected version constraints.");
        var result = true;
        foreach (var term in range.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var op = term.StartsWith(">=") || term.StartsWith("<=") ? term[..2]
                : term[0] is '>' or '<' or '=' ? term[..1] : "";
            var required = Parse(term[op.Length..]);
            result &= op switch
            {
                ">=" => actual >= required, "<=" => actual <= required,
                ">" => actual > required, "<" => actual < required, _ => actual == required
            };
        }
        return result;
    }

    internal static string? Error(PluginManifest consumer, PluginManifest provider)
        => consumer.DependencyVersions?.TryGetValue(provider.Id, out var range) == true && !Matches(provider.Version, range)
            ? $"{consumer.Id} requires {provider.Id} {range}, installed {provider.Version}." : null;
}
