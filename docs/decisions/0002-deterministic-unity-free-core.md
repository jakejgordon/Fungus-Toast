# 0002: Game rules live in a deterministic, Unity-free Core

- **Status:** Accepted (backfilled 2026-10-29 from `ARCHITECTURE_OVERVIEW.md`)
- **Details:** [ARCHITECTURE_OVERVIEW.md](../../FungusToast.Core/docs/ARCHITECTURE_OVERVIEW.md)

## Context

Balance work depends on running thousands of headless games, and those games must use exactly the rules the playable build uses. Rules embedded in MonoBehaviours cannot run headless or be tested cheaply.

## Decision

- `FungusToast.Core` (netstandard2.1, nullable enabled) owns board state, round sequencing, mutation, Mycovariant and Adaptation effects, AI, and events. It has no Unity dependency.
- Core is deterministic for a given seed and inputs.
- `FungusToast.Simulation` observes and exports Core behavior; it never redefines rules.
- `FungusToast.Unity` owns views, controllers, input, animation and presentation timing, and reacts to Core events.
- New cross-layer behavior goes through Core events and observer interfaces.

## Consequences

- Rules are unit-tested with `dotnet test` (about 1,070 tests as of 2026-10-29) and exercised by the simulation runner without Unity.
- Unity changes cannot alter gameplay correctness, and Core changes must be shipped to Unity as a DLL (ADR 0003).
