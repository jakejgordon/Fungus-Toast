using FungusToast.Core.Board;
using FungusToast.Core.Campaign;
using FungusToast.Core.Config;
using FungusToast.Core.Death;
using FungusToast.Core.Events;
using FungusToast.Core.Growth;
using FungusToast.Core.Metrics;
using FungusToast.Core.Mutations;
using FungusToast.Core.Players;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FungusToast.Core.Phases
{
    /// <summary>
    /// Handles all mutation effects related to the Fungicide category.
    /// </summary>
    public static class FungicideMutationProcessor
    {
        /// <summary>
        /// Checks if any adjacent enemy cell applies a Putrefactive Mycotoxin effect.
        /// </summary>
        public static bool CheckPutrefactiveMycotoxin(
            FungalCell target,
            GameBoard board,
            List<Player> players,
            double? roll,
            out float chance,
            out int? killerPlayerId,
            out int? attackerTileId,
            Random rng,
            ISimulationObserver observer)
        {
            chance = 0f;
            killerPlayerId = null;
            attackerTileId = null;

            // Build list of (playerId, effect, tileId) tuples for each orthogonally adjacent enemy with effect > 0
            var effects = new List<(int playerId, float effect, int tileId)>();

            foreach (var neighborTile in board.GetOrthogonalNeighbors(target.TileId))
            {
                var neighbor = neighborTile.FungalCell;
                if (neighbor is null || !neighbor.IsAlive) continue; // Only living cells can apply Putrefactive Mycotoxin
                if (neighbor.OwnerPlayerId == target.OwnerPlayerId) continue;
                if (!neighbor.OwnerPlayerId.HasValue) continue;

                var enemy = FindPlayer(players, neighbor.OwnerPlayerId.Value);
                if (enemy == null) continue;

                float baseEffect = enemy.GetMutationEffect(MutationType.AdjacentFungicide);
                
                // Apply Putrefactive Cascade effectiveness bonus
                int cascadeLevel = enemy.GetMutationLevel(MutationIds.PutrefactiveCascade);
                float cascadeBonus = cascadeLevel * GameBalance.PutrefactiveCascadeEffectivenessBonus;
                float totalEffect = baseEffect + cascadeBonus;

                if (totalEffect > 0f)
                {
                    effects.Add((enemy.PlayerId, totalEffect, neighborTile.TileId));
                    chance += totalEffect;
                }
            }

            foreach (var marker in board.GetActiveChemobeacons())
            {
                var beaconOwner = FindPlayer(players, marker.PlayerId);
                if (beaconOwner == null) continue;
                if (beaconOwner.PlayerId == target.OwnerPlayerId) continue;
                if (!IsPutrefactiveBeaconAuraActive(beaconOwner, target, marker, board)) continue;

                float baseEffect = beaconOwner.GetMutationEffect(MutationType.AdjacentFungicide);

                int cascadeLevel = beaconOwner.GetMutationLevel(MutationIds.PutrefactiveCascade);
                float cascadeBonus = cascadeLevel * GameBalance.PutrefactiveCascadeEffectivenessBonus;
                float totalEffect = baseEffect + cascadeBonus;

                if (totalEffect > 0f)
                {
                    effects.Add((beaconOwner.PlayerId, totalEffect, marker.TileId));
                    chance += totalEffect;
                }
            }

            if (chance <= 0f)
                return false;

            // Putrefactive Resilience: reduce kill chance when target has this adaptation
            if (target.OwnerPlayerId.HasValue)
            {
                var targetPlayer = players.FirstOrDefault(p => p.PlayerId == target.OwnerPlayerId.Value);
                if (targetPlayer?.HasAdaptation(AdaptationIds.PutrefactiveResilience) == true)
                    chance -= AdaptationGameBalance.PutrefactiveResilienceKillChanceReduction;
            }
            if (chance <= 0f)
                return false;

            // The toxin rolls on its own: a caller that has no roll lets this method draw one, and only
            // when an attacker is in range, so cells with no toxin exposure consume no randomness.
            double toxinRoll = roll ?? rng.NextDouble();
            if (toxinRoll >= chance)
                return false;

            // Proportional interval assignment for fairness: each attacker owns a slice of the summed
            // effects. Scale the roll onto the unreduced total so a resistance reduction keeps the split.
            float summedEffects = 0f;
            foreach (var effect in effects)
                summedEffects += effect.effect;
            double sliceRoll = toxinRoll * (summedEffects / chance);
            float runningTotal = 0f;
            foreach (var (playerId, effect, tileId) in effects)
            {
                runningTotal += effect;
                if (sliceRoll < runningTotal)
                {
                    killerPlayerId = playerId;
                    attackerTileId = tileId;
                    break;
                }
            }

            if (!killerPlayerId.HasValue && effects.Count > 0)
            {
                // Floating-point edge: the scaled roll can land on the very top of the last slice.
                killerPlayerId = effects[effects.Count - 1].playerId;
                attackerTileId = effects[effects.Count - 1].tileId;
            }

            return true;
        }

        private static Player? FindPlayer(List<Player> players, int playerId)
        {
            foreach (var player in players)
            {
                if (player.PlayerId == playerId)
                    return player;
            }

            return null;
        }

        private static bool IsPutrefactiveBeaconAuraActive(
            Player beaconOwner,
            FungalCell target,
            GameBoard.ChemobeaconMarker marker,
            GameBoard board)
        {
            if (beaconOwner.GetMutationLevel(MutationIds.PutrefactiveMycotoxin) < GameBalance.PutrefactiveMycotoxinMaxLevel)
            {
                return false;
            }

            if (!beaconOwner.IsSurgeActive(MutationIds.ChemotacticBeacon))
            {
                return false;
            }

            var targetTile = board.GetTileById(target.TileId);
            var markerTile = board.GetTileById(marker.TileId);
            if (targetTile == null || markerTile == null)
            {
                return false;
            }

            int dx = Math.Abs(targetTile.X - markerTile.X);
            int dy = Math.Abs(targetTile.Y - markerTile.Y);
            return Math.Max(dx, dy) <= 2;
        }

        /// <summary>
        /// Applies toxin aura deaths (Mycotoxin Potentiation effect).
        /// </summary>
        public static void ApplyToxinAuraDeaths(GameBoard board,
                                         List<Player> players,
                                         Random rng,
                                         ISimulationObserver simulationObserver)
        {
            foreach (var tile in board.AllToxinTiles())
            {
                var toxinCell = tile.FungalCell!;
                int? ownerId = toxinCell.OwnerPlayerId;
                Player? owner = players.FirstOrDefault(p => p.PlayerId == ownerId);
                if (owner == null)
                    continue;

                float killChance = owner.GetMutationEffect(MutationType.ToxinKillAura);
                if (owner.HasAdaptation(AdaptationIds.MycotoxicHalo))
                {
                    killChance += AdaptationGameBalance.MycotoxicHaloOrthogonalKillChanceBonus;
                }

                killChance = Math.Clamp(killChance, 0f, 1f);
                if (killChance <= 0f)
                    continue;

                int killCount = 0;

                foreach (var neighborTile in board.GetAdjacentLivingTiles(tile.TileId, excludePlayerId: owner.PlayerId))
                {
                    float effectiveKillChance = killChance;
                    var neighborOwner = players.FirstOrDefault(p => p.PlayerId == neighborTile.FungalCell!.OwnerPlayerId);
                    if (neighborOwner?.HasAdaptation(AdaptationIds.PutrefactiveResilience) == true)
                        effectiveKillChance -= AdaptationGameBalance.PutrefactiveResilienceKillChanceReduction;
                    if (rng.NextDouble() < effectiveKillChance)
                    {
                        board.KillFungalCell(neighborTile.FungalCell!, DeathReason.MycotoxinPotentiation, owner.PlayerId);
                        killCount++;
                    }
                }

                if (killCount > 0)
                {
                    simulationObserver.RecordAttributedKill(owner.PlayerId, DeathReason.MycotoxinPotentiation, killCount);
                }
            }
        }

        /// <summary>
        /// Handles Sporicidal Bloom spore drops during decay phase.
        /// Enhanced with Competitive Antagonism surge targeting.
        /// </summary>
        public static void OnDecayPhase_SporicidalBloom(
            GameBoard board,
            List<Player> players,
            Random rng,
            ISimulationObserver observer,
            DecayPhaseContext decayPhaseContext)
        {
            var (allMutations, _) = MutationRepository.BuildFullMutationSet();
            Mutation sporocidalBloom = allMutations[MutationIds.SporicidalBloom];

            foreach (var player in players)
            {
                int level = player.GetMutationLevel(MutationIds.SporicidalBloom);
                if (level <= 0) continue;

                // Count living cells for this player
                var yourLivingIds = board.AllTiles()
                    .Where(t => t.FungalCell is { IsAlive: true, OwnerPlayerId: var oid } && oid == player.PlayerId)
                    .Select(t => t.TileId)
                    .ToHashSet();

                int livingCellCount = yourLivingIds.Count;
                int sporesToDrop = (int)Math.Floor(livingCellCount * level * GameBalance.SporicialBloomEffectPerLevel);
                if (sporesToDrop <= 0) continue;

                // Filter out tiles that contain the player's living or dead cells
                var availableTiles = board.AllTiles()
                    .Where(t => {
                        var cell = t.FungalCell;
                        // Exclude tiles with player's own living or dead cells
                        return !board.IsTileBlockedForOccupation(t.TileId)
                            && !(cell != null && cell.OwnerPlayerId == player.PlayerId)
                            && !t.HasNutrientPatch;
                    })
                    .ToList();

                if (availableTiles.Count == 0) continue;

                // Check if Competitive Antagonism surge is active for enhanced targeting
                bool hasCompetitiveAntagonism = player.IsSurgeActive(MutationIds.CompetitiveAntagonism);

                // Max level bonus: Remove 25% of empty tiles to increase enemy targeting
                bool isMaxLevel = level >= GameBalance.SporicidalBloomMaxLevel;
                if (isMaxLevel)
                {
                    availableTiles = ApplySporicidalBloomMaxLevelBonus(availableTiles, rng);
                }

                // Competitive Antagonism enhancement
                if (hasCompetitiveAntagonism)
                {
                    availableTiles = ApplyCompetitiveAntagonismSporicidalBloomTargeting(
                        availableTiles, player, players, board, rng, decayPhaseContext);

                    // Record the competitive targeting effect
                    int targetsAffected = Math.Min(sporesToDrop, availableTiles.Count);
                    if (targetsAffected > 0)
                    {
                        observer.RecordCompetitiveAntagonismTargeting(player.PlayerId, targetsAffected);
                    }
                }

                int kills = 0, toxified = 0;
                int toxinLifespan = ToxinHelper.GetToxinExpirationAge(player, GameBalance.DefaultToxinDuration);

                for (int i = 0; i < sporesToDrop; i++)
                {
                    var target = availableTiles[rng.Next(availableTiles.Count)];

                    // Re-read cell state at iteration time: reactive effects fired by earlier
                    // iterations (NecrotoxicConversion, NecrophoricAdaptation, etc.) can change
                    // tile occupancy between snapshot and iteration.
                    var cell = target.FungalCell;

                    if (cell != null && cell.IsAlive)
                    {
                        // Enemy cell: kill and toxify (use helper)
                        ToxinHelper.KillAndToxify(board, target.TileId, toxinLifespan, DeathReason.SporicidalBloom, GrowthSource.SporicidalBloom, player);
                        kills++;
                    }
                    else if (cell == null || !cell.IsAlive)
                    {
                        // Re-check at call site: skip if the tile has been reclaimed as alive
                        // since the branch check above (e.g., via NecrotoxicConversion).
                        var currentCell = target.FungalCell;
                        if (currentCell != null && currentCell.IsAlive)
                            continue;

                        // Empty tile or existing toxin: place/refresh toxin
                        ToxinHelper.ConvertToToxin(board, target.TileId, toxinLifespan, GrowthSource.SporicidalBloom, player);
                        toxified++;
                    }
                }

                // Report total spores dropped for this player (once per player per round)
                int actualDrops = kills + toxified;
                if (actualDrops > 0)
                {
                    observer.ReportSporicidalSporeDrop(player.PlayerId, actualDrops);
                }
            }
        }

        /// <summary>
        /// Applies the max level bonus for Sporicidal Bloom by removing 25% of empty tiles.
        /// </summary>
        private static List<BoardTile> ApplySporicidalBloomMaxLevelBonus(List<BoardTile> availableTiles, Random rng)
        {
            // Separate empty tiles from enemy tiles
            var emptyTiles = availableTiles.Where(t => !t.IsOccupiedForSporePlacement).ToList();
            var nonEmptyTiles = availableTiles.Where(t => t.IsOccupiedForSporePlacement).ToList();

            // Remove 25% of empty tiles randomly
            int emptyTilesToRemove = (int)Math.Floor(emptyTiles.Count * 0.25f);
            for (int i = 0; i < emptyTilesToRemove && emptyTiles.Count > 0; i++)
            {
                int removeIndex = rng.Next(emptyTiles.Count);
                emptyTiles.RemoveAt(removeIndex);
            }

            // Recombine the lists
            return nonEmptyTiles.Concat(emptyTiles).ToList();
        }

        /// <summary>
        /// Applies Competitive Antagonism targeting enhancements to Sporicidal Bloom.
        /// Further reduces empty tiles and eliminates tiles from smaller colony players.
        /// </summary>
        private static List<BoardTile> ApplyCompetitiveAntagonismSporicidalBloomTargeting(
            List<BoardTile> availableTiles,
            Player currentPlayer,
            List<Player> allPlayers,
            GameBoard board,
            Random rng,
            DecayPhaseContext decayPhaseContext)
        {
            // Use DecayPhaseContext for optimized colony size categorization
            var (largerColonies, smallerColonies) = decayPhaseContext.GetColonySizeCategorization(currentPlayer);
            var smallerColonyPlayerIds = smallerColonies.Select(p => p.PlayerId).ToHashSet();
            var largerColonyPlayerIds = largerColonies.Select(p => p.PlayerId).ToHashSet();

            // Separate tiles by type
            var emptyTiles = new List<BoardTile>();
            var largerColonyTiles = new List<BoardTile>();
            var smallerColonyTiles = new List<BoardTile>();

            foreach (var tile in availableTiles)
            {
                var cell = tile.FungalCell;
                if (cell == null)
                {
                    emptyTiles.Add(tile);
                    continue;
                }

                if (!cell.OwnerPlayerId.HasValue)
                    continue;

                int ownerId = cell.OwnerPlayerId.Value;
                if (largerColonyPlayerIds.Contains(ownerId))
                {
                    largerColonyTiles.Add(tile);
                }
                else if (smallerColonyPlayerIds.Contains(ownerId))
                {
                    smallerColonyTiles.Add(tile);
                }
            }

            // 1. Remove additional 25% of empty tiles (stacks with max level bonus)
            int emptyTilesToRemove = (int)Math.Floor(emptyTiles.Count * GameBalance.CompetitiveAntagonismSporicidalBloomEmptyTileReduction);
            for (int i = 0; i < emptyTilesToRemove && emptyTiles.Count > 0; i++)
            {
                int removeIndex = rng.Next(emptyTiles.Count);
                emptyTiles.RemoveAt(removeIndex);
            }

            // 2. Remove 75% of smaller colony tiles (living, dead, and toxins)
            int smallerColonyTilesToRemove = (int)Math.Floor(smallerColonyTiles.Count * GameBalance.CompetitiveAntagonismSporicidalBloomSmallerColonyReduction);
            for (int i = 0; i < smallerColonyTilesToRemove && smallerColonyTiles.Count > 0; i++)
            {
                int removeIndex = rng.Next(smallerColonyTiles.Count);
                smallerColonyTiles.RemoveAt(removeIndex);
            }

            // Combine remaining tiles: prioritize larger colonies, then smaller colonies, then empty
            return largerColonyTiles.Concat(smallerColonyTiles).Concat(emptyTiles).ToList();
        }

        /// <summary>
        /// Handles Necrotoxic Conversion effect when cells die to toxin effects.
        /// </summary>
        public static void OnCellDeath_NecrotoxicConversion(
            FungalCellDiedEventArgs eventArgs,
            GameBoard board,
            List<Player> players,
            Random rng,
            ISimulationObserver observer)
        {
            // Only applies to toxin-based deaths (including cascade deaths)
            if (eventArgs.Reason != DeathReason.PutrefactiveMycotoxin &&
                eventArgs.Reason != DeathReason.SporicidalBloom &&
                eventArgs.Reason != DeathReason.MycotoxinPotentiation &&
                eventArgs.Reason != DeathReason.PutrefactiveCascade &&
                eventArgs.Reason != DeathReason.PutrefactiveCascadePoison)
                return;

            // Must know the killer (the player whose toxin killed this cell)
            if (!eventArgs.KillerPlayerId.HasValue)
                return;

            int killerPlayerId = eventArgs.KillerPlayerId.Value;
            var killerPlayer = players.FirstOrDefault(p => p.PlayerId == killerPlayerId);
            if (killerPlayer == null)
                return;

            int ntcLevel = killerPlayer.GetMutationLevel(MutationIds.NecrotoxicConversion);
            if (ntcLevel <= 0)
                return;

            var deadCell = eventArgs.Cell;
            if (deadCell == null)
                return;

            // Guard: Check if the cell is still reclaimable before attempting to reclaim
            // This prevents race conditions where the cell might have been converted to a toxin
            // or otherwise modified by other mutation effects that run in the same event cycle
            if (!deadCell.IsReclaimable)
                return;

            // No adjacency check needed. Killer just needs to have the mutation.
            float chance = ntcLevel * GameBalance.NecrotoxicConversionReclaimChancePerLevel;
            if (rng.NextDouble() < chance)
            {
                // Use the board's safe TryReclaimDeadCell method instead of calling FungalCell.Reclaim directly
                // This method handles all the validation, board state updates, and event firing properly
                bool success = board.TryReclaimDeadCell(killerPlayerId, deadCell.TileId, GrowthSource.NecrotoxicConversion, requireSameOwner: false);
                
                if (success)
                {
                    observer.RecordNecrotoxicConversionReclaim(killerPlayerId, 1);
                }
            }
        }

        /// <summary>
        /// Handles Putrefactive Rejuvenation effect when cells are killed by Putrefactive Mycotoxin.
        /// </summary>
        public static void OnCellDeath_PutrefactiveRejuvenation(
            FungalCellDiedEventArgs eventArgs,
            GameBoard board,
            List<Player> players,
            ISimulationObserver observer)
        {
            if (eventArgs.Reason != DeathReason.PutrefactiveMycotoxin || eventArgs.KillerPlayerId == null)
                return;

            var killerPlayer = players.FirstOrDefault(p => p.PlayerId == eventArgs.KillerPlayerId.Value);
            if (killerPlayer == null)
                return;

            int level = killerPlayer.GetMutationLevel(MutationIds.PutrefactiveRejuvenation);
            if (level <= 0)
                return;

            int baseRadius = GameBalance.PutrefactiveRejuvenationEffectRadius;
            int radius = (level >= GameBalance.PutrefactiveRejuvenationMaxLevel)
                ? baseRadius * GameBalance.PutrefactiveRejuvenationMaxLevelRangeRadiusMultiplier
                : baseRadius;
            int ageReduction = GameBalance.PutrefactiveRejuvenationAgeReductionPerLevel * level;

            // Find all friendly living cells within radius of the poisoned cell
            var centerTile = board.GetTileById(eventArgs.TileId);
            if (centerTile == null)
                return;

            var affectedCells = board.GetAllCellsOwnedBy(killerPlayer.PlayerId)
                .Where(cell => {
                    if (!cell.IsAlive) return false;
                    var tile = board.GetTileById(cell.TileId);
                    return tile != null && tile.DistanceTo(centerTile) <= radius;
                })
                .ToList();

            int totalCyclesReduced = 0;
            foreach (var cell in affectedCells)
            {
                totalCyclesReduced += cell.ReduceGrowthCycleAge(ageReduction);
            }
            if (observer != null && totalCyclesReduced > 0)
            {
                observer.RecordPutrefactiveRejuvenationGrowthCyclesReduced(killerPlayer.PlayerId, totalCyclesReduced);
            }
        }

        /// <summary>
        /// Handles Putrefactive Cascade effect when cells are killed by Putrefactive Mycotoxin.
        /// </summary>
        public static void OnCellDeath_PutrefactiveCascade(
            FungalCellDiedEventArgs eventArgs,
            GameBoard board,
            List<Player> players,
            Random rng,
            ISimulationObserver observer)
        {
            // Only applies to Putrefactive Mycotoxin deaths and cascade deaths for true recursion
            if (eventArgs.Reason != DeathReason.PutrefactiveMycotoxin &&
                eventArgs.Reason != DeathReason.PutrefactiveCascade &&
                eventArgs.Reason != DeathReason.PutrefactiveCascadePoison)
                return;

            // Must have a killer player
            if (!eventArgs.KillerPlayerId.HasValue)
                return;

            var killer = players.FirstOrDefault(p => p.PlayerId == eventArgs.KillerPlayerId.Value);
            if (killer == null)
                return;

            // Must have Putrefactive Cascade mutation
            int cascadeLevel = killer.GetMutationLevel(MutationIds.PutrefactiveCascade);
            if (cascadeLevel <= 0)
                return;

            // Must have attacker tile information for direction calculation
            if (!eventArgs.AttackerTileId.HasValue)
                return;

            var attackerTile = board.GetTileById(eventArgs.AttackerTileId.Value);
            if (attackerTile == null)
                return;

            // Now execute the cascade with the direct attacker tile info
            TryPutrefactiveCascade(killer, eventArgs.Cell, attackerTile, board, players, rng, observer);
        }

        /// <summary>
        /// Applies Mycotoxin Tracer spore drops during decay phase.
        /// Enhanced with Competitive Antagonism surge targeting.
        /// </summary>
        public static int ApplyMycotoxinTracer(
            Player player,
            GameBoard board,
            int failedGrowthsThisRound,
            int livingCells,
            int opponentCount,
            List<Player> allPlayers,
            Random rng,
            ISimulationObserver observer,
            DecayPhaseContext decayPhaseContext)
        {
            int level = player.GetMutationLevel(MutationIds.MycotoxinTracer);
            if (level == 0) return 0;

            // Calculate total toxins this player can drop
            int totalToxins = CalculateMycotoxinTracerToxinCount(
                player, board, level, failedGrowthsThisRound, opponentCount, livingCells, rng);

            if (totalToxins == 0) return 0;

            // Check if Competitive Antagonism surge is active for enhanced targeting
            bool hasCompetitiveAntagonism = player.IsSurgeActive(MutationIds.CompetitiveAntagonism);
            List<BoardTile> candidateTiles;

            if (hasCompetitiveAntagonism)
            {
                candidateTiles = FindCompetitiveAntagonismMycotoxinTargets(board, player, allPlayers, decayPhaseContext);

                // Record the competitive targeting effect
                int targetsAffected = Math.Min(totalToxins, candidateTiles.Count);
                if (targetsAffected > 0)
                {
                    observer.RecordCompetitiveAntagonismTargeting(player.PlayerId, targetsAffected);
                }
            }
            else
            {
                // Use normal targeting logic
                candidateTiles = ToxinHelper.FindMycotoxinTargetTiles(board, player);
            }

            int placed = 0;
            for (int i = 0; i < totalToxins && candidateTiles.Count > 0; i++)
            {
                int index = rng.Next(candidateTiles.Count);
                BoardTile chosen = candidateTiles[index];
                candidateTiles.RemoveAt(index);

                int toxinLifespan = ToxinHelper.GetToxinExpirationAge(player, GameBalance.MycotoxinTracerTileDuration);
                ToxinHelper.ConvertToToxin(board, chosen.TileId, toxinLifespan, GrowthSource.MycotoxinTracer, player);
                placed++;
            }

            if (placed > 0)
            {
                observer.ReportMycotoxinTracerSporeDrop(player.PlayerId, placed);
            }

            return placed;
        }

        /// <summary>
        /// Calculates the total number of toxins a player can drop with Mycotoxin Tracer.
        /// Combines base toxins, failed growth bonus, and percentage-based early game bonus.
        /// </summary>
        private static int CalculateMycotoxinTracerToxinCount(
            Player player,
            GameBoard board,
            int level,
            int failedGrowthsThisRound,
            int opponentCount,
            int livingCells,
            Random rng)
        {
            // Convert accumulated failed growths to average per growth cycle
            // failedGrowthsThisRound represents total across all growth cycles (typically 5)
            float averageFailedGrowthsPerCycle = (float)failedGrowthsThisRound / GameBalance.TotalGrowthCycles;
            int failedGrowthsThisRoundAdjusted = (int)Math.Round(averageFailedGrowthsPerCycle);

            int totalTiles = board.PlayableTileCount;
            int maxToxinsThisRound = totalTiles / GameBalance.MycotoxinTracerMaxToxinsDivisor;

            // 1. Base toxin count with diminishing returns (square root scaling)
            int baseToxins = (int)Math.Floor(Math.Sqrt(level));
            int toxinsFromLevel = rng.Next(0, baseToxins + 1);

            // 2. Failed growth bonus with logarithmic scaling to prevent excessive scaling
            float logLevel = (float)Math.Log(level + 1, 2); // Log base 2 of (level + 1)
            float weightedFailures = failedGrowthsThisRoundAdjusted * logLevel * GameBalance.MycotoxinTracerFailedGrowthWeightPerLevel;
            int toxinsFromFailures = rng.Next(0, (int)weightedFailures + 1);

            // 3. Percentage-based bonus for early game (when living cells are low)
            int toxinsFromPercentageBonus = 0;
            if (livingCells > 0 && failedGrowthsThisRoundAdjusted > 0)
            {
                // Calculate failure rate as percentage of living cells that failed to grow
                float failureRate = (float)failedGrowthsThisRoundAdjusted / livingCells;
                // Clamp failure rate to [0, 1] to handle edge cases where failures exceed living cells
                failureRate = Math.Clamp(failureRate, 0f, 1f);

                // Establish maximum possible bonus toxins: MIN(opponents, failed growths)
                int maxBonusToxins = Math.Min(opponentCount, failedGrowthsThisRoundAdjusted);

                // Calculate level multiplier: 10% per level, capped at 100% (level 10+)
                float levelMultiplier = Math.Min(level * 0.1f, 1.0f);

                // Apply percentage bonus scaling:
                // Level 1: 10% of (failureRate * maxBonusToxins)  
                // Level 5: 50% of (failureRate * maxBonusToxins)
                // Level 10+: 100% of (failureRate * maxBonusToxins)
                float baseBonusToxins = failureRate * maxBonusToxins;
                float scaledBonus = baseBonusToxins * levelMultiplier;
                toxinsFromPercentageBonus = (int)Math.Round(scaledBonus);
            }

            // Combine all sources and apply maximum cap
            int totalToxins = toxinsFromLevel + toxinsFromFailures + toxinsFromPercentageBonus;
            return Math.Min(totalToxins, maxToxinsThisRound);
        }

        /// <summary>
        /// Finds candidate tiles for Mycotoxin Tracer when Competitive Antagonism surge is active.
        /// Prioritizes tiles adjacent to players with larger colonies, falling back to smaller colonies if needed.
        /// </summary>
        private static List<BoardTile> FindCompetitiveAntagonismMycotoxinTargets(GameBoard board, Player player, List<Player> allPlayers, DecayPhaseContext decayPhaseContext)
        {
            // Use DecayPhaseContext for optimized colony size categorization
            var (largerColonies, smallerColonies) = decayPhaseContext.GetColonySizeCategorization(player);
            var summaries = BoardUtilities.GetPlayerBoardSummaries(allPlayers, board);
            int GetLivingCount(Player p) => summaries.TryGetValue(p.PlayerId, out var summary) ? summary.LivingCells : 0;

            // Sort players with larger colonies by descending colony size (target largest first)
            var sortedLargerColonies = largerColonies
                .OrderByDescending(GetLivingCount)
                .ToList();

            // Sort players with smaller colonies by ascending colony size (target weakest last)
            var sortedSmallerColonies = smallerColonies
                .OrderBy(GetLivingCount)
                .ToList();

            // Build prioritized target list: larger colonies first, then smaller colonies
            var prioritizedTargetPlayers = sortedLargerColonies.Concat(sortedSmallerColonies).ToList();
            var playerPriority = new Dictionary<int, int>();
            for (int i = 0; i < prioritizedTargetPlayers.Count; i++)
            {
                playerPriority[prioritizedTargetPlayers[i].PlayerId] = i;
            }

            var prioritizedBuckets = new List<BoardTile>[prioritizedTargetPlayers.Count];
            for (int i = 0; i < prioritizedBuckets.Length; i++)
            {
                prioritizedBuckets[i] = new List<BoardTile>();
            }

            // Single pass over empty tiles: assign each tile to the highest-priority adjacent target player.
            foreach (var tile in board.AllTiles())
            {
                if (tile.IsOccupiedForSporePlacement)
                    continue;

                int bestPriority = int.MaxValue;
                foreach (var neighbor in board.GetOrthogonalNeighbors(tile.TileId))
                {
                    var neighborCell = neighbor.FungalCell;
                    if (neighborCell == null || !neighborCell.IsAlive || !neighborCell.OwnerPlayerId.HasValue)
                        continue;

                    if (playerPriority.TryGetValue(neighborCell.OwnerPlayerId.Value, out int priority) && priority < bestPriority)
                    {
                        bestPriority = priority;
                    }
                }

                if (bestPriority != int.MaxValue)
                {
                    prioritizedBuckets[bestPriority].Add(tile);
                }
            }

            var uniqueCandidates = new List<BoardTile>();
            foreach (var bucket in prioritizedBuckets)
            {
                uniqueCandidates.AddRange(bucket);
            }

            return uniqueCandidates;
        }

        /// <summary>
        /// Attempts to trigger a Putrefactive Cascade from the killed cell in the same direction as the attack.
        /// </summary>
        private static void TryPutrefactiveCascade(
            Player killer,
            FungalCell killedCell,
            BoardTile attackerTile,
            GameBoard board,
            List<Player> players,
            Random rng,
            ISimulationObserver observer,
            int recursionDepth = 0)
        {
            int cascadeLevel = killer.GetMutationLevel(MutationIds.PutrefactiveCascade);
            if (cascadeLevel <= 0) return;

            // Prevent infinite recursion - limit cascade depth
            if (recursionDepth >= GameBalance.PutrefactiveCascadeMaxCascadeDepth) return;

            float cascadeChance = cascadeLevel * GameBalance.PutrefactiveCascadeCascadeChance;
            bool isMaxLevel = cascadeLevel >= GameBalance.PutrefactiveCascadeMaxLevel;

            // Determine cascade direction (from attacker to killed cell)
            var killedTile = board.GetTileById(killedCell.TileId);
            if (killedTile == null) return;

            int dx = killedTile.X - attackerTile.X;
            int dy = killedTile.Y - attackerTile.Y;

            // Start cascading from the killed cell position
            int cascadeKills = 0;
            int cascadeToxified = 0;
            var currentTile = killedTile;

            while (rng.NextDouble() < cascadeChance)
            {
                // Move to next tile in the same direction
                int nextX = currentTile.X + dx;
                int nextY = currentTile.Y + dy;
                var nextTile = board.GetTile(nextX, nextY);
                
                if (nextTile == null) break; // Hit board edge

                var nextCell = nextTile.FungalCell;
                if (nextCell == null) break; // Empty tile, cascade stops
                if (!nextCell.IsAlive) break; // Dead or toxin cell, cascade stops
                if (nextCell.OwnerPlayerId == killer.PlayerId) break; // Own cell, cascade stops

                // Kill the next cell in the cascade
                if (isMaxLevel)
                {
                    // At max level: convert to toxin (poison effect) with attacker tile info for potential cascade recursion
                    int toxinLifespan = ToxinHelper.GetToxinExpirationAge(killer, GameBalance.DefaultToxinDuration);
                    ToxinHelper.KillAndToxify(board, nextTile.TileId, toxinLifespan, DeathReason.PutrefactiveCascadePoison, GrowthSource.PutrefactiveCascade, killer, currentTile.TileId);
                    cascadeToxified++;
                }
                else
                {
                    // Below max level: just kill with attacker tile info for potential cascade recursion
                    board.KillFungalCell(nextCell, DeathReason.PutrefactiveCascade, killer.PlayerId, currentTile.TileId);
                }
                
                cascadeKills++;
                currentTile = nextTile;
            }

            // Record cascade effects
            if (observer != null)
            {
                if (cascadeKills > 0)
                    observer.RecordPutrefactiveCascadeKills(killer.PlayerId, cascadeKills);
                if (cascadeToxified > 0)
                    observer.RecordPutrefactiveCascadeToxified(killer.PlayerId, cascadeToxified);
            }
        }

        // Phase event handlers
        public static void OnDecayPhase_MycotoxinTracer(
            GameBoard board,
            List<Player> players,
            Dictionary<int, int> failedGrowthsByPlayerId,
            Random rng,
            ISimulationObserver observer,
            DecayPhaseContext decayPhaseContext)
        {
            // Count living cells for each player in one board pass
            var playerSummaries = BoardUtilities.GetPlayerBoardSummaries(players, board);
            var playerLivingCellCounts = players.ToDictionary(
                p => p.PlayerId,
                p => playerSummaries.TryGetValue(p.PlayerId, out var summary) ? summary.LivingCells : 0);
            
            // Order players by living cell count (fewest first, most last)
            var playersOrderedByLivingCells = players.OrderBy(p => playerLivingCellCounts[p.PlayerId]).ToList();

            foreach (var player in playersOrderedByLivingCells)
            {
                int failedGrowths = failedGrowthsByPlayerId.TryGetValue(player.PlayerId, out var v) ? v : 0;
                int livingCells = playerLivingCellCounts[player.PlayerId];
                int opponentCount = players.Count - 1;
                ApplyMycotoxinTracer(player, board, failedGrowths, livingCells, opponentCount, players, rng, observer, decayPhaseContext);
            }
        }

        public static void OnDecayPhase_MycotoxinPotentiation(
            GameBoard board,
            List<Player> players,
            Random rng,
            ISimulationObserver observer)
        {
            ApplyToxinAuraDeaths(board, players, rng, observer);
        }
    }
}