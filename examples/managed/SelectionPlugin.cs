using System.Text.Json;
using Avalonia.Controls;
using GeoPreviewer.PluginContracts;

namespace GeoPreviewer.Examples;

public sealed class SelectionPlugin : IGeoPlugin
{
    private IPluginContext? _context;
    private Action<JsonElement>? _refresh;

    public void Activate(IPluginContext context)
    {
        _context = context;
        context.RegisterPanel("overview", () => CreateOverview(context));
        context.RegisterCommand("summarize", SummarizeAsync);
    }

    private static Task<IReadOnlyDictionary<string, string>> SummarizeAsync(JsonElement request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var count = request.GetProperty("context").GetProperty("selection.features").EnumerateArray()
            .Select(item => item.GetProperty("layer").GetString()).Distinct().Count();
        return Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string> { ["layers"] = count.ToString() });
    }

    private Control CreateOverview(IPluginContext context)
    {
        var layer = new SelectableTextBlock();
        var count = new TextBlock();
        var ids = new SelectableTextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        var zoom = new Button { Content = "缩放至所选" };
        var error = new TextBlock { IsVisible = false, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        zoom.Click += async (_, _) =>
        {
            error.IsVisible = false;
            try { await context.InvokeAsync("map.zoomSelection", JsonSerializer.SerializeToElement(new { })); }
            catch (OperationCanceledException) { }
            catch (Exception ex) { error.Text = ex.Message; error.IsVisible = true; }
        };
        if (_refresh != null) context.ContextChanged -= _refresh;
        _refresh = snapshot =>
        {
            layer.Text = snapshot.TryGetProperty("layer.name", out var name) ? name.GetString() : null;
            int selected = snapshot.TryGetProperty("selection.count", out var n) ? n.GetInt32() : 0;
            count.Text = $"已选要素  {selected}";
            zoom.IsEnabled = selected > 0;
            ids.IsVisible = snapshot.TryGetProperty("setting.value", out var option) && option.ValueKind == JsonValueKind.True;
            ids.Text = ids.IsVisible && snapshot.TryGetProperty("selection.ids", out var values)
                ? string.Join(", ", values.EnumerateArray()) : null;
        };
        context.ContextChanged += _refresh;
        _refresh(context.Snapshot);
        return new StackPanel { Spacing = 10, Children = { layer, count, ids, zoom, error } };
    }

    public void Dispose()
    {
        if (_context != null) _context.ContextChanged -= _refresh;
        _context = null;
        _refresh = null;
    }
}
