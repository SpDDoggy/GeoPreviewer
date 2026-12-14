using GeoPreviewer.Contracts.DataSources;

namespace GeoPreviewer.Contracts.Rendering;

public sealed record SpatialScenePreview(
    DataSourceSelection Source,
    int TableId,
    string LayerName,
    string GeometryType,
    long FeatureCount,
    GeometryPreview? Geometry,
    IReadOnlyList<string> Issues,
    bool IsComplete,
    SceneLayerIdentity? Identity = null,
    SpatialReadDiagnostics? ReadDiagnostics = null,
    string SpatialReference = "",
    bool IsV4FallbackOverview = false);

public readonly record struct SpatialEnvelope(double MinX, double MinY, double MaxX, double MaxY)
{
    public bool IsValid => double.IsFinite(MinX) && double.IsFinite(MinY)
        && double.IsFinite(MaxX) && double.IsFinite(MaxY) && MinX <= MaxX && MinY <= MaxY;

    public bool Intersects(SpatialEnvelope other) =>
        IsValid && other.IsValid
        && MinX <= other.MaxX && MaxX >= other.MinX
        && MinY <= other.MaxY && MaxY >= other.MinY;
}

public sealed record SpatialLayerRenderSymbol(
    string SourcePath,
    int TableId,
    SymbolPreviewSpec Symbol,
    bool RequiresManagedFeatureRenderer);

/// <summary>
/// Optional read scope that can be pushed down into a source adapter. A null viewport means the
/// authoritative full layer. Limits are explicit LOD bounds and never change the source data.
/// </summary>
public sealed record SpatialSceneReadRequest(
    SpatialEnvelope? Viewport = null,
    int MaximumFeatures = int.MaxValue,
    int CoordinateBudget = int.MaxValue,
    double MapUnitsPerPixel = 0,
    int PixelWidth = 0,
    int PixelHeight = 0,
    long Generation = 0,
    bool DimUnselected = false,
    bool CreateRenderCacheAfterDisplay = false,
    SymbolPreviewSpec? RasterSymbol = null,
    bool RequiresManagedFeatureRenderer = false,
    IReadOnlyList<SpatialLayerRenderSymbol>? LayerRenderSymbols = null,
    string SymbologyFingerprint = "",
    SymbolPreviewSpec? DefaultPointSymbol = null,
    SymbolPreviewSpec? DefaultLineSymbol = null,
    SymbolPreviewSpec? DefaultPolygonSymbol = null,
    bool RequiresCompleteGeometry = false,
    bool AllowNativeRaster = true,
    double ReferenceSymbolScale = 1d)
{
    public static SpatialSceneReadRequest Full { get; } = new();

    public RasterSymbolSpec? ImagerySymbol { get; init; }
    public IReadOnlyList<RasterLayerRenderSymbol>? RasterLayerSymbols { get; init; }
    public string? TargetSpatialReference { get; init; }
    public string? SourceSpatialReferenceOverride { get; init; }

    /// <summary>Immutable display-only snapshots in source coordinates. Never marks a read complete or enters a cache key.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public Action<GeometryPreview>? PreviewProgress { get; init; }

    public bool IsFull => Viewport is null && MaximumFeatures == int.MaxValue
        && CoordinateBudget == int.MaxValue && MapUnitsPerPixel <= 0;

    public void Validate()
    {
        if (Viewport is { IsValid: false }) throw new ArgumentOutOfRangeException(nameof(Viewport));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaximumFeatures);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(CoordinateBudget);
        if (!double.IsFinite(MapUnitsPerPixel) || MapUnitsPerPixel < 0)
            throw new ArgumentOutOfRangeException(nameof(MapUnitsPerPixel));
        ArgumentOutOfRangeException.ThrowIfNegative(PixelWidth);
        ArgumentOutOfRangeException.ThrowIfNegative(PixelHeight);
        if (!double.IsFinite(ReferenceSymbolScale) || ReferenceSymbolScale <= 0)
            throw new ArgumentOutOfRangeException(nameof(ReferenceSymbolScale));
    }

    public SpatialSceneReadRequest ForLayer(string sourcePath, int tableId)
    {
        var raster = RasterLayerSymbols?.FirstOrDefault(x => x.TableId == tableId && string.Equals(x.SourcePath, sourcePath, StringComparison.OrdinalIgnoreCase));
        if (raster is not null) return this with { ImagerySymbol = raster.Symbol, RasterLayerSymbols = null, LayerRenderSymbols = null };
        var layer = LayerRenderSymbols?.FirstOrDefault(candidate =>
            candidate.TableId == tableId &&
            string.Equals(candidate.SourcePath, sourcePath, StringComparison.OrdinalIgnoreCase));
        return layer is null
            ? this
            : this with
            {
                RasterSymbol = layer.Symbol,
                RequiresManagedFeatureRenderer = layer.RequiresManagedFeatureRenderer,
                LayerRenderSymbols = null
            };
    }

    public string CacheDiscriminator
    {
        get
        {
            var viewport = Viewport is null
                ? "full"
                : string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"{Math.Round(Viewport.Value.MinX, 4):R},{Math.Round(Viewport.Value.MinY, 4):R}," +
                    $"{Math.Round(Viewport.Value.MaxX, 4):R},{Math.Round(Viewport.Value.MaxY, 4):R}");
            var zoomBucket = MapUnitsPerPixel > 0
                ? Math.Round(Math.Log2(MapUnitsPerPixel) * 16d) / 16d
                : 0d;
            return FormattableString.Invariant(
                $"{viewport}|{MaximumFeatures}|{CoordinateBudget}|z{zoomBucket:R}|{PixelWidth}|{PixelHeight}|dim:{DimUnselected}|cache:{CreateRenderCacheAfterDisplay}|managed:{RequiresManagedFeatureRenderer}|symbol:{RasterSymbol}|symbology:{SymbologyFingerprint}|default-point:{DefaultPointSymbol}|default-line:{DefaultLineSymbol}|default-polygon:{DefaultPolygonSymbol}|complete:{RequiresCompleteGeometry}|native:{AllowNativeRaster}|reference-scale:{ReferenceSymbolScale:R}|imagery:{System.Text.Json.JsonSerializer.Serialize(ImagerySymbol)}|target-crs:{TargetSpatialReference?.Length}:{TargetSpatialReference}|source-crs:{SourceSpatialReferenceOverride?.Length}:{SourceSpatialReferenceOverride}");
        }
    }
}

public sealed record SpatialReadDiagnostics(
    long ScannedRecords,
    long CandidateRecords,
    long DecodedRecords,
    long CoordinatesDecoded,
    long GeometryBytesRead,
    bool UsedRecordOffsetIndex,
    bool SpatialFilterApplied,
    bool LodLimitReached);

public readonly record struct SpatialFeaturePickRequest(
    double X,
    double Y,
    double Tolerance)
{
    public void Validate()
    {
        if (!double.IsFinite(X) || !double.IsFinite(Y))
            throw new ArgumentOutOfRangeException(nameof(X));
        if (!double.IsFinite(Tolerance) || Tolerance <= 0d)
            throw new ArgumentOutOfRangeException(nameof(Tolerance));
    }
}

public readonly record struct SpatialFeaturePickResult(long ObjectId, bool Uncertain = false);

/// <summary>
/// Optional authoritative source-level picking used when the presented viewport is a raster frame
/// and therefore does not contain managed feature geometry.
/// </summary>
public interface ISpatialFeaturePicker
{
    bool CanPick(DataSourceSelection source);

    Task<SpatialFeaturePickResult?> PickAsync(
        DataSourceSelection source,
        int tableId,
        SpatialFeaturePickRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Reads the authoritative geometry of selected source features. V4 uses this separate read to
/// keep the base viewport raster bounded while presenting exact selected geometry in an overlay.
/// </summary>
public interface ISpatialSelectionGeometryReader
{
    bool CanReadSelection(DataSourceSelection source);

    Task<GeometryPreview?> ReadSelectionAsync(
        DataSourceSelection source,
        int tableId,
        IReadOnlyCollection<long> objectIds,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// V4 post-display cache hook. Cache construction is deliberately separated from source reads:
/// a viewport that was cancelled or never presented must not create a display cache artifact.
/// </summary>
public interface ISpatialDisplayCacheWriter
{
    bool CanBuildDisplayCache(DataSourceSelection source);

    Task<bool> BuildDisplayCacheAfterDisplayAsync(
        DataSourceSelection source,
        int tableId,
        SpatialSceneReadRequest request,
        CancellationToken cancellationToken = default);
}

public interface ISpatialSceneReader
{
    bool CanRead(DataSourceSelection source);

    Task<SpatialScenePreview> ReadSceneAsync(
        DataSourceSelection source,
        int tableId,
        CancellationToken cancellationToken = default);

    Task<SpatialScenePreview> ReadSceneAsync(
        DataSourceSelection source,
        int tableId,
        SpatialSceneReadRequest request,
        CancellationToken cancellationToken = default) =>
        ReadSceneAsync(source, tableId, cancellationToken);
}

/// <summary>Reader can warp original raster data directly into the requested target viewport.</summary>
public interface ITargetSpatialReferenceSceneReader
{
    bool CanReadTargetSpatialReference(DataSourceSelection source, int tableId);
}

/// <summary>Reader can query raster band count for a raster layer.</summary>
public interface IRasterBandCountReader
{
    Task<int> GetBandCountAsync(DataSourceSelection source, int tableId, CancellationToken cancellationToken = default);
}

public sealed record RasterLayerRenderSymbol(string SourcePath, int TableId, RasterSymbolSpec Symbol);
