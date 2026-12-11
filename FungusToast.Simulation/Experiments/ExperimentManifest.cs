using FungusToast.Core.AI;
using FungusToast.Core.Board;
using FungusToast.Simulation.Models;
using System.Text.Json.Serialization;

namespace FungusToast.Simulation.Experiments;

/// <summary>
/// Versioned, machine-readable description of the conditions requested for an experiment.
/// This is the input contract; later phases will add the fully resolved evidence manifest.
/// </summary>
public sealed class ExperimentManifest
{
    public const string CurrentSchemaVersion = "fungus-toast.experiment-input.v4";
    /// <summary>
    /// Ceiling for the four staged evidence gates. It exists so a candidate cannot buy
    /// significance with an ever-larger batch: failure must stop it rather than consume more games.
    /// </summary>
    public const int MaximumGamesPerCondition = 100;

    /// <summary>
    /// Ceiling for exploratory runs, which measure rather than decide. An exploratory plan cannot
    /// carry a hypothesis and cannot emit a verdict, so nothing advances on its evidence and the
    /// reason for the staged ceiling does not apply. Calibrating a reference panel needs far more
    /// games per context than a promotion stage does, because the seats are shared across a whole
    /// panel rather than spent on one comparison.
    /// </summary>
    public const int MaximumExploratoryGamesPerCondition = 1_000;

    /// <summary>The ceiling that applies to a given evidence stage.</summary>
    public static int MaximumGamesForStage(ExperimentEvidenceStage stage)
        => stage == ExperimentEvidenceStage.Exploratory
            ? MaximumExploratoryGamesPerCondition
            : MaximumGamesPerCondition;

    public required string SchemaVersion { get; init; }
    public required string ExperimentId { get; init; }
    public required string Purpose { get; init; }
    public required int GamesPerCondition { get; init; }
    public required int BaseSeed { get; init; }
    public required int TotalGameBudget { get; init; }
    public required double RuntimeBudgetSeconds { get; init; }
    public required ExperimentAnalysisPlan Analysis { get; init; }
    public required IReadOnlyList<ExperimentCondition> Conditions { get; init; }
}

public sealed class ExperimentAnalysisPlan
{
    public required string AnalysisVersion { get; init; }
    public required ExperimentEvidenceStage EvidenceStage { get; init; }
    public ExperimentHypothesis? Hypothesis { get; init; }
}

public enum ExperimentEvidenceStage
{
    Exploratory,
    Smoke,
    Calibration,
    Comparison,
    Holdout
}

public sealed class ExperimentHypothesis
{
    public required string HypothesisId { get; init; }
    public required string PrimaryContextId { get; init; }
    public required string TargetStrategyId { get; init; }

    /// <summary>
    /// The strategy occupying the target's slot in the control arm, when the treatment is a
    /// strategy swap rather than an environment change. Omit it when both arms run the same
    /// strategy, which is the original paired shape.
    ///
    /// Serialized only when set, so every manifest written before this field existed still
    /// produces byte-identical JSON and keeps its recorded checksum.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ControlStrategyId { get; init; }

    public required ExperimentPrimaryMetric PrimaryMetric { get; init; }
    public required ExperimentEstimand Estimand { get; init; }
    public required ExperimentDirection Direction { get; init; }
    public required double Margin { get; init; }
}

public enum ExperimentPrimaryMetric
{
    NormalizedBoardShare,
    NormalizedRank,
    WinCredit
}

public enum ExperimentEstimand
{
    PairedMeanDifference
}

public enum ExperimentDirection
{
    Increase,
    Decrease,
    NonInferiority
}

public sealed record ExperimentCondition
{
    public required string ConditionId { get; init; }
    public string PairingGroupId { get; init; } = string.Empty;
    public required int PlayerCount { get; init; }
    public required ExperimentBoard Board { get; init; }
    public required ExperimentStrategySelection Strategies { get; init; }
    public required ExperimentSystems Systems { get; init; }
    public required ExperimentPositioning Positioning { get; init; }
    public required SlotAssignmentPolicy SlotAssignmentPolicy { get; init; }

    /// <summary>
    /// A campaign stage whose lineup, seats, starts, molds and drafted Adaptations are drawn per
    /// game. Serialized only when set, so earlier manifests keep their fingerprints.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CampaignEncounterSpec? CampaignEncounter { get; init; }
}

public sealed class ExperimentBoard
{
    public required int Width { get; init; }
    public required int Height { get; init; }
    public string GeometryId { get; init; } = "rectangle";
    public IReadOnlyList<int> BlockedTileIds { get; init; } = Array.Empty<int>();
}

public sealed class ExperimentStrategySelection
{
    public required StrategySetEnum StrategySet { get; init; }
    public required StrategySelectionPolicy SelectionPolicy { get; init; }
    public IReadOnlyList<string> ExplicitStrategyNames { get; init; } = Array.Empty<string>();
    public ExperimentStrategyFilter Filter { get; init; } = new();
}

public sealed class ExperimentStrategyFilter
{
    public IReadOnlyList<StrategyArchetype> Archetypes { get; init; } = Array.Empty<StrategyArchetype>();
    /// <summary>
    /// Retired with authored power tiers; must be empty. Kept so recorded manifests still load and
    /// the canonical condition fingerprint of an empty filter is unchanged.
    /// </summary>
    public IReadOnlyList<string> PowerTiers { get; init; } = Array.Empty<string>();
    public IReadOnlyList<StrategyRole> Roles { get; init; } = Array.Empty<StrategyRole>();
    public IReadOnlyList<StrategyLifecycle> Lifecycles { get; init; } = Array.Empty<StrategyLifecycle>();
    /// <summary>Matches a strategy's authored intended bands. The JSON name predates the rename.</summary>
    [JsonPropertyName("difficultyBands")]
    public IReadOnlyList<DifficultyBand> IntendedBands { get; init; } = Array.Empty<DifficultyBand>();
    public IReadOnlyList<CampaignDifficulty> CampaignDifficulties { get; init; } = Array.Empty<CampaignDifficulty>();
    public IReadOnlyList<StrategyPool> Pools { get; init; } = Array.Empty<StrategyPool>();

    [JsonIgnore]
    public bool IsEmpty => Archetypes.Count == 0
        && PowerTiers.Count == 0
        && Roles.Count == 0
        && Lifecycles.Count == 0
        && IntendedBands.Count == 0
        && CampaignDifficulties.Count == 0
        && Pools.Count == 0;
}

public sealed class ExperimentSystems
{
    public bool IntroductoryRotEnabled { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool QuarantineRotEnabled { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool CentralRotEnabled { get; init; }
    public required bool NutrientPatchesEnabled { get; init; }
    public required bool MycovariantDraftEnabled { get; init; }
    public bool StartingAdaptationsEnabled { get; init; } = true;
    /// <summary>Starting nutrient patch types allowed; null allows every type. Omitted when null.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<NutrientPatchType>? AllowedNutrientPatchTypes { get; init; }
    public IReadOnlyList<PlayerStartingAdaptations> StartingAdaptations { get; init; } = Array.Empty<PlayerStartingAdaptations>();
}

public sealed class PlayerStartingAdaptations
{
    public required int PlayerSlot { get; init; }
    public required IReadOnlyList<string> AdaptationIds { get; init; }
}

public sealed class ExperimentPositioning
{
    public IReadOnlyList<BoardCoordinate> ExactStartingPositions { get; init; } = Array.Empty<BoardCoordinate>();
    public IReadOnlyList<PlayerStartingPositionPool> PreferredPositionPools { get; init; } = Array.Empty<PlayerStartingPositionPool>();
    public IReadOnlyList<StrategyStartingSporeEdgeOffsetOverride> StrategyEdgeOffsetOverrides { get; init; } = Array.Empty<StrategyStartingSporeEdgeOffsetOverride>();
}

public sealed class StrategyStartingSporeEdgeOffsetOverride
{
    public required string StrategyName { get; init; }
    public required int EdgeOffset { get; init; }
}

public sealed class PlayerStartingPositionPool
{
    public required int PlayerSlot { get; init; }
    public required IReadOnlyList<BoardCoordinate> Positions { get; init; }
}

public sealed class BoardCoordinate
{
    public required int X { get; init; }
    public required int Y { get; init; }
}
