namespace Caas.Domain.Common;

public interface IArchivable
{
    DateTime? ArchivedAt { get; set; }
    Guid? ArchivedBy { get; set; }
}
