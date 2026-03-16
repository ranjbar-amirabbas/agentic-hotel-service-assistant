using HotelGuestAgenticSupportPlatform.AgentCore;
using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.EventBus;
using HotelGuestAgenticSupportPlatform.KnowledgeService;
using HotelGuestAgenticSupportPlatform.LLM;
using HotelGuestAgenticSupportPlatform.NotificationService;
using HotelGuestAgenticSupportPlatform.Observability;
using HotelGuestAgenticSupportPlatform.Persistence;
using HotelGuestAgenticSupportPlatform.RAG;
using HotelGuestAgenticSupportPlatform.Realtime;
using HotelGuestAgenticSupportPlatform.RequestOrchestrationService;
using HotelGuestAgenticSupportPlatform.ServiceCatalogService;
using HotelGuestAgenticSupportPlatform.VectorStore;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using GuestChatAPI.HostedServices;

var builder = WebApplication.CreateBuilder(args);

builder.AddPlatformObservability();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddPolicy(
        "demo-ui",
        policy => policy
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithOrigins("http://localhost:8081", "http://127.0.0.1:8081"));
});

builder.Services.Configure<DemoOptions>(builder.Configuration.GetSection(DemoOptions.SectionName));
builder.Services.AddHotelPersistence(builder.Configuration);
builder.Services.AddKafkaEventBus(builder.Configuration);
builder.Services.AddPlatformLlm(builder.Configuration);
builder.Services.AddVectorStore(builder.Configuration);
builder.Services.AddPlatformRag();
builder.Services.AddKnowledgeServices();
builder.Services.AddCatalogServices();
builder.Services.AddRequestOrchestration();
builder.Services.AddAgentCore();
builder.Services.AddRealtimeMessaging();
builder.Services.AddNotificationServices();
builder.Services.AddHostedService<WorkflowConsumerService>();
builder.Services.AddHostedService<NotificationConsumerService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UsePlatformObservability();
app.UseCors("demo-ui");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

var demoOptions = app.Services.GetRequiredService<IOptions<DemoOptions>>().Value;
if (demoOptions.SeedOnStartup)
{
    await app.Services.InitializeHotelDatabaseAsync();
}

app.MapHealthChecks("/health");
app.MapHub<ChatHub>("/hubs/guest-chat");

var api = app.MapGroup("/api");

api.MapPost(
        "/chat/message",
        async Task<Results<Accepted<ChatMessageAcceptedResponse>, ValidationProblem>> (
            [FromBody] SendChatMessageRequest request,
            IWorkflowStateService workflowStateService,
            IEventBus eventBus,
            IRealtimeNotifier realtimeNotifier,
            CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(request.Message))
            {
                return TypedResults.ValidationProblem(
                    new Dictionary<string, string[]>
                    {
                        ["message"] = ["Message is required."]
                    });
            }

            var session = await workflowStateService.GetOrCreateSessionAsync(request, cancellationToken);
            var correlationId = Guid.NewGuid().ToString("N");
            var guestMessage = await workflowStateService.AddGuestMessageAsync(session.Id, request.Message, correlationId, cancellationToken);

            var integrationEvent = IntegrationEventFactory.Create(
                EventTypes.GuestMessageReceived,
                correlationId,
                session.Id,
                session.GuestId,
                request.RoomNumber ?? session.RoomNumber,
                new GuestMessageReceivedPayload(
                    guestMessage.Id,
                    request.GuestName,
                    request.Message,
                    request.RoomNumber ?? session.RoomNumber));

            await eventBus.PublishAsync(KafkaTopics.GuestChatEvents, integrationEvent, cancellationToken);
            await workflowStateService.LogEventAsync(integrationEvent, KafkaTopics.GuestChatEvents, cancellationToken);

            await realtimeNotifier.NotifySessionAsync(
                session.Id,
                new DemoWorkflowUpdate(
                    session.Id,
                    null,
                    correlationId,
                    EventTypes.GuestMessageReceived,
                    "Guest message received",
                    request.Message,
                    new ChatMessageView(guestMessage.Id, guestMessage.AuthorRole, guestMessage.Content, guestMessage.CorrelationId, guestMessage.SentAtUtc),
                    DateTime.UtcNow),
                cancellationToken);

            return TypedResults.Accepted(
                $"/api/chat/session/{session.Id}",
                new ChatMessageAcceptedResponse(session.Id, guestMessage.Id, correlationId, DateTime.UtcNow));
        })
    .WithName("SendGuestMessage")
    .WithSummary("Send a guest message and publish the workflow event.");

api.MapGet(
        "/chat/session/{id:guid}",
        async Task<Results<Ok<ChatSessionView>, NotFound>> (
            Guid id,
            IWorkflowStateService workflowStateService,
            CancellationToken cancellationToken) =>
        {
            var session = await workflowStateService.GetChatSessionViewAsync(id, cancellationToken);
            return session is null ? TypedResults.NotFound() : TypedResults.Ok(session);
        })
    .WithName("GetChatSession");

api.MapGet(
        "/workflow/task/{id:guid}",
        async Task<Results<Ok<WorkflowExecutionSummaryView>, NotFound>> (
            Guid id,
            IWorkflowStateService workflowStateService,
            CancellationToken cancellationToken) =>
        {
            var workflow = await workflowStateService.GetWorkflowViewAsync(id, cancellationToken);
            return workflow is null ? TypedResults.NotFound() : TypedResults.Ok(workflow);
        })
    .WithName("GetWorkflowExecution");

api.MapGet(
        "/service-requests/{id:guid}",
        async Task<Results<Ok<ServiceRequestView>, NotFound>> (
            Guid id,
            IWorkflowStateService workflowStateService,
            CancellationToken cancellationToken) =>
        {
            var request = await workflowStateService.GetServiceRequestViewAsync(id, cancellationToken);
            return request is null ? TypedResults.NotFound() : TypedResults.Ok(request);
        })
    .WithName("GetServiceRequest");

api.MapGet(
        "/demo/execution/{taskId:guid}",
        async Task<Results<Ok<DemoExecutionView>, NotFound>> (
            Guid taskId,
            IWorkflowStateService workflowStateService,
            CancellationToken cancellationToken) =>
        {
            var demo = await workflowStateService.GetDemoExecutionViewAsync(taskId, cancellationToken);
            return demo is null ? TypedResults.NotFound() : TypedResults.Ok(demo);
        })
    .WithName("GetDemoExecution");

api.MapGet(
        "/knowledge/search",
        async Task<Ok<KnowledgeSearchResponse>> (
            [FromQuery] string q,
            IKnowledgeService knowledgeService,
            CancellationToken cancellationToken) =>
        {
            var results = await knowledgeService.SearchAsync(q, 6, cancellationToken);
            return TypedResults.Ok(new KnowledgeSearchResponse(q, results));
        })
    .WithName("SearchKnowledge");

api.MapGet(
        "/catalog/services",
        async Task<Ok<IReadOnlyList<CatalogServiceView>>> (
            IServiceCatalogQueries catalogQueries,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await catalogQueries.GetServicesAsync(cancellationToken)))
    .WithName("GetCatalogServices");

api.MapGet(
        "/catalog/menu",
        async Task<Ok<IReadOnlyList<MenuItemView>>> (
            IServiceCatalogQueries catalogQueries,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await catalogQueries.GetMenuAsync(cancellationToken)))
    .WithName("GetCatalogMenu");

app.Run();

public partial class Program;
