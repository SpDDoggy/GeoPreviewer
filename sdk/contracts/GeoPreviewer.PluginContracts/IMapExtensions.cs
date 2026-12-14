using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using GeoPreviewer.Contracts.Rendering;

namespace GeoPreviewer.PluginContracts;

/// <summary>Optional managed context. All calls and callbacks run on the desktop UI thread.</summary>
public interface IMapExtensions
{
    MapFrame? CurrentFrame { get; }
    IDisposable RegisterDrawingLayer(Action<DrawingContext, MapFrame> draw);
    IDisposable RegisterBasemap(Action<DrawingContext, MapFrame> draw);
    IDisposable RegisterRenderer(Func<MapFrame, GeometryPreviewFeature, SymbolPreviewSpec?> renderer);
    IDisposable RegisterTool(Func<MapPointer, bool> tool);
    IDisposable RegisterLabels(Func<MapFrame, IReadOnlyList<GeometryPreviewFeature>, IEnumerable<MapLabel>> engine);
    IDisposable AddTemporaryLayer(string crs, IReadOnlyList<GeometryPreviewFeature> features);
    void InvalidateMap();
    Task AnimateToAsync(SpatialEnvelope extent, TimeSpan duration, CancellationToken token = default);
    IMapCanvas CreateCanvas(GeometryPreview scene);
}

public interface IMapCanvas : IDisposable
{
    Control View { get; }
    MapFrame? CurrentFrame { get; }
    void SetScene(GeometryPreview scene);
    void Fit();
}

public sealed record MapPointer(string Phase, Point Position, GeometryCoordinate Coordinate, MapFrame Frame,
    KeyModifiers Modifiers, PointerPointProperties Buttons, double WheelDelta);

public sealed record MapLabel(GeometryCoordinate Anchor, string Text, double Size = 12, string Color = "#202020",
    string Font = "Microsoft YaHei UI", bool AvoidOverlap = true);

/// <summary>Map coordinates in the current CRS. Screen positions use logical units from the top left.</summary>
public sealed record MapFrame(SpatialEnvelope Extent, string? Crs, double Width, double Height)
{
    public Point Project(GeometryCoordinate coordinate) => new(
        (coordinate.X - Extent.MinX) / (Extent.MaxX - Extent.MinX) * Width,
        (Extent.MaxY - coordinate.Y) / (Extent.MaxY - Extent.MinY) * Height);
    public GeometryCoordinate Unproject(Point position) => new(
        Extent.MinX + position.X / Width * (Extent.MaxX - Extent.MinX),
        Extent.MaxY - position.Y / Height * (Extent.MaxY - Extent.MinY));
}
