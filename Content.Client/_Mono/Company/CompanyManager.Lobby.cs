using Content.Shared._Forge.Company;
using Content.Shared._Mono.Company;
using Robust.Shared.Prototypes;

namespace Content.Client._Mono.Company;

/// <summary>Forge: what the lobby's company tab knows besides the catalog: public words, sizes, invites.</summary>
public sealed partial class CompanyManager
{
    private readonly Dictionary<string, string> _publicTexts = new();
    private readonly Dictionary<string, int> _memberCounts = new();

    /// <summary>The selected character's company context; null until the server answers.</summary>
    public MsgCompanyLobbyState? LobbyState { get; private set; }

    public event Action? LobbyUpdated;

    private void InitializeLobby()
    {
        _net.RegisterNetMessage<MsgCompanyLobbyRequest>();
        _net.RegisterNetMessage<MsgCompanyLobbyState>(OnLobbyState);
        _net.RegisterNetMessage<MsgCompanyPublicTexts>(OnPublicTexts);
    }

    public string GetPublicText(ProtoId<CompanyPrototype> company)
    {
        return _publicTexts.GetValueOrDefault(company.Id) ?? string.Empty;
    }

    public int? GetMemberCount(ProtoId<CompanyPrototype> company)
    {
        return _memberCounts.TryGetValue(company.Id, out var count) ? count : null;
    }

    public void SendLobby(CompanyLobbyAction action, string text = "", bool flag = false, Guid inviteId = default)
    {
        _net.ClientSendMessage(new MsgCompanyLobbyRequest
        {
            Action = action,
            Text = text,
            Flag = flag,
            InviteId = inviteId,
        });
    }

    public void SendLobby(MsgCompanyLobbyRequest request)
    {
        _net.ClientSendMessage(request);
    }

    private void OnLobbyState(MsgCompanyLobbyState msg)
    {
        LobbyState = msg;
        LobbyUpdated?.Invoke();
    }

    private void OnPublicTexts(MsgCompanyPublicTexts msg)
    {
        _publicTexts.Clear();
        foreach (var (id, text) in msg.Texts)
            _publicTexts[id] = text;
        _memberCounts.Clear();
        foreach (var (id, count) in msg.MemberCounts)
            _memberCounts[id] = count;
        LobbyUpdated?.Invoke();
    }
}
