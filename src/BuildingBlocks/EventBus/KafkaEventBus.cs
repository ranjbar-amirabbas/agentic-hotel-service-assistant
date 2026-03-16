using System.Text.Json;
using Confluent.Kafka;
using HotelGuestAgenticSupportPlatform.Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HotelGuestAgenticSupportPlatform.EventBus;

public sealed class KafkaEventBus : IEventBus, IDisposable
{
    private readonly IProducer<Null, string> _producer;
    private readonly ILogger<KafkaEventBus> _logger;

    public KafkaEventBus(IOptions<KafkaOptions> options, ILogger<KafkaEventBus> logger)
    {
        _logger = logger;

        var producerConfig = new ProducerConfig
        {
            BootstrapServers = options.Value.BootstrapServers,
            AllowAutoCreateTopics = true,
            ClientId = "hotel-support-producer"
        };

        _producer = new ProducerBuilder<Null, string>(producerConfig).Build();
    }

    public async Task PublishAsync(string topic, IntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(integrationEvent, JsonDefaults.Options);

        await _producer.ProduceAsync(
            topic,
            new Message<Null, string> { Value = payload },
            cancellationToken);

        _logger.LogInformation(
            "Published event {EventType} ({EventId}) to {Topic}.",
            integrationEvent.EventType,
            integrationEvent.EventId,
            topic);
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(3));
        _producer.Dispose();
    }
}
