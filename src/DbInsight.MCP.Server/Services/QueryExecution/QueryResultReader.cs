using DbInsight.MCP.Server.Models;
using Microsoft.Data.SqlClient;
using System.Text.Json;
using DbInsight.MCP.Server.Configuration;

namespace DbInsight.MCP.Server.Services.QueryExecution
{
    internal static class QueryResultReader
    {
        private static readonly HashSet<string> SupportedSqlTypes =
    new(StringComparer.OrdinalIgnoreCase)
    {
        // Numeric
        "bit",
        "tinyint",
        "smallint",
        "int",
        "bigint",
        "decimal",
        "numeric",
        "money",
        "smallmoney",
        "float",
        "real",

        // Text
        "char",
        "varchar",
        "nchar",
        "nvarchar",
        "text",
        "ntext",

        // Binary
        "binary",
        "varbinary",
        "image",
        "timestamp",
        "rowversion",

        // Date and time
        "date",
        "datetime",
        "datetime2",
        "smalldatetime",
        "datetimeoffset",
        "time",

        // Identifiers
        "uniqueidentifier"
    };
        public static IReadOnlyList<QueryColumnInfo> ReadColumns(
            SqlDataReader reader)
        {
            var columns = new List<QueryColumnInfo>(
                reader.FieldCount);

            for (var i = 0; i < reader.FieldCount; i++)
            {
                var columnName = reader.GetName(i);
                var dataType = reader.GetDataTypeName(i);

                if (!SupportedSqlTypes.Contains(dataType))
                {
                    throw new NotSupportedException(
                        $"SQL data type '{dataType}' is not supported.");
                }
                columns.Add(new QueryColumnInfo(
                    columnName,
                    dataType,
                    i));
            }

            return columns;
        }

        public static async Task<object?[]?> ReadRowAsync(
            SqlDataReader reader,
            int maxBytes,
            CancellationToken cancellationToken)
        {
            var row = new object?[reader.FieldCount];

            var remainingBytes = maxBytes;

            for (var i = 0; i < reader.FieldCount; i++)
            {
                if (await reader.IsDBNullAsync(
                    i, cancellationToken))
                {
                    row[i] = null;
                }
                else
                {
                    var fieldType = reader.GetFieldType(i);
                    //Type-aware streaming:Instead of treating every column identically, we choose the reading strategy based on its data type

                    if (fieldType == typeof(string))
                    {
                        using var textReader =
                            reader.GetTextReader(i); //Stream text

                        var value =
                            await BoundedValueReader.ReadTextAsync(
                                textReader,
                                remainingBytes,
                                cancellationToken);

                        if (value is null)
                        {
                            return null;
                        }

                        row[i] = value;
                    }
                    else if (fieldType == typeof(byte[]))
                    {
                        using var stream = reader.GetStream(i);//Stream binary data

                        if (remainingBytes < 2)
                        {
                            return null;
                        }

                        var maxBinaryBytes =
                            ((remainingBytes - 2) / 4) * 3;

                        var value =
                            await BoundedValueReader.ReadBinaryAsync(
                                stream,
                                maxBinaryBytes,
                                cancellationToken);

                        if (value is null)
                        {
                            return null;
                        }

                        row[i] = value;
                    }
                    else
                    {
                        row[i] =
                            await reader.GetFieldValueAsync<object>(
                                i,
                                cancellationToken);
                    }
                }

                var valueBytes =
                    System.Text.Json.JsonSerializer
                        .SerializeToUtf8Bytes(row[i]).Length;

                if (valueBytes > remainingBytes)
                {
                    return null;
                }

                remainingBytes -= valueBytes;
            }

            return row;
        }

        public static async Task<(
    IReadOnlyList<object?[]> Rows,
    bool IsTruncated)> ReadRowsAsync(
        SqlDataReader reader,
        ResponseSizeBudget budget,
        int maxRows,
        CancellationToken cancellationToken)
        {
            var rows = new List<object?[]>();

            while (await reader.ReadAsync(cancellationToken))
            {
                if (rows.Count >= maxRows)
                {
                    return (rows, true);
                }

                // Account for the comma separating JSON rows.
                var separatorBytes = rows.Count > 0 ? 1 : 0;

                var availableBytes =
                    budget.RemainingBytes - separatorBytes;

                if (availableBytes <= 0)
                {
                    return (rows, true);
                }

                var row = await ReadRowAsync(
                    reader,
                    availableBytes,
                    cancellationToken);

                if (row is null)
                {
                    return (rows, true);
                }

                var rowSize = JsonSerializer
                    .SerializeToUtf8Bytes(row).Length;

                if (!budget.TryConsume(rowSize + separatorBytes))
                {
                    return (rows, true);
                }

                rows.Add(row);
            }

            return (rows, false);
        }
    }
}