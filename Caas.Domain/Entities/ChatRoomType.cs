namespace Caas.Domain.Entities;

public enum ChatRoomType
{
    /// <summary>A named room with any number of members, possibly spanning organizations.</summary>
    Group = 0,

    /// <summary>A 1:1 conversation between two contacts, created by their first message.</summary>
    Direct = 1
}
