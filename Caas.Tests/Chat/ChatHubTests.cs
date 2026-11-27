using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Caas.Abstractions.Chat;
using Caas.Api.Features.Chat;
using Caas.Application.Features.Chat.SendMessage;
using Caas.Infrastructure.Data.Seeding;
using Caas.Tests.TestSupport;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

namespace Caas.Tests.Chat;

/// <summary>End-to-end over the real hub: send → persist → deliver, plus offline sync and history.</summary>
public class ChatHubTests : IAsyncLifetime
{
    private static readonly Guid RoomId = SeedData.SharedRoom.Id;
    private static readonly TimeSpan DeliveryTimeout = TimeSpan.FromSeconds(5);

    private readonly CaasApiFactory _factory = new();
    private readonly List<HubConnection> _connections = [];

    public async Task InitializeAsync()
    {
        _factory.CreateClient().Dispose(); // starts the in-process server
        await _factory.SeedDevelopmentDataAsync();
    }

    public async Task DisposeAsync()
    {
        foreach (var connection in _connections)
            await connection.DisposeAsync();

        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task Message_reaches_online_members_of_the_other_organization_in_real_time()
    {
        var alice = await ConnectAsync("alice");
        var carol = await ConnectAsync("carol");
        var received = NextMessage(carol);

        var result = await SendAsync(alice, "hello Globex");

        Assert.True(result.IsAccepted);
        var message = await received.WaitAsync(DeliveryTimeout);
        Assert.Equal(result.MessageId, message.MessageId);
        Assert.Equal("hello Globex", message.Content);
        Assert.Equal("alice", message.SenderUserName);
        Assert.Equal(SeedData.Acme.Id, message.SenderOrganizationId);
    }

    [Fact]
    public async Task First_direct_message_reaches_a_recipient_who_was_already_online()
    {
        var alice = await ConnectAsync("alice");
        var bob = await ConnectAsync("bob"); // connected before the direct room exists
        var received = NextMessage(bob);

        var result = await alice.InvokeAsync<SendChatMessageResult>(nameof(ChatHub.SendDirectMessage), SeedData.Bob.Id, "hi bob");

        Assert.True(result.IsAccepted, result.Error);
        var message = await received.WaitAsync(DeliveryTimeout);
        Assert.Equal(result.ChatRoomId, message.ChatRoomId);
        Assert.Equal("hi bob", message.Content);
    }

    [Fact]
    public async Task Offline_member_catches_up_with_sync_after_connecting()
    {
        var alice = await ConnectAsync("alice");
        var first = await SendAsync(alice, "first");
        await SendAsync(alice, "second");

        var carol = await ConnectAsync("carol");
        var everything = await SyncAsync(carol, afterMessageId: null);
        var sinceFirst = await SyncAsync(carol, afterMessageId: first.MessageId);

        Assert.Equal(["first", "second"], everything.Select(m => m.Content));
        Assert.Equal(["second"], sinceFirst.Select(m => m.Content));
    }

    [Fact]
    public async Task Invalid_message_is_rejected_with_a_reason()
    {
        var alice = await ConnectAsync("alice");

        var result = await SendAsync(alice, "   ");

        Assert.False(result.IsAccepted);
        Assert.Equal("content is required.", result.Error);
    }

    [Fact]
    public async Task Non_member_cannot_sync_a_room()
    {
        await _factory.CreateUserAsync("mallory", "Initech");
        var mallory = await ConnectAsync("mallory");

        var error = await Assert.ThrowsAsync<HubException>(() => SyncAsync(mallory, afterMessageId: null));
        Assert.Contains("Chat room not found", error.Message);
    }

    [Fact]
    public async Task Connecting_without_a_token_is_refused()
    {
        var anonymous = _factory.CreateChatConnection(accessToken: null);
        _connections.Add(anonymous);

        await Assert.ThrowsAnyAsync<Exception>(() => anonymous.StartAsync());
    }

    [Fact]
    public async Task History_endpoint_returns_messages_to_members_only()
    {
        var alice = await ConnectAsync("alice");
        await SendAsync(alice, "for the record");
        await _factory.CreateUserAsync("mallory", "Initech");

        var memberResponse = await GetHistoryAsync("carol");
        var outsiderResponse = await GetHistoryAsync("mallory");

        Assert.Equal(HttpStatusCode.OK, memberResponse.StatusCode);
        var history = await memberResponse.Content.ReadFromJsonAsync<List<ChatMessageDto>>();
        Assert.Equal(["for the record"], history!.Select(m => m.Content));
        Assert.Equal(HttpStatusCode.NotFound, outsiderResponse.StatusCode);
    }

    private async Task<HubConnection> ConnectAsync(string userName)
    {
        var tokens = await _factory.LoginAsync(userName);
        var connection = _factory.CreateChatConnection(tokens.AccessToken);
        _connections.Add(connection);
        await connection.StartAsync();
        return connection;
    }

    private static Task<SendChatMessageResult> SendAsync(HubConnection connection, string content) =>
        connection.InvokeAsync<SendChatMessageResult>(nameof(ChatHub.SendMessage), RoomId, content);

    private static Task<List<ChatMessageDto>> SyncAsync(HubConnection connection, Guid? afterMessageId) =>
        connection.InvokeAsync<List<ChatMessageDto>>(nameof(ChatHub.SyncMessages), RoomId, afterMessageId);

    private static Task<ChatMessageDto> NextMessage(HubConnection connection)
    {
        var received = new TaskCompletionSource<ChatMessageDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<ChatMessageDto>(nameof(IChatClient.MessageReceived), message => received.TrySetResult(message));
        return received.Task;
    }

    private async Task<HttpResponseMessage> GetHistoryAsync(string userName)
    {
        var tokens = await _factory.LoginAsync(userName);
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(tokens.TokenType, tokens.AccessToken);
        return await client.GetAsync($"/api/rooms/{RoomId}/messages");
    }
}
