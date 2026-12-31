using Content.Shared._Forge.Company;

namespace Content.Client._Mono.Company;

/// <summary>Forge: company and role behind each character slot, for jobs granted by rank.</summary>
public sealed partial class CompanyManager
{
    private Dictionary<int, (string Company, bool Owner, Guid RoleId)> _jobAccess = new();

    public event Action? JobAccessUpdated;

    private void InitializeRanks()
    {
        _net.RegisterNetMessage<MsgCompanyJobAccess>(msg =>
        {
            _jobAccess = msg.Slots;
            JobAccessUpdated?.Invoke();
        });
    }

    public (string Company, bool Owner, Guid RoleId)? GetSlotMembership(int slot)
    {
        return _jobAccess.TryGetValue(slot, out var membership) ? membership : null;
    }
}
