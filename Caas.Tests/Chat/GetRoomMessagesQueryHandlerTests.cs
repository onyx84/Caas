using Caas.Abstractions.Chat;
using Caas.Application.Features.Chat.GetRoomMessages;
using Caas.Domain.Entities;
using Caas.Tests.TestSupport;

namespace Caas.Tests.Chat;

public class GetRoomMessagesQueryHandlerTests : IAsyncLifetime
{
    private static readonly DateTime Start = new(2026, 1, 15, 9, 0, 0, DateTimeKind.Utc);
    private TestDatabase _db = null!;
    private List<ChatMessage> _messages = null!;

    public async Task InitializeAsync()
    {
        _db = await new TestDatabase().SeedSharedRoomAsync();
        _messages = Enumerable.Range(0, 5)
            .Select(i => new ChatMessage
            {
                Id = Guid.CreateVersion7(),
                ChatRoomId = _db.SharedRoom.Id,
                SenderUserId = i % 2 == 0 ? _db.AcmeUser.Id : _db.GlobexUser.Id,
                SenderOrganizationId = i % 2 == 0 ? _db.Acme.Id : _db.Globex.Id,
                Content = $"message {i}",
                CreatedAt = Start.AddSeconds(i)
            })
            .ToList();

        await using var context = _db.CreateContext();
        context.ChatMessages.AddRange(_messages);
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Without_cursor_returns_the_newest_page_oldest_first()
    {
        var page = await QueryAsync(new GetRoomMessagesQuery(_db.AcmeUser.Id, _db.SharedRoom.Id, Limit: 2));

        Assert.Equal(["message 3", "message 4"], page!.Select(m => m.Content));
    }

    [Fact]
    public async Task After_cursor_returns_the_following_messages_for_offline_sync()
    {
        var page = await QueryAsync(new GetRoomMessagesQuery(
            _db.GlobexUser.Id, _db.SharedRoom.Id, AfterMessageId: _messages[1].Id, Limit: 2));

        Assert.Equal(["message 2", "message 3"], page!.Select(m => m.Content));
    }

    [Fact]
    public async Task Before_cursor_returns_the_preceding_messages_for_history()
    {
        var page = await QueryAsync(new GetRoomMessagesQuery(
            _db.AcmeUser.Id, _db.SharedRoom.Id, BeforeMessageId: _messages[3].Id, Limit: 2));

        Assert.Equal(["message 1", "message 2"], page!.Select(m => m.Content));
    }

    [Fact]
    public async Task Messages_carry_the_sender_name_and_organization()
    {
        var page = await QueryAsync(new GetRoomMessagesQuery(_db.AcmeUser.Id, _db.SharedRoom.Id));

        var fromGlobex = page!.First(m => m.SenderUserId == _db.GlobexUser.Id);
        Assert.Equal("bob", fromGlobex.SenderUserName);
        Assert.Equal(_db.Globex.Id, fromGlobex.SenderOrganizationId);
        Assert.Equal(5, page!.Count);
    }

    [Fact]
    public async Task Non_member_gets_nothing()
    {
        var page = await QueryAsync(new GetRoomMessagesQuery(Guid.NewGuid(), _db.SharedRoom.Id));

        Assert.Null(page);
    }

    [Theory]
    [InlineData(null, GetRoomMessagesQuery.DefaultLimit)]
    [InlineData(0, 1)]
    [InlineData(10_000, GetRoomMessagesQuery.MaxLimit)]
    public void Page_size_is_clamped(int? requested, int expected)
    {
        Assert.Equal(expected, new GetRoomMessagesQuery(Guid.Empty, Guid.Empty, Limit: requested).PageSize);
    }

    private async Task<IReadOnlyList<ChatMessageDto>?> QueryAsync(GetRoomMessagesQuery query)
    {
        await using var context = _db.CreateContext();
        return await new GetRoomMessagesQueryHandler(context).Handle(query, CancellationToken.None);
    }
}
