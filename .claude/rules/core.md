---
paths:
  - "FungusToast.Core/**/*.cs"
  - "FungusToast.Core/FungusToast.Core.csproj"
---

# Core source (ADR 0002, 0003, 0005)

- Game rules stay deterministic and Unity-free: no `UnityEngine` reference, and no source of nondeterminism the simulation runner could not replay.
- After a source change, build Core and commit the refreshed `FungusToast.Unity/Assets/Plugins/FungusToast.Core.dll` with it (the Stop hook checks). If you built only to test, restore the DLL, PDB and `bin/Debug` copy with `git checkout --`.
- Tunable numbers go in the constants files under `FungusToast.Core/Config/`, never inline.
- Nullable is on project-wide in Core: never add `#nullable enable` here.
- Gameplay changes: build Simulation, run `dotnet test FungusToast.sln`, and run a smoke simulation ([SIMULATION_HELPER.md](../../FungusToast.Core/docs/SIMULATION_HELPER.md)).
