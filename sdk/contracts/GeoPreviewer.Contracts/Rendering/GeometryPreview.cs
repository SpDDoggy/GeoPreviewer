using GeoPreviewer.Contracts.DataSources;

namespace GeoPreviewer.Contracts.Rendering;

public sealed record GeometryPreview(
    IReadOnlyList<GeometryPreviewFeature> Features,
    SceneIdentity? Identity = null,
    RasterPreview? Raster = null,
    SpatialEnvelope? DeclaredExtent = null,
    bool FeaturesAreRasterized = false,
    string ProjectionStatusText = "",
    IV4ManagedGeometryFrame? ManagedFrame = null,
    SpatialEnvelope? InitialViewExtent = null,
    RasterPreview? ImageryRaster = null,
    IReadOnlyList<GeometryRenderPass>? RenderPasses = null);

public sealed record GeometryRenderPass(string LayerKey, GeometryPreview Geometry, bool IsImagery);

/// <summary>
/// Opaque cross-platform host boundary for V4's compact GeometryData frame. The frame remains
/// owned by the directly compiled V4 core; Geo passes it between the source adapter, projection
/// adapter and raster presenter without expanding it into per-coordinate view-model objects.
/// </summary>
public interface IV4ManagedGeometryFrame
{
    SpatialEnvelope? Extent { get; }
    IReadOnlyList<long> ObjectIds { get; }
    long EstimatedBytes { get; }
    long VertexCount { get; }
    int FeatureCount { get; }
    long SkippedGeometryCount { get; }
    bool Truncated { get; }

    void ApplyProjection(SpatialPointTransform transform, CancellationToken cancellationToken = default);
}

/// <summary>Marks stateless coordinate transforms that support concurrent independent calls.</summary>
public interface IConcurrentSpatialPointTransform { }

public delegate bool SpatialPointTransform(
    double x,
    double y,
    out double projectedX,
    out double projectedY);

public sealed record RasterPreview(
    int PixelWidth,
    int PixelHeight,
    byte[] Rgba32,
    SpatialEnvelope Extent,
    RasterPixelOrder PixelOrder = RasterPixelOrder.Rgba);

public enum RasterPixelOrder
{
    Rgba,
    Bgra
}

/// <summary>
/// Immutable identity of the authoritative source revision represented by a scene.
/// The revision is derived from source files, never from cached geometry.
/// </summary>
public sealed record SceneIdentity(
    string Revision,
    IReadOnlyList<SceneLayerIdentity> Layers,
    string SpatialReference = "");

public sealed record SceneLayerIdentity(
    string SourcePath,
    int TableId,
    string SourceRevision,
    DataSourceKind Kind = DataSourceKind.SpatialFile);

public sealed record GeometryPreviewFeature(
    long ObjectId,
    string GeometryType,
    IReadOnlyList<GeometryPreviewPart> Parts,
    SymbolPreviewSpec? Symbol = null,
    SymbolPreviewSpec? SelectionSymbol = null,
    string? LayerKey = null,
    string? Label = null,
    AnnotationPreviewSpec? Annotation = null,
    bool GeometryRasterized = false);

public sealed record AnnotationPreviewSpec(
    double Angle = 0d,
    double FontSize = 12d,
    string FontName = "",
    bool Bold = false,
    bool Italic = false,
    bool Underline = false,
    int? HorizontalAlignment = null,
    int? VerticalAlignment = null,
    double XOffset = 0d,
    double YOffset = 0d,
    int AnnotationClassId = 0,
    bool PreservePlacement = false,
    double? MapTextHeight = null,
    string? TextColor = null);

public readonly record struct GeometryFeatureIdentity(string LayerKey, long ObjectId);

public sealed record GeometryPreviewPart(
    IReadOnlyList<GeometryCoordinate> Coordinates,
    bool IsClosed);

public readonly record struct GeometryCoordinate(double X, double Y);
