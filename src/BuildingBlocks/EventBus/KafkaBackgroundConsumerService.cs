using System.Text.Json;
using Confluent.Kafka;
using HotelGuestAgenticSupportPlatform.Common;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HotelGuestAgenticSupportPlatform.EventBus;

public abstract class KafkaBackgroundConsumerService(
    IOptions<KafkaOptions> options,
    IEventBus eventBus,
    ILogger logger) : BackgroundService
{
    protected abstract string Topic { get; }
    protected abstract string ConsumerGroupSuffix { get; }

    private readonly KafkaOptions _options = options.Value;
    private readonly IEventBus _eventBus = eventBus;
    private readonly ILogger _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var config = new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId = $"{_options.ConsumerGroupPrefix}-{ConsumerGroupSuffix}",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            AllowAutoCreateTopics = true
        };

        using var consumer = new ConsumerBuilder<Ignore, string>(config).Build();
        consumer.Subscribe(Topic);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = consumer.Consume(stoppingToken);
                if (result?.Message?.Value is null)
                {
                    continue;
                }

                var integrationEvent =
                    JsonSerializer.Deserialize<IntegrationEvent>(result.Message.Value, JsonDefaults.Options)
                    ?? throw new InvalidOperationException("Failed to deserialize Kafka event.");

                await HandleEventAsync(integrationEvent, config.GroupId, stoppingToken);
                consumer.Commit(result);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ConsumeException exception)
                when (exception.Error.Code == ErrorCode.UnknownTopicOrPart ||
                      exception.Error.Code == ErrorCode.Local_UnknownTopic)
            {
                _logger.LogWarning(
                    exception,
                    "Topic {Topic} is not ready yet. Waiting 2 seconds before retrying the Kafka consumer.",
                    Topic);

                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed while consuming topic {Topic}.", Topic);
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }
    }

    protected abstract Task HandleEventAsync(
        IntegrationEvent integrationEvent,
        string consumerGroup,
        CancellationToken cancellationToken);

    protected async Task PublishDeadLetterAsync(
        IntegrationEvent integrationEvent,
        string consumerGroup,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var deadLetter = IntegrationEventFactory.Create(
            EventTypes.DeadLetterPublished,
            integrationEvent.CorrelationId,
            integrationEvent.ChatSessionId,
            integrationEvent.GuestId,
            integrationEvent.RoomNumber,
            new DeadLetterEventPayload(integrationEvent, consumerGroup, exception.ToString()));

        await _eventBus.PublishAsync(KafkaTopics.DeadLetterEvents, deadLetter, cancellationToken);
    }
}
