using System.Text;

namespace DbInsight.MCP.Server.Services.QueryExecution
{
    internal static class BoundedValueReader
    {
        private const int BufferSize = 4096;

        public static async Task<string?> ReadTextAsync(
            TextReader reader,
            int maxCharacters,
            CancellationToken cancellationToken)
        {
            ArgumentOutOfRangeException
                .ThrowIfNegative(maxCharacters);

            var buffer = new char[BufferSize];

            var builder = new StringBuilder();

            while (true)
            {
                var count = await reader.ReadAsync(
                    buffer.AsMemory(),
                    cancellationToken);

                if (count == 0)
                {
                    return builder.ToString();
                }

                if (count > maxCharacters - builder.Length)
                {
                    return null;
                }

                builder.Append(buffer, 0, count);
            }
        }
        public static async Task<byte[]?> ReadBinaryAsync(Stream stream,int maxBytes,CancellationToken cancellationToken)
        {
            ArgumentOutOfRangeException
                .ThrowIfNegative(maxBytes);

            var buffer = new byte[BufferSize];

            using var memoryStream = new MemoryStream();

            while (true)
            {
                var count = await stream.ReadAsync(
                    buffer.AsMemory(),
                    cancellationToken);

                if (count == 0)
                {
                    return memoryStream.ToArray();
                }

                if (count > maxBytes - memoryStream.Length)
                {
                    return null;
                }

                memoryStream.Write(buffer, 0, count);
            }
        }
    }
}