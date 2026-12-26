using Lidgren.Network;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Company;

/// <summary>
/// The company membership behind each of the player's character slots, so the lobby can tell
/// which rank jobs are open. Slots in no company are not listed.
/// </summary>
public sealed class MsgCompanyJobAccess : NetMessage
{
    public override MsgGroups MsgGroup => MsgGroups.EntityEvent;

    public Dictionary<int, (string Company, bool Owner, Guid RoleId)> Slots = new();

    public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer)
    {
        var count = buffer.ReadVariableInt32();
        Slots = new Dictionary<int, (string, bool, Guid)>(count);
        for (var i = 0; i < count; i++)
        {
            var slot = buffer.ReadVariableInt32();
            var company = buffer.ReadString();
            var owner = buffer.ReadBoolean();
            Slots[slot] = (company, owner, new Guid(buffer.ReadBytes(16)));
        }
    }

    public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer)
    {
        buffer.WriteVariableInt32(Slots.Count);
        foreach (var (slot, (company, owner, roleId)) in Slots)
        {
            buffer.WriteVariableInt32(slot);
            buffer.Write(company);
            buffer.Write(owner);
            buffer.Write(roleId.ToByteArray());
        }
    }
}
