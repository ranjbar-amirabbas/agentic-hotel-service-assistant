using HotelGuestAgenticSupportPlatform.Common;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace HotelGuestAgenticSupportPlatform.Realtime;

public sealed class ChatHub : Hub
{
    public async Task JoinSession(Guid chatSessionId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(chatSessionId));
    }

    public async Task LeaveSession(Guid chatSessionId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(chatSessionId));
    }

    public static string GroupName(Guid chatSessionId) => $"chat-session:{chatSessionId}";
}

public interface IRealtimeNotifier
{
    Task NotifySessionAsync(Guid chatSessionId, DemoWorkflowUpdate update, CancellationToken cancellationToken = default);
}

public sealed class SignalRRealtimeNotifier(IHubContext<ChatHub> hubContext) : IRealtimeNotifier
{
    public Task NotifySessionAsync(Guid chatSessionId, DemoWorkflowUpdate update, CancellationToken cancellationToken = default)
        => hubContext.Clients.Group(ChatHub.GroupName(chatSessionId))
            .SendAsync("workflowUpdate", update, cancellationToken);
}

public static class DependencyInjection
{
    public static IServiceCollection AddRealtimeMessaging(this IServiceCollection services)
    {
        services.AddSignalR();
        services.AddSingleton<IRealtimeNotifier, SignalRRealtimeNotifier>();
        return services;
    }
}
