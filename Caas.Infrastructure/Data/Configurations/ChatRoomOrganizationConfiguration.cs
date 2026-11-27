using Caas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Caas.Infrastructure.Data.Configurations;

public class ChatRoomOrganizationConfiguration : IEntityTypeConfiguration<ChatRoomOrganization>
{
    public void Configure(EntityTypeBuilder<ChatRoomOrganization> builder)
    {
        builder.ToTable("ChatRoomOrganizations");
        builder.HasKey(x => new { x.ChatRoomId, x.OrganizationId });
        builder.Property(x => x.JoinedAt).HasDefaultValueSql("now()");

        builder.HasOne(x => x.ChatRoom)
            .WithMany(x => x.Organizations)
            .HasForeignKey(x => x.ChatRoomId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Organization)
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.OrganizationId);
    }
}
