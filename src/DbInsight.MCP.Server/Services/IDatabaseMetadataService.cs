using DbInsight.MCP.Server.Models;

namespace DbInsight.MCP.Server.Services
{
    public interface IDatabaseMetadataService
    {
        Task<DatabaseInfo> GetDatabaseInfoAsync(
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<SchemaInfo>> GetSchemasAsync(
        CancellationToken cancellationToken = default);

        Task<IReadOnlyList<TableInfo>> GetTablesAsync(
            string? schemaName = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ColumnInfo>> GetTableSchemaAsync(
            string schemaName,
            string tableName,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ForeignKeyInfo>> GetForeignKeysAsync(
            string schemaName,
            string tableName,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<IndexInfo>> GetIndexesAsync(
            string schemaName,
            string tableName,
            CancellationToken cancellationToken = default);
    }
}
