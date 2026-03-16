using FluentAssertions;
using HotelGuestAgenticSupportPlatform.AgentCore;
using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.EventBus;
using HotelGuestAgenticSupportPlatform.KnowledgeService;
using HotelGuestAgenticSupportPlatform.LLM;
using HotelGuestAgenticSupportPlatform.Persistence;
using HotelGuestAgenticSupportPlatform.RequestOrchestrationService;
using HotelGuestAgenticSupportPlatform.ServiceCatalogService;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentCoreTests;

public sealed class AgentWorkflowOrchestratorTests
{
    [Fact]
    public async Task ProcessGuestMessageAsync_CreatesHousekeepingRequest_ForTowelRequest()
    {
        await using var dbContext = CreateDbContext();
        var stateService = new WorkflowStateService(dbContext);
        var fakeEventBus = new FakeEventBus();

        var session = await stateService.GetOrCreateSessionAsync(
            new SendChatMessageRequest(null, null, "Jordan Lee", "504", "Please send fresh towels to room 504."),
            CancellationToken.None);

        var message = await stateService.AddGuestMessageAsync(session.Id, "Please send fresh towels to room 504.", "corr-1");
        var orchestrator = CreateOrchestrator(stateService, fakeEventBus);

        var integrationEvent = IntegrationEventFactory.Create(
            EventTypes.GuestMessageReceived,
            "corr-1",
            session.Id,
            session.GuestId,
            "504",
            new GuestMessageReceivedPayload(message.Id, "Jordan Lee", "Please send fresh towels to room 504.", "504"));

        var result = await orchestrator.ProcessGuestMessageAsync(integrationEvent, CancellationToken.None);

        result.Action.Should().Be(AgentActionType.CreateServiceRequest);
        result.Intent.Should().Be(IntentType.HousekeepingRequest);
        result.RoomNumber.Should().Be("504");
        result.ServiceRequestId.Should().NotBeNull();
        fakeEventBus.Published.Should().Contain(x => x.integrationEvent.EventType == EventTypes.HousekeepingRequestCreated);
    }

    [Fact]
    public async Task ProcessGuestMessageAsync_AsksForRoomNumber_WhenRequestNeedsFulfillment()
    {
        await using var dbContext = CreateDbContext();
        var stateService = new WorkflowStateService(dbContext);
        var fakeEventBus = new FakeEventBus();

        var session = await stateService.GetOrCreateSessionAsync(
            new SendChatMessageRequest(null, null, "Jordan Lee", null, "The AC is not working."),
            CancellationToken.None);

        var message = await stateService.AddGuestMessageAsync(session.Id, "The AC is not working.", "corr-2");
        var orchestrator = CreateOrchestrator(stateService, fakeEventBus);

        var integrationEvent = IntegrationEventFactory.Create(
            EventTypes.GuestMessageReceived,
            "corr-2",
            session.Id,
            session.GuestId,
            null,
            new GuestMessageReceivedPayload(message.Id, "Jordan Lee", "The AC is not working.", null));

        var result = await orchestrator.ProcessGuestMessageAsync(integrationEvent, CancellationToken.None);

        result.Action.Should().Be(AgentActionType.AskClarification);
        result.ServiceRequestId.Should().BeNull();
        result.FinalResponse.Should().Contain("room number");
    }

    [Fact]
    public async Task ProcessGuestMessageAsync_ReturnsRicherMenuResponse_ForDinnerQuestion()
    {
        await using var dbContext = CreateDbContext();
        var stateService = new WorkflowStateService(dbContext);
        var fakeEventBus = new FakeEventBus();

        var session = await stateService.GetOrCreateSessionAsync(
            new SendChatMessageRequest(null, null, "Jordan Lee", "504", "Can you show me the dinner menu?"),
            CancellationToken.None);

        var message = await stateService.AddGuestMessageAsync(session.Id, "Can you show me the dinner menu?", "corr-3");
        var orchestrator = CreateOrchestrator(stateService, fakeEventBus);

        var integrationEvent = IntegrationEventFactory.Create(
            EventTypes.GuestMessageReceived,
            "corr-3",
            session.Id,
            session.GuestId,
            "504",
            new GuestMessageReceivedPayload(message.Id, "Jordan Lee", "Can you show me the dinner menu?", "504"));

        var result = await orchestrator.ProcessGuestMessageAsync(integrationEvent, CancellationToken.None);

        result.Intent.Should().Be(IntentType.MenuQuestion);
        result.FinalResponse.Should().Contain("Grilled Salmon");
        result.FinalResponse.Should().Contain("Margherita Pizza");
        result.FinalResponse.Should().Contain("11:00 AM to 10:00 PM");
        result.FinalResponse.Should().NotContain("Classic Breakfast");
        result.FinalResponse.Should().NotContain("Avocado Toast");
        result.FinalResponse.Should().NotContain("Breakfast");
    }

    [Fact]
    public async Task ProcessGuestMessageAsync_UsesRequestedQuantity_NotRoomNumber_ForHousekeepingReply()
    {
        await using var dbContext = CreateDbContext();
        var stateService = new WorkflowStateService(dbContext);
        var fakeEventBus = new FakeEventBus();

        var session = await stateService.GetOrCreateSessionAsync(
            new SendChatMessageRequest(null, null, "Jordan Lee", "504", "Please send two extra pillows to room 504."),
            CancellationToken.None);

        var message = await stateService.AddGuestMessageAsync(session.Id, "Please send two extra pillows to room 504.", "corr-4");
        var orchestrator = CreateOrchestrator(stateService, fakeEventBus);

        var integrationEvent = IntegrationEventFactory.Create(
            EventTypes.GuestMessageReceived,
            "corr-4",
            session.Id,
            session.GuestId,
            "504",
            new GuestMessageReceivedPayload(message.Id, "Jordan Lee", "Please send two extra pillows to room 504.", "504"));

        var result = await orchestrator.ProcessGuestMessageAsync(integrationEvent, CancellationToken.None);

        result.FinalResponse.Should().Contain("2 pillows");
        result.FinalResponse.Should().NotContain("504 pillows");
    }

    [Fact]
    public async Task ProcessGuestMessageAsync_ReturnsServiceOverview_ForBroadServiceQuestion()
    {
        await using var dbContext = CreateDbContext();
        var stateService = new WorkflowStateService(dbContext);
        var fakeEventBus = new FakeEventBus();

        var session = await stateService.GetOrCreateSessionAsync(
            new SendChatMessageRequest(null, null, "Jordan Lee", "504", "What services do you offer?"),
            CancellationToken.None);

        var message = await stateService.AddGuestMessageAsync(session.Id, "What services do you offer?", "corr-5");
        var orchestrator = CreateOrchestrator(stateService, fakeEventBus);

        var integrationEvent = IntegrationEventFactory.Create(
            EventTypes.GuestMessageReceived,
            "corr-5",
            session.Id,
            session.GuestId,
            "504",
            new GuestMessageReceivedPayload(message.Id, "Jordan Lee", "What services do you offer?", "504"));

        var result = await orchestrator.ProcessGuestMessageAsync(integrationEvent, CancellationToken.None);

        result.FinalResponse.Should().Contain("Housekeeping");
        result.FinalResponse.Should().Contain("Maintenance");
        result.FinalResponse.Should().Contain("Tell me which service you want");
    }

    private static AgentWorkflowOrchestrator CreateOrchestrator(IWorkflowStateService stateService, FakeEventBus fakeEventBus)
        => new(
            stateService,
            new FakeKnowledgeService(),
            new FakeCatalogQueries(),
            new ThrowingLlmClient(),
            fakeEventBus,
            NullLogger<AgentWorkflowOrchestrator>.Instance);

    private static HotelDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<HotelDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new HotelDbContext(options);
    }

    private sealed class FakeKnowledgeService : IKnowledgeService
    {
        public Task<IReadOnlyList<KnowledgeSnippet>> SearchAsync(string query, int limit, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<KnowledgeSnippet>>(
                [
                    new KnowledgeSnippet("faq-1", "Housekeeping Guide", "docs/hotel-knowledge/housekeeping-guide.md", "Housekeeping requests should capture room number and requested item.", 0.92d, ["housekeeping"])
                ]);

        public Task<int> IngestDirectoryAsync(string directoryPath, CancellationToken cancellationToken = default)
            => Task.FromResult(0);
    }

    private sealed class FakeCatalogQueries : IServiceCatalogQueries
    {
        public Task<IReadOnlyList<CatalogServiceView>> GetServicesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<CatalogServiceView>>(
                [
                    new CatalogServiceView(Guid.NewGuid(), "Housekeeping", "TOWELS", "Fresh towels", "Fresh towels delivery to room.", true, true, "24/7"),
                    new CatalogServiceView(Guid.NewGuid(), "Housekeeping", "PILLOWS", "Extra pillows", "Provide extra pillows.", true, true, "24/7"),
                    new CatalogServiceView(Guid.NewGuid(), "Maintenance", "AC", "Air conditioning support", "Investigate room AC issues.", true, true, "24/7"),
                    new CatalogServiceView(Guid.NewGuid(), "Food & Beverage", "MENU", "Room service menu", "Provide room service menu details.", false, true, "11:00 - 22:00"),
                    new CatalogServiceView(Guid.NewGuid(), "Food & Beverage", "BREAKFAST", "Breakfast information", "Provide breakfast hours and options.", false, true, "06:30 - 10:30"),
                    new CatalogServiceView(Guid.NewGuid(), "Front Desk", "LATECHECKOUT", "Late checkout request", "Submit late checkout request.", true, true, "Subject to availability")
                ]);

        public Task<IReadOnlyList<MenuItemView>> GetMenuAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<MenuItemView>>(
                [
                    new MenuItemView(Guid.NewGuid(), "Dinner", "Grilled Salmon", "Salmon with vegetables.", 29m, true),
                    new MenuItemView(Guid.NewGuid(), "Dinner", "Margherita Pizza", "Fresh mozzarella, basil, tomato.", 21m, true),
                    new MenuItemView(Guid.NewGuid(), "Dinner", "Caesar Salad", "Romaine, parmesan, croutons.", 16m, true)
                ]);

        public Task<IReadOnlyList<MenuItemView>> SearchMenuAsync(string query, CancellationToken cancellationToken = default)
            => GetMenuAsync(cancellationToken);

        public Task<IReadOnlyList<CatalogServiceView>> SearchServicesAsync(string query, CancellationToken cancellationToken = default)
            => GetServicesAsync(cancellationToken);
    }

    private sealed class ThrowingLlmClient : ILlmClient
    {
        public Task<string> CompleteAsync(string systemPrompt, string userPrompt, bool expectJson, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("LLM disabled for test.");

        public Task<IReadOnlyList<float>> CreateEmbeddingAsync(string input, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Embeddings not required for this test.");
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
