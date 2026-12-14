using GeoPreviewer.Contracts.DataSources;

namespace GeoPreviewer.Contracts.Catalog;

public sealed record DataSourceCatalog(
    DataSourceSelection Source,
    IReadOnlyList<DataSourceCatalogEntry> Entries,
    IReadOnlyList<string> Issues);

public sealed record DataSourceCatalogEntry(
    int Id,
    string Name,
    int Format,
    bool IsSystemTable,
    bool Exists,
    string? Issue,
    CatalogSemanticType SemanticType = CatalogSemanticType.Unknown,
    long? RowCount = null,
    bool IsContainer = false,
    string? StableId = null,
    string? ParentStableId = null,
    string? DisplayName = null,
    string? CatalogPath = null);

public enum CatalogSemanticType
{
    Unknown,
    FeatureDataset,
    Point,
    Multipoint,
    Polyline,
    Polygon,
    Annotation,
    Table,
    Raster,
    Mixed
}
