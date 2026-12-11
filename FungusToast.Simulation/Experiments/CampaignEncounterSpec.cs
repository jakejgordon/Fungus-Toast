using System.Text.Json;
using System.Text.Json.Serialization;

namespace FungusToast.Simulation.Experiments;

/// <summary>
/// The authored inputs of one campaign stage that the real campaign resolves per run: the AI
/// lineup or pool, the AI Adaptations, the human's start positions and how many Adaptations a
/// player has drafted on reaching the stage. A run that carries a spec draws a fresh campaign run
/// for every game (see CampaignEncounterSetupProvider), so its win rate describes the stage rather
/// than one arbitrary setup. Board shape, rot and nutrient rules travel in the condition's
/// existing board and systems fields.
///
/// <c>scripts/run_campaign_balance.py</c> writes this file from the Unity campaign assets.
/// </summary>
public sealed class CampaignEncounterSpec
{
    public const string CurrentSchemaVersion = "fungus-toast.campaign-encounter.v1";

    public required string SchemaVersion { get; init; }

    /// <summary>Zero-based campaign level; Stage N is level N-1.</summary>
    public required int LevelIndex { get; init; }

    /// <summary>Board preset id, used to seed pooled-AI selection exactly as the campaign does.</summary>
    public required string PresetId { get; init; }

    /// <summary>Preset id whose generated starting-position metadata supplies the human's start window.</summary>
    public required string StartingPositionCatalogPresetId { get; init; }

    /// <summary>The strategy that stands in for the human in slot 0.</summary>
    public required string ProxyStrategyName { get; init; }

    /// <summary>
    /// Adaptations the proxy drafts before the game, on top of its mold's starting Adaptation.
    /// A Training-start player entering level N has won N levels and drafted N Adaptations.
    /// </summary>
    public required int ProxyDraftedAdaptationCount { get; init; }

    /// <summary>Fixed AI lineup in seat order. Empty when the stage uses a pool.</summary>
    public IReadOnlyList<CampaignEncounterAi> FixedAiPlayers { get; init; } = Array.Empty<CampaignEncounterAi>();

    public IReadOnlyList<string> AiStrategyPool { get; init; } = Array.Empty<string>();

    public int PooledAiPlayerCount { get; init; }

    /// <summary>Authored Adaptations for pooled strategies, by strategy name.</summary>
    public IReadOnlyList<CampaignEncounterAi> PoolAdaptationOverrides { get; init; } = Array.Empty<CampaignEncounterAi>();

    /// <summary>Authored human start coordinates. When present they replace the catalog window.</summary>
    public IReadOnlyList<BoardCoordinate> HumanStartingCoordinatePool { get; init; } = Array.Empty<BoardCoordinate>();

    /// <summary>
    /// Screening override for the stage's AI starting-spore center shift, in tiles. Null uses the
    /// game's table (CampaignAiBalance.StageAiStartingSporeCenterShiftByLevelIndex).
    /// </summary>
    public int? AiStartingSporeCenterShiftOverride { get; init; }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true
    };

    public static CampaignEncounterSpec Load(string path)
    {
        var spec = JsonSerializer.Deserialize<CampaignEncounterSpec>(File.ReadAllText(path), JsonOptions)
            ?? throw new InvalidOperationException($"Campaign encounter file '{path}' is empty.");
        if (!string.Equals(spec.SchemaVersion, CurrentSchemaVersion, StringComparison.Ordinal))
            throw new InvalidOperationException($"Unsupported campaign encounter schema '{spec.SchemaVersion}'.");
        return spec;
    }
}

public sealed class CampaignEncounterAi
{
    public required string StrategyName { get; init; }
    public IReadOnlyList<string> AdaptationIds { get; init; } = Array.Empty<string>();
}
