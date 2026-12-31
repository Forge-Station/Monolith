using System.IO;
using System.IO.Compression;
using Content.Shared._Forge.RoundSetup;
using Content.Shared._Forge.Shipyard.Hangar;
using Robust.Shared.Timing;

namespace Content.Client._Forge.RoundSetup;

/// <summary>
/// Forge: the account hangar as Crew Setup sees it, the stored vessels and their grids for the preview.
/// </summary>
public sealed partial class ForgeHangarCrewClientSystem : EntitySystem
{
    /// <summary>The last list the server sent, null until one arrives.</summary>
    public List<ShipyardHangarVesselEntry>? Vessels { get; private set; }

    public bool Enabled { get; private set; } = true;

    private readonly Dictionary<Guid, (string Name, string Yaml)> _grids = new();
    private readonly Dictionary<int, Guid> _lobbyVessels = new();
    private readonly Dictionary<Guid, TimeSpan> _requestedVessels = new();
    private readonly Dictionary<int, TimeSpan> _requestedLobbies = new();

    /// <summary>Raised when the list or a preview grid arrives.</summary>
    public event Action? Changed;

    [Dependency] private IGameTiming _timing = default!;

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(3);

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<ForgeHangarCrewListEvent>(OnList);
        SubscribeNetworkEvent<ForgeHangarPreviewEvent>(OnPreview);
    }

    public void RequestList()
    {
        RaiseNetworkEvent(new ForgeHangarCrewListRequestEvent());
    }

    public void Create(Guid vessel, string title, string description)
    {
        RaiseNetworkEvent(new ForgeHangarCrewCreateEvent(vessel, title, description));
    }

    /// <summary>The stored grid of one of the player's own vessels, requested once if it is not here yet.</summary>
    public bool TryGetGrid(Guid vessel, out string name, out string yaml)
    {
        if (_grids.TryGetValue(vessel, out var grid))
        {
            (name, yaml) = grid;
            return true;
        }

        if (ShouldRequest(_requestedVessels, vessel))
            RaiseNetworkEvent(new ForgeHangarPreviewRequestEvent(vessel, 0));

        name = yaml = string.Empty;
        return false;
    }

    /// <summary>The stored grid a hangar crew the player belongs to is launching.</summary>
    public bool TryGetLobbyGrid(int lobbyId, out Guid vessel, out string name, out string yaml)
    {
        if (_lobbyVessels.TryGetValue(lobbyId, out vessel) && _grids.TryGetValue(vessel, out var grid))
        {
            (name, yaml) = grid;
            return true;
        }

        if (ShouldRequest(_requestedLobbies, lobbyId))
            RaiseNetworkEvent(new ForgeHangarPreviewRequestEvent(null, lobbyId));

        name = yaml = string.Empty;
        return false;
    }

    /// <summary>The server drops requests that come too fast, so an unanswered one is retried after a while.</summary>
    private bool ShouldRequest<T>(Dictionary<T, TimeSpan> requested, T key) where T : notnull
    {
        var now = _timing.RealTime;
        if (requested.TryGetValue(key, out var last) && now - last < RetryDelay)
            return false;

        requested[key] = now;
        return true;
    }

    private void OnList(ForgeHangarCrewListEvent msg)
    {
        Vessels = msg.Vessels;
        Enabled = msg.Enabled;
        Changed?.Invoke();
    }

    private void OnPreview(ForgeHangarPreviewEvent msg)
    {
        try
        {
            using var input = new MemoryStream(msg.CompressedYaml);
            using var deflate = new DeflateStream(input, CompressionMode.Decompress);
            using var reader = new StreamReader(deflate);
            _grids[msg.Vessel] = (msg.Name, reader.ReadToEnd());
        }
        catch (Exception e)
        {
            Log.Error($"Failed to read hangar vessel preview {msg.Vessel}: {e}");
            return;
        }

        if (msg.LobbyId != 0)
            _lobbyVessels[msg.LobbyId] = msg.Vessel;

        Changed?.Invoke();
    }
}
