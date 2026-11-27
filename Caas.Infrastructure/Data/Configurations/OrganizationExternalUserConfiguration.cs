using Caas.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Caas.Infrastructure.Data.Configurations;

public class OrganizationExternalUserConfiguration : IEntityTypeConfiguration<OrganizationExternalUser>
{
    public void Configure(EntityTypeBuilder<OrganizationExternalUser> builder)
    {
        builder.ToTable("OrganizationExternalUsers");
        builder.HasKey(x => new { x.OrganizationId, x.UserId });

        builder.HasOne(x => x.Organization)
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.UserId);
        builder.HasQueryFilter(x => x.DeletedAt == null);
    }
}
