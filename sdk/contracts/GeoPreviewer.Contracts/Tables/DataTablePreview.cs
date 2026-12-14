using GeoPreviewer.Contracts.DataSources;
using GeoPreviewer.Contracts.Rendering;

namespace GeoPreviewer.Contracts.Tables;

public sealed record DataTablePreview(
    DataSourceSelection Source,
    int TableId,
    string TableName,
    string GeometryType,
    long RowCount,
    long MaxObjectId,
    IReadOnlyList<DataTableField> Fields,
    IReadOnlyList<DataTableRow> Rows,
    GeometryPreview? Geometry,
    IReadOnlyList<string> Issues,
    DataTableMetadata? Metadata = null);

public sealed record DataTableField(
    string Name,
    string? Alias,
    string FieldType,
    bool Nullable,
    int Length,
    int Precision = 0,
    int Scale = 0,
    string? DefaultValue = null,
    string? Description = null);

public sealed record DataTableMetadata(
    string? SpatialReferenceText,
    double? ExtentMinX,
    double? ExtentMinY,
    double? ExtentMaxX,
    double? ExtentMaxY,
    bool HasZ,
    bool HasM,
    SpatialEnvelope? SourceInferenceExtent = null);

public sealed record DataTableRow(long ObjectId, IReadOnlyList<DataTableCell> Cells);

public sealed record DataTableCell(string? DisplayValue, bool IsNull, bool IsTruncated);
