namespace AlertGateway.Api.v1.Options
{
    public sealed class DedupOptions
    {
        public int TtlSeconds { get; set; } = 3600;
    }
}
