namespace HotelGuestAgenticSupportPlatform.Common;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";
    public string Provider { get; set; } = "PostgreSql";
}

public sealed class KafkaOptions
{
    public const string SectionName = "Kafka";
    public string BootstrapServers { get; set; } = "localhost:19092";
    public string ConsumerGroupPrefix { get; set; } = "hotel-support";
}

public sealed class LlmOptions
{
    public const string SectionName = "Llm";
    public string Provider { get; set; } = "Ollama";
    public string BaseUrl { get; set; } = "http://localhost:11434";
    public string? ApiKey { get; set; }
    public string ChatModel { get; set; } = "llama3.1:8b";
    public string EmbeddingModel { get; set; } = "nomic-embed-text";
    public double Temperature { get; set; } = 0.1d;
}

public sealed class VectorStoreOptions
{
    public const string SectionName = "VectorStore";
    public string Provider { get; set; } = "Qdrant";
    public string QdrantEndpoint { get; set; } = "http://localhost:6333";
    public string CollectionName { get; set; } = "hotel-knowledge";
    public int EmbeddingDimensions { get; set; } = 768;
}

public sealed class DemoOptions
{
    public const string SectionName = "Demo";
    public bool SeedOnStartup { get; set; } = true;
}

public sealed class KnowledgeIngestionOptions
{
    public const string SectionName = "KnowledgeIngestion";
    public string SourcePath { get; set; } = "docs/hotel-knowledge";
}

public sealed class DemoApiOptions
{
    public const string SectionName = "DemoApi";
    public string BaseUrl { get; set; } = "http://localhost:8080";
    public string PublicBaseUrl { get; set; } = "http://localhost:8080";
}
