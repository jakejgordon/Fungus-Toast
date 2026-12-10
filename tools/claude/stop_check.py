"""Claude Code Stop hook (ADR 0016): a turn cannot end while a quick check fails on the work this branch changed.

It looks at the files this checkout changed against origin/main (committed, staged, unstaged or untracked). Nothing
changed: it exits at once. Otherwise it runs only the cheap checks those files need; none of them builds anything:

- skills: .claude/skills/ and the .agents/skills/ copies agree (scripts/sync_skills.py --check);
- docs: relative markdown links resolve (scripts/check_markdown_links.py, the same check CI runs);
- Core DLL (ADR 0003): Core source changed without a refreshed Unity DLL, or the DLL changed with no Core source change;
- content catalogs (ADR 0011): mutation or Mycovariant definitions changed while no generated catalog did.

A passing state is remembered by a hash of the changes, so an unchanged checkout is not checked twice. On a failure it
tells Claude what failed and to fix it or explain it in the report. It never blocks twice in a row.
"""

import hashlib
import json
import subprocess
import sys
from pathlib import Path

CORE_DLL = "FungusToast.Unity/Assets/Plugins/FungusToast.Core.dll"
CONTENT_DEFINITIONS = ("FungusToast.Core/Mutations/Factories/", "FungusToast.Core/Mycovariants/Factories/")
CONTENT_CATALOGS = (
    "FungusToast.Core/docs/MUTATION_CATALOG.md",
    "FungusToast.Core/docs/MYCOVARIANT_CATALOG.md",
    "FungusToast.Core/docs/CONTENT_TAG_INDEX.md",
    "FungusToast.Core/docs/CONTENT_COVERAGE_REPORT.md",
)


def git(root, *args):
    result = subprocess.run(["git", *args], cwd=root, capture_output=True, text=True)
    return result.stdout if result.returncode == 0 else ""


def is_core_source(path):
    return (path.startswith("FungusToast.Core/") and path.endswith((".cs", ".csproj"))
            and "/bin/" not in path and "/obj/" not in path)


def main():
    try:
        event = json.load(sys.stdin)
    except Exception:
        event = {}
    if event.get("stop_hook_active"):
        return 0
    top = git(Path(event.get("cwd") or "."), "rev-parse", "--show-toplevel").strip()
    if not top:
        return 0
    root = Path(top)
    if not (root / "scripts" / "sync_skills.py").exists():
        return 0

    changed = set()
    for args in (["diff", "--name-only", "origin/main...HEAD"], ["diff", "--name-only", "HEAD"],
                 ["ls-files", "--others", "--exclude-standard"]):
        changed.update(line.strip() for line in git(root, *args).splitlines() if line.strip())
    if not changed:
        return 0

    state = hashlib.sha256((git(root, "rev-parse", "HEAD") + git(root, "diff", "HEAD", "--", ".", ":!*.dll", ":!*.pdb")
                            + "\n".join(sorted(changed))).encode()).hexdigest()
    marker = Path(git(root, "rev-parse", "--absolute-git-dir").strip() or root / ".git") / "claude-stop-check"
    if marker.is_file() and marker.read_text().strip() == state:
        return 0

    py = sys.executable
    failed = []
    commands = []
    if any(p.startswith((".claude/skills/", ".agents/skills/")) for p in changed):
        commands.append(("skill copies", [py, "scripts/sync_skills.py", "--check"]))
    if any(p.endswith(".md") for p in changed):
        commands.append(("markdown links", [py, "scripts/check_markdown_links.py"]))
    for label, command in commands:
        try:
            result = subprocess.run(command, cwd=root, capture_output=True, text=True, timeout=120)
        except Exception as error:
            failed.append(f"{label}: could not run ({error})")
            continue
        if result.returncode != 0:
            tail = "\n".join((result.stdout + result.stderr).strip().splitlines()[-12:])
            failed.append(f"{label} failed:\n{tail}")

    core_changed = any(is_core_source(p) for p in changed)
    if core_changed and CORE_DLL not in changed:
        failed.append("Core DLL (ADR 0003): FungusToast.Core source changed but the Unity copy of the DLL did not. "
                      "Run dotnet build FungusToast.Core/FungusToast.Core.csproj and commit the refreshed "
                      f"{CORE_DLL} with the source change.")
    if CORE_DLL in changed and not core_changed:
        failed.append("Core DLL (ADR 0003): the Unity copy of the Core DLL changed but no Core source did. That is "
                      "build churn: restore the DLL, PDB and FungusToast.Core/bin/Debug/netstandard2.1/FungusToast.Core.dll "
                      "with git checkout --.")
    if any(p.startswith(CONTENT_DEFINITIONS) for p in changed) and not any(p in changed for p in CONTENT_CATALOGS):
        failed.append("Content catalogs (ADR 0011): mutation or Mycovariant definitions changed but no generated "
                      "catalog did. Run FUNGUS_UPDATE_CONTENT_CATALOG=1 dotnet test FungusToast.Core.Tests --filter "
                      "ContentProfiles and commit what it writes (or say in the report that the catalogs are unaffected).")

    if failed:
        print(json.dumps({"decision": "block", "reason": "Quick checks fail on this branch's changes (ADR 0016). Fix "
                          "them before reporting, or say in the report why they still fail:\n\n" + "\n\n".join(failed)}))
        return 0
    try:
        marker.write_text(state)
    except OSError:
        pass
    return 0


if __name__ == "__main__":
    sys.exit(main())
