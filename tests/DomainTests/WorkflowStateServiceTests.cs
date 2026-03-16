using FluentAssertions;
using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.Persistence;
using HotelGuestAgenticSupportPlatform.RequestOrchestrationService;
using Microsoft.EntityFrameworkCore;

namespace DomainTests;

public sealed class WorkflowStateServiceTests
{
    [Fact]
    public async Task CreateServiceRequestAsync_PersistsWorkflowStateAndProjection()
    {
        await using var dbContext = CreateDbContext();
        var service = new WorkflowStateService(dbContext);

        var session = await service.GetOrCreateSessionAsync(
            new SendChatMessageRequest(null, null, "Jordan Lee", "504", "Please send fresh towels."),
            CancellationToken.None);

        var guestMessage = await service.AddGuestMessageAsync(session.Id, "Please send fresh towels.", "corr-1");
        var workflow = await service.CreateWorkflowAsync(session.Id, guestMessage.Id, "corr-1");

        var request = await service.CreateServiceRequestAsync(
            session.Id,
            workflow.Id,
            "corr-1",
            ServiceRequestKind.Housekeeping,
            "Fresh towels request",
            "Please send fresh towels.",
            "towels",
            2,
            "504",
            UrgencyLevel.Medium);

        await service.CompleteWorkflowAsync(
            workflow.Id,
            WorkflowStatus.Completed,
            IntentType.HousekeepingRequest,
            AgentActionType.CreateServiceRequest,
            UrgencyLevel.Medium,
            "504",
            "Fresh towels request",
            "Your towels are on the way.");

        var requestView = await service.GetServiceRequestViewAsync(request.Id);
        var demoView = await service.GetDemoExecutionViewAsync(workflow.Id);

        requestView.Should().NotBeNull();
        requestView!.Kind.Should().Be(ServiceRequestKind.Housekeeping);
        requestView.RoomNumber.Should().Be("504");
        requestView.RequestedItem.Should().Be("towels");

        demoView.Should().NotBeNull();
        demoView!.ServiceRequest.Should().NotBeNull();
        demoView.FinalResponse.Should().Be("Your towels are on the way.");
    }

    private static HotelDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<HotelDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new HotelDbContext(options);
    }
}
