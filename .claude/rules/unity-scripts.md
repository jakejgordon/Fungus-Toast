---
paths:
  - "FungusToast.Unity/Assets/Scripts/**/*.cs"
---

# Unity scripts (ADR 0004, 0012, 0015)

- Presentation only: rules belong in Core.
- Code-first: build and wire new UI in C#, with no serialized cross-references; migrate Inspector wiring you are already touching ([UNITY_CODE_FIRST_MIGRATION.md](../../FungusToast.Core/docs/UNITY_CODE_FIRST_MIGRATION.md)).
- Nullable is per file here: a file that uses `?` on a reference type, `null!` or `!` starts with `#nullable enable`. Match the file you are in.
- UI colors come from `UIStyleTokens`; never put a label on a raw `Accent.*` or `State.*` fill, use `UIStyleTokens.Badge` and check contrast in every state ([UI_STYLE_GUIDE.md](../../FungusToast.Core/docs/UI_STYLE_GUIDE.md)).
- Compile health is no errors and no new warnings; verify the flow in Play Mode with a capture ([UNITY_AGENT_TESTING.md](../../docs/UNITY_AGENT_TESTING.md)). The `unity` MCP server is configured in `.mcp.json`.
