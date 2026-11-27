using Caas.Application.Features.Chat.MarkAsRead;
using Caas.Domain.Entities;
using Caas.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Caas.Tests.Chat;

public class MarkRoomAsReadCommandHandlerTests : IAsyncLifetime
{
    private static readonly DateTime Start = new(2026, 1, 15, 9, 0, 0, DateTimeKind.Utc);
    private TestDatabase _db = null!;
    private ChatMessage _early = null!;
    private ChatMessage _late = null!;

    public async Task InitializeAsync()
    {
        _db = await new TestDatabase().SeedSharedRoomAsync();
        _early = MessageAt(Start);
        _late = MessageAt(Start.AddMinutes(5));

        await using var context = _db.CreateContext();
        context.ChatMessages.AddRange(_early, _late);
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Moves_the_read_cursor_to_the_given_message()
    {
        Assert.True(await MarkAsync(_db.AcmeUser, _late.Id));

        Assert.Equal(_late.CreatedAt, await LastReadAtAsync(_db.AcmeUser));
    }

    [Fact]
    public async Task Never_moves_the_read_cursor_backward()
    {
        await MarkAsync(_db.AcmeUser, _late.Id);
        await MarkAsync(_db.AcmeUser, _early.Id);

        Assert.Equal(_late.CreatedAt, await LastReadAtAsync(_db.AcmeUser));
    }

    [Fact]
    public async Task Without_a_message_marks_everything_read_up_to_now()
    {
        Assert.True(await MarkAsync(_db.AcmeUser, upToMessageId: null));

        Assert.Equal(FixedTimeProvider.DefaultNow.UtcDateTime, await LastReadAtAsync(_db.AcmeUser));
    }

    [Fact]
    public async Task Fails_for_non_members_and_unknown_messages()
    {
        var outsider = await _db.AddUserAsync("mallory", _db.Acme);

        Assert.False(await MarkAsync(outsider, _late.Id));
        Assert.False(await MarkAsync(_db.AcmeUser, Guid.NewGuid()));
    }

    private ChatMessage MessageAt(DateTime sentAt) => new()
    {
        Id = Guid.CreateVersion7(),
        ChatRoomId = _db.SharedRoom.Id,
        SenderUserId = _db.GlobexUser.Id,
        SenderOrganizationId = _db.Globex.Id,
        Content = "hello",
        CreatedAt = sentAt
    };

    private async Task<bool> MarkAsync(ApplicationUser user, Guid? upToMessageId)
    {
        await using var context = _db.CreateContext();
        return await new MarkRoomAsReadCommandHandler(context, new FixedTimeProvider())
            .Handle(new MarkRoomAsReadCommand(user.Id, _db.SharedRoom.Id, upToMessageId), CancellationToken.None);
    }

    private async Task<DateTime?> LastReadAtAsync(ApplicationUser user)
    {
        await using var context = _db.CreateContext();
        return await context.ChatRoomMembers
            .Where(m => m.ChatRoomId == _db.SharedRoom.Id && m.UserId == user.Id)
            .Select(m => m.LastReadAt)
            .SingleAsync();
    }
}
