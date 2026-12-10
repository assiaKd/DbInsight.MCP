namespace DbInsight.MCP.Server.Services.QueryExecution
{
    internal sealed class ResponseSizeBudget
    {
        public int MaxBytes { get; }

        public int UsedBytes { get; private set; }

        public int RemainingBytes => MaxBytes - UsedBytes;

        public ResponseSizeBudget(int maxBytes)
        {
            ArgumentOutOfRangeException
                .ThrowIfNegativeOrZero(maxBytes);

            MaxBytes = maxBytes;
        }

        public bool TryConsume(int bytes)
        {
            ArgumentOutOfRangeException
                .ThrowIfNegative(bytes);

            if (bytes > RemainingBytes)
            {
                return false;
            }

            UsedBytes += bytes;

            return true;
        }
    }
}