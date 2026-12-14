using GeoPreviewer.Contracts.Catalog;
using GeoPreviewer.Contracts.Tables;

namespace GeoPreviewer.Contracts.DataSources;

/// <summary>Opens one read-only session for a file matched by the registered extension.</summary>
public interface IDataProvider
{
    Task<IDataProviderSession> OpenAsync(DataSourceSelection source, CancellationToken cancellationToken);
}

/// <summary>
/// The host serializes calls within a file and disposes the session after the last read.
/// Implement ISpatialSceneReader and optionally ISpatialSelectionGeometryReader for spatial layers.
/// </summary>
public interface IDataProviderSession : IDisposable
{
    Task<DataSourceCatalog> ReadCatalogAsync(CancellationToken cancellationToken);
    Task<DataTablePreview> ReadTableAsync(int tableId, int rowLimit, CancellationToken cancellationToken);
    Task<AttributeTablePage> ReadPageAsync(int tableId, int pageIndex, int pageSize, CancellationToken cancellationToken);
    Task<IReadOnlyList<DataTableRow>> ReadFeaturesAsync(int tableId, IReadOnlyCollection<long> objectIds,
        CancellationToken cancellationToken);
}
