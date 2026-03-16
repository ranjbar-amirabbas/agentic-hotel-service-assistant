using Confluent.Kafka;
using Confluent.Kafka.Admin;
using HotelGuestAgenticSupportPlatform.Common;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HotelGuestAgenticSupportPlatform.EventBus;

public sealed class KafkaTopicProvisionerService(
    IOptions<KafkaOptions> options,
    ILogger<KafkaTopicProvisionerService> logger) : IHostedService
{
    private static readonly string[] TopicNames =
    [
        KafkaTopics.GuestChatEvents,
        KafkaTopics.AgentWorkflowEvents,
        KafkaTopics.ServiceRequestEvents,
        KafkaTopics.NotificationEvents,
        KafkaTopics.DeadLetterEvents
    ];

    private readonly KafkaOptions _options = options.Value;
    private readonly ILogger<KafkaTopicProvisionerService> _logger = logger;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var adminClient = new AdminClientBuilder(
            new AdminClientConfig
            {
                BootstrapServers = _options.BootstrapServers
            }).Build();

        var topicSpecifications = TopicNames
            .Select(name => new TopicSpecification
            {
                Name = name,
                NumPartitions = 1,
                ReplicationFactor = 1
            })
            .ToArray();

        const int maxAttempts = 10;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await adminClient.CreateTopicsAsync(topicSpecifications);
                _logger.LogInformation("Kafka topics provisioned: {Topics}.", string.Join(", ", TopicNames));
                return;
            }
            catch (CreateTopicsException exception)
            {
                var fatalResults = exception.Results
                    .Where(result => result.Error.Code != ErrorCode.TopicAlreadyExists)
                    .ToArray();

                if (fatalResults.Length == 0 || AllTopicsExist(adminClient))
                {
                    _logger.LogInformation("Kafka topics already exist: {Topics}.", string.Join(", ", TopicNames));
                    return;
                }

                if (attempt == maxAttempts)
                {
                    throw;
                }

                _logger.LogWarning(
                    exception,
                    "Kafka topic provisioning attempt {Attempt}/{MaxAttempts} failed. Retrying in 2 seconds.",
                    attempt,
                    maxAttempts);
            }
            catch (KafkaException exception) when (attempt < maxAttempts)
            {
                _logger.LogWarning(
                    exception,
                    "Kafka broker not ready during topic provisioning attempt {Attempt}/{MaxAttempts}. Retrying in 2 seconds.",
                    attempt,
                    maxAttempts);
            }

            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static bool AllTopicsExist(IAdminClient adminClient)
    {
        var metadata = adminClient.GetMetadata(TimeSpan.FromSeconds(5));
        var knownTopics = metadata.Topics
            .Where(topic => topic.Error.Code == ErrorCode.NoError)
            .Select(topic => topic.Topic)
            .ToHashSet(StringComparer.Ordinal);

        return TopicNames.All(knownTopics.Contains);
    }
}
