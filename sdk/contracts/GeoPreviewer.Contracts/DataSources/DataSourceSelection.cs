namespace GeoPreviewer.Contracts.DataSources;

public sealed record DataSourceSelection(string Name, string Path, DataSourceKind Kind);

public enum DataSourceKind
{
    FileGeodatabase,
    SpatialFile,
    ZipArchive
}
