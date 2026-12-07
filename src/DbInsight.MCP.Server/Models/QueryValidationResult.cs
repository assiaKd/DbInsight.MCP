namespace DbInsight.MCP.Server.Models
{
    public sealed record QueryValidationResult
    {
        public bool IsValid { get; }

        public string? ErrorMessage { get; }

        private QueryValidationResult(
            bool isValid,
            string? errorMessage)
        {
            IsValid = isValid;
            ErrorMessage = errorMessage;
        }

        public static QueryValidationResult Success()
            => new(true, null);

        public static QueryValidationResult Failure(string error)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(error);

            return new(false, error);
        }
    }
}
