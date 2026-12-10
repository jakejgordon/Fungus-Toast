"""Copy the agent skills from Claude Code's folder to Codex's (ADR 0016).

    py -3 scripts/sync_skills.py           write .agents/skills/<name>/ from .claude/skills/<name>/
    py -3 scripts/sync_skills.py --check   exit 1 when a copy is missing, stale or has no original

The originals live in .claude/skills/ (Claude Code reads that folder, and it is tracked so every clone and worktree has
the skills). Codex and other tools that read the shared Agent Skills layout read .agents/skills/. Each skill folder is
copied file for file. In SKILL.md the frontmatter keys only Claude Code understands are dropped from the copy, so Codex
gets the same words without Claude's switches. Each copy's agents/ subfolder (Codex display metadata such as
agents/openai.yaml) belongs to Codex only: it has no original and is left alone. CI runs --check.
"""

import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
SOURCE = ROOT / ".claude" / "skills"
TARGET = ROOT / ".agents" / "skills"

# Frontmatter keys Claude Code reads that are not in the shared Agent Skills format; kept in the original only.
CLAUDE_ONLY_KEYS = {
    "disable-model-invocation", "user-invocable", "allowed-tools", "argument-hint",
    "model", "context", "agent", "hooks", "paths",
}

# The subfolder of each copy that holds Codex-only metadata and has no original.
CODEX_ONLY_SUBFOLDER = "agents"


def strip_claude_keys(text):
    """SKILL.md as Codex gets it: the frontmatter without Claude-only keys (and their indented lines)."""
    lines = text.split("\n")
    if not lines or lines[0].strip() != "---":
        return text
    end = next((i for i in range(1, len(lines)) if lines[i].strip() == "---"), None)
    if end is None:
        return text
    kept, dropping = [], False
    for line in lines[1:end]:
        if line and not line[0].isspace():
            dropping = line.split(":", 1)[0].strip() in CLAUDE_ONLY_KEYS
        if not dropping:
            kept.append(line)
    return "\n".join([lines[0]] + kept + lines[end:])


def is_codex_only(rel):
    parts = rel.split("/")
    return len(parts) > 2 and parts[1] == CODEX_ONLY_SUBFOLDER


def skill_dirs(root):
    if not root.exists():
        return []
    # A directory junction or symlink here is the old gitignored mirror; it is not an original.
    return sorted(p for p in root.iterdir() if p.is_dir() and not p.is_symlink() and not is_junction(p))


def is_junction(path):
    try:
        return path.is_junction()  # Python 3.12+
    except AttributeError:
        return False


def expected_copies():
    """{relative path under .agents/skills: bytes} for every file the originals produce."""
    files = {}
    for skill in skill_dirs(SOURCE):
        for path in sorted(p for p in skill.rglob("*") if p.is_file()):
            rel = path.relative_to(SOURCE).as_posix()
            data = path.read_bytes()
            if path.name == "SKILL.md":
                data = strip_claude_keys(data.decode("utf-8")).encode("utf-8")
            files[rel] = data
    return files


def actual_copies():
    files = {}
    for skill in skill_dirs(TARGET):
        for path in sorted(p for p in skill.rglob("*") if p.is_file()):
            rel = path.relative_to(TARGET).as_posix()
            if not is_codex_only(rel):
                files[rel] = path.read_bytes()
    return files


def main():
    stale_links = [p.name for p in (SOURCE.iterdir() if SOURCE.exists() else []) if p.is_symlink() or is_junction(p)]
    if stale_links:
        print("These .claude/skills entries are links left by the old link-claude-skills script: "
              + ", ".join(stale_links) + ". Remove the links (not their targets) and check out the tracked folders.")
        return 1

    expected, actual = expected_copies(), actual_copies()
    problems = [f"missing copy: .agents/skills/{p}" for p in expected if p not in actual]
    problems += [f"stale copy: .agents/skills/{p}" for p in expected if p in actual and actual[p] != expected[p]]
    problems += [f"no original in .claude/skills: .agents/skills/{p}" for p in actual if p not in expected]

    if "--check" in sys.argv:
        for line in problems:
            print(line)
        if problems:
            print("Run py -3 scripts/sync_skills.py (edit the original in .claude/skills/, never the copy).")
            return 1
        print(f"Skills in sync: {len({p.split('/')[0] for p in expected})} skill(s).")
        return 0

    for rel in [p for p in actual if p not in expected]:
        (TARGET / rel).unlink()
    for skill in skill_dirs(TARGET):
        if not any(p.is_file() for p in skill.rglob("*")):
            for sub in sorted((p for p in skill.rglob("*") if p.is_dir()), reverse=True):
                sub.rmdir()
            skill.rmdir()
    for rel, data in expected.items():
        out = TARGET / rel
        out.parent.mkdir(parents=True, exist_ok=True)
        if not out.exists() or out.read_bytes() != data:
            out.write_bytes(data)
    print(f"Wrote {len(expected)} file(s) to .agents/skills/ ({len(problems)} change(s)).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
