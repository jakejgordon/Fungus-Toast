using FungusToast.Core.Config;
using FungusToast.Core.Events;
using FungusToast.Core.Death;
using FungusToast.Core.Metrics;
using FungusToast.Core.Mutations;
using FungusToast.Core.Players;
using FungusToast.Core.Phases;
using FungusToast.Core.Growth;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FungusToast.Core.Board
{
    // Game board root – maintains authoritative mapping of tileId -> FungalCell
    public partial class GameBoard
    {
        public enum BoardCorner
        {
            TopLeft = 0,
            TopRight = 1,
            BottomRight = 2,
            BottomLeft = 3
        }

        public sealed class ChemobeaconMarker
        {
            public ChemobeaconMarker(int playerId, int mutationId, int tileId, int turnsRemaining)
            {
                PlayerId = playerId;
                MutationId = mutationId;
                TileId = tileId;
                TurnsRemaining = turnsRemaining;
            }

            public int PlayerId { get; }
            public int MutationId { get; }
            public int TileId { get; }
            public int TurnsRemaining { get; private set; }

            internal void SetTurnsRemaining(int turnsRemaining)
            {
                TurnsRemaining = Math.Max(0, turnsRemaining);
            }
        }

        public sealed class DirectedVectorSurgeEventArgs
        {
            public DirectedVectorSurgeEventArgs(int playerId, int originTileId, IReadOnlyList<int> affectedTileIds)
            {
                PlayerId = playerId;
                OriginTileId = originTileId;
                AffectedTileIds = affectedTileIds?.ToArray() ?? Array.Empty<int>();
            }

            public int PlayerId { get; }
            public int OriginTileId { get; }
            public IReadOnlyList<int> AffectedTileIds { get; }
            public int AffectedTileCount => AffectedTileIds.Count;
        }

        public sealed class ConduitProjectionEventArgs
        {
            public ConduitProjectionEventArgs(int playerId, GrowthSource source, int originTileId, IReadOnlyList<int> pathTileIds, IReadOnlyList<int> affectedTileIds, int finalLandingTileId)
            {
                PlayerId = playerId;
                Source = source;
                OriginTileId = originTileId;
                PathTileIds = pathTileIds?.ToArray() ?? Array.Empty<int>();
                AffectedTileIds = affectedTileIds?.ToArray() ?? Array.Empty<int>();
                FinalLandingTileId = finalLandingTileId;
            }

            public int PlayerId { get; }
            public GrowthSource Source { get; }
            public int OriginTileId { get; }
            public IReadOnlyList<int> PathTileIds { get; }
            public IReadOnlyList<int> AffectedTileIds { get; }
            public int FinalLandingTileId { get; }
            public int AffectedTileCount => AffectedTileIds.Count;
        }

        public sealed class HyphalGrowthVisualEventArgs
        {
            public HyphalGrowthVisualEventArgs(int playerId, int sourceTileId, int destinationTileId)
            {
                PlayerId = playerId;
                SourceTileId = sourceTileId;
                DestinationTileId = destinationTileId;
            }

            public int PlayerId { get; }
            public int SourceTileId { get; }
            public int DestinationTileId { get; }
        }

        public sealed class FilamentOverdriveEventArgs
        {
            public FilamentOverdriveEventArgs(int playerId, int sourceTileId, IReadOnlyList<int> runnerTileIds)
            {
                PlayerId = playerId;
                SourceTileId = sourceTileId;
                RunnerTileIds = runnerTileIds?.ToArray() ?? Array.Empty<int>();
            }

            public int PlayerId { get; }
            public int SourceTileId { get; }
            public IReadOnlyList<int> RunnerTileIds { get; }
        }

        public int Width { get; }
        public int Height { get; }
        public BoardTile[,] Grid { get; }
        public List<Player> Players { get; }

        // Occupancy index (authoritative for all occupied tiles)
        private readonly TileCellIndex tileIdToCell;
        private readonly Dictionary<int, ChemobeaconMarker> chemobeaconsByPlayerId = new();
        private readonly Queue<int> pendingHypervariationDraftPlayerIds = new();
        private readonly HashSet<int> permanentlyBlockedTileIds = new();
        private readonly HashSet<int> playableEdgeTileIds = new();
        private readonly Dictionary<int, int> playableEdgeDistanceByTileId = new();
        private readonly Dictionary<BoardCorner, int> cornerTileIdsByCorner = new();

        public int CurrentRound { get; private set; } = 1;
        public int CurrentGrowthCycle { get; private set; } = 0;
        public RoundContext CurrentRoundContext { get; private set; } = new();
        public bool NecrophyticBloomActivated { get; set; } = false;
        public float CachedOccupiedTileRatio { get; private set; } = 0f;
        public DecayPhaseContext? CachedDecayPhaseContext { get; private set; } = null;
        public int TotalTiles => Width * Height;
        public int PlayableTileCount => Math.Max(0, TotalTiles - permanentlyBlockedTileIds.Count);
        public bool HasPendingHypervariationDrafts => pendingHypervariationDraftPlayerIds.Count > 0;
        internal int PendingHypervariationDraftCount => pendingHypervariationDraftPlayerIds.Count;

        #region Delegates
        public delegate void CellColonizedEventHandler(int playerId, int tileId, GrowthSource source);
        public delegate void CellInfestedEventHandler(int playerId, int tileId, int oldOwnerId, GrowthSource source);
        public delegate void CellReclaimedEventHandler(int playerId, int tileId, GrowthSource source);
        public delegate void CellToxifiedEventHandler(int playerId, int tileId, GrowthSource source);
        public delegate void CellPoisonedEventHandler(int playerId, int tileId, int oldOwnerId, GrowthSource source);
        public delegate void CellOvergrownEventHandler(int playerId, int tileId, int oldOwnerId, GrowthSource source); // NEW
        public delegate void CellCatabolizedEventHandler(int playerId, int tileId);
        public delegate void CellDeathEventHandler(int playerId, int tileId, DeathReason reason);
        public delegate void CellSurgeGrowthEventHandler(int playerId, int tileId);
        public delegate void NecrotoxicConversionEventHandler(int playerId, int tileId, int oldOwnerId);
        public delegate void SporeDropEventHandler(int playerId, int tileId, MutationType mutationType);
        public delegate void MutationPointsEarnedEventHandler(int playerId, int amount);
        public delegate void MutationPointsSpentEventHandler(int playerId, MutationTier tier, int amount);
        public delegate void TendrilGrowthEventHandler(int playerId, int tileId, DiagonalDirection direction);
        public delegate void CreepingMoldMoveEventHandler(int playerId, int fromTileId, int toTileId);
        public delegate void NutrientPatchConsumedEventHandler(int playerId, int nutrientTileId, int destinationTileId, NutrientPatchType patchType, NutrientRewardType rewardType, int rewardAmount);
        public delegate void PostGrowthPhaseEventHandler();
        public delegate void PostGrowthPhaseCompletedEventHandler();
        public delegate void DecayPhaseEventHandler(Dictionary<int, int> failedGrowthsByPlayerId);
        public delegate void PreGrowthCycleEventHandler();
        public delegate void DecayPhaseWithFailedGrowthsEventHandler(Dictionary<int, int> failedGrowthsByPlayerId);
        public delegate void NecrophyticBloomActivatedEventHandler();
        public delegate void MutationPhaseStartEventHandler();
        public delegate void ToxinPlacedEventHandler(object sender, ToxinPlacedEventArgs e);
        public delegate void ToxinExpiredEventHandler(object sender, ToxinExpiredEventArgs e);
        public delegate void CatabolicRebirthEventHandler(object sender, CatabolicRebirthEventArgs e);
        public delegate void PreGrowthPhaseEventHandler();
        public delegate void ResistanceAppliedBatchEventHandler(int playerId, GrowthSource source, IReadOnlyList<int> tileIds);
        public delegate void NecroticClearanceBatchEventHandler(int playerId, IReadOnlyList<int> tileIds);
        public delegate void DirectedVectorSurgeEventHandler(DirectedVectorSurgeEventArgs e);
        public delegate void ConduitProjectionEventHandler(ConduitProjectionEventArgs e);
        public delegate void HyphalGrowthVisualEventHandler(HyphalGrowthVisualEventArgs e);
        public delegate void FilamentOverdriveEventHandler(FilamentOverdriveEventArgs e);
        public delegate void RegenerativeHyphaeReclaimedEventHandler(int playerId, int tileId);
        public delegate void PostDecayPhaseEventHandler(); // NEW
        public delegate void ChemobeaconMarkerEventHandler(int playerId, int tileId);
        #endregion

        #region Events
        public event CellColonizedEventHandler? CellColonized;
        public event CellInfestedEventHandler? CellInfested;
        public event CellReclaimedEventHandler? CellReclaimed;
        public event CellToxifiedEventHandler? CellToxified;
        public event CellPoisonedEventHandler? CellPoisoned;
        public event CellOvergrownEventHandler? CellOvergrown; // NEW
        public event CellCatabolizedEventHandler? CellCatabolized;
        public event EventHandler<FungalCellDiedEventArgs>? CellDeath;
        public event CellSurgeGrowthEventHandler? CellSurgeGrowth;
        public event NecrotoxicConversionEventHandler? NecrotoxicConversion;
        public event SporeDropEventHandler? SporeDrop;
        public event MutationPointsEarnedEventHandler? MutationPointsEarned;
        public event MutationPointsSpentEventHandler? MutationPointsSpent;
        public event TendrilGrowthEventHandler? TendrilGrowth;
        public event CreepingMoldMoveEventHandler? CreepingMoldMove;
        public event NutrientPatchConsumedEventHandler? NutrientPatchConsumed;
        public event PostGrowthPhaseEventHandler? PostGrowthPhase;
        public event PostGrowthPhaseCompletedEventHandler? PostGrowthPhaseCompleted;
        public event DecayPhaseEventHandler? DecayPhase;
        public event PreGrowthCycleEventHandler? PreGrowthCycle;
        public event DecayPhaseWithFailedGrowthsEventHandler? DecayPhaseWithFailedGrowths;
        public event NecrophyticBloomActivatedEventHandler? NecrophyticBloomActivatedEvent;
        public event MutationPhaseStartEventHandler? MutationPhaseStart;
        public event ToxinPlacedEventHandler? ToxinPlaced;
        public event ToxinExpiredEventHandler? ToxinExpired;
        public event CatabolicRebirthEventHandler? CatabolicRebirth;
        public event PreGrowthPhaseEventHandler? PreGrowthPhase;
        public event ResistanceAppliedBatchEventHandler? ResistanceAppliedBatch;
        public event NecroticClearanceBatchEventHandler? NecroticClearanceBatch;
        public event DirectedVectorSurgeEventHandler? DirectedVectorSurge;
        public event ConduitProjectionEventHandler? ConduitProjection;
        public event HyphalGrowthVisualEventHandler? HyphalGrowthVisualized;
        public event FilamentOverdriveEventHandler? FilamentOverdriveTriggered;
        public event RegenerativeHyphaeReclaimedEventHandler? RegenerativeHyphaeReclaimed;
        public event PostDecayPhaseEventHandler? PostDecayPhase; // NEW
        public event ChemobeaconMarkerEventHandler? ChemobeaconPlaced;
        public event ChemobeaconMarkerEventHandler? ChemobeaconExpired;
        public event EventHandler<SpecialBoardEventArgs>? SpecialBoardEventTriggered;
        // Growth attempt lifecycle events
        public event EventHandler<GrowthAttemptEventArgs>? BeforeGrowthAttempt;
        public event EventHandler<GrowthAttemptEventArgs>? AfterGrowthAttempt;
        public event Action<FungalCell, int>? OnDeadCellReclaim; // (cell, playerId)
        #endregion

        #region Event Invokers
        protected virtual void OnCellColonized(int playerId, int tileId, GrowthSource source) => CellColonized?.Invoke(playerId, tileId, source);
        protected virtual void OnCellInfested(int playerId, int tileId, int oldOwnerId, GrowthSource source) => CellInfested?.Invoke(playerId, tileId, oldOwnerId, source);
        protected virtual void OnCellReclaimed(int playerId, int tileId, GrowthSource source) => CellReclaimed?.Invoke(playerId, tileId, source);
        protected virtual void OnCellToxified(int playerId, int tileId, GrowthSource source) => CellToxified?.Invoke(playerId, tileId, source);
        protected virtual void OnCellPoisoned(int playerId, int tileId, int oldOwnerId, GrowthSource source) => CellPoisoned?.Invoke(playerId, tileId, oldOwnerId, source);
        protected virtual void OnCellOvergrown(int playerId, int tileId, int oldOwnerId, GrowthSource source) => CellOvergrown?.Invoke(playerId, tileId, oldOwnerId, source); // NEW
        protected virtual void OnCellCatabolized(int playerId, int tileId) => CellCatabolized?.Invoke(playerId, tileId);
        protected virtual void OnCellDeath(int playerId, int tileId, DeathReason reason, int? killerPlayerId = null, FungalCell? cell = null, int? attackerTileId = null)
        {
            var args = new FungalCellDiedEventArgs(tileId, playerId, reason, killerPlayerId, cell!, attackerTileId);
            CellDeath?.Invoke(this, args);
        }
        protected virtual void OnCellSurgeGrowth(int playerId, int tileId) => CellSurgeGrowth?.Invoke(playerId, tileId);
        protected virtual void OnNecrotoxicConversion(int playerId, int tileId, int oldOwnerId) => NecrotoxicConversion?.Invoke(playerId, tileId, oldOwnerId);
        protected virtual void OnSporeDrop(int playerId, int tileId, MutationType mutationType) => SporeDrop?.Invoke(playerId, tileId, mutationType);
        protected virtual void OnMutationPointsEarned(int playerId, int amount) => MutationPointsEarned?.Invoke(playerId, amount);
        protected virtual void OnMutationPointsSpent(int playerId, MutationTier tier, int amount) => MutationPointsSpent?.Invoke(playerId, tier, amount);
        protected virtual void OnTendrilGrowth(int playerId, int tileId, DiagonalDirection direction) => TendrilGrowth?.Invoke(playerId, tileId, direction);
        protected virtual void OnCreepingMoldMove(int playerId, int fromTileId, int toTileId) => CreepingMoldMove?.Invoke(playerId, fromTileId, toTileId);
        internal void RaiseCreepingMoldMove(int playerId, int fromTileId, int toTileId) => OnCreepingMoldMove(playerId, fromTileId, toTileId);
        protected virtual void OnNutrientPatchConsumed(int playerId, int nutrientTileId, int destinationTileId, NutrientPatchType patchType, NutrientRewardType rewardType, int rewardAmount)
            => NutrientPatchConsumed?.Invoke(playerId, nutrientTileId, destinationTileId, patchType, rewardType, rewardAmount);
        protected virtual void OnToxinExpiredInternal(ToxinExpiredEventArgs e) => ToxinExpired?.Invoke(this, e);
        public virtual void OnPostGrowthPhase() => PostGrowthPhase?.Invoke();
        public virtual void OnPostGrowthPhaseCompleted() => PostGrowthPhaseCompleted?.Invoke();
        public virtual void OnDecayPhase(Dictionary<int, int> failedGrowthsByPlayerId) => DecayPhase?.Invoke(failedGrowthsByPlayerId);
        public virtual void OnPreGrowthCycle() => PreGrowthCycle?.Invoke();
        public virtual void OnDecayPhaseWithFailedGrowths(Dictionary<int, int> failedGrowthsByPlayerId) => DecayPhaseWithFailedGrowths?.Invoke(failedGrowthsByPlayerId);
        public virtual void OnPostDecayPhase() => PostDecayPhase?.Invoke(); // NEW
        public virtual void OnSpecialBoardEventTriggered(SpecialBoardEventArgs e) => SpecialBoardEventTriggered?.Invoke(this, e);
        protected virtual void RaiseToxinExpired(ToxinExpiredEventArgs e) => ToxinExpired?.Invoke(this, e);
        protected virtual void OnRegenerativeHyphaeReclaimed(int playerId, int tileId) => RegenerativeHyphaeReclaimed?.Invoke(playerId, tileId);
        protected virtual void OnBeforeGrowthAttempt(GrowthAttemptEventArgs e) => BeforeGrowthAttempt?.Invoke(this, e);
        protected virtual void OnAfterGrowthAttempt(GrowthAttemptEventArgs e) => AfterGrowthAttempt?.Invoke(this, e);
        public virtual void OnResistanceAppliedBatch(int playerId, GrowthSource source, List<int> tileIds) => ResistanceAppliedBatch?.Invoke(playerId, source, tileIds);
        public virtual void OnNecroticClearanceBatch(int playerId, IReadOnlyList<int> tileIds) => NecroticClearanceBatch?.Invoke(playerId, tileIds);
        public virtual void OnDirectedVectorSurge(int playerId, int originTileId, IReadOnlyList<int> affectedTileIds) => DirectedVectorSurge?.Invoke(new DirectedVectorSurgeEventArgs(playerId, originTileId, affectedTileIds));
        public virtual void OnConduitProjection(int playerId, GrowthSource source, int originTileId, IReadOnlyList<int> pathTileIds, IReadOnlyList<int> affectedTileIds, int finalLandingTileId)
            => ConduitProjection?.Invoke(new ConduitProjectionEventArgs(playerId, source, originTileId, pathTileIds, affectedTileIds, finalLandingTileId));
        public virtual void OnHyphalGrowthVisualized(int playerId, int sourceTileId, int destinationTileId)
            => HyphalGrowthVisualized?.Invoke(new HyphalGrowthVisualEventArgs(playerId, sourceTileId, destinationTileId));
        public virtual void OnFilamentOverdriveTriggered(int playerId, int sourceTileId, IReadOnlyList<int> runnerTileIds)
            => FilamentOverdriveTriggered?.Invoke(new FilamentOverdriveEventArgs(playerId, sourceTileId, runnerTileIds));
        protected virtual void OnChemobeaconPlaced(int playerId, int tileId) => ChemobeaconPlaced?.Invoke(playerId, tileId);
        protected virtual void OnChemobeaconExpired(int playerId, int tileId) => ChemobeaconExpired?.Invoke(playerId, tileId);
        #endregion

        #region Construction
        public GameBoard(int width, int height, int playerCount, IEnumerable<int>? permanentlyBlockedTileIds = null)
        {
            Width = width;
            Height = height;
            Grid = new BoardTile[width, height];
            tileIdToCell = new TileCellIndex(width * height);
            Players = new List<Player>(playerCount);
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    Grid[x, y] = new BoardTile(x, y, width);

            ApplyPermanentBlockedTiles(permanentlyBlockedTileIds);
            RebuildBoardShapeMetadata();
        }
        #endregion

        #region Basic Tile Accessors
        public IEnumerable<BoardTile> AllTiles()
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    yield return Grid[x, y];
        }

        public IReadOnlyCollection<int> GetPermanentlyBlockedTileIds()
        {
            return permanentlyBlockedTileIds.OrderBy(tileId => tileId).ToList();
        }

        public IReadOnlyCollection<int> GetPlayableEdgeTileIds()
        {
            return playableEdgeTileIds.OrderBy(tileId => tileId).ToList();
        }

        public bool IsPermanentlyBlockedTile(int tileId) => permanentlyBlockedTileIds.Contains(tileId);
        public bool IsPlayableEdgeTile(int tileId) => playableEdgeTileIds.Contains(tileId);
        public bool IsWithinPlayableEdgeDistance(int tileId, int distance)
        {
            if (distance <= 0)
            {
                return false;
            }

            return playableEdgeDistanceByTileId.TryGetValue(tileId, out int edgeDistance)
                && edgeDistance <= distance;
        }
        public int? GetPlayableEdgeDistance(int tileId)
        {
            return playableEdgeDistanceByTileId.TryGetValue(tileId, out int distance)
                ? distance
                : null;
        }
        public int? GetCornerTileId(BoardCorner corner)
        {
            return cornerTileIdsByCorner.TryGetValue(corner, out int tileId)
                ? tileId
                : null;
        }
        public IReadOnlyDictionary<BoardCorner, int> GetCornerTileIds() => cornerTileIdsByCorner;
        public (int x, int y) GetXYFromTileId(int tileId) => (tileId % Width, tileId / Width);
        public BoardTile? GetTile(int x, int y) => (x >= 0 && y >= 0 && x < Width && y < Height) ? Grid[x, y] : null;
        public BoardTile? GetTileById(int tileId) { var (x, y) = GetXYFromTileId(tileId); return GetTile(x, y); }
        public bool TryDequeuePendingHypervariationDraftPlayerId(out int playerId)
        {
            if (pendingHypervariationDraftPlayerIds.Count > 0)
            {
                playerId = pendingHypervariationDraftPlayerIds.Dequeue();
                return true;
            }

            playerId = -1;
            return false;
        }

        public IReadOnlyList<int> GetPendingHypervariationDraftPlayerIds() => pendingHypervariationDraftPlayerIds.ToList();
        #endregion

        #region Neighbor Queries
        public List<BoardTile> GetOrthogonalNeighbors(int x, int y)
        {
            List<BoardTile> neighbors = new();
            int[] dx = { -1, 0, 1, 0 };
            int[] dy = { 0, -1, 0, 1 };
            for (int d = 0; d < 4; d++)
            {
                int nx = x + dx[d];
                int ny = y + dy[d];
                if (nx >= 0 && ny >= 0 && nx < Width && ny < Height)
                    neighbors.Add(Grid[nx, ny]);
            }
            return neighbors;
        }
        public List<BoardTile> GetOrthogonalNeighbors(int tileId) { var (x, y) = GetXYFromTileId(tileId); return GetOrthogonalNeighbors(x, y); }
        public List<BoardTile> GetDiagonalNeighbors(int x, int y)
        {
            List<BoardTile> neighbors = new();
            int[] dx = { -1, -1, -1, 0, 0, 1, 1, 1 };
            int[] dy = { -1, 0, 1, -1, 1, -1, 0, 1 };
            int[] diagonalIndices = { 0, 2, 5, 7 }; // NW, NE, SW, SE
            foreach (int d in diagonalIndices)
            {
                int nx = x + dx[d];
                int ny = y + dy[d];
                if (nx >= 0 && ny >= 0 && nx < Width && ny < Height)
                    neighbors.Add(Grid[nx, ny]);
            }
            return neighbors;
        }
        public List<BoardTile> GetDiagonalNeighbors(int tileId) { var (x, y) = GetXYFromTileId(tileId); return GetDiagonalNeighbors(x, y); }
        public List<int> GetAdjacentTileIds(int tileId)
        {
            var (x, y) = GetXYFromTileId(tileId);
            List<int> neighbors = new();
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = x + dx; int ny = y + dy;
                    if (nx >= 0 && ny >= 0 && nx < Width && ny < Height)
                        neighbors.Add(ny * Width + nx);
                }
            return neighbors;
        }
        public List<BoardTile> GetAdjacentTiles(int tileId)
        {
            List<BoardTile> result = new();
            foreach (int id in GetAdjacentTileIds(tileId))
            {
                var tile = GetTileById(id);
                if (tile != null) result.Add(tile);
            }
            return result;
        }
        public IEnumerable<BoardTile> GetAdjacentLivingTiles(int tileId, int? excludePlayerId = null)
        {
            foreach (int id in GetAdjacentTileIds(tileId))
            {
                var tile = GetTileById(id);
                var cell = tile?.FungalCell;
                if (cell == null || !cell.IsAlive) continue;
                if (excludePlayerId.HasValue && cell.OwnerPlayerId == excludePlayerId.Value) continue;
                yield return tile!;
            }
        }
        #endregion

        #region Occupancy Helpers
        /// <summary>Number of tiles holding any cell; a cheap signal that the board changed.</summary>
        public int OccupiedTileCount => tileIdToCell.Count;
        private IEnumerable<FungalCell> OccupiedCells() => tileIdToCell.Values;
        private BoardTile GetTileForCell(FungalCell cell) { var (x, y) = GetXYFromTileId(cell.TileId); return Grid[x, y]; }
        public IEnumerable<BoardTile> AllToxinTiles()
        {
            var snapshot = tileIdToCell.Values.Where(c => c.CellType == FungalCellType.Toxin).ToList();
            foreach (var c in snapshot)
            {
                var tile = GetTileForCell(c);
                if (tile.FungalCell != null && tile.FungalCell.CellType == FungalCellType.Toxin)
                    yield return tile;
            }
        }
        public IEnumerable<FungalCell> AllToxinFungalCells()
        {
            var snapshot = tileIdToCell.Values.Where(c => c.CellType == FungalCellType.Toxin).ToList();
            foreach (var c in snapshot)
            {
                var tile = GetTileForCell(c);
                if (tile.FungalCell != null && ReferenceEquals(tile.FungalCell, c) && tile.FungalCell.CellType == FungalCellType.Toxin)
                    yield return c;
            }
        }
        internal void RemoveCellInternal(int tileId, bool removeControl = true)
        {
            if (!tileIdToCell.TryGetValue(tileId, out var cell)) return;
            var (x, y) = GetXYFromTileId(tileId);
            var tile = Grid[x, y];
            if (tile.FungalCell != null && !ReferenceEquals(tile.FungalCell, cell)) { tileIdToCell.Remove(tileId); return; }
            tile.ClearCell();
            tileIdToCell.Remove(tileId);
            if (removeControl && cell.OwnerPlayerId.HasValue)
            {
                int ownerId = cell.OwnerPlayerId.Value;
                if (ownerId >= 0 && ownerId < Players.Count)
                    Players[ownerId].ControlledTileIds.Remove(tileId);
            }
        }
        private int ComputeOccupiedTileCount()
        {
            int count = 0;
            foreach (var kv in tileIdToCell)
            {
                var (x, y) = GetXYFromTileId(kv.Key);
                if (Grid[x, y].FungalCell != null) count++;
            }
            return count;
        }
        #endregion

        #region Cell / Player Queries
        public List<FungalCell> GetAllCells() => tileIdToCell.Values.ToList();
        public List<FungalCell> GetAllCellsOwnedBy(int playerId) => tileIdToCell.Values.Where(c => c.OwnerPlayerId == playerId).ToList();
        public List<int> GetAllTileIds() => tileIdToCell.Keys.ToList();
        public float GetOccupiedTileRatio()
        {
            int occupied = ComputeOccupiedTileCount() + rotTileIds.Count;
            int playableTiles = PlayableTileCount;
            return occupied == 0 || playableTiles <= 0 ? 0f : (float)occupied / playableTiles;
        }

        public bool ShouldTriggerEndgame() => GetOccupiedTileRatio() >= GameBalance.GetGameEndTileOccupancyThreshold(PlayableTileCount);
        public IReadOnlyCollection<ChemobeaconMarker> GetActiveChemobeacons() => chemobeaconsByPlayerId.Values.ToList();
        public ChemobeaconMarker? GetChemobeacon(int playerId)
            => chemobeaconsByPlayerId.TryGetValue(playerId, out var marker) ? marker : null;
        public ChemobeaconMarker? GetChemobeaconAtTile(int tileId)
            => chemobeaconsByPlayerId.Values.FirstOrDefault(marker => marker.TileId == tileId);
        public bool HasChemobeacon(int playerId) => chemobeaconsByPlayerId.ContainsKey(playerId);
        public bool IsChemobeaconTile(int tileId) => chemobeaconsByPlayerId.Values.Any(marker => marker.TileId == tileId);
        public bool IsTileBlockedForOccupation(int tileId) => IsPermanentlyBlockedTile(tileId) || IsChemobeaconTile(tileId) || rotTileIds.Contains(tileId);
        public bool IsTileOpenForChemobeacon(int tileId)
        {
            var tile = GetTileById(tileId);
            return tile != null && !tile.IsOccupiedForSporePlacement && !IsChemobeaconTile(tileId);
        }

        public bool TryPlaceChemobeacon(int playerId, int tileId, int mutationId, int turnsRemaining)
        {
            if (HasChemobeacon(playerId) || !IsTileOpenForChemobeacon(tileId))
            {
                return false;
            }

            chemobeaconsByPlayerId[playerId] = new ChemobeaconMarker(playerId, mutationId, tileId, turnsRemaining);
            OnChemobeaconPlaced(playerId, tileId);
            return true;
        }

        public void SynchronizeChemobeaconsWithSurges(IEnumerable<Player> players)
        {
            if (players == null || chemobeaconsByPlayerId.Count == 0)
            {
                return;
            }

            var playersById = players.ToDictionary(player => player.PlayerId);
            var expiredPlayerIds = new List<int>();

            foreach (var marker in chemobeaconsByPlayerId.Values)
            {
                if (!playersById.TryGetValue(marker.PlayerId, out var player)
                    || !player.IsSurgeActive(MutationIds.ChemotacticBeacon))
                {
                    expiredPlayerIds.Add(marker.PlayerId);
                    continue;
                }

                marker.SetTurnsRemaining(player.GetSurgeTurnsRemaining(MutationIds.ChemotacticBeacon));
            }

            foreach (int playerId in expiredPlayerIds)
            {
                if (!chemobeaconsByPlayerId.TryGetValue(playerId, out var marker))
                {
                    continue;
                }

                chemobeaconsByPlayerId.Remove(playerId);
                OnChemobeaconExpired(marker.PlayerId, marker.TileId);
            }
        }

        public IEnumerable<FungalCell> AllLivingFungalCells()
        {
            var snapshot = tileIdToCell.Values.ToList();
            foreach (var c in snapshot) if (c.CellType == FungalCellType.Alive) yield return c;
        }
        public IEnumerable<(BoardTile tile, FungalCell cell)> AllLivingFungalCellsWithTiles()
        {
            var snapshot = tileIdToCell.Values.ToList();
            foreach (var c in snapshot) if (c.CellType == FungalCellType.Alive) yield return (GetTileForCell(c), c);
        }
        public IEnumerable<BoardTile> AllNutrientPatchTiles()
        {
            foreach (var tile in AllTiles())
            {
                if (tile.HasNutrientPatch)
                {
                    yield return tile;
                }
            }
        }
        public int GetNutrientPatchCount() => AllNutrientPatchTiles().Count();

        public int GetNextNutrientClusterId()
        {
            int maxClusterId = AllNutrientPatchTiles()
                .Select(tile => tile.NutrientPatch?.ClusterId ?? 0)
                .DefaultIfEmpty(0)
                .Max();

            return maxClusterId + 1;
        }

        public IReadOnlyList<int> GetNutrientClusterTileIds(int tileId)
        {
            NutrientPatch? nutrientPatch = GetTileById(tileId)?.NutrientPatch;
            if (nutrientPatch == null)
            {
                return Array.Empty<int>();
            }

            return AllNutrientPatchTiles()
                .Where(tile => tile.NutrientPatch?.ClusterId == nutrientPatch.ClusterId)
                .Select(tile => tile.TileId)
                .ToList();
        }

        public int GetNutrientClusterTileCount(int tileId)
        {
            return GetTileById(tileId)?.NutrientPatch?.ClusterTileCount ?? 0;
        }
        #endregion

        #region Spawning / Placement / Removal
        public void PlaceInitialSpore(int playerId, int x, int y)
        {
            int tileId = y * Width + x;
            var tile = Grid[x, y];
            if (tile.IsOccupiedForSporePlacement || IsTileBlockedForOccupation(tileId)) return;
            var cell = new FungalCell(ownerPlayerId: playerId, tileId: tileId, source: GrowthSource.InitialSpore, lastOwnerPlayerId: null);
            cell.MakeResistant();
            cell.SetBirthRound(CurrentRound);
            tile.PlaceFungalCell(cell);
            tileIdToCell[tileId] = cell;
            Players[playerId].ControlledTileIds.Add(tileId);
            Players[playerId].SetStartingTile(tileId);
        }
        public bool PlaceNutrientPatch(int tileId, NutrientPatch nutrientPatch)
        {
            if (nutrientPatch == null)
            {
                return false;
            }

            var tile = GetTileById(tileId);
            if (tile == null || tile.IsOccupiedForSporePlacement || IsTileBlockedForOccupation(tileId))
            {
                return false;
            }

            tile.PlaceNutrientPatch(nutrientPatch);
            return true;
        }

        public bool ConvertDeadClusterToNutrientPatch(IReadOnlyList<int> clusterTileIds, NutrientPatch nutrientPatch, int triggeringPlayerId)
        {
            if (clusterTileIds == null || clusterTileIds.Count == 0 || nutrientPatch == null)
            {
                return false;
            }

            var uniqueTileIds = clusterTileIds.Distinct().ToList();
            foreach (int tileId in uniqueTileIds)
            {
                var tile = GetTileById(tileId);
                if (tile == null
                    || tile.HasNutrientPatch
                    || tile.FungalCell?.IsDead != true
                    || tile.FungalCell.IsToxin
                    || IsTileBlockedForOccupation(tileId))
                {
                    return false;
                }
            }

            foreach (int tileId in uniqueTileIds)
            {
                RemoveCellInternal(tileId, removeControl: true);
            }

            int patchTileCount = Math.Min(nutrientPatch.ClusterTileCount, uniqueTileIds.Count);
            if (patchTileCount <= 0)
            {
                return false;
            }

            var nutrientTileIds = uniqueTileIds.Take(patchTileCount).ToList();
            foreach (int tileId in nutrientTileIds)
            {
                if (!PlaceNutrientPatch(tileId, nutrientPatch))
                {
                    return false;
                }
            }

            int anchorTileId = nutrientTileIds[0];
            OnSpecialBoardEventTriggered(new SpecialBoardEventArgs(
                SpecialBoardEventKind.NecrophyticBloomComposted,
                triggeringPlayerId,
                anchorTileId,
                anchorTileId,
                nutrientTileIds,
                nutrientPatch.PatchType,
                nutrientPatch.RewardType,
                nutrientPatch.RewardAmount,
                nutrientPatch.Source));

            return true;
        }
        public bool TryRelocateStartingSpore(Player player, int targetTileId)
        {
            if (player == null || !player.StartingTileId.HasValue)
            {
                return false;
            }

            int currentTileId = player.StartingTileId.Value;
            if (currentTileId == targetTileId)
            {
                return false;
            }

            var currentTile = GetTileById(currentTileId);
            var targetTile = GetTileById(targetTileId);
            if (currentTile == null || targetTile == null || targetTile.IsOccupiedForSporePlacement || IsTileBlockedForOccupation(targetTileId))
            {
                return false;
            }

            var currentCell = currentTile.FungalCell;
            if (currentCell == null
                || currentCell.OwnerPlayerId != player.PlayerId
                || !currentCell.IsAlive
                || !currentCell.IsResistant)
            {
                return false;
            }

            RemoveCellInternal(currentTileId, removeControl: true);

            var cell = new FungalCell(ownerPlayerId: player.PlayerId, tileId: targetTileId, source: GrowthSource.InitialSpore, lastOwnerPlayerId: null);
            cell.MakeResistant();
            cell.SetBirthRound(CurrentRound);
            targetTile.PlaceFungalCell(cell);
            tileIdToCell[targetTileId] = cell;
            player.ControlledTileIds.Add(targetTileId);
            player.RelocateStartingTile(targetTileId);

            return true;
        }
        public FungalCell? GetCell(int tileId) { tileIdToCell.TryGetValue(tileId, out var cell); return cell; }
        public bool SpawnSporeForPlayer(Player player, int tileId, GrowthSource source)
        {
            var tile = GetTileById(tileId);
            if (tile == null || tile.IsOccupiedForSporePlacement || IsTileBlockedForOccupation(tileId)) return false;
            var cell = new FungalCell(ownerPlayerId: player.PlayerId, tileId: tileId, source: source, lastOwnerPlayerId: null);
            cell.MarkAsNewlyGrown();
            cell.SetBirthRound(CurrentRound);
            tile.PlaceFungalCell(cell);
            tileIdToCell[tileId] = cell;
            player.ControlledTileIds.Add(tileId);
            OnCellColonized(player.PlayerId, tileId, source);
            return true;
        }
        internal void PlaceFungalCell(FungalCell cell)
        {
            var (x, y) = GetXYFromTileId(cell.TileId);
            var tile = Grid[x, y];
            var oldCell = tile.FungalCell;
            if (oldCell == null && IsTileBlockedForOccupation(cell.TileId)) return;
            if (oldCell != null && oldCell.IsResistant && !ReferenceEquals(oldCell, cell)) return; // cannot replace resistant
            bool isNew = oldCell == null;

            if (oldCell != null && !ReferenceEquals(oldCell, cell) && oldCell.OwnerPlayerId.HasValue)
            {
                int prevOwner = oldCell.OwnerPlayerId.Value;
                if (prevOwner >= 0 && prevOwner < Players.Count)
                    Players[prevOwner].ControlledTileIds.Remove(cell.TileId);
            }
            if (!ReferenceEquals(oldCell, cell)) tile.PlaceFungalCell(cell);
            tileIdToCell[cell.TileId] = cell;

            if (cell.OwnerPlayerId.HasValue)
            {
                int newOwner = cell.OwnerPlayerId.Value;
                if (newOwner >= 0 && newOwner < Players.Count && !Players[newOwner].ControlledTileIds.Contains(cell.TileId))
                    Players[newOwner].ControlledTileIds.Add(cell.TileId);
            }
            if (cell.IsAlive && cell.BirthRound == 0 && (cell.SourceOfGrowth ?? GrowthSource.Unknown) != GrowthSource.InitialSpore)
            {
                cell.MarkAsNewlyGrown();
                cell.SetBirthRound(CurrentRound);
            }
            int ownerId = cell.OwnerPlayerId.GetValueOrDefault(-1);
            var source = cell.SourceOfGrowth ?? GrowthSource.Unknown;
            // A re-placed cell that was once reclaimed reports a reclaim only while it is alive: the
            // same object turned into a toxin (ToxinHelper) is not a reclaim.
            if (cell.IsAlive && cell.ReclaimCount > 0 && !isNew)
            {
                OnCellReclaimed(ownerId, cell.TileId, source);
                TryConsumeNutrientPatchOnEnteredTile(ownerId, cell);
                return;
            }
            if (isNew)
            {
                if (cell.IsToxin) { OnCellToxified(ownerId, cell.TileId, source); }
                else { OnCellColonized(ownerId, cell.TileId, source); }
                TryConsumeNutrientPatchOnEnteredTile(ownerId, cell);
                return;
            }
            if (oldCell == null || ReferenceEquals(oldCell, cell)) return;
            if (oldCell.IsAlive)
            {
                int oldOwner = oldCell.OwnerPlayerId.GetValueOrDefault(-1);
                if (oldOwner != ownerId) OnCellInfested(ownerId, cell.TileId, oldOwner, source); else OnCellColonized(ownerId, cell.TileId, source);
            }
            else if (oldCell.IsToxin)
            {
                int oldOwner = oldCell.OwnerPlayerId.GetValueOrDefault(-1);
                OnCellOvergrown(ownerId, cell.TileId, oldOwner, source); // changed from OnCellPoisoned
            }
            else if (oldCell.IsDead)
            {
                if (cell.IsToxin) OnCellToxified(ownerId, cell.TileId, source); else OnCellReclaimed(ownerId, cell.TileId, source);
            }
            TryConsumeNutrientPatchOnEnteredTile(ownerId, cell);
        }
        public void KillFungalCell(FungalCell cell, DeathReason reason, int? killerPlayerId = null, int? attackerTileId = null)
        {
            if (cell.IsResistant) return;
            int tileId = cell.TileId;
            int ownerId = cell.OwnerPlayerId ?? -1;
            cell.MarkAsDying();
            cell.Kill(reason);
            if (cell.IsDead)
                cell.SetDeathGrowthCycle(CurrentGrowthCycle);
            RemoveControlFromPlayer(tileId);
            OnCellDeath(ownerId, tileId, reason, killerPlayerId, cell, attackerTileId);
        }
        public void ConsumeFungalCell(FungalCell cell, DeathReason reason, int? killerPlayerId = null, int? attackerTileId = null)
        {
            if (cell.IsResistant) return;
            int tileId = cell.TileId;
            int ownerId = cell.OwnerPlayerId ?? -1;
            cell.MarkAsDying();
            cell.Kill(reason);
            if (cell.IsDead)
                cell.SetDeathGrowthCycle(CurrentGrowthCycle);
            RemoveControlFromPlayer(tileId);
            RemoveCellInternal(tileId, removeControl: false);
            OnCellDeath(ownerId, tileId, reason, killerPlayerId, cell, attackerTileId);
        }
        public bool TryReclaimDeadCell(int playerId, int tileId, GrowthSource reclaimGrowthSource, bool requireSameOwner = true)
        {
            var tile = GetTileById(tileId);
            if (tile?.FungalCell == null || !tile.FungalCell.IsDead) return false;
            var cell = tile.FungalCell;
            if (requireSameOwner && cell.OwnerPlayerId != playerId) return false;
            cell.Reclaim(playerId, reclaimGrowthSource);
            cell.MarkAsNewlyGrown();
            cell.SetBirthRound(CurrentRound);
            tileIdToCell[cell.TileId] = cell;
            Players[playerId].AddControlledTile(tileId);
            OnCellReclaimed(playerId, cell.TileId, reclaimGrowthSource);
            OnDeadCellReclaim?.Invoke(cell, playerId);
            if (reclaimGrowthSource == GrowthSource.RegenerativeHyphae) OnRegenerativeHyphaeReclaimed(playerId, cell.TileId);
            TryConsumeNutrientPatchOnEnteredTile(playerId, cell);
            return true;
        }
        public void RemoveControlFromPlayer(int tileId)
        {
            foreach (var p in Players) p.ControlledTileIds.Remove(tileId);
        }

        private void TryConsumeNutrientPatchOnEnteredTile(int playerId, FungalCell cell)
        {
            if (playerId < 0
                || cell == null
                || !cell.IsAlive
                || !cell.IsNewlyGrown
                || (cell.SourceOfGrowth ?? GrowthSource.Unknown) == GrowthSource.InitialSpore)
            {
                return;
            }

            BoardTile? tile = GetTileById(cell.TileId);
            NutrientPatch? nutrientPatch = tile?.NutrientPatch;
            if (tile == null || nutrientPatch == null)
            {
                return;
            }

            List<int> clusterTileIds = GetNutrientClusterTileIds(cell.TileId).Distinct().ToList();
            if (clusterTileIds.Count == 0)
            {
                return;
            }

            foreach (int clusterTileId in clusterTileIds)
            {
                GetTileById(clusterTileId)?.ClearNutrientPatch();
            }

            // Rhizomorphic Hunger: treat patch as one cluster size bigger for reward calculation
            bool hasRhizomorphicHunger = playerId >= 0 && playerId < Players.Count
                && Players[playerId].HasAdaptation(Campaign.AdaptationIds.RhizomorphicHunger);
            int effectiveClusterSize = nutrientPatch.ClusterTileCount
                + (hasRhizomorphicHunger ? Config.AdaptationGameBalance.RhizomorphicHungerClusterSizeBonus : 0);

            int effectiveRewardAmount = nutrientPatch.RewardType switch
            {
                NutrientRewardType.MutationPoints => hasRhizomorphicHunger
                    ? effectiveClusterSize
                    : nutrientPatch.RewardAmount,
                NutrientRewardType.FreeGrowth => ApplySporemealGrowth(playerId, cell.TileId, clusterTileIds),
                NutrientRewardType.MycovariantDraft => QueueHypervariationDraft(playerId),
                _ => 0
            };

            ApplyNutrientReward(playerId, cell.TileId, cell.TileId, nutrientPatch, effectiveRewardAmount, clusterTileIds);
        }

        private int ApplySporemealGrowth(int playerId, int originTileId, IReadOnlyList<int> clusterTileIds)
        {
            if (playerId < 0 || playerId >= Players.Count)
            {
                return 0;
            }

            Player player = Players[playerId];
            var clusterTileSet = new HashSet<int>(clusterTileIds);
            var visitedTileIds = new HashSet<int> { originTileId };
            var frontierTileIds = new Queue<int>();
            frontierTileIds.Enqueue(originTileId);

            int freeGrowthsApplied = 0;
            while (frontierTileIds.Count > 0)
            {
                int frontierTileId = frontierTileIds.Dequeue();
                foreach (BoardTile neighbor in GetOrthogonalNeighbors(frontierTileId))
                {
                    if (!clusterTileSet.Contains(neighbor.TileId) || !visitedTileIds.Add(neighbor.TileId))
                    {
                        continue;
                    }

                    if (SpawnSporeForPlayer(player, neighbor.TileId, GrowthSource.SporemealPatch))
                    {
                        freeGrowthsApplied++;
                        frontierTileIds.Enqueue(neighbor.TileId);
                    }
                }
            }

            return freeGrowthsApplied;
        }

        private void ApplyNutrientReward(int playerId, int nutrientTileId, int destinationTileId, NutrientPatch nutrientPatch, int effectiveRewardAmount, IReadOnlyList<int>? affectedTileIds = null)
        {
            if (playerId < 0 || playerId >= Players.Count)
            {
                return;
            }

            switch (nutrientPatch.RewardType)
            {
                case NutrientRewardType.MutationPoints:
                    Players[playerId].AddMutationPoints(effectiveRewardAmount);
                    OnMutationPointsEarned(playerId, effectiveRewardAmount);
                    break;
                case NutrientRewardType.FreeGrowth:
                case NutrientRewardType.MycovariantDraft:
                    break;
            }

            OnNutrientPatchConsumed(playerId, nutrientTileId, destinationTileId, nutrientPatch.PatchType, nutrientPatch.RewardType, effectiveRewardAmount);
            OnSpecialBoardEventTriggered(new SpecialBoardEventArgs(
                SpecialBoardEventKind.NutrientPatchConsumed,
                playerId,
                nutrientTileId,
                destinationTileId,
                affectedTileIds ?? new[] { nutrientTileId, destinationTileId },
                nutrientPatch.PatchType,
                nutrientPatch.RewardType,
                effectiveRewardAmount,
                nutrientPatch.Source));
        }

        private int QueueHypervariationDraft(int playerId)
        {
            if (playerId < 0 || playerId >= Players.Count)
            {
                return 0;
            }

            pendingHypervariationDraftPlayerIds.Enqueue(playerId);
            return 1;
        }
        #endregion

        #region Metrics / Counts
        public int CountReclaimedCellsByPlayer(int playerId) => tileIdToCell.Values.Count(c => c.CellType == FungalCellType.Alive && c.OwnerPlayerId == playerId && c.OriginalOwnerPlayerId == playerId && c.ReclaimCount > 0);
        #endregion

        #region Cached / Phase Helpers
        public void OnMutationPhaseStart() => MutationPhaseStart?.Invoke();
        public void OnPreGrowthPhase() => PreGrowthPhase?.Invoke();
        public void UpdateCachedOccupiedTileRatio() => CachedOccupiedTileRatio = GetOccupiedTileRatio();

        private void ApplyPermanentBlockedTiles(IEnumerable<int>? blockedTileIds)
        {
            if (blockedTileIds == null)
            {
                return;
            }

            foreach (int tileId in blockedTileIds.Distinct())
            {
                if (tileId < 0 || tileId >= TotalTiles)
                {
                    continue;
                }

                permanentlyBlockedTileIds.Add(tileId);
                GetTileById(tileId)?.SetBlocked(true);
            }
        }

        private void RebuildBoardShapeMetadata()
        {
            playableEdgeTileIds.Clear();
            playableEdgeDistanceByTileId.Clear();
            cornerTileIdsByCorner.Clear();
            foreach (var tile in AllTiles())
            {
                tile.SetEdgeOfBoard(false);
            }

            var playableTileIds = AllTiles()
                .Where(tile => !tile.IsBlocked)
                .Select(tile => tile.TileId)
                .ToList();

            if (playableTileIds.Count == 0)
            {
                return;
            }

            bool[,] exteriorBlockedOrVoid = BuildExteriorBlockedOrVoidMap();
            BuildPlayableEdgeTileIds(exteriorBlockedOrVoid);
            foreach (int tileId in playableEdgeTileIds)
            {
                GetTileById(tileId)?.SetEdgeOfBoard(true);
            }

            BuildPlayableEdgeDistances();
            BuildCornerTileIds(playableTileIds);
        }

        private bool[,] BuildExteriorBlockedOrVoidMap()
        {
            int expandedWidth = Width + 2;
            int expandedHeight = Height + 2;
            var visited = new bool[expandedWidth, expandedHeight];
            var queue = new Queue<(int x, int y)>();
            queue.Enqueue((0, 0));
            visited[0, 0] = true;

            int[] dx = { -1, 1, 0, 0 };
            int[] dy = { 0, 0, -1, 1 };

            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();
                for (int i = 0; i < dx.Length; i++)
                {
                    int nx = x + dx[i];
                    int ny = y + dy[i];
                    if (nx < 0 || ny < 0 || nx >= expandedWidth || ny >= expandedHeight || visited[nx, ny])
                    {
                        continue;
                    }

                    if (!IsExteriorTraversable(nx, ny))
                    {
                        continue;
                    }

                    visited[nx, ny] = true;
                    queue.Enqueue((nx, ny));
                }
            }

            return visited;
        }

        private bool IsExteriorTraversable(int expandedX, int expandedY)
        {
            int boardX = expandedX - 1;
            int boardY = expandedY - 1;
            if (boardX < 0 || boardY < 0 || boardX >= Width || boardY >= Height)
            {
                return true;
            }

            return Grid[boardX, boardY].IsBlocked;
        }

        private void BuildPlayableEdgeTileIds(bool[,] exteriorBlockedOrVoid)
        {
            int[] dx = { -1, 1, 0, 0 };
            int[] dy = { 0, 0, -1, 1 };

            foreach (var tile in AllTiles())
            {
                if (tile.IsBlocked)
                {
                    continue;
                }

                for (int i = 0; i < dx.Length; i++)
                {
                    int nx = tile.X + dx[i];
                    int ny = tile.Y + dy[i];
                    if (nx < 0 || ny < 0 || nx >= Width || ny >= Height)
                    {
                        playableEdgeTileIds.Add(tile.TileId);
                        break;
                    }

                    if (Grid[nx, ny].IsBlocked && exteriorBlockedOrVoid[nx + 1, ny + 1])
                    {
                        playableEdgeTileIds.Add(tile.TileId);
                        break;
                    }
                }
            }

            if (playableEdgeTileIds.Count == 0)
            {
                foreach (var tile in AllTiles())
                {
                    if (!tile.IsBlocked)
                    {
                        playableEdgeTileIds.Add(tile.TileId);
                    }
                }
            }
        }

        private void BuildPlayableEdgeDistances()
        {
            var queue = new Queue<int>();
            foreach (int tileId in playableEdgeTileIds)
            {
                playableEdgeDistanceByTileId[tileId] = 1;
                queue.Enqueue(tileId);
            }

            while (queue.Count > 0)
            {
                int tileId = queue.Dequeue();
                int nextDistance = playableEdgeDistanceByTileId[tileId] + 1;
                foreach (var neighbor in GetOrthogonalNeighbors(tileId))
                {
                    if (neighbor.IsBlocked || playableEdgeDistanceByTileId.ContainsKey(neighbor.TileId))
                    {
                        continue;
                    }

                    playableEdgeDistanceByTileId[neighbor.TileId] = nextDistance;
                    queue.Enqueue(neighbor.TileId);
                }
            }
        }

        private void BuildCornerTileIds(IReadOnlyCollection<int> playableTileIds)
        {
            var anchorByCorner = new Dictionary<BoardCorner, (int x, int y)>
            {
                [BoardCorner.TopLeft] = (0, 0),
                [BoardCorner.TopRight] = (Width - 1, 0),
                [BoardCorner.BottomRight] = (Width - 1, Height - 1),
                [BoardCorner.BottomLeft] = (0, Height - 1)
            };

            var candidateTileIds = playableEdgeTileIds.Count > 0
                ? playableEdgeTileIds.ToList()
                : playableTileIds.ToList();
            var assigned = new HashSet<int>();

            foreach (BoardCorner corner in Enum.GetValues(typeof(BoardCorner)))
            {
                var anchor = anchorByCorner[corner];
                int chosenTileId = ChooseCornerTileId(candidateTileIds, assigned, anchor);
                cornerTileIdsByCorner[corner] = chosenTileId;
                assigned.Add(chosenTileId);
            }
        }

        private int ChooseCornerTileId(IReadOnlyCollection<int> candidateTileIds, HashSet<int> assignedTileIds, (int x, int y) anchor)
        {
            var preferredCandidateIds = candidateTileIds.Where(tileId => !assignedTileIds.Contains(tileId)).ToList();
            var searchPool = preferredCandidateIds.Count > 0 ? preferredCandidateIds : candidateTileIds;

            return searchPool
                .Select(tileId =>
                {
                    var (x, y) = GetXYFromTileId(tileId);
                    int dx = x - anchor.x;
                    int dy = y - anchor.y;
                    return new
                    {
                        tileId,
                        squaredDistance = (dx * dx) + (dy * dy),
                        manhattanDistance = Math.Abs(dx) + Math.Abs(dy)
                    };
                })
                .OrderBy(candidate => candidate.squaredDistance)
                .ThenBy(candidate => candidate.manhattanDistance)
                .ThenBy(candidate => candidate.tileId)
                .First()
                .tileId;
        }
        public void UpdateCachedDecayPhaseContext() { if (CachedDecayPhaseContext == null) CachedDecayPhaseContext = new DecayPhaseContext(this, Players); }
        public void ClearCachedDecayPhaseContext() => CachedDecayPhaseContext = null;
        public void OnNecrophyticBloomActivatedEvent() => NecrophyticBloomActivatedEvent?.Invoke();

        public void RestoreRoundState(
            int currentRound,
            int currentGrowthCycle,
            bool necrophyticBloomActivated,
            IEnumerable<int>? pendingHypervariationDraftPlayerIds)
        {
            CurrentRound = Math.Max(1, currentRound);
            CurrentGrowthCycle = Math.Max(0, currentGrowthCycle);
            NecrophyticBloomActivated = necrophyticBloomActivated;
            CachedDecayPhaseContext = null;
            CurrentRoundContext.Reset();

            this.pendingHypervariationDraftPlayerIds.Clear();
            if (pendingHypervariationDraftPlayerIds == null)
            {
                return;
            }

            foreach (int playerId in pendingHypervariationDraftPlayerIds)
            {
                if (playerId >= 0)
                {
                    this.pendingHypervariationDraftPlayerIds.Enqueue(playerId);
                }
            }
        }
        public void OnCatabolicRebirth(CatabolicRebirthEventArgs e) => CatabolicRebirth?.Invoke(this, e);
        public void OnToxinPlaced(ToxinPlacedEventArgs e) => ToxinPlaced?.Invoke(this, e);
        public void FireCellPoisonedEvent(int playerId, int tileId, int oldOwnerId, GrowthSource source) => OnCellPoisoned(playerId, tileId, oldOwnerId, source);
        #endregion

        #region Growth Cycle / Aging / Toxins
        public void ExpireToxinTiles(int currentGrowthCycle, ISimulationObserver observer)
        {
            foreach (var toxinCell in AllToxinFungalCells())
            {
                var adjacent = GetOrthogonalNeighbors(toxinCell.TileId);
                bool shouldAgeDouble = false;
                foreach (var t in adjacent)
                {
                    var c = t.FungalCell;
                    if (c != null && c.IsDead && c.OwnerPlayerId.HasValue)
                    {
                        var owner = Players.FirstOrDefault(p => p.PlayerId == c.OwnerPlayerId.Value);
                        var catabolicRebirth = MutationRegistry.GetById(MutationIds.CatabolicRebirth);
                        if (owner != null && catabolicRebirth != null && owner.GetMutationLevel(MutationIds.CatabolicRebirth) == catabolicRebirth.MaxLevel)
                        {
                            shouldAgeDouble = true;
                            observer.RecordCatabolicRebirthAgedToxin(owner.PlayerId, 1);
                            break;
                        }
                    }
                }
                if (shouldAgeDouble) toxinCell.IncrementGrowthAge();
            }
            var toxins = AllToxinFungalCells().ToList();
            foreach (var cell in toxins)
            {
                if (cell.HasToxinExpired())
                {
                    int? toxinOwnerId = cell.OwnerPlayerId;
                    RaiseToxinExpired(new ToxinExpiredEventArgs(cell.TileId, toxinOwnerId));
                    RemoveCellInternal(cell.TileId, removeControl: true);
                }
            }
        }
        #endregion

        #region Geometry Helpers
        public List<int> GetTileLine(int startTileId, CardinalDirection direction, int length, bool includeStartingTile = false)
        {
            var result = new List<int>();
            int current = startTileId;
            if (includeStartingTile)
            {
                result.Add(current);
                if (result.Count >= length) return result;
            }
            for (int i = 0; i < length; i++)
            {
                int next = GetNeighborTileId(current, direction);
                if (next == -1) break;
                result.Add(next);
                if (result.Count >= length) break;
                current = next;
            }
            return result;
        }
        public List<int> GetTileCone(int startTileId, CardinalDirection direction)
            => GetTileCone(startTileId, direction, MycovariantGameBalance.JettingMyceliumIToxinRowWidths, 0);

        public List<int> GetTileCone(int startTileId, CardinalDirection direction, IReadOnlyList<int> rowWidths, int distanceOffset = 0)
        {
            var result = new List<int>();
            var (startX, startY) = GetXYFromTileId(startTileId);
            var (dirX, dirY) = GetDirectionVector(direction);
            var (perpX, perpY) = GetPerpendicularVector(direction);
            for (var rowIndex = 0; rowIndex < rowWidths.Count; rowIndex++)
            {
                AddConeRow(result, startX, startY, dirX, dirY, perpX, perpY, rowWidths[rowIndex], distanceOffset + rowIndex + 1);
            }

            return result;
        }
        private (int dx, int dy) GetDirectionVector(CardinalDirection direction) => direction switch
        {
            CardinalDirection.North => (0, 1),
            CardinalDirection.South => (0, -1),
            CardinalDirection.East => (1, 0),
            CardinalDirection.West => (-1, 0),
            _ => (0, 0)
        };
        private (int perpX, int perpY) GetPerpendicularVector(CardinalDirection direction) => direction switch
        {
            CardinalDirection.North => (1, 0),
            CardinalDirection.South => (1, 0),
            CardinalDirection.East => (0, 1),
            CardinalDirection.West => (0, 1),
            _ => (0, 0)
        };
        private void AddConeRow(List<int> result, int startX, int startY, int dirX, int dirY, int perpX, int perpY, int rowWidth, int distanceFromSource)
        {
            int centerX = startX + distanceFromSource * dirX;
            int centerY = startY + distanceFromSource * dirY;
            int leftSpan = (rowWidth - 1) / 2;
            int rightSpan = rowWidth / 2;
            for (int offset = -leftSpan; offset <= rightSpan; offset++)
            {
                int tileX = centerX + offset * perpX;
                int tileY = centerY + offset * perpY;
                if (tileX >= 0 && tileX < Width && tileY >= 0 && tileY < Height)
                {
                    int tileId = tileY * Width + tileX;
                    if (!result.Contains(tileId)) result.Add(tileId);
                }
            }
        }
        public int GetNeighborTileId(int tileId, CardinalDirection direction)
        {
            int x = tileId % Width; int y = tileId / Width;
            switch (direction)
            {
                case CardinalDirection.North: y += 1; break;
                case CardinalDirection.South: y -= 1; break;
                case CardinalDirection.East: x += 1; break;
                case CardinalDirection.West: x -= 1; break;
            }
            if (x < 0 || x >= Width || y < 0 || y >= Height) return -1;
            return y * Width + x;
        }
        #endregion

        #region Spore / Death Effects
        public void TryTriggerSporeOnDeath(Player player, Random rng, ISimulationObserver observer)
        {
            float dropChance = player.GetMutationEffect(MutationType.Necrosporulation);
            if (dropChance <= 0f || rng.NextDouble() > dropChance) return;

            int selectedTileId = -1;
            int validCandidateCount = 0;
            foreach (var tile in AllTiles())
            {
                if (tile.IsOccupiedForSporePlacement || IsTileBlockedForOccupation(tile.TileId))
                {
                    continue;
                }

                validCandidateCount++;
                if (rng.Next(validCandidateCount) == 0)
                {
                    selectedTileId = tile.TileId;
                }
            }

            if (selectedTileId < 0)
            {
                return;
            }

            if (SpawnSporeForPlayer(player, selectedTileId, GrowthSource.Necrosporulation))
            {
                OnSporeDrop(player.PlayerId, selectedTileId, MutationType.Necrosporulation);
                observer.ReportNecrosporeDrop(player.PlayerId, 1);
            }
        }
        #endregion

        #region Takeover Logic
        public FungalCellTakeoverResult TakeoverCell(int tileId, int newOwnerPlayerId, bool allowToxin, GrowthSource source, List<Player> players, Random rng, ISimulationObserver observer)
        {
            var tile = GetTileById(tileId);
            if (tile == null) return FungalCellTakeoverResult.Invalid;
            var existing = tile.FungalCell;
            if (existing == null) return FungalCellTakeoverResult.Invalid;
            if (existing.IsResistant) return FungalCellTakeoverResult.Invalid;
            if (existing.IsAlive && existing.OwnerPlayerId == newOwnerPlayerId) return FungalCellTakeoverResult.AlreadyOwned;

            var newCell = new FungalCell(ownerPlayerId: newOwnerPlayerId, tileId: tileId, source: source, lastOwnerPlayerId: existing.OwnerPlayerId);
            if (existing.IsAlive) { PlaceFungalCell(newCell); return FungalCellTakeoverResult.Infested; }
            if (existing.IsDead) { PlaceFungalCell(newCell); return FungalCellTakeoverResult.Reclaimed; }
            if (existing.IsToxin)
            {
                if (!allowToxin) return FungalCellTakeoverResult.Invalid;
                PlaceFungalCell(newCell);
                return FungalCellTakeoverResult.Overgrown;
            }
            return FungalCellTakeoverResult.Invalid;
        }
        #endregion

        #region Round / Cycle
        public void IncrementGrowthCycle() => CurrentGrowthCycle++;
        public void IncrementRound()
        {
            CurrentRound++;
            CurrentRoundContext.Reset();
        }
        #endregion
    }
}
