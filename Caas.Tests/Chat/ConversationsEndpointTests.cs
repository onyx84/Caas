using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Caas.Api.Features.Chat;
using Caas.Application.Features.Chat;
using Caas.Application.Features.Chat.GetConversations;
using Caas.Application.Features.Chat.SendMessage;
using Caas.Domain.Entities;
using Caas.Infrastructure.Data;
using Caas.Infrastructure.Data.Seeding;
using Caas.Tests.TestSupport;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Caas.Tests.Chat;

/// <summary>The external-contact lifecycle over the real API, with the dev seed (carol is an external user of Acme).</summary>
public class ConversationsEndpointTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly CaasApiFactory _factory = new();
    private HubConnection _carol = null!;

    public async Task InitializeAsync()
    {
        _factory.CreateClient().Dispose();
        await _factory.SeedDevelopmentDataAsync();
        _carol = _factory.CreateChatConnection((await _factory.LoginAsync("carol")).AccessToken);
        await _carol.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _carol.DisposeAsync();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task Lists_colleagues_external_contacts_and_group_rooms()
    {
        var conversations = await GetConversationsAsync("alice");

        Assert.Contains(conversations, c => c is { Type: ChatRoomType.Direct, RoomId: null } && c.Users.Single().Name == "bob");
        Assert.Contains(conversations, c => c is { Type: ChatRoomType.Direct, RoomId: null } && c.Users.Single().Name == "carol");
        Assert.Contains(conversations, c => c.Type == ChatRoomType.Group && c.RoomId == SeedData.SharedRoom.Id);
    }

    [Fact]
    public async Task External_contact_lifecycle_unread_read_then_revoked()
    {
        var sent = await SendDirectAsync(_carol, SeedData.Alice.Id, "hello from Globex");
        Assert.True(sent.IsAccepted, sent.Error);

        var withCarol = CarolFor(await GetConversationsAsync("alice"));
        Assert.Equal(sent.ChatRoomId, withCarol.RoomId);
        Assert.Equal(1, withCarol.UnreadMessageCount);

        var read = await PostAsync("alice", $"/api/rooms/{sent.ChatRoomId}/read", new { messageId = sent.MessageId });
        Assert.Equal(HttpStatusCode.NoContent, read.StatusCode);
        Assert.Equal(0, CarolFor(await GetConversationsAsync("alice")).UnreadMessageCount);

        await RevokeCarolAtAcmeAsync();

        var afterRevoke = await SendDirectAsync(_carol, SeedData.Alice.Id, "still there?");
        Assert.Equal(ChatAccessRules.UserUnreachable, afterRevoke.Error);
        var archived = CarolFor(await GetConversationsAsync("alice"));
        Assert.True(archived.IsArchived);
        Assert.Equal(sent.ChatRoomId, archived.RoomId);
    }

    private static ConversationDto CarolFor(IEnumerable<ConversationDto> conversations) =>
        Assert.Single(conversations, c => c.Type == ChatRoomType.Direct && c.Users.Single().UserId == SeedData.Carol.Id);

    private static Task<SendChatMessageResult> SendDirectAsync(HubConnection connection, Guid recipientId, string content) =>
        connection.InvokeAsync<SendChatMessageResult>(nameof(ChatHub.SendDirectMessage), recipientId, content);

    private async Task<List<ConversationDto>> GetConversationsAsync(string userName)
    {
        using var client = await AuthorizedClientAsync(userName);
        var response = await client.GetAsync("/api/conversations");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<List<ConversationDto>>(Json))!;
    }

    private async Task<HttpResponseMessage> PostAsync(string userName, string path, object body)
    {
        using var client = await AuthorizedClientAsync(userName);
        return await client.PostAsJsonAsync(path, body);
    }

    private async Task<HttpClient> AuthorizedClientAsync(string userName)
    {
        var tokens = await _factory.LoginAsync(userName);
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(tokens.TokenType, tokens.AccessToken);
        return client;
    }

    private async Task RevokeCarolAtAcmeAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.OrganizationExternalUsers.Remove(await db.OrganizationExternalUsers.SingleAsync(
            g => g.OrganizationId == SeedData.Acme.Id && g.UserId == SeedData.Carol.Id));
        await db.SaveChangesAsync();
    }
}
