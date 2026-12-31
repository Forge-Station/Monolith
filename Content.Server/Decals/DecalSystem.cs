using System.Linq;
using System.Numerics;
using System.Threading; // Forge-Change
using System.Threading.Tasks;
using Content.Server._WF.EngineCompat; // Forge-Change
using Content.Server.Administration.Logs;
using Content.Server.Administration.Managers;
using Content.Shared.Administration;
using Content.Shared.Chunking;
using Content.Shared.Database;
using Content.Shared.Decals;
using Content.Shared.Maps;
using Microsoft.Extensions.ObjectPool;
using Robust.Server.GameObjects;
using Robust.Server.Player;
using Robust.Shared;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Player;
using Robust.Shared.Threading;
using Robust.Shared.Timing;
using Robust.Shared.Utility;
using static Content.Shared.Decals.DecalGridComponent;
using ChunkIndicesEnumerator = Robust.Shared.Map.Enumerators.ChunkIndicesEnumerator;

namespace Content.Server.Decals
{
    public sealed partial class DecalSystem : SharedDecalSystem
    {
        [Dependency] private IPlayerManager _playerManager = default!;
        [Dependency] private IAdminManager _adminManager = default!;
        [Dependency] private IParallelManager _parMan = default!;
        [Dependency] private ChunkingSystem _chunking = default!;
        [Dependency] private IConfigurationManager _conf = default!;
        [Dependency] private IGameTiming _timing = default!;
        [Dependency] private IAdminLogManager _adminLogger = default!;
        [Dependency] private SharedMapSystem _mapSystem = default!;
        [Dependency] private SharedTransformSystem _transform = default!;
        [Dependency] private TurfSystem _turf = default!;
        [Dependency] private WFGridSplitOriginSystem _splitOrigin = default!; // Forge-Change

        private readonly Dictionary<NetEntity, HashSet<Vector2i>> _dirtyChunks = new();
        private readonly Dictionary<ICommonSession, Dictionary<NetEntity, HashSet<Vector2i>>> _previousSentChunks = new();
        private readonly Dictionary<ICommonSession, Dictionary<NetEntity, Dictionary<Vector2i, Dictionary<uint, NetDecalData>>>> _previousSentChunkData = new();
        private static readonly Vector2 _boundsMinExpansion = new(0.01f, 0.01f);
        private static readonly Vector2 _boundsMaxExpansion = new(1.01f, 1.01f);

        private UpdatePlayerJob _updateJob;
        private List<ICommonSession> _sessions = new();

        private static readonly ThreadLocal<ObjectPool<HashSet<Vector2i>>> ChunkIndexPool = // Forge-Change
            new(() => new DefaultObjectPool<HashSet<Vector2i>>( // Forge-Change
                new DefaultPooledObjectPolicy<HashSet<Vector2i>>(), 64)); // Forge-Change

        private static readonly ThreadLocal<ObjectPool<Dictionary<NetEntity, HashSet<Vector2i>>>> ChunkViewerPool = // Forge-Change
            new(() => new DefaultObjectPool<Dictionary<NetEntity, HashSet<Vector2i>>>( // Forge-Change
                new DefaultPooledObjectPolicy<Dictionary<NetEntity, HashSet<Vector2i>>>(), 64)); // Forge-Change

        private EntityQuery<DecalGridComponent> _decalGridQuery; // Mono

        public override void Initialize()
        {
            base.Initialize();

            _updateJob = new UpdatePlayerJob()
            {
                System = this,
                Sessions = _sessions,
            };

            _playerManager.PlayerStatusChanged += OnPlayerStatusChanged;
            SubscribeLocalEvent<TileChangedEvent>(OnTileChanged);

            SubscribeNetworkEvent<RequestDecalPlacementEvent>(OnDecalPlacementRequest);
            SubscribeNetworkEvent<RequestDecalRemovalEvent>(OnDecalRemovalRequest);
            SubscribeLocalEvent<PostGridSplitEvent>(OnGridSplit);

            Subs.CVar(_conf, CVars.NetPVS, OnPvsToggle, true);

            _decalGridQuery = GetEntityQuery<DecalGridComponent>(); // Mono
        }

        private void OnPvsToggle(bool value)
        {
            if (value == PvsEnabled)
                return;

            PvsEnabled = value;

            if (value)
                return;

            foreach (var playerData in _previousSentChunks.Values)
            {
                playerData.Clear();
            }

            var query = AllEntityQuery<DecalGridComponent, MetaDataComponent>();
            while (query.MoveNext(out var uid, out var grid, out var meta))
            {
                grid.ForceTick = _timing.CurTick;
                Dirty(uid, grid, meta);
            }
        }

        private void OnGridSplit(ref PostGridSplitEvent ev)
        {
            if (!TryComp(ev.OldGrid, out DecalGridComponent? oldComp))
                return;

            if (!TryComp(ev.Grid, out DecalGridComponent? newComp))
                return;

            // Transfer decals over to the new grid.
            var enumerator = _mapSystem.GetAllTiles(ev.Grid, Comp<MapGridComponent>(ev.Grid));

            var oldChunkCollection = oldComp.ChunkCollection.ChunkCollection;
            var chunkCollection = newComp.ChunkCollection.ChunkCollection;
            // Forge-Change-Start: engine v291 gives the new grid its own origin; a tile here sat at tilePos + offset on the old grid
            var offset = (Vector2) _splitOrigin.SplitOffset(ev.OldGrid, ev.Grid);

            while (enumerator.MoveNext(out var tile))
            {
                var tilePos = (Vector2) tile.Value.GridIndices;
                var chunkIndices = GetChunkIndices(tilePos);
                var oldTilePos = tilePos + offset;
                var oldChunkIndices = GetChunkIndices(oldTilePos);

                if (!oldChunkCollection.TryGetValue(oldChunkIndices, out var oldChunk))
                    continue;

                var bounds = new Box2(oldTilePos - _boundsMinExpansion, oldTilePos + _boundsMaxExpansion);
                var toRemove = new RemQueue<uint>();

                foreach (var (oldDecalId, decal) in oldChunk.Decals)
                {
                    if (!bounds.Contains(decal.Coordinates))
                        continue;

                    var newDecalId = newComp.ChunkCollection.NextDecalId++;
                    var newChunk = chunkCollection.GetOrNew(chunkIndices);
                    newChunk.Decals[newDecalId] = decal.WithCoordinates(decal.Coordinates - offset);
                    newComp.DecalIndex[newDecalId] = chunkIndices;
                    toRemove.Add(oldDecalId);
                }

                foreach (var oldDecalId in toRemove)
                {
                    oldChunk.Decals.Remove(oldDecalId);
                    oldComp.DecalIndex.Remove(oldDecalId);
                }

                DirtyChunk(ev.Grid, chunkIndices, chunkCollection.GetOrNew(chunkIndices));

                if (oldChunk.Decals.Count == 0)
                    oldChunkCollection.Remove(oldChunkIndices);

                if (toRemove.List?.Count > 0)
                    DirtyChunk(ev.OldGrid, oldChunkIndices, oldChunk);
            }
            // Forge-Change-End
        }

        public override void Shutdown()
        {
            base.Shutdown();

            _playerManager.PlayerStatusChanged -= OnPlayerStatusChanged;
        }

        private void OnTileChanged(ref TileChangedEvent args)
        {
            if (!TryComp(args.Entity, out DecalGridComponent? grid))
                return;

            var toDelete = new HashSet<uint>();

            foreach (var change in args.Changes)
            {
                if (!_turf.IsSpace(change.NewTile))
                    continue;

                var indices = GetChunkIndices(change.GridIndices);

                if (!grid.ChunkCollection.ChunkCollection.TryGetValue(indices, out var chunk))
                    continue;

                toDelete.Clear();

                foreach (var (uid, decal) in chunk.Decals)
                {
                    if (new Vector2((int)Math.Floor(decal.Coordinates.X), (int)Math.Floor(decal.Coordinates.Y)) ==
                        change.GridIndices)
                    {
                        toDelete.Add(uid);
                    }
                }

                if (toDelete.Count == 0)
                    continue;

                foreach (var decalId in toDelete)
                {
                    grid.DecalIndex.Remove(decalId);
                    chunk.Decals.Remove(decalId);
                }

                DirtyChunk(args.Entity, indices, chunk);
                if (chunk.Decals.Count == 0)
                    grid.ChunkCollection.ChunkCollection.Remove(indices);
            }
        }

        private void OnPlayerStatusChanged(object? sender, SessionStatusEventArgs e)
        {
            switch (e.NewStatus)
            {
                case SessionStatus.InGame:
                    _previousSentChunks[e.Session] = new();
                    _previousSentChunkData[e.Session] = new();
                    break;
                case SessionStatus.Disconnected:
                    _previousSentChunks.Remove(e.Session);
                    _previousSentChunkData.Remove(e.Session);
                    break;
            }
        }

        private void OnDecalPlacementRequest(RequestDecalPlacementEvent ev, EntitySessionEventArgs eventArgs)
        {
            if (eventArgs.SenderSession is not { } session)
                return;

            // bad
            if (!_adminManager.HasAdminFlag(session, AdminFlags.Spawn))
                return;

            var coordinates = GetCoordinates(ev.Coordinates);

            if (!coordinates.IsValid(EntityManager))
                return;

            if (!TryAddDecal(ev.Decal, coordinates, out _))
                return;

            if (eventArgs.SenderSession.AttachedEntity != null)
            {
                _adminLogger.Add(LogType.CrayonDraw, LogImpact.High,
                    $"{ToPrettyString(eventArgs.SenderSession.AttachedEntity.Value):actor} drew a {ev.Decal.Color} {ev.Decal.Id} at {ev.Coordinates}");
            }
            else
            {
                _adminLogger.Add(LogType.CrayonDraw, LogImpact.High,
                    $"{eventArgs.SenderSession.Name} drew a {ev.Decal.Color} {ev.Decal.Id} at {ev.Coordinates}");
            }
        }

        private void OnDecalRemovalRequest(RequestDecalRemovalEvent ev, EntitySessionEventArgs eventArgs)
        {
            if (eventArgs.SenderSession is not { } session)
                return;

            // bad
            if (!_adminManager.HasAdminFlag(session, AdminFlags.Spawn))
                return;

            var coordinates = GetCoordinates(ev.Coordinates);

            if (!coordinates.IsValid(EntityManager))
                return;

            var gridId = _transform.GetGrid(coordinates);

            if (gridId == null)
                return;

            // remove all decals on the same tile
            foreach (var (decalId, decal) in GetDecalsInRange(gridId.Value, ev.Coordinates.Position))
            {
                if (eventArgs.SenderSession.AttachedEntity != null)
                {
                    _adminLogger.Add(LogType.CrayonDraw, LogImpact.High,
                        $"{ToPrettyString(eventArgs.SenderSession.AttachedEntity.Value):actor} removed a {decal.Color} {decal.Id} at {ev.Coordinates}");
                }
                else
                {
                    _adminLogger.Add(LogType.CrayonDraw, LogImpact.High,
                        $"{eventArgs.SenderSession.Name} removed a {decal.Color} {decal.Id} at {ev.Coordinates}");
                }

                RemoveDecal(gridId.Value, decalId);
            }
        }

        protected override void DirtyChunk(EntityUid uid, Vector2i chunkIndices, DecalChunk chunk)
        {
            var id = GetNetEntity(uid);
            chunk.LastModified = _timing.CurTick;
            if(!_dirtyChunks.ContainsKey(id))
                _dirtyChunks[id] = new HashSet<Vector2i>();
            _dirtyChunks[id].Add(chunkIndices);
        }

        public bool TryAddDecal(string id, EntityCoordinates coordinates, out uint decalId, Color? color = null, Angle? rotation = null, int zIndex = 0, bool cleanable = false)
        {
            rotation ??= Angle.Zero;
            var decal = new Decal(coordinates.Position, id, color, rotation.Value, zIndex, cleanable);

            return TryAddDecal(decal, coordinates, out decalId);
        }

        public bool TryAddDecal(Decal decal, EntityCoordinates coordinates, out uint decalId)
        {
            decalId = 0;

            if (!ProtoMan.HasIndex<DecalPrototype>(decal.Id))
                return false;

            var gridId = _transform.GetGrid(coordinates);
            if (!TryComp(gridId, out MapGridComponent? grid))
                return false;

            if (_turf.IsSpace(_mapSystem.GetTileRef(gridId.Value, grid, coordinates)))
                return false;

            if (!TryComp(gridId, out DecalGridComponent? comp))
                return false;

            var chunkIndices = GetChunkIndices(decal.Coordinates);

            var chunk = comp.ChunkCollection.ChunkCollection.GetOrNew(chunkIndices);

            decalId = comp.ChunkCollection.NextDecalId++;
            chunk.Decals[decalId] = decal;
            comp.DecalIndex[decalId] = chunkIndices;
            DirtyChunk(gridId.Value, chunkIndices, chunk);

            return true;
        }

        public override bool RemoveDecal(EntityUid gridId, uint decalId, DecalGridComponent? component = null)
            => RemoveDecalInternal(gridId, decalId, out _, component);

        public override HashSet<(uint Index, Decal Decal)> GetDecalsInRange(EntityUid gridId, Vector2 position, float distance = 0.75f, Func<Decal, bool>? validDelegate = null)
        {
            var decalIds = new HashSet<(uint, Decal)>();
            var chunkCollection = ChunkCollection(gridId);
            var chunkIndices = GetChunkIndices(position);
            if (chunkCollection == null || !chunkCollection.TryGetValue(chunkIndices, out var chunk))
                return decalIds;

            foreach (var (uid, decal) in chunk.Decals)
            {
                if ((position - decal.Coordinates - new Vector2(0.5f, 0.5f)).Length() > distance)
                    continue;

                if (validDelegate == null || validDelegate(decal))
                {
                    decalIds.Add((uid, decal));
                }
            }

            return decalIds;
        }

        public HashSet<(uint Index, Decal Decal)> GetDecalsIntersecting(EntityUid gridUid, Box2 bounds, DecalGridComponent? component = null)
        {
            var decalIds = new HashSet<(uint, Decal)>();
            var chunkCollection = ChunkCollection(gridUid, component);

            if (chunkCollection == null)
                return decalIds;

            var chunks = new ChunkIndicesEnumerator(bounds, ChunkSize);

            while (chunks.MoveNext(out var chunkOrigin))
            {
                if (!chunkCollection.TryGetValue(chunkOrigin.Value, out var chunk))
                    continue;

                foreach (var (id, decal) in chunk.Decals)
                {
                    if (!bounds.Contains(decal.Coordinates))
                        continue;

                    decalIds.Add((id, decal));
                }
            }

            return decalIds;
        }

        /// <summary>
        ///     Changes a decals position. Note this will actually result in a new decal being created, possibly on a new grid or chunk.
        /// </summary>
        /// <remarks>
        ///     If the new position is invalid, this will result in the decal getting deleted.
        /// </remarks>
        public bool SetDecalPosition(EntityUid gridId, uint decalId, EntityCoordinates coordinates, DecalGridComponent? comp = null)
        {
            if (!Resolve(gridId, ref comp))
                return false;

            if (!RemoveDecalInternal(gridId, decalId, out var removed, comp))
                return false;

            return TryAddDecal(removed.WithCoordinates(coordinates.Position), coordinates, out _);
        }

        private bool ModifyDecal(EntityUid gridId, uint decalId, Func<Decal, Decal> modifyDecal, DecalGridComponent? comp = null)
        {
            if (!Resolve(gridId, ref comp))
                return false;

            if (!comp.DecalIndex.TryGetValue(decalId, out var indices))
                return false;

            var chunk = comp.ChunkCollection.ChunkCollection[indices];
            var decal = chunk.Decals[decalId];
            chunk.Decals[decalId] = modifyDecal(decal);
            DirtyChunk(gridId, indices, chunk);
            return true;
        }

        public bool SetDecalColor(EntityUid gridId, uint decalId, Color? value, DecalGridComponent? comp = null)
            => ModifyDecal(gridId, decalId, x => x.WithColor(value), comp);

        public bool SetDecalRotation(EntityUid gridId, uint decalId, Angle value, DecalGridComponent? comp = null)
            => ModifyDecal(gridId, decalId, x => x.WithRotation(value), comp);

        public bool SetDecalZIndex(EntityUid gridId, uint decalId, int value, DecalGridComponent? comp = null)
            => ModifyDecal(gridId, decalId, x => x.WithZIndex(value), comp);

        public bool SetDecalCleanable(EntityUid gridId, uint decalId, bool value, DecalGridComponent? comp = null)
            => ModifyDecal(gridId, decalId, x => x.WithCleanable(value), comp);

        public bool SetDecalId(EntityUid gridId, uint decalId, string id, DecalGridComponent? comp = null)
        {
            if (!ProtoMan.HasIndex<DecalPrototype>(id))
                throw new ArgumentOutOfRangeException($"Tried to set decal id to invalid prototypeid: {id}");

            return ModifyDecal(gridId, decalId, x => x.WithId(id), comp);
        }

        public override void Update(float frameTime)
        {
            base.Update(frameTime);

            if (!PvsEnabled)
            {
                // Legacy non-PVS path: rely on component-state replication. Mark dirty grids for the engine to sync.
                foreach (var ent in _dirtyChunks.Keys)
                {
                    if (TryGetEntity(ent, out var uid) && TryComp(uid, out DecalGridComponent? decals))
                        Dirty(uid.Value, decals);
                }

                _dirtyChunks.Clear();
                return;
            }

            // PVS-enabled path: ship per-player chunk deltas via DecalChunkUpdateEvent.
            _sessions.Clear();

            foreach (var session in _playerManager.Sessions)
            {
                if (session.Status != SessionStatus.InGame)
                    continue;

                _sessions.Add(session);
            }

            if (_sessions.Count > 0)
                _parMan.ProcessNow(_updateJob, _sessions.Count);

            _dirtyChunks.Clear();
        }

        public void UpdatePlayer(ICommonSession player)
        {
            var indexPool = ChunkIndexPool.Value!; // Forge-Change
            var viewerPool = ChunkViewerPool.Value!; // Forge-Change
            var chunksInRange = _chunking.GetChunksForSession(player, ChunkSize, indexPool, viewerPool); // Forge-Change
            var staleChunks = viewerPool.Get(); // Forge-Change
            var previouslySent = _previousSentChunks[player];
            var previouslySentData = _previousSentChunkData[player];
            var previouslySentRemoveBuffer = new List<NetEntity>(); // Forge-Change

            // Get any chunks not in range anymore
            // Then, remove them from previousSentChunks (for stuff like grids out of range)
            // and also mark them as stale for networking.

            foreach (var (netGrid, oldIndices) in previouslySent)
            {
                // Mark the whole grid as stale and flag for removal.
                if (!chunksInRange.TryGetValue(netGrid, out var chunks))
                {
                    previouslySentRemoveBuffer.Add(netGrid); // Forge-Change

                    continue;
                }

                var elmo = indexPool.Get(); // Forge-Change

                // Get individual stale chunks.
                foreach (var chunk in oldIndices)
                {
                    if (chunks.Contains(chunk))
                        continue;

                    elmo.Add(chunk);
                }

                if (elmo.Count == 0)
                {
                    indexPool.Return(elmo); // Forge-Change
                    continue;
                }

                staleChunks.Add(netGrid, elmo);
            }

            foreach (var netGrid in previouslySentRemoveBuffer) // Forge-Change
            {
                if (!previouslySent.Remove(netGrid, out var oldIndices)) // Forge-Change
                    continue; // Forge-Change
                previouslySentData.Remove(netGrid);

                // Was the grid deleted?
                if (TryGetEntity(netGrid, out var gridId) && HasComp<MapGridComponent>(gridId.Value)) // Forge-Change
                {
                    // no -> add it to the list of stale chunks
                    staleChunks[netGrid] = oldIndices; // Forge-Change
                }
                else
                {
                    // If the grid was deleted then don't worry about telling the client to delete the chunk.
                    oldIndices.Clear(); // Forge-Change
                    indexPool.Return(oldIndices); // Forge-Change
                }
            }

            var updatedChunks = viewerPool.Get(); // Forge-Change
            foreach (var (netGrid, gridChunks) in chunksInRange)
            {
                var newChunks = indexPool.Get(); // Forge-Change
                _dirtyChunks.TryGetValue(netGrid, out var dirtyChunks);
                TryGetEntity(netGrid, out var gridUid);
                var chunkCollection = gridUid != null ? ChunkCollection(gridUid.Value) : null;

                if (!previouslySent.TryGetValue(netGrid, out var previousChunks))
                {
                    foreach (var index in gridChunks)
                    {
                        if (chunkCollection != null && chunkCollection.ContainsKey(index))
                            newChunks.Add(index);
                    }
                }
                else
                {
                    foreach (var index in gridChunks)
                    {
                        if (chunkCollection != null && !chunkCollection.ContainsKey(index) && (dirtyChunks == null || !dirtyChunks.Contains(index)))
                            continue;

                        if (!previousChunks.Contains(index) || dirtyChunks != null && dirtyChunks.Contains(index))
                            newChunks.Add(index);
                    }

                    previousChunks.Clear();
                    indexPool.Return(previousChunks); // Forge-Change
                }

                previouslySent[netGrid] = gridChunks;

                if (newChunks.Count == 0)
                    indexPool.Return(newChunks); // Forge-Change
                else
                    updatedChunks[netGrid] = newChunks;
            }

            //send all gridChunks to client
            SendChunkUpdates(player, updatedChunks, staleChunks, previouslySentData);
        }

        private void ReturnToPool(Dictionary<NetEntity, HashSet<Vector2i>> chunks)
        {
            var indexPool = ChunkIndexPool.Value!; // Forge-Change
            var viewerPool = ChunkViewerPool.Value!; // Forge-Change
            foreach (var (_, previous) in chunks)
            {
                previous.Clear();
                indexPool.Return(previous); // Forge-Change
            }

            chunks.Clear();
            viewerPool.Return(chunks); // Forge-Change
        }

        private void SendChunkUpdates(
            ICommonSession session,
            Dictionary<NetEntity, HashSet<Vector2i>> updatedChunks,
            Dictionary<NetEntity, HashSet<Vector2i>> staleChunks,
            Dictionary<NetEntity, Dictionary<Vector2i, Dictionary<uint, NetDecalData>>> previousSentData)
        {
            var updatedDecals = new Dictionary<NetEntity, Dictionary<Vector2i, DecalChunkDelta>>();
            foreach (var (netGrid, chunks) in updatedChunks)
            {
                var gridId = GetEntity(netGrid);

                var collection = ChunkCollection(gridId);
                if (collection == null)
                    continue;

                var gridChunks = new Dictionary<Vector2i, DecalChunkDelta>();
                if (!previousSentData.TryGetValue(netGrid, out var previousGridData))
                {
                    previousGridData = new Dictionary<Vector2i, Dictionary<uint, NetDecalData>>();
                    previousSentData[netGrid] = previousGridData;
                }

                foreach (var indices in chunks)
                {
                    if (!collection.TryGetValue(indices, out var chunk))
                    {
                        if (!staleChunks.TryGetValue(netGrid, out var stale))
                        {
                            stale = new HashSet<Vector2i>();
                            staleChunks[netGrid] = stale;
                        }

                        stale.Add(indices);
                        previousGridData.Remove(indices);
                        continue;
                    }

                    var delta = BuildChunkDelta(indices, chunk, previousGridData);
                    if (delta != null)
                        gridChunks[indices] = delta;
                }

                if (gridChunks.Count > 0)
                    updatedDecals[netGrid] = gridChunks;
            }

            if (updatedDecals.Count != 0 || staleChunks.Count != 0)
                RaiseNetworkEvent(new DecalChunkUpdateEvent{Data = updatedDecals, RemovedChunks = staleChunks}, session);

            foreach (var (netGrid, removed) in staleChunks)
            {
                if (!previousSentData.TryGetValue(netGrid, out var previousGridData))
                    continue;

                foreach (var chunk in removed)
                {
                    previousGridData.Remove(chunk);
                }
            }

            ReturnToPool(updatedChunks);
            ReturnToPool(staleChunks);
        }

        #region Jobs

        private DecalChunkDelta? BuildChunkDelta(
            Vector2i chunkIndices,
            DecalChunk chunk,
            Dictionary<Vector2i, Dictionary<uint, NetDecalData>> previousGridData)
        {
            var hasPrevious = previousGridData.TryGetValue(chunkIndices, out var previousChunkData);
            var currentChunkData = new Dictionary<uint, NetDecalData>(chunk.Decals.Count);
            foreach (var (id, decal) in chunk.Decals)
            {
                currentChunkData[id] = ToNetDecalData(chunkIndices, decal);
            }

            // Always update the snapshot to current state, even if we end up not sending a delta.
            // That keeps the next diff honest if anything else changes the chunk later.
            previousGridData[chunkIndices] = currentChunkData;

            if (!hasPrevious && currentChunkData.Count == 0)
                return null;

            var upserts = new Dictionary<uint, NetDecalData>();
            var removed = new List<uint>();
            DiffDecalSnapshots(currentChunkData, hasPrevious ? previousChunkData : null, upserts, removed);

            if (upserts.Count == 0 && removed.Count == 0)
                return null;

            return new DecalChunkDelta
            {
                Upserts = upserts,
                RemovedDecals = removed,
                ResetChunk = !hasPrevious
            };
        }

        private NetDecalData ToNetDecalData(Vector2i chunkIndices, Decal decal)
        {
            var relX = decal.Coordinates.X - chunkIndices.X * ChunkSize;
            var relY = decal.Coordinates.Y - chunkIndices.Y * ChunkSize;

            return new NetDecalData
            {
                RelX = QuantizeDecalCoord(relX),
                RelY = QuantizeDecalCoord(relY),
                PrototypeNetId = GetDecalPrototypeNetId(decal.Id),
                Color = decal.Color,
                Angle = decal.Angle,
                ZIndex = decal.ZIndex,
                Cleanable = decal.Cleanable
            };
        }

        /// <summary>
        /// Updates per-player data for decals.
        /// </summary>
        private record struct UpdatePlayerJob : IParallelRobustJob
        {
            public int BatchSize => 2;

            public DecalSystem System;

            public List<ICommonSession> Sessions;

            public void Execute(int index)
            {
                System.UpdatePlayer(Sessions[index]);
            }
        }

        #endregion
    }
}
