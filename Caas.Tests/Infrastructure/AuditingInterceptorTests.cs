using Caas.Domain.Entities;
using Caas.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace Caas.Tests.Infrastructure;

public class AuditingInterceptorTests
{
    private readonly FixedTimeProvider _clock = new();
    private readonly TestDatabase _db;

    public AuditingInterceptorTests()
    {
        _db = new TestDatabase(_clock);
    }

    [Fact]
    public async Task Stamps_created_at_on_insert_and_updated_at_on_change()
    {
        var room = await AddRoomAsync();
        _clock.Now = _clock.Now.AddMinutes(5);

        await using (var context = _db.CreateContext())
        {
            var tracked = await context.ChatRooms.SingleAsync(x => x.Id == room.Id);
            tracked.Name = "Renamed";
            await context.SaveChangesAsync();
        }

        await using var verify = _db.CreateContext();
        var stored = await verify.ChatRooms.SingleAsync(x => x.Id == room.Id);
        Assert.Equal(FixedTimeProvider.DefaultNow.UtcDateTime, stored.CreatedAt);
        Assert.Equal(_clock.Now.UtcDateTime, stored.UpdatedAt);
    }

    [Fact]
    public async Task Converts_delete_into_soft_delete_hidden_by_query_filter()
    {
        var room = await AddRoomAsync();

        await using (var context = _db.CreateContext())
        {
            context.ChatRooms.Remove(await context.ChatRooms.SingleAsync(x => x.Id == room.Id));
            await context.SaveChangesAsync();
        }

        await using var verify = _db.CreateContext();
        Assert.Empty(verify.ChatRooms);
        var softDeleted = await verify.ChatRooms.IgnoreQueryFilters().SingleAsync(x => x.Id == room.Id);
        Assert.Equal(_clock.Now.UtcDateTime, softDeleted.DeletedAt);
    }

    private async Task<ChatRoom> AddRoomAsync()
    {
        var room = new ChatRoom { Id = Guid.NewGuid(), Name = "General" };
        await using var context = _db.CreateContext();
        context.ChatRooms.Add(room);
        await context.SaveChangesAsync();
        return room;
    }
}
