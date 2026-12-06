using Dapper;
using DbInsight.MCP.Server.Configuration;
using DbInsight.MCP.Server.Data;
using DbInsight.MCP.Server.Models;
using Microsoft.Extensions.Options;

namespace DbInsight.MCP.Server.Services
{
    public sealed class SqlServerMetadataService(
    ISqlConnectionFactory connectionFactory,
    IOptions<DatabaseOptions> options)
    : IDatabaseMetadataService
    {
        public async Task<DatabaseInfo> GetDatabaseInfoAsync(
            CancellationToken cancellationToken = default)
        {
            const string sql = """
            SELECT
                DB_NAME() AS DatabaseName,
                CAST(SERVERPROPERTY('ServerName')
                    AS nvarchar(128)) AS ServerName,
                CAST(SERVERPROPERTY('ProductVersion')
                    AS nvarchar(128)) AS SqlServerVersion,
                (SELECT COUNT(*) FROM sys.tables
                    WHERE is_ms_shipped = 0) AS TableCount,
                (SELECT COUNT(*) FROM sys.views
                    WHERE is_ms_shipped = 0) AS ViewCount,
                (SELECT COUNT(DISTINCT schema_id)
                    FROM sys.objects
                    WHERE is_ms_shipped = 0
                    AND type IN ('U', 'V')) AS SchemaCount;
            """;

            await using var connection =
                await connectionFactory.CreateOpenConnectionAsync(
                    cancellationToken);

            var command = new CommandDefinition(
                sql,
                commandTimeout: options.Value.CommandTimeoutSeconds,
                cancellationToken: cancellationToken);

            return await connection
                .QuerySingleAsync<DatabaseInfo>(command);
        }


        public Task<IReadOnlyList<SchemaInfo>> GetSchemasAsync(
    CancellationToken cancellationToken = default)
        {
            const string sql = """
        SELECT
            s.name AS SchemaName,
            COUNT(CASE WHEN o.type = 'U'
                THEN 1 END) AS TableCount,
            COUNT(CASE WHEN o.type = 'V'
                THEN 1 END) AS ViewCount
        FROM sys.schemas s
        INNER JOIN sys.objects o
            ON s.schema_id = o.schema_id
        WHERE o.is_ms_shipped = 0
            AND o.type IN ('U', 'V')
        GROUP BY s.name
        ORDER BY s.name;
        """;

            return QueryAsync<SchemaInfo>(
                sql,
                null,
                cancellationToken);
        }

        public Task<IReadOnlyList<TableInfo>> GetTablesAsync(
    string? schemaName = null,
    CancellationToken cancellationToken = default)
        {
            const string sql = """
        SELECT
            s.name AS SchemaName,
            t.name AS TableName,
            t.create_date AS CreatedDate,
            t.modify_date AS ModifiedDate
        FROM sys.tables t
        INNER JOIN sys.schemas s
            ON t.schema_id = s.schema_id
        WHERE t.is_ms_shipped = 0
            AND (@SchemaName IS NULL
                OR s.name = @SchemaName)
        ORDER BY s.name, t.name;
        """;

            return QueryAsync<TableInfo>(
                sql,
                new { SchemaName = schemaName },
                cancellationToken);
        }
        public Task<IReadOnlyList<ColumnInfo>> GetTableSchemaAsync(
    string schemaName,
    string tableName,
    CancellationToken cancellationToken = default)
        {
            const string sql = """
        SELECT
            c.column_id AS ColumnId,
            c.name AS ColumnName,
            ty.name AS DataType,
            CAST(c.max_length AS int) AS MaxLength,
            CAST(c.precision AS int) AS Precision,
            CAST(c.scale AS int) AS Scale,
            c.is_nullable AS IsNullable,
            c.is_identity AS IsIdentity,
            c.is_computed AS IsComputed,
            dc.definition AS DefaultValue,
            CAST(
                CASE WHEN EXISTS (
                    SELECT 1
                    FROM sys.indexes i
                    INNER JOIN sys.index_columns ic
                        ON i.object_id = ic.object_id
                        AND i.index_id = ic.index_id
                    WHERE i.object_id = c.object_id
                        AND ic.column_id = c.column_id
                        AND i.is_primary_key = 1
                        AND ic.key_ordinal > 0
                ) THEN 1 ELSE 0 END
            AS bit) AS IsPrimaryKey
        FROM sys.columns c
        INNER JOIN sys.tables t
            ON c.object_id = t.object_id
        INNER JOIN sys.schemas s
            ON t.schema_id = s.schema_id
        INNER JOIN sys.types ty
            ON c.user_type_id = ty.user_type_id
        LEFT JOIN sys.default_constraints dc
            ON c.default_object_id = dc.object_id
        WHERE s.name = @SchemaName
            AND t.name = @TableName
            AND t.is_ms_shipped = 0
        ORDER BY c.column_id;
        """;

            return QueryAsync<ColumnInfo>(
                sql,
                new
                {
                    SchemaName = schemaName,
                    TableName = tableName
                },
                cancellationToken);
        }


        public Task<IReadOnlyList<ForeignKeyInfo>> GetForeignKeysAsync(
            string schemaName,
            string tableName,
            CancellationToken cancellationToken = default)
        {
            const string sql = """
        SELECT
            fk.name AS ForeignKeyName,
            ss.name AS SourceSchema,
            st.name AS SourceTable,
            sc.name AS SourceColumn,
            ts.name AS TargetSchema,
            tt.name AS TargetTable,
            tc.name AS TargetColumn,
            fkc.constraint_column_id AS ColumnOrder,
            fk.delete_referential_action_desc AS DeleteAction,
            fk.update_referential_action_desc AS UpdateAction
        FROM sys.foreign_keys fk
        INNER JOIN sys.foreign_key_columns fkc
            ON fk.object_id = fkc.constraint_object_id
        INNER JOIN sys.tables st
            ON fkc.parent_object_id = st.object_id
        INNER JOIN sys.schemas ss
            ON st.schema_id = ss.schema_id
        INNER JOIN sys.columns sc
            ON st.object_id = sc.object_id
            AND fkc.parent_column_id = sc.column_id
        INNER JOIN sys.tables tt
            ON fkc.referenced_object_id = tt.object_id
        INNER JOIN sys.schemas ts
            ON tt.schema_id = ts.schema_id
        INNER JOIN sys.columns tc
            ON tt.object_id = tc.object_id
            AND fkc.referenced_column_id = tc.column_id
        WHERE
            (ss.name = @SchemaName
                AND st.name = @TableName)
            OR
            (ts.name = @SchemaName
                AND tt.name = @TableName)
        ORDER BY
            ss.name,
            st.name,
            fk.name,
            fkc.constraint_column_id;
        """;

            return QueryAsync<ForeignKeyInfo>(
                sql,
                new
                {
                    SchemaName = schemaName,
                    TableName = tableName
                },
                cancellationToken);
        }
        public Task<IReadOnlyList<IndexInfo>> GetIndexesAsync(
    string schemaName,
    string tableName,
    CancellationToken cancellationToken = default)
        {
            const string sql = """
        SELECT
            i.name AS IndexName,
            i.type_desc AS IndexType,
            i.is_unique AS IsUnique,
            i.is_primary_key AS IsPrimaryKey,
            i.is_disabled AS IsDisabled,
            c.name AS ColumnName,
            CAST(ic.key_ordinal AS int) AS KeyOrdinal,
            ic.is_included_column AS IsIncludedColumn,
            ic.is_descending_key AS IsDescending,
            i.filter_definition AS FilterDefinition
        FROM sys.indexes i
        INNER JOIN sys.tables t
            ON i.object_id = t.object_id
        INNER JOIN sys.schemas s
            ON t.schema_id = s.schema_id
        INNER JOIN sys.index_columns ic
            ON i.object_id = ic.object_id
            AND i.index_id = ic.index_id
        INNER JOIN sys.columns c
            ON ic.object_id = c.object_id
            AND ic.column_id = c.column_id
        WHERE s.name = @SchemaName
            AND t.name = @TableName
            AND i.index_id > 0
            AND i.is_hypothetical = 0
        ORDER BY
            i.name,
            ic.is_included_column,
            ic.key_ordinal,
            ic.index_column_id;
        """;

            return QueryAsync<IndexInfo>(
                sql,
                new
                {
                    SchemaName = schemaName,
                    TableName = tableName
                },
                cancellationToken);
        }

        private async Task<IReadOnlyList<T>> QueryAsync<T>(
    string sql,
    object? parameters,
    CancellationToken cancellationToken)
        {
            await using var connection =
                await connectionFactory.CreateOpenConnectionAsync(
                    cancellationToken);

            var command = new CommandDefinition(
                sql,
                parameters,
                commandTimeout: options.Value.CommandTimeoutSeconds,
                cancellationToken: cancellationToken);

            var result = await connection.QueryAsync<T>(command);

            return result.AsList();
        }
    }
}
