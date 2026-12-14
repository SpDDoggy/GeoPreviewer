using System.Text.Json.Serialization;

namespace GeoPreviewer.Contracts.Rendering;

public enum SymbolPreviewGeometry
{
    Point,
    Line,
    Polygon
}

public enum SymbolRendererKind
{
    UniqueValue,
    GraduatedColor,
    Bivariate,
    UnclassedColor,
    GraduatedSymbol,
    ProportionalSymbol,
    Chart,
    Dictionary
}

public enum SymbolLayerKind
{
    Marker,
    Stroke,
    Fill
}

public enum SymbolFillKind
{
    Solid,
    Hatch,
    Gradient
}

public enum SymbolHatchPattern
{
    Horizontal,
    Vertical,
    ForwardDiagonal,
    BackwardDiagonal,
    Cross,
    DiagonalCross
}

public enum SymbolGradientFillType
{
    Linear,
    Radial
}

public sealed record SymbolGradientStop(
    double Offset,
    string Color,
    double Opacity = 1d);

public sealed record SymbolLayerSpec(
    SymbolLayerKind Kind,
    bool Enabled,
    string Color,
    double Opacity = 1d,
    double Width = 1d,
    string StrokeType = "Solid",
    IReadOnlyList<double>? DashSequence = null,
    double Offset = 0d,
    string Cap = "Round",
    string Shape = "Circle",
    SymbolFillKind FillKind = SymbolFillKind.Solid,
    SymbolHatchPattern HatchPattern = SymbolHatchPattern.DiagonalCross,
    string BackgroundColor = "#FFFFFF",
    double BackgroundOpacity = 0d,
    double Spacing = 8d,
    double FillStrokeWidth = 1d,
    SymbolGradientFillType GradientType = SymbolGradientFillType.Linear,
    IReadOnlyList<SymbolGradientStop>? GradientStops = null,
    double Angle = 0d,
    double CenterX = .5d,
    double CenterY = .5d,
    double Radius = .5d,
    string? LayerId = null);

public sealed record SymbolRendererRule(
    string Label,
    IReadOnlyList<string?> Values,
    double? Minimum,
    double? Maximum,
    int? XIndex,
    int? YIndex,
    SymbolPreviewSpec Symbol,
    IReadOnlyList<SymbolDictionaryCondition>? Conditions = null,
    bool MatchAllConditions = true,
    bool IncludeLowerBound = true,
    bool IncludeUpperBound = false);

public sealed record SymbolDictionaryCondition(
    string Field,
    string Operator,
    string? Value = null,
    IReadOnlyList<string?>? Values = null);

public sealed record SymbolRendererSpec(
    SymbolRendererKind Kind,
    IReadOnlyList<string> Fields,
    IReadOnlyList<SymbolRendererRule> Rules,
    double? Minimum = null,
    double? Maximum = null,
    double? MinimumSize = null,
    double? MaximumSize = null,
    bool IncludeOtherValues = false,
    string? Variant = null,
    bool IncludeDefaultSymbol = false,
    double? Size = null,
    bool ScaleBySum = false,
    IReadOnlyList<string>? ClassificationMethods = null,
    SymbolPreviewSpec? OtherSymbol = null,
    IReadOnlyList<string>? ExpectedFieldTypes = null);

public sealed record SymbolChartSegment(
    string Label,
    double Value,
    string Color);

public sealed record SymbolChartPreview(
    string Type,
    IReadOnlyList<SymbolChartSegment> Segments,
    double Size);

public sealed record SymbolPreviewSpec(
    SymbolPreviewGeometry Geometry,
    bool IsSelection,
    string StrokeColor,
    string FillColor,
    double StrokeWidth,
    double PointSize,
    SymbolRendererSpec? Renderer = null,
    IReadOnlyList<SymbolLayerSpec>? Layers = null,
    SymbolChartPreview? Chart = null,
    bool Visible = true,
    [property: JsonIgnore] string? V4PrestyleJson = null,
    string? PrimaryColorLayerId = null,
    string? OutlineLayerId = null,
    string? SizeLayerId = null,
    ArcGisSymbolSpec? ArcGis = null);

public sealed record ArcGisFontResource(string Family, string DataBase64, int FaceIndex = 0, string Style = "Regular");
public sealed record ArcGisStyleOrigin(string Format, long Id, string Key, string Name, string Class,
    string Category, string Tags, string Definition, string Library);
public sealed record ArcGisSymbolSpec(string Json, IReadOnlyList<ArcGisFontResource> Fonts, double Scale = 1d,
    ArcGisStyleOrigin? Origin = null);
