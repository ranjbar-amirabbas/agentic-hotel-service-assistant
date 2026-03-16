using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HotelGuestAgenticSupportPlatform.Common;
using HotelGuestAgenticSupportPlatform.EventBus;
using HotelGuestAgenticSupportPlatform.Persistence;
using HotelGuestAgenticSupportPlatform.Realtime;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace ApiTests;

public sealed class ChatApiTests : IClassFixture<HotelApiFactory>
{
    private readonly HttpClient _client;

    public ChatApiTests(HotelApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostChatMessage_ReturnsAcceptedAndPersistsChatSession()
    {
        var request = new SendChatMessageRequest(null, null, "Jordan Lee", "504", "Please send fresh towels to room 504.");

        var response = await _client.PostAsJsonAsync("/api/chat/message", request);
        var accepted = await response.Content.ReadFromJsonAsync<ChatMessageAcceptedResponse>();

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        accepted.Should().NotBeNull();

        var sessionResponse = await _client.GetAsync($"/api/chat/session/{accepted!.ChatSessionId}");
        var session = await sessionResponse.Content.ReadFromJsonAsync<ChatSessionView>();

        sessionResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        session.Should().NotBeNull();
        session!.Messages.Should().ContainSingle(x => x.AuthorRole == MessageAuthorRole.Guest);
        session.RoomNumber.Should().Be("504");
    }

    [Fact]
    public async Task GetCatalogMenu_ReturnsSeededMenuItems()
    {
        var response = await _client.GetAsync("/api/catalog/menu");
        var menuItems = await response.Content.ReadFromJsonAsync<List<MenuItemView>>();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        menuItems.Should().NotBeNullOrEmpty();
        menuItems!.Should().Contain(item => item.Name == "Grilled Salmon");
    }
}

public sealed class HotelApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configurationBuilder) =>
        {
            configurationBuilder.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["DatabaseProvider"] = "InMemory",
                    ["ConnectionStrings:InMemory"] = $"hotel-api-tests-{Guid.NewGuid():N}",
                    ["Demo:SeedOnStartup"] = "true"
                });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IEventBus>();
            services.RemoveAll<IRealtimeNotifier>();

            services.AddSingleton<IEventBus, FakeEventBus>();
            services.AddSingleton<IRealtimeNotifier, FakeRealtimeNotifier>();
        });
    }

    private sealed class FakeEventBus : IEventBus
    {
        public Task PublishAsync(string topic, IntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class FakeRealtimeNotifier : IRealtimeNotifier
    {
        public Task NotifySessionAsync(Guid chatSessionId, DemoWorkflowUpdate update, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
