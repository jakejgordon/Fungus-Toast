---
paths:
  - "**/*.unity"
  - "**/*.prefab"
---

# Scenes and prefabs (ADR 0004, 0013)

Prefer a code change: when a value or wiring lives in the scene as a `[SerializeField]`, move it into code and drop the field. A serialized value overrides the C# default, so changing only the default does nothing. Edit the YAML only when no code change can do it, keep the edit minimal, and follow [UNITY_CONCURRENT_WORKFLOW.md](../../docs/UNITY_CONCURRENT_WORKFLOW.md) for churn and merge conflicts.
