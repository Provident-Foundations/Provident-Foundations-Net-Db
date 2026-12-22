namespace NetDb.Management.Studio
{
    public sealed class AboutInfo
    {
        public string ApplicationName { get; init; } = string.Empty;
        public string Publisher { get; init; } = string.Empty;
        public string Version { get; init; } = string.Empty;
        public string Edition { get; init; } = string.Empty;
        public string Release { get; init; } = string.Empty;
        public string Copyright { get; init; } = string.Empty;

        public List<ComponentInfo> Components { get; init; } = [];
    }

    public sealed class ComponentInfo
    {
        public string? Name { get; init; } = string.Empty;
        public string? Version { get; init; } = string.Empty;
    }
}
