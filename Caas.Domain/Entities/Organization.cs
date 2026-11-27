using Caas.Domain.Common;

namespace Caas.Domain.Entities;

public class Organization : IAuditable, ISoftDeletable
{
    public Guid Id { get; set; }
    public required string Name { get; set; }

    public ICollection<ApplicationUser> Users { get; set; } = [];

    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
