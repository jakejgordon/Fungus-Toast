# 0012: UI colors come from style tokens, and labels never sit on raw accents

- **Status:** Accepted (backfilled 2026-12-09)
- **Details:** [UI_STYLE_GUIDE.md](../../FungusToast.Core/docs/UI_STYLE_GUIDE.md), `FungusToast.Unity/Assets/Scripts/Unity/UI/UIStyleTokens.cs`

## Context

Fungus Toast's chrome is built in code across many controllers. Hard-coded colors drifted, and several label and fill pairings failed contrast.

Evidence: commit `e8864d40` (2026-03-01, "Implementing style guide") introduced the guide, and `ad4f4fab` (2026-03-05) retuned colors for accessibility. Commit `ee37a474` (2026-09-29) switched the UI to the Foxfire palette after players found the olive menus muddy, re-measured every text, button and badge pairing, moved hard-coded chrome colors onto tokens, and stopped serializing draft highlight colors because scene values overrode the code. Commit `6b3ed8d6` (2026-09-22) found that every `Accent.*` and `State.*` token is a mid-tone (light text at 1.9-3.3:1, dark text barely at 4.5:1, `Accent.Moss` measured 4.43:1) and generalized `UIStyleTokens.Badge`. The Badge rule has been an AGENTS.md hard rule since 2026-10-29.

## Decision

- UI colors, button roles, spacing and type sizes come from `UIStyleTokens` and the style guide, not ad hoc values.
- A text label never sits directly on a raw `Accent.*` or `State.*` fill; it uses `UIStyleTokens.Badge` (accent blended into the dark surface, accent border, `Text.Primary` label), with chip labels floored at 14px.
- Contrast is computed in every state of a stateful control.

## Consequences

- A palette change is a token change plus a contrast re-measure, not a hunt through controllers.
- Colors are not serialized in scenes or prefabs, consistent with [ADR 0004](0004-code-first-unity-wiring.md).
