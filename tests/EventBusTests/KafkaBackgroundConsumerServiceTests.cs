using FluentAssertions;
using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.EventBus;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EventBusTests;

public sealed class KafkaBackgroundConsumerServiceTests
{
    [Fact]
    public async Task PublishDeadLetterAsync_SendsDeadLetterEventToExpectedTopic()
    {
        var fakeEventBus = new FakeEventBus();
        var service = new TestConsumer(fakeEventBus);

        var originalEvent = IntegrationEventFactory.Create(
            EventTypes.GuestMessageReceived,
            "corr-1",
            Guid.NewGuid(),
            null,
            "504",
            new GuestMessageReceivedPayload(Guid.NewGuid(), "Jordan Lee", "The AC is not working.", "504"));

        await service.PublishDeadLetterForTestAsync(originalEvent, "test-group", new InvalidOperationException("boom"));

        fakeEventBus.Published.Should().ContainSingle();
        fakeEventBus.Published[0].topic.Should().Be(KafkaTopics.DeadLetterEvents);
        fakeEventBus.Published[0].integrationEvent.EventType.Should().Be(EventTypes.DeadLetterPublished);
    }

    private sealed class TestConsumer(IEventBus eventBus)
        : KafkaBackgroundConsumerService(
            Options.Create(new KafkaOptions { BootstrapServers = "localhost:19092", ConsumerGroupPrefix = "tests" }),
            eventBus,
            NullLogger<TestConsumer>.Instance)
    {
        protected override string Topic => KafkaTopics.GuestChatEvents;
        protected override string ConsumerGroupSuffix => "unit";

        public Task PublishDeadLetterForTestAsync(IntegrationEvent integrationEvent, string consumerGroup, Exception exception)
            => PublishDeadLetterAsync(integrationEvent, consumerGroup, exception, CancellationToken.None);

        protected override Task HandleEventAsync(IntegrationEvent integrationEvent, string consumerGroup, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private sealed class FakeEventBus : IEventBus
    {
        public List<(string topic, IntegrationEvent integrationEvent)> Published { get; } = [];

        public Task PublishAsync(string topic, IntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
        {
            Published.Add((topic, integrationEvent));
            return Task.CompletedTask;
        }
    }
}
