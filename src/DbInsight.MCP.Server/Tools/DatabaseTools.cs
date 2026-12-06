using DbInsight.MCP.Server.Models;
using DbInsight.MCP.Server.Services;
using ModelContextProtocol.Server;
using System.ComponentModel;

namespace DbInsight.MCP.Server.Tools
{
    [McpServerToolType]
    public sealed class DatabaseTools(IDatabaseMetadataService metadataService)
    {
        [McpServerTool(Name = "get_database_info",ReadOnly = true)]
        [Description(
        "Returns information about the connected SQL Server " +
        "database, including its name, version, table count, " +
        "view count and schema count.")]
        public Task<DatabaseInfo> GetDatabaseInfoAsync(
        CancellationToken cancellationToken = default)
        {
            return metadataService.GetDatabaseInfoAsync(
           cancellationToken);
        }


       [McpServerTool(Name = "get_schemas",ReadOnly = true)]
        [Description("Lists database schemas containing user tables or views,including the number of tables and views in each schema.")]
        public Task<IReadOnlyList<SchemaInfo>> GetSchemasAsync(CancellationToken cancellationToken = default)
        {
            return metadataService.GetSchemasAsync(cancellationToken);
        }


        [McpServerTool(Name = "get_tables",ReadOnly = true)]
        [Description("Lists user tables in the database.Optionally filters by schema name.")]
        public Task<IReadOnlyList<TableInfo>> GetTablesAsync([Description( "Optional schema name, for example Sales or Production.")]
        string? schemaName = null, CancellationToken cancellationToken = default)
        {
            return metadataService.GetTablesAsync(schemaName,cancellationToken);
        }


        [McpServerTool(Name = "get_table_schema", ReadOnly = true)]
        [Description("Returns table columns, SQL data types, nullability,primary keys, identity columns and default values.")]
        public Task<IReadOnlyList<ColumnInfo>> GetTableSchemaAsync(
            [Description("Schema name of the table.")] string schemaName,
            [Description("Table name without the schema prefix.")] string tableName,
            CancellationToken cancellationToken = default)
        {
            return metadataService.GetTableSchemaAsync(schemaName,tableName,cancellationToken);
        }

        [McpServerTool(Name = "get_foreign_keys",ReadOnly = true)]
        [Description(
            "Returns incoming and outgoing foreign key relationships " +
            "for a specified table, including referenced columns " +
            "and cascading actions.")]
        public Task<IReadOnlyList<ForeignKeyInfo>> GetForeignKeysAsync(
        [Description("Schema name of the table.")] string schemaName,
        [Description("Table name without the schema prefix.")] string tableName,
            CancellationToken cancellationToken = default)
        {
            return metadataService.GetForeignKeysAsync(
                schemaName,
                tableName,
                cancellationToken);
        }



        [McpServerTool(Name = "get_indexes",ReadOnly = true)]
        [Description("Returns indexes defined on a table, including index types, key columns, included columns, uniqueness and filters.")]
        public Task<IReadOnlyList<IndexInfo>> GetIndexesAsync(
            [Description("Schema name of the table.")] string schemaName,
            [Description("Table name without the schema prefix.")] string tableName,
            CancellationToken cancellationToken = default)
        {
            return metadataService.GetIndexesAsync(
                schemaName,
                tableName,
                cancellationToken);
        }
    }
}
