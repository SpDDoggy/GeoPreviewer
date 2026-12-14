using GeoPreviewer.Contracts.DataSources;

namespace GeoPreviewer.Contracts.Tables;

public sealed record AttributeTablePage(
    DataSourceSelection Source,
    int TableId,
    string TableName,
    long RowCount,
    IReadOnlyList<DataTableField> Fields,
    IReadOnlyList<DataTableRow> Rows,
    int PageIndex,
    int PageSize,
    IReadOnlyList<string> Issues,
    bool IsPaged = true,
    bool Truncated = false)
{
    public long PageCount => RowCount == 0 ? 0 : !IsPaged ? 1 : ((RowCount - 1) / PageSize) + 1;
}
