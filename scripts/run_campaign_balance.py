#!/usr/bin/env python3
from __future__ import annotations

import argparse
import re
import json
import os
import subprocess
import sys
from pathlib import Path
from typing import Dict, List, Optional

ROOT = Path(__file__).resolve().parents[1]
PROGRESSION = ROOT / "FungusToast.Unity/Assets/Configs/Campaign/CampaignProgression.asset"
BOARD_PRESETS_DIR = ROOT / "FungusToast.Unity/Assets/Configs/Board Presets"
SIM_PROJECT = ROOT / "FungusToast.Simulation/FungusToast.Simulation.csproj"
PLAYER_PROXY = "TST_CampaignPlayer_SafeBaseline"
DEFAULT_CONFIRMATION_GAMES = 100
DEFAULT_CONFIRMATION_RUNTIME_BUDGET_SECONDS = 1800
ENCOUNTER_SCHEMA_VERSION = "fungus-toast.campaign-encounter.v1"


def parse_progression(path: Path) -> List[dict]:
    import validate_board_backgrounds as v
    levels = v.load_unity_yaml(path)["MonoBehaviour"]["levels"]
    return [dict(level, guid=level["boardPreset"]["guid"]) for level in levels]


def build_guid_map(directory: Path) -> Dict[str, Path]:
    mapping: Dict[str, Path] = {}
    for meta in directory.glob("*.asset.meta"):
        guid = None
        for line in meta.read_text().splitlines():
            if line.startswith("guid: "):
                guid = line.split(":", 1)[1].strip()
                break
        if guid:
            mapping[guid] = meta.with_suffix("")
    return mapping


def parse_board_preset(path: Path) -> dict:
    preset = {
        "path": str(path),
        "humanStartingCoordinatePool": [],
        "aiPlayers": [],
        "aiPlayerAdaptations": [],  # list of lists, aligned with aiPlayers
        "aiStrategyPool": [],
        "pooledAiPlayerCount": 0,
        "poolAdaptationOverrides": {},  # dict: strategyName -> [adaptation_ids]
    }
    in_human_start_pool = False
    pending_human_start_x: Optional[int] = None
    in_ai_players = False
    in_ai_player_adaptations = False
    in_ai_pool = False
    in_pool_overrides = False
    in_pool_override_adaptations = False
    current_pool_override: Optional[dict] = None

    for raw in path.read_text().splitlines():
        line = raw.strip()
        if not line:
            continue

        if line.startswith("presetId:"):
            preset["presetId"] = line.split(":", 1)[1].strip()
            in_ai_players = False
            in_ai_pool = False
            in_pool_overrides = False
            in_ai_player_adaptations = False
            in_pool_override_adaptations = False
        elif line.startswith("boardWidth:"):
            preset["boardWidth"] = int(line.split(":", 1)[1].strip())
            in_ai_players = False
            in_ai_pool = False
            in_pool_overrides = False
            in_ai_player_adaptations = False
            in_pool_override_adaptations = False
        elif line.startswith("boardHeight:"):
            preset["boardHeight"] = int(line.split(":", 1)[1].strip())
            in_human_start_pool = False
            in_ai_players = False
            in_ai_pool = False
            in_pool_overrides = False
            in_ai_player_adaptations = False
            in_pool_override_adaptations = False
        elif line.startswith("humanStartingCoordinatePool:"):
            in_human_start_pool = True
            pending_human_start_x = None
            in_ai_players = False
            in_ai_player_adaptations = False
            in_ai_pool = False
            in_pool_overrides = False
            in_pool_override_adaptations = False
        elif line.startswith("aiPlayers:"):
            in_human_start_pool = False
            in_ai_players = True
            in_ai_player_adaptations = False
            in_ai_pool = False
            in_pool_overrides = False
            in_pool_override_adaptations = False
        elif line.startswith("pooledAiPlayerCount:"):
            preset["pooledAiPlayerCount"] = int(line.split(":", 1)[1].strip())
            in_human_start_pool = False
            in_ai_players = False
            in_ai_player_adaptations = False
            in_ai_pool = False
            in_pool_overrides = False
            in_pool_override_adaptations = False
        elif line.startswith("aiStrategyPool:"):
            in_human_start_pool = False
            in_ai_players = False
            in_ai_player_adaptations = False
            in_ai_pool = True
            in_pool_overrides = False
            in_pool_override_adaptations = False
        elif line.startswith("poolAdaptationOverrides:"):
            in_human_start_pool = False
            in_ai_players = False
            in_ai_player_adaptations = False
            in_ai_pool = False
            in_pool_overrides = True
            in_pool_override_adaptations = False
            if current_pool_override:
                preset["poolAdaptationOverrides"][current_pool_override["name"]] = current_pool_override["ids"]
                current_pool_override = None
        elif in_human_start_pool and line.startswith("- x:"):
            pending_human_start_x = int(line.split(":", 1)[1].strip())
        elif in_human_start_pool and line.startswith("y:") and pending_human_start_x is not None:
            preset["humanStartingCoordinatePool"].append((pending_human_start_x, int(line.split(":", 1)[1].strip())))
            pending_human_start_x = None
        elif in_ai_players and line.startswith("- strategyName:"):
            preset["aiPlayers"].append(line.split(":", 1)[1].strip())
            preset["aiPlayerAdaptations"].append([])
            in_ai_player_adaptations = False
        elif in_ai_players and line.startswith("startingAdaptationIds:"):
            in_ai_player_adaptations = True
        elif in_ai_players and in_ai_player_adaptations and line.startswith("- "):
            value = line[2:].strip()
            if value and preset["aiPlayerAdaptations"]:
                preset["aiPlayerAdaptations"][-1].append(value)
        elif in_pool_overrides and line.startswith("- strategyName:"):
            if current_pool_override:
                preset["poolAdaptationOverrides"][current_pool_override["name"]] = current_pool_override["ids"]
            name = line.split(":", 1)[1].strip()
            current_pool_override = {"name": name, "ids": []}
            in_pool_override_adaptations = False
        elif in_pool_overrides and current_pool_override is not None and line.startswith("startingAdaptationIds:"):
            in_pool_override_adaptations = True
        elif in_pool_overrides and current_pool_override is not None and in_pool_override_adaptations and line.startswith("- "):
            value = line[2:].strip()
            if value:
                current_pool_override["ids"].append(value)
        elif in_ai_pool and line.startswith("-"):
            value = line[1:].strip()
            if value:
                preset["aiStrategyPool"].append(value)
        elif not raw.startswith(" ") and not raw.startswith("\t"):
            in_human_start_pool = False
            in_ai_players = False
            in_ai_pool = False
            in_ai_player_adaptations = False
            in_pool_override_adaptations = False

    # Finalize any pending pool override
    if current_pool_override:
        preset["poolAdaptationOverrides"][current_pool_override["name"]] = current_pool_override["ids"]

    return preset


def build_encounter_spec(level: dict, preset: dict, catalog_preset_id: str) -> dict:
    """Authored stage inputs for the simulator's --campaign-encounter mode.

    The simulator draws a fresh campaign run per game from this spec, the way the Unity campaign
    does for a Training-start player: pooled lineup from the run seed, shuffled AI seats, the
    human's start from the authored pool or the catalog's Training window, a random mold, and one
    drafted Adaptation per level already won (levelIndex of them).
    """
    fixed = [
        {"strategyName": name, "adaptationIds": list(ids)}
        for name, ids in zip(preset["aiPlayers"], preset["aiPlayerAdaptations"])
    ]
    return {
        "schemaVersion": ENCOUNTER_SCHEMA_VERSION,
        "levelIndex": level["levelIndex"],
        "presetId": preset["presetId"],
        "startingPositionCatalogPresetId": catalog_preset_id,
        "proxyStrategyName": PLAYER_PROXY,
        "proxyDraftedAdaptationCount": level["levelIndex"],
        "fixedAiPlayers": fixed,
        "aiStrategyPool": [] if fixed else list(preset["aiStrategyPool"]),
        "pooledAiPlayerCount": 0 if fixed else preset["pooledAiPlayerCount"],
        "poolAdaptationOverrides": [] if fixed else [
            {"strategyName": name, "adaptationIds": list(ids)}
            for name, ids in sorted(preset["poolAdaptationOverrides"].items())
        ],
        "humanStartingCoordinatePool": [{"x": x, "y": y} for x, y in preset.get("humanStartingCoordinatePool", [])],
    }


def compute_board_mask(width: int, height: int) -> tuple[list[int], str]:
    """Blocked tiles of the board silhouette Unity uses at this size, and its shape key."""
    sys.path.insert(0, str(ROOT / "scripts"))
    import generate_campaign_starting_position_metadata as g
    spec = g.PresetSpec("harness", 0, width, height, 2, [])
    info = g.resolve_shape_info(ROOT, [spec])[(width, height)]
    return sorted(info.blocked_tile_ids), info.shape_key


def compute_kaiser_mask() -> list[int]:
    """Rotten Heart's real Kaiser outline at 90x90 (it overrides the size-based background)."""
    import validate_board_backgrounds as v
    asset = v.load_unity_yaml(ROOT / "FungusToast.Unity/Assets/Configs/Toast Configs/ToastBoardMedium.asset")["MonoBehaviour"]
    sprites = v.build_sprite_guid_map(ROOT / "FungusToast.Unity/Assets/Sprites/UI/Bread Backgrounds")
    metadata = v.build_metadata_map(asset, sprites)
    override = next(o for o in asset["boardBackgroundOverrides"] if o.get("minBoardWidth") == 90)
    settings = v.build_settings(override, metadata, sprites, "Kaiser", "level8", 90, 90, 90, 90)
    blocked = v.build_outline_blocked_tile_ids(v.get_playable_outline_tester(settings),
        v.get_effective_safe_area(settings, 90, 90), 90, 90, settings.min_tile_coverage,
        v.build_clip_budget_sample_offsets(v.PLAYABLE_SURFACE_TILE_SCALE, settings.max_tile_clip_fraction, settings.tile_clip_sample_resolution))
    return sorted(blocked)


def expected_shape_key(preset_id: str) -> Optional[str]:
    catalog = json.loads((ROOT / "FungusToast.Core/Board/Generated/campaign_board_starting_positions.json").read_text())
    return next((m["shape_key"] for m in catalog if m["preset_id"] == preset_id), None)


def run_level(level: dict, preset: dict, games: int, seed: int, runtime_budget_seconds: int, parallel: int, dry_run: bool,
              ai_center_shift: Optional[int] = None) -> int:
    rot_layout = level.get("rotLayout", 0)
    catalog_preset_id = "Campaign7" if rot_layout == 3 else preset["presetId"]
    encounter = build_encounter_spec(level, preset, catalog_preset_id)
    if ai_center_shift is not None:
        encounter["aiStartingSporeCenterShiftOverride"] = ai_center_shift

    width, height = preset["boardWidth"], preset["boardHeight"]
    if rot_layout == 3:
        blocked = compute_kaiser_mask()
    else:
        blocked, shape_key = compute_board_mask(width, height)
        catalog_key = expected_shape_key(preset["presetId"])
        if catalog_key is not None and catalog_key != shape_key:
            raise SystemExit(
                f"Board mask for {preset['presetId']} ({width}x{height}) does not match the starting-position "
                "catalog's shape key; regenerate the catalog before trusting this run.")

    scratch = ROOT / "TEMP" / "campaign-balance"
    scratch.mkdir(parents=True, exist_ok=True)
    tag = f"lvl{level['levelIndex']:02d}_{preset['presetId']}" + (f"_{level['variantId']}" if level.get("variantId") else "")
    encounter_path = scratch / f"{tag}.encounter.json"
    encounter_path.write_text(json.dumps(encounter, indent=2) + "\n", encoding="utf-8")
    mask_path = scratch / f"{tag}.blocked.txt"
    mask_path.write_text(",".join(map(str, blocked)), encoding="utf-8")

    experiment_id = f"campaign_balance_lvl{level['levelIndex']:02d}_{preset['presetId']}_g{games}_seed{seed}"
    if ai_center_shift is not None:
        experiment_id += f"_aishift{ai_center_shift}"
    cmd = [
        "dotnet",
        "run",
        "--project",
        str(SIM_PROJECT),
        "--",
        "--games",
        str(games),
        "--evidence-stage",
        "Exploratory",
        "--width",
        str(width),
        "--height",
        str(height),
        "--strategy-set",
        "Campaign",
        "--campaign-encounter",
        str(encounter_path),
        "--blocked-tiles-file",
        str(mask_path),
        # Each game's seed is hashed into its own campaign run, so adjacent levels can share a base.
        "--seed",
        str(seed),
        "--experiment-id",
        experiment_id,
        "--runtime-budget-seconds",
        str(runtime_budget_seconds),
        "--no-keyboard",
        "--parallel",
        str(parallel),
    ]
    if rot_layout == 3:
        cmd.append("--central-rot")
    if level.get("enableRotPatch"):
        cmd.append("--introductory-rot")
    if not level.get("enableNutrientPatches", True):
        cmd.append("--no-nutrient-patches")
    allowed_types = [int(t) for t in (level.get("allowedNutrientPatchTypes") or [])]
    if allowed_types and level.get("enableNutrientPatches", True):
        cmd.extend(["--allowed-nutrient-patch-types", ",".join(map(str, sorted(set(allowed_types))))])

    opponents = (", ".join(preset["aiPlayers"]) if preset["aiPlayers"]
                 else f"{preset['pooledAiPlayerCount']} drawn per game from {', '.join(preset['aiStrategyPool'])}")
    print(f"\n=== Campaign level {level['levelIndex']} :: {preset['presetId']} ===")
    print(f"Board: {width}x{height} ({len(blocked)} blocked tiles) | Nutrients: {'On' if level.get('enableNutrientPatches', True) else 'Off'}"
          f"{' (types ' + ','.join(map(str, allowed_types)) + ')' if allowed_types else ''}"
          f" | Rot: {'central' if rot_layout == 3 else 'introductory' if level.get('enableRotPatch') else 'none'}")
    print(f"Proxy: {PLAYER_PROXY}, random mold, {level['levelIndex']} drafted Adaptation(s) | Opponents: {opponents}")
    print("Command:")
    print(" ".join(cmd))
    if dry_run:
        return 0
    completed = subprocess.run(cmd, cwd=ROOT)
    return completed.returncode


def main() -> int:
    parser = argparse.ArgumentParser(description="Run campaign-balance simulations: the safe player proxy plays one freshly drawn campaign run per game against each stage's authored lineup or pool.")
    parser.add_argument("--level", type=int, help="Run only a single campaign level index.")
    parser.add_argument(
        "--games",
        type=int,
        default=DEFAULT_CONFIRMATION_GAMES,
        help=(
            "Games per campaign level. Defaults to the 100-game confirmation/holdout "
            "standard; pass a smaller value explicitly for exploratory screening."
        ),
    )
    parser.add_argument("--seed", type=int, default=20260327)
    parser.add_argument(
        "--runtime-budget-seconds",
        type=int,
        help=(
            "Runtime budget for each level. Defaults to 1800 seconds for the 100-game "
            "confirmation standard and 600 seconds for smaller exploratory runs."
        ),
    )
    parser.add_argument(
        "--parallel",
        type=int,
        default=os.cpu_count() or 1,
        help="Games to run at once (default: every core). Results match a one-at-a-time run.",
    )
    parser.add_argument("--variant", help="Explicit authored alternate ID (requires --level).")
    parser.add_argument(
        "--ai-center-shift",
        type=int,
        help=(
            "Screening override: tiles every AI's starting spore moves toward the board center, "
            "replacing the stage's CampaignAiBalance.StageAiStartingSporeCenterShiftByLevelIndex entry."
        ),
    )
    parser.add_argument("--dry-run", action="store_true")
    args = parser.parse_args()
    runtime_budget_seconds = args.runtime_budget_seconds
    if runtime_budget_seconds is None:
        runtime_budget_seconds = (
            DEFAULT_CONFIRMATION_RUNTIME_BUDGET_SECONDS
            if args.games == DEFAULT_CONFIRMATION_GAMES
            else 600
        )
    if runtime_budget_seconds <= 0:
        raise SystemExit("--runtime-budget-seconds must be positive.")
    if args.parallel < 1:
        raise SystemExit("--parallel must be 1 or more.")

    levels = parse_progression(PROGRESSION)
    guid_map = build_guid_map(BOARD_PRESETS_DIR)

    selected = [lvl for lvl in levels if args.level is None or lvl["levelIndex"] == args.level]
    if not selected:
        raise SystemExit("No matching campaign levels found.")

    for level in selected:
        if args.variant:
            if args.level is None: raise SystemExit("--variant requires --level")
            variants = [v for v in level.get("variants", []) if v["variantId"] == args.variant]
            if len(variants) != 1: raise SystemExit("Unknown/ambiguous variant ID")
            level = dict(level, **variants[0]); level["guid"] = level["boardPreset"]["guid"]
        if level.get("rotLayout", 0) not in (0, 3):
            raise SystemExit("This harness does not yet support that rot layout; do not simulate it without rot.")
        preset_path = guid_map.get(level.get("guid", ""))
        if preset_path is None:
            raise SystemExit(f"Could not resolve board preset for campaign level {level['levelIndex']}.")
        preset = parse_board_preset(preset_path)
        code = run_level(level, preset, args.games, args.seed, runtime_budget_seconds, args.parallel, args.dry_run,
                         args.ai_center_shift)
        if code != 0:
            return code

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
