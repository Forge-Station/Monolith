using Lidgren.Network;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Shared._Forge.Company;

public enum CompanyLobbyAction : byte
{
    Refresh,
    /// <summary>The leader's public word about the company, shown in every player's catalog.</summary>
    SetPublicText,
    SetRecruiting,
    Invite,
    AcceptInvite,
    DeclineInvite,
    CancelInvite,
    /// <summary>Give <see cref="MsgCompanyLobbyRequest.TargetId"/>'s character a role.</summary>
    AssignRole,
    CreateRole,
    UpdateRole,
    DeleteRole,
    Kick,
    /// <summary>Join the open company named in <see cref="MsgCompanyLobbyRequest.Text"/>.</summary>
    Join,
    Leave,
}

/// <summary>
/// What the lobby's company tab asks of the server. Everything works on the selected character, the same way the
/// company PDA does, but needs no body: nothing here touches money, the vault or items.
/// </summary>
public sealed class MsgCompanyLobbyRequest : NetMessage
{
    public override MsgGroups MsgGroup => MsgGroups.Command;

    public CompanyLobbyAction Action;
    public string Text = string.Empty;
    public bool Flag;
    public Guid InviteId;
    /// <summary>The member a role or kick action is about.</summary>
    public Guid TargetId;
    public int TargetSlot;
    public Guid RoleId;
    public CompanyPermission Permissions;
    public CompanyAccessTier Tier;

    public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer)
    {
        Action = (CompanyLobbyAction) buffer.ReadByte();
        Text = buffer.ReadString();
        Flag = buffer.ReadBoolean();
        InviteId = new Guid(buffer.ReadBytes(16));
        TargetId = new Guid(buffer.ReadBytes(16));
        TargetSlot = buffer.ReadVariableInt32();
        RoleId = new Guid(buffer.ReadBytes(16));
        Permissions = (CompanyPermission) buffer.ReadInt64();
        Tier = (CompanyAccessTier) buffer.ReadByte();
    }

    public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer)
    {
        buffer.Write((byte) Action);
        buffer.Write(Text);
        buffer.Write(Flag);
        buffer.Write(InviteId.ToByteArray());
        buffer.Write(TargetId.ToByteArray());
        buffer.WriteVariableInt32(TargetSlot);
        buffer.Write(RoleId.ToByteArray());
        buffer.Write((long) Permissions);
        buffer.Write((byte) Tier);
    }
}

public sealed class CompanyLobbyInvite
{
    public Guid Id;
    public string CompanyId = string.Empty;
    public string CompanyName = string.Empty;
    /// <summary>Incoming: who invited us. Outgoing: who our company invited.</summary>
    public string OtherName = string.Empty;
    public bool Incoming;
}

public sealed class CompanyLobbyMember
{
    public Guid UserId;
    public int Slot;
    public string UserName = string.Empty;
    public string CharacterName = string.Empty;
    public bool Owner;
    public bool Online;
    public Guid RoleId;
    public string RoleName = string.Empty;
}

public sealed class CompanyLobbyRole
{
    public Guid Id;
    public string Name = string.Empty;
    public CompanyPermission Permissions;
    public CompanyAccessTier Tier;
    public bool IsDefault;
    public int Holders;
}

/// <summary>The player's own company context in the lobby: their invites and what the selected character may do.</summary>
public sealed class MsgCompanyLobbyState : NetMessage
{
    public override MsgGroups MsgGroup => MsgGroups.Command;

    /// <summary>The selected character's company, empty when it is in none.</summary>
    public string CompanyId = string.Empty;
    public string CharacterName = string.Empty;
    public bool IsOwner;
    public bool CanEditText;
    public bool CanInvite;
    /// <summary>What the selected character may do; owners get <see cref="CompanyPermission.All"/>.</summary>
    public CompanyPermission Permissions;
    public CompanyAccessTier Tier;
    /// <summary>The selected character's own role name (a locale id for presets).</summary>
    public string RoleName = string.Empty;
    public List<CompanyLobbyMember> Members = new();
    public List<CompanyLobbyRole> Roles = new();
    public int MemberCount;
    public int MaxMembers;
    public List<CompanyLobbyInvite> Invites = new();
    /// <summary>A short reply to the last action, a locale id; empty when there is nothing to say.</summary>
    public string Notice = string.Empty;

    public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer)
    {
        CompanyId = buffer.ReadString();
        CharacterName = buffer.ReadString();
        IsOwner = buffer.ReadBoolean();
        CanEditText = buffer.ReadBoolean();
        CanInvite = buffer.ReadBoolean();
        MemberCount = buffer.ReadVariableInt32();
        MaxMembers = buffer.ReadVariableInt32();
        var count = buffer.ReadVariableInt32();
        Invites = new List<CompanyLobbyInvite>(count);
        for (var i = 0; i < count; i++)
        {
            Invites.Add(new CompanyLobbyInvite
            {
                Id = new Guid(buffer.ReadBytes(16)),
                CompanyId = buffer.ReadString(),
                CompanyName = buffer.ReadString(),
                OtherName = buffer.ReadString(),
                Incoming = buffer.ReadBoolean(),
            });
        }

        Permissions = (CompanyPermission) buffer.ReadInt64();
        Tier = (CompanyAccessTier) buffer.ReadByte();
        RoleName = buffer.ReadString();
        var members = buffer.ReadVariableInt32();
        Members = new List<CompanyLobbyMember>(members);
        for (var i = 0; i < members; i++)
        {
            Members.Add(new CompanyLobbyMember
            {
                UserId = new Guid(buffer.ReadBytes(16)),
                Slot = buffer.ReadVariableInt32(),
                UserName = buffer.ReadString(),
                CharacterName = buffer.ReadString(),
                Owner = buffer.ReadBoolean(),
                Online = buffer.ReadBoolean(),
                RoleId = new Guid(buffer.ReadBytes(16)),
                RoleName = buffer.ReadString(),
            });
        }

        var roles = buffer.ReadVariableInt32();
        Roles = new List<CompanyLobbyRole>(roles);
        for (var i = 0; i < roles; i++)
        {
            Roles.Add(new CompanyLobbyRole
            {
                Id = new Guid(buffer.ReadBytes(16)),
                Name = buffer.ReadString(),
                Permissions = (CompanyPermission) buffer.ReadInt64(),
                Tier = (CompanyAccessTier) buffer.ReadByte(),
                IsDefault = buffer.ReadBoolean(),
                Holders = buffer.ReadVariableInt32(),
            });
        }

        Notice = buffer.ReadString();
    }

    public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer)
    {
        buffer.Write(CompanyId);
        buffer.Write(CharacterName);
        buffer.Write(IsOwner);
        buffer.Write(CanEditText);
        buffer.Write(CanInvite);
        buffer.WriteVariableInt32(MemberCount);
        buffer.WriteVariableInt32(MaxMembers);
        buffer.WriteVariableInt32(Invites.Count);
        foreach (var invite in Invites)
        {
            buffer.Write(invite.Id.ToByteArray());
            buffer.Write(invite.CompanyId);
            buffer.Write(invite.CompanyName);
            buffer.Write(invite.OtherName);
            buffer.Write(invite.Incoming);
        }

        buffer.Write((long) Permissions);
        buffer.Write((byte) Tier);
        buffer.Write(RoleName);
        buffer.WriteVariableInt32(Members.Count);
        foreach (var member in Members)
        {
            buffer.Write(member.UserId.ToByteArray());
            buffer.WriteVariableInt32(member.Slot);
            buffer.Write(member.UserName);
            buffer.Write(member.CharacterName);
            buffer.Write(member.Owner);
            buffer.Write(member.Online);
            buffer.Write(member.RoleId.ToByteArray());
            buffer.Write(member.RoleName);
        }

        buffer.WriteVariableInt32(Roles.Count);
        foreach (var role in Roles)
        {
            buffer.Write(role.Id.ToByteArray());
            buffer.Write(role.Name);
            buffer.Write((long) role.Permissions);
            buffer.Write((byte) role.Tier);
            buffer.Write(role.IsDefault);
            buffer.WriteVariableInt32(role.Holders);
        }

        buffer.Write(Notice);
    }
}

/// <summary>Every company's public word and size, for the lobby catalog. Sent to all players.</summary>
public sealed class MsgCompanyPublicTexts : NetMessage
{
    public override MsgGroups MsgGroup => MsgGroups.Command;

    public Dictionary<string, string> Texts = new();
    public Dictionary<string, int> MemberCounts = new();

    public override void ReadFromBuffer(NetIncomingMessage buffer, IRobustSerializer serializer)
    {
        var count = buffer.ReadVariableInt32();
        Texts = new Dictionary<string, string>(count);
        for (var i = 0; i < count; i++)
            Texts[buffer.ReadString()] = buffer.ReadString();

        var sizes = buffer.ReadVariableInt32();
        MemberCounts = new Dictionary<string, int>(sizes);
        for (var i = 0; i < sizes; i++)
            MemberCounts[buffer.ReadString()] = buffer.ReadVariableInt32();
    }

    public override void WriteToBuffer(NetOutgoingMessage buffer, IRobustSerializer serializer)
    {
        buffer.WriteVariableInt32(Texts.Count);
        foreach (var (id, text) in Texts)
        {
            buffer.Write(id);
            buffer.Write(text);
        }

        buffer.WriteVariableInt32(MemberCounts.Count);
        foreach (var (id, count) in MemberCounts)
        {
            buffer.Write(id);
            buffer.WriteVariableInt32(count);
        }
    }
}
