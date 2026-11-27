using Caas.Domain.Common;

namespace Caas.Domain.Entities;

/// <summary>
/// Grants a user from another organization access to this organization's members as contacts.
/// Removing the grant (soft delete) stops new messages between them; history stays readable.
/// </summary>
public class OrganizationExternalUser : IAuditable, ISoftDeletable
{
    public Guid OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;

    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
