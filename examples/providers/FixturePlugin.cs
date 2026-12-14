using System.Globalization;
using GeoPreviewer.Contracts.Catalog;
using GeoPreviewer.Contracts.DataSources;
using GeoPreviewer.Contracts.Rendering;
using GeoPreviewer.Contracts.Tables;
using GeoPreviewer.PluginContracts;

namespace GeoPreviewer.Examples;

public sealed class FixturePlugin : IGeoPlugin
{
    public void Activate(IPluginContext context) => context.RegisterProvider(".gpfixture", () => new FixtureProvider());
    public void Dispose() { }
}

public sealed class FixtureProvider : IDataProvider
{
    public async Task<IDataProviderSession> OpenAsync(DataSourceSelection source, CancellationToken cancellationToken)
    {
        var lines = await File.ReadAllLinesAsync(source.Path, cancellationToken);
        if (lines.Length < 2 || lines[0] != "GPFIXTURE 1")
            throw new InvalidDataException("Expected GPFIXTURE 1 and at least one point");
        var points = new Dictionary<long, Point>();
        foreach (var line in lines.Skip(1))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var cells = line.Split('|');
            if (cells.Length != 4 ||
                !long.TryParse(cells[0], NumberStyles.None, CultureInfo.InvariantCulture, out var id) ||
                !double.TryParse(cells[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ||
                !double.TryParse(cells[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var y) ||
                !double.IsFinite(x) || !double.IsFinite(y) || Math.Abs(x) > 180 || Math.Abs(y) > 90 ||
                !points.TryAdd(id, new Point(id, cells[1], x, y)))
                throw new InvalidDataException("Invalid or duplicate point: " + line);
        }
        return new Session(source, points);
    }

    private sealed record Point(long Id, string Name, double X, double Y)
    {
        public DataTableRow Row => new(Id, [new(Name, false, false)]);
        public GeometryPreviewFeature Feature => new(Id, "Point", [new([new(X, Y)], false)]);
    }

    private sealed class Session(DataSourceSelection file, Dictionary<long, Point> points)
        : IDataProviderSession, ISpatialSceneReader, ISpatialSelectionGeometryReader
    {
        private const string Title = "Cities";
        private const string Crs = "EPSG:4326";
        private static readonly DataTableField[] Fields = [new("NAME", null, "String", false, 80)];
        private readonly SpatialEnvelope _extent = new(points.Values.Min(p => p.X), points.Values.Min(p => p.Y),
            points.Values.Max(p => p.X), points.Values.Max(p => p.Y));

        private static void Check(int tableId, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (tableId != 1) throw new ArgumentOutOfRangeException(nameof(tableId));
        }

        public Task<DataSourceCatalog> ReadCatalogAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(new DataSourceCatalog(file,
                [new(1, Title, 0, false, true, null, CatalogSemanticType.Point, points.Count)], []));
        }

        public Task<DataTablePreview> ReadTableAsync(int tableId, int rowLimit, CancellationToken token)
        {
            Check(tableId, token);
            return Task.FromResult(new DataTablePreview(file, 1, Title, "Point", points.Count, points.Keys.Max(),
                Fields, points.Values.Take(rowLimit).Select(p => p.Row).ToArray(), null, [],
                new(Crs, _extent.MinX, _extent.MinY, _extent.MaxX, _extent.MaxY, false, false)));
        }

        public Task<AttributeTablePage> ReadPageAsync(int tableId, int pageIndex, int pageSize, CancellationToken token)
        {
            Check(tableId, token);
            var rows = points.Values.Skip(checked(pageIndex * pageSize)).Take(pageSize).Select(p => p.Row).ToArray();
            return Task.FromResult(new AttributeTablePage(file, 1, Title, points.Count, Fields, rows, pageIndex, pageSize, []));
        }

        public Task<IReadOnlyList<DataTableRow>> ReadFeaturesAsync(int tableId, IReadOnlyCollection<long> ids,
            CancellationToken token)
        {
            Check(tableId, token);
            return Task.FromResult<IReadOnlyList<DataTableRow>>(ids.Where(points.ContainsKey).Select(id => points[id].Row).ToArray());
        }

        public bool CanRead(DataSourceSelection source) => file == source;
        public bool CanReadSelection(DataSourceSelection source) => CanRead(source);

        public Task<SpatialScenePreview> ReadSceneAsync(DataSourceSelection source, int tableId, CancellationToken token)
        {
            Check(tableId, token);
            return Task.FromResult(new SpatialScenePreview(file, 1, Title, "Point", points.Count,
                new(points.Values.Select(p => p.Feature).ToArray(), DeclaredExtent: _extent), [], true,
                SpatialReference: Crs));
        }

        public Task<GeometryPreview?> ReadSelectionAsync(DataSourceSelection source, int tableId,
            IReadOnlyCollection<long> ids, CancellationToken token)
        {
            Check(tableId, token);
            return Task.FromResult<GeometryPreview?>(new(ids.Where(points.ContainsKey).Select(id => points[id].Feature).ToArray()));
        }

        public void Dispose() => points.Clear();
    }
}
