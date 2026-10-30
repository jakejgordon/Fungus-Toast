# 0007: Testing and validation layers

- **Status:** Accepted
- **Date:** 2026-10-29
- **Details:** [TESTING_HELPER.md](../../FungusToast.Core/docs/TESTING_HELPER.md), [UNITY_AGENT_TESTING.md](../UNITY_AGENT_TESTING.md), [SIMULATION_HELPER.md](../../FungusToast.Core/docs/SIMULATION_HELPER.md)

## Context

Rules are covered by xUnit tests, but the Unity front end has no Unity Test Framework tests. Unity-side changes were validated by compiling in the Editor and playing by hand. The Unity CLI (`unity`, with the `com.unity.pipeline` package already in the project) now lets an agent drive a running Editor: recompile, read the console, enter Play Mode, run C# in the Editor, and capture the Game view.

## Decision

Each layer proves something different, and a change uses the layers it can affect:

1. **`dotnet test FungusToast.sln`** (Core and Simulation xUnit) proves rules and tooling.
2. **Simulation runs with exported artifacts** prove balance (ADR 0009).
3. **Unity compile health** (no errors, no new warnings from touched files) proves the Unity code builds.
4. **A Unity play-mode smoke test through the Unity CLI or MCP server**, with a Game view capture and a console check, proves a Unity flow works. The recipe is in `UNITY_AGENT_TESTING.md`.
5. **A Windows player build** (`scripts/publish_itch_release.ps1 -BuildOnly`) plus a short launch proves the shipped build starts.

## Consequences

- Agents can verify Unity changes themselves instead of asking Jake to check.
- Unity EditMode and PlayMode tests can be added later under a test assembly and run with `unity test`; until then, layer 4 is the automated Unity check.
