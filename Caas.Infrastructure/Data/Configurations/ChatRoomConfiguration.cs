using Caas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Caas.Infrastructure.Data.Configurations;

public class ChatRoomConfiguration : IEntityTypeConfiguration<ChatRoom>
{
    public void Configure(EntityTypeBuilder<ChatRoom> builder)
    {
        builder.ToTable("ChatRooms");
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Name).HasMaxLength(ChatRoom.MaxNameLength);
        builder.Property(x => x.DirectKey).HasMaxLength(ChatRoom.DirectKeyLength);

        // Guarantees one direct room per pair, even when both users send their first message at once.
        builder.HasIndex(x => x.DirectKey).IsUnique();

        builder.HasQueryFilter(x => x.DeletedAt == null);
    }
}
