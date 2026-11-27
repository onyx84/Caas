using Microsoft.AspNetCore.Identity;

namespace Caas.Domain.Entities;

public class ApplicationUser : IdentityUser<Guid>
{
    public Guid OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;
}
