# Fungus Toast UI Style Guide

> Purpose: Establish a consistent, moldy/fungal, desktop-first UX motif across all Unity UI surfaces.
> Audience: Human developers and GitHub Copilot.
> Scope (v1): Full UI coverage (menus, in-game HUD, mutation tree, logs, tooltips, overlays/endgame).
> Enforcement (v1): Soft guidance (strong defaults + checklist), not hard blockers.
> Related implementation patterns: See [UI_ARCHITECTURE_HELPER.md](UI_ARCHITECTURE_HELPER.md) for the canonical Unity UI service, tooltip, pooling, and façade patterns that new UI work should reuse.

## 1) Design Intent

### Brand Tone
- **Niche + geeky + fungal**: scientific-lab readability with organic mold accents.
- **Mood**: bioluminescent night ("Foxfire"): deep ink-violet chrome, with a glowing lime for anything interactive, like the foxfire of Panellus and Mycena. Strategic and a little eerie.
- **Why violet**: the play area is warm (tan boards, breads, cheeses, white plates). Violet sits opposite tan on the color wheel, so the interface recedes and the scene reads as lit. Keep large surfaces violet-dark and low-to-moderate in saturation so the seven mold colors stay distinct.
- **Readability priority**: gameplay data must remain immediately legible.

### Flavor Voice
Applies to every `FlavorText` string (Mutations, Mycovariants) and to any evocative line elsewhere in the UI. Mechanics copy is governed by [GAMEPLAY_TERMINOLOGY.md](GAMEPLAY_TERMINOLOGY.md) instead.

- **Register: lab notebook, not epic fantasy.** The narrator is a mycologist writing a terse field note about a mold that happens to be at war on a slice of toast. Precise, a little wry, faintly unsettling. One sentence; two only when the second earns it.
  - On-brand: `Oscillatory homeostasis stabilizes intracellular pressure and toxin accumulation.` / `Even in death, the colony endures.` / `Compressed hyphae redirect their force into the few pores that remain.`
  - Off-brand: `Ultimate genomic instability unlocks forbidden evolutionary pathways, sacrificing foundational adaptations to achieve impossible transcendence.`
- **Setting is the medium.** Mutation and mycovariant flavor appears on every level, so when a line needs a place, use words that fit any medium: `medium`, `surface`, `pores`, `crust` (the established edge term), `grain`. Bread words (`loaf`, `crumb`, `toast`) belong only in copy tied to a bread medium. Never `battlefield`, `terrain`, `arena`, `warzone`, or other martial-setting words.
- **Banned intensifiers.** `ultimate`, `impossible`, `unstoppable`, `unassailable`, `impenetrable`, `unprecedented`, `catastrophic`, `lethal precision`, `dominoes of death`, and similar superlatives. If the tier is high, let the mechanism sound stranger, not louder.
- **Vocabulary.** Real mycology and cell biology (`hyphae`, `septa`, `conidia`, `ascus`, `plasmid`, `chitin`, `autolysis`, `quorum`) is encouraged; one specialist term per sentence is plenty. Check that the term means what the mechanic does (`actinic` is about light, not spores).
- **Voice, not mechanics.** Flavor never restates or contradicts the description. It may hint at the mechanism poetically, but the numbers, timing, and targeting live only in the description.
- **Tone across tiers.** Higher tiers get colder and more clinical, not more heroic. A Tier 6 line reads like the observation the mycologist did not want to make.

### Realistic Board, Stylized Chrome
- The mold grows on a **medium** that varies by level (toast, cracker, cheese, pita, later toenail or tree bark), and each medium will get a realistic photographic backdrop (plate or cutting board on a table for breads). See [NEW_BACKGROUND_HELPER.md](NEW_BACKGROUND_HELPER.md#mediums-and-backdrops).
- Never tint, glow, or stylize the medium or its backdrop to serve the UI palette. Color energy and quirk come from the UI chrome: surfaces, buttons, headings, and the menu backdrop.
- The UI palette must hold up next to every backdrop, so do not tune it against a single one. Surfaces that sit in the same hue family as common backdrops (warm wood browns in particular) blend into them and should be avoided.
- The mold colors and board art are well received by players. Palette work targets the menus, panels, and frame, not those.
- One global UI palette for now. Per-medium accents are deferred until all mediums and backdrops exist and can be judged together.
- The logo art is not a constraint on the palette; it will be updated to match whichever palette is chosen.

### Core UX Principles
1. **Clarity over decoration**: gameplay state is always more important than style flourish.
2. **Semantic consistency**: same meaning must use same colors/states everywhere.
3. **Progressive emphasis**: use strong accents only for important actions or alerts.
4. **Desktop-first layout**: optimize for mouse/keyboard and wide aspect ratios.
5. **Mobile-retrofit aware**: avoid tiny text and low-hit-target controls.

---

## 2) Canonical Token Dictionary (v1)

Use these names in docs, comments, and future theme assets.
Do not introduce ad hoc color names in new UI work.
Read chrome colors from `UIStyleTokens` in code rather than exposing them as serialized `Color` fields: a value saved in a scene or prefab overrides the code default, so a palette change silently misses it. Board and gameplay effect colors (tile highlights, growth flashes) are not chrome and live in `UIEffectConstants`.

### 2.1 Core Surfaces
- `Surface.Canvas`: `#14111D` (global background / night-loam anchor)
- `Surface.PanelPrimary`: `#221C31` (sidebar + major panel)
- `Surface.PanelSecondary`: `#2C2440` (nested cards/sections)
- `Surface.PanelElevated`: `#3A3052` (hovered/active section)
- `Surface.OverlayDim`: `#0B0912CC` (modal/overlay dim)
- `Surface.ModalBackdrop`: `#0B0912` (opaque backdrop for full-screen moments that replace the game, such as stage results; hides the gameplay HUD)
- `Surface.CanvasGlow`: `#342A52` (soft light pool behind the main-menu logo and buttons)
- `Surface.Vignette`: `#07050C` (edge darkening for full-screen backdrops; always darker than Canvas)
- `Surface.PanelSelected`: `#4E4078` (selected, "on", or your-row state on dark panels; `Text.Primary` 8.1:1, `Accent.Lichen` 7.5:1)

**Never tint violet surfaces with lime or green.** Lime and violet sit nearly opposite each other, so any weak blend of the two (a green at 20-40% over a panel, or `Badge.Fill` of a green accent on a violet panel) comes out olive, the muddy look this palette replaced. Mark a selected or active dark element by lifting the violet to `Surface.PanelSelected` and putting the lime on a thin strip, border, badge, or label instead.

### 2.2 Fungal Accent Palette
- `Accent.Moss`: `#5E9A1F` (deep foxfire; hover tints on dark buttons)
- `Accent.Lichen`: `#B8FF3C` (foxfire lime: positive/selected, the signature color)
- `Accent.Spore`: `#C9FF6E` (pale lime: titles, highlighted labels)
- `Accent.Hyphae`: `#E4FFB8` (palest lime: section headings, subtle bright details)
- `Accent.Putrefaction`: `#7F6242` (bread-crust brown for icon art; not a chrome color)

### 2.3 Text Colors
- `Text.Primary`: `#F4F0FF`
- `Text.Secondary`: `#D9D2EC`
- `Text.Muted`: `#A9A1C2`
- `Text.Disabled`: `#6F6789`
- `Text.OnAccent`: `#16200A`

Measured on the panels: `Text.Primary` 10.9-14.7:1, `Text.Secondary` 8.3-11.3:1, `Text.Muted` 5.0-6.7:1 (on `PanelElevated` through `PanelPrimary`).

### 2.4 Semantic States
- `State.Success`: `#8EE05A`
- `State.Info`: `#5FD0E3`
- `State.Warning`: `#FFC53D`
- `State.Danger`: `#FF7A92`
- `State.Focus`: `#B8FF3C`

Every state color clears 4.5:1 as text on every panel; `State.Danger` is the tightest at 4.9:1 on `PanelElevated`.

### 2.5 Buttons (State Tokens)
- `Button.Bg.Default`: `#EDE6FF` (ghost-gill lavender)
- `Button.Bg.Hover`: `#F7F3FF`
- `Button.Bg.Pressed`: `#D6CCF0`
- `Button.Bg.Selected`: `#B8FF3C` (foxfire lime: the affirmative call to action)
- `Button.Bg.SelectedHover`: `Bg.Selected` blended 0.4 toward `Accent.Spore`, so hovering a lime button still shows feedback
- `Button.DarkHover` / `Button.DarkPressed`: hover and press for dark, panel-colored buttons, which lift or sink the violet toward `Surface.PanelSelected` rather than tinting it green
- `Button.Bg.Disabled`: `#9C95B4`
- `Button.Text.Default`: `#1A1426` (14.8:1 on `Bg.Default` and on `Bg.Selected`)
- `Button.Text.Disabled`: `#3A3450` (4.1:1 on `Bg.Disabled`)
- `Button.Text.Placeholder`: `#4A4262` (hint text such as "Select Mycovariant..." on light controls; 7.7:1 on `Bg.Default`)

### 2.6 Mutation Category Accents
Each accent is a pigment found in a real fungus, and the six sit at least 39 degrees apart on the hue wheel so they read as distinct lanes at a glance.
- `Category.Growth`: `#6FCB5E` (moss)
- `Category.CellularResilience`: `#5EAEF5` (indigo milk cap)
- `Category.Fungicide`: `#B27DF2` (amethyst deceiver)
- `Category.GeneticDrift`: `#F5A343` (orange peel fungus)
- `Category.MycelialSurges`: `#F26FB5` (coral fungus)
- `Category.SubstrateEcology`: `#3DC9B0` (turquoise elf cup)

### 2.7 Player Mold Icon Palette (Color-vision-safe)
- `Player.Blue`: `#0072D1`
- `Player.Orange`: `#FF8A00`
- `Player.Sky`: `#00AEEF`
- `Player.Purple`: `#8E5DFF`
- `Player.Yellow`: `#7EA000`
- `Player.Teal`: `#008F7A`
- `Player.Vermillion`: `#C73E1D`
- `Player.NeutralDead`: `#6F7680`

Current sprite mapping (64x64 mold set):
- `purple_mold_new_64x64.png` -> `Player.Blue`
- `orange_red_mold_64x64.png` -> `Player.Orange`
- `aqua_mold_64x64.png` -> `Player.Sky`
- `pink_mold_64x64.png` -> `Player.Purple`
- `yellow_mold_64x64.png` -> `Player.Yellow`
- `green_mold_64x64.png` -> `Player.Teal`
- `red_mold_64x64.png` -> `Player.Vermillion`
- `mold_dead_64x64.png` -> `Player.NeutralDead`

Notes:
- Category accents are for headers, rails, chips, and small emphasis areas. Blended into a dark card fill they should stay at or below 0.26 so `Text.Primary` keeps at least 5:1.
- Do not use raw category colors for body text. `MutationTreeColors.GetReadableCategoryAccent` lifts an accent toward `Text.Primary` for the one place (the inspector title) that sets text in a category hue.
- Category hue is an identity signal, never a state signal: dim it for locked content, but do not swap it for gold, amber, or grey.

---

## 3) Typography (v1)

### Current Rule
- Keep current TMP default font for phase 1 to minimize risk.

### Usage Levels
- `Type.H1` (major title): 52–68 px
- `Type.H2` (screen title): 36–48 px
- `Type.H3` (section title): 26–32 px
- `Type.Body`: 20–24 px
- `Type.Caption`: 16–18 px
- `Type.Micro`: 14–16 px (avoid smaller unless non-interactive)

### Text Rules
- Use sentence case for instructional labels.
- Use Title Case for short, standalone screen titles and hero headings, including menu titles, major modal titles, pause titles, and victory/defeat banners.
- Keep subtitles, helper text, confirmation prompts, and other explanatory copy in sentence case even when paired with a Title Case heading.
- Keep button labels short and verb-oriented.
- Avoid all-caps except tiny overline/meta labels.
- Avoid abbreviations when the full word fits in the available UI space; prefer full wording to reduce ambiguity (especially for non-native English readers).
- On dark blue surfaces, default body and control text to `Text.Primary` unless the element is intentionally de-emphasized and still clears contrast comfortably at its rendered size.
- Treat `Text.Secondary`, `Text.Muted`, `State.Success`, and `State.Warning` as supporting colors, not the default for dense small copy on dark cards.
- Chip and badge labels floor at `Type.Micro` (14px) for auto-sizing. Small size and marginal contrast compound; see section 5.12.

---

## 4) Layout, Spacing, and Shape

### Spacing Scale
- `Space.2` = 2px
- `Space.4` = 4px
- `Space.8` = 8px
- `Space.12` = 12px
- `Space.16` = 16px
- `Space.24` = 24px
- `Space.32` = 32px

### Corner Radius
- `Radius.Small`: 4px (chips)
- `Radius.Medium`: 6px (buttons/cards)
- `Radius.Large`: 10px (major panels/overlays)

### Interaction Sizes (desktop-first, mobile-aware)
- Minimum click target: 36x36px (goal 40x40).
- Standard primary action button height: 52–64px.
- Avoid dense clusters of controls with <8px gap.

### Desktop Action Stack Standard
- For major menu, campaign, pause, and confirmation stacks on desktop, treat the campaign screen as the canonical button size reference.
- Canonical primary menu action button: `500x56px`.
- Canonical compact lower-emphasis stack action (for `Back`, `Exit`, or similar dismissal actions): `330x56px`.
- Canonical desktop action-stack column width: `500px`.
- Canonical vertical spacing between large stacked actions: `10-14px`.
- Narrower setup flows may use a tighter `470x52px` button when the whole column is intentionally constrained, but overlays and modal confirmation states should default back to the `500x56px` standard.
- In two-column layouts with a right-side development/testing rail, keep the main action stack centered in the available overlay and top-align the rail with the stack rather than allowing the rail width to pull the primary actions off-center.

### Button Size Tiers
- Width signals role and nothing else. Buttons in one action group share a height and one label font-size range; do not vary height or label size to create emphasis.
- Use at most two width tiers per group: the `500px` primary tier for forward, neutral, and main navigation actions (including `Main Menu`, `Inspect Board`, and `Play Again`), and the `330px` compact tier for `Back`, `Exit Game`, cancel, and other dismissals.
- Emphasis comes from the semantic role colours in section 5.1.0, not from size. The green forward action is never narrower than its siblings.
- A styling helper's width and its container's width must agree. If a helper applies the canonical `500px` width, the stack column must be at least `500px`, or the button overflows into neighbouring UI.

### Action Rows vs Stacks
- Modal and end-game action groups always use the vertical action stack. Do not lay them out as a horizontal row: a row forces mixed widths and label auto-sizing that make the forward action read smallest.
- The only horizontal button group on these surfaces is the compact docked-results bar, which is a toolbar rather than a decision point.

### Development/Testing Rail
- Rail width `400px`, placed beside the main column with at least an `18px` gap between the column's `500px` edge and the rail.
- Rail buttons use the dark panel-secondary utility style, fill the rail card's inner width, and stay `40-44px` high (`DevelopmentTestingCardController` owns these sizes); dropdown rows follow section 5.3.
- The rail never changes the width, height, or centering of the main action stack.

---

## 5) Component Recipes

### 5.1 Primary Buttons
- Background from `Button.Bg.*` tokens.
- Text from `Button.Text.*` tokens.
- Hover and pressed states must be visibly distinct.
- Selected state uses `Button.Bg.Selected`.
- Readability rule: button labels on light or selected button backgrounds must use high-contrast dark text (`Button.Text.Default` or `Text.OnAccent`). Do not use `Text.Secondary` or `Text.Muted` for interactive button labels.
- Button color must communicate semantic role, not just visual emphasis.

### 5.1.0 Button Semantic Roles
- **Affirmative CTA / continue / start**: use accent-filled green (`Button.Bg.Selected` as the resting state). This is the default treatment for the single best forward-progress action in a local action cluster.
- **Neutral active action / peer choice**: use the light neutral button fill (`Button.Bg.Default`) for active choices that are not the single forward CTA, including symmetric mode choices and non-destructive alternatives.
- **Secondary utility / settings action**: use the dark raised panel-secondary treatment for settings, audio controls, testing controls, compact details actions, and other lower-emphasis utilities on dark surfaces.
- **Destructive / abandon / dismissive action**: never use success-green styling for `Exit Game`, `Quit to Desktop`, `Main Menu`, `Delete`, or `Back`. Use neutral or darker secondary styling unless the flow explicitly requires a stronger warning treatment.
- **Single-green rule**: within one visible action cluster, prefer exactly one green button. Only break this when multiple buttons intentionally represent the same class of positive continuation.
- **Mode-choice exception**: when a screen is presenting two or more peer mode choices without a recommended path (for example `Solo / Hotseat Game` vs `Campaign`), it is valid for all of those buttons to remain neutral/light instead of forcing one to read as primary.
- **Contextual draft utility rule**: actions like `Use Spore Sifting`, `Redraw Draft`, or other optional pre-pick draft utilities are not the primary CTA of the draft. The real primary action remains choosing one of the offered cards. These utility actions should therefore read as scoped controls, not full-width hero buttons.
- Unity implementation note: prefer semantic helpers such as `ApplyAffirmativeMenuAction`, `ApplyNeutralMenuAction`, and `ApplySecondaryMenuAction` instead of treating all large menu buttons as the same role.

### 5.1.4 Draft Utility Buttons
- In draft overlays, optional utility actions that sit above or near the card row should generally be centered and narrower than the full draft content width.
- Default semantic match: use the same panel-secondary utility-button family as Settings and Audio controls, not the light primary or neutral menu button fills.
- Default recommendation for desktop: use a width that reads as an intentional control group rather than a page-level CTA, roughly `260-360px` when the draft surface is around `780-900px` wide.
- Avoid full-width treatment for optional draft utilities unless the action is truly the only meaningful next step. A full-width button above the cards visually competes with the card choices and can misread as the main action of the screen.
- If a draft utility uses confirmation-on-second-click behavior, keep the button footprint stable between idle and confirm states so the control does not jump or pull surrounding content.
- Pair draft utility buttons with a short status line above or below the button. Prefer helper text for availability/used-state messaging instead of expanding the button itself.
- Keep a clear resting-state value step between the surrounding utility strip and the button itself. Default dark-panel pattern: utility strip near `Surface.PanelPrimary`, button near `Surface.PanelElevated`, label in `Text.Primary`.
- On dark draft panels, use a utility or scoped-action treatment first. Only use the affirmative green resting state when the control genuinely needs strong emphasis and does not obscure the fact that card selection is the primary outcome.

### 5.1.1 Buttons With Icons
- Use icons only when they reinforce a familiar action or improve scan speed. Good candidates include menu, play, pause, skip, close, back, add, delete, download, and settings.
- Prefer text plus icon over icon-only for large menu and overlay buttons. Icon-only buttons are appropriate for compact HUD controls, toolbars, and other space-constrained surfaces.
- Keep icon and label the same visual color unless a semantic state explicitly requires otherwise.
- Keep icon spacing tight and intentional. The icon should read as part of the button content, not as a detached decoration.
- In related button stacks or groups, be consistent. If icons are introduced for one large sibling action, either use icons for all sibling actions that benefit from them or remove icons from the set.
- Do not add icons to low-recognition or ambiguous actions just to decorate the button.
- Canonical storage location for reusable button icons: `FungusToast.Unity/Assets/Sprites/UI/Buttons/`. If candidate art is first imported elsewhere under `Assets/Sprites/UI/`, move the approved button-use asset into `Buttons/` before wiring it into prefabs or scripts.
- For new button icon source files, follow the Unity asset naming guidance in `second-level/UNIT_ASSET_NAMING_CONVENTIONS.md`: use lowercase `snake_case`, keep names semantic, and avoid repeating folder words in the file name.
- High-confidence icon use in the current game: `Main Menu`, `Inspect Board`, `Next Track`, `Settings`, `Back`, `Delete`, `Bank Points & End Turn`, and `Time-Lapse` / presentation-speed utility controls.
- Default text-only buttons in the current game: stateful forward CTAs and long dynamic labels such as `Resume`, `Restart Level`, `Continue Campaign`, `Select Adaptation`, `Claim Moldiness Reward`, `Preserve Spores for Next Run`, `Confirm Carryover`, `Sound Effects: On`, `SFX Volume: 25%`, `Music Volume: 25%`, `Replay Tutorial Tips`, and development-testing toggles.
- Stateful-label rule: if a control changes between distinct meanings, the icon must change with the meaning or disappear. Example: a magnifying-glass icon is appropriate for `Inspect Board`, but should not remain visible when that same button changes to `Show Results`.

### 5.1.2 Large Button Icon Alignment
- For large buttons in menus, pause overlays, modal action lists, and other full-width stacks, do not pin the icon to the extreme left edge while keeping the label centered. This creates a split focal point and makes the button feel visually unbalanced.
- Default Fungus Toast pattern for large labeled buttons: treat the icon and label as one compound content group. Keep the icon leading the label with a modest gap, and center that combined group within the button when the button set is primarily menu-like.
- If a screen uses left-aligned button labels as a deliberate list/navigation pattern, then both icon and label should share the same leading inset. Do not mix a left-edge icon with a centered label.
- Large buttons should not leave large unused gutters between icon and text. If the icon feels stranded on one side of the button, the layout is wrong even if the hit area is technically correct.
- In a vertical stack of large buttons, use one alignment model throughout the stack:
	1. centered compound content for menu/action-choice stacks
	2. shared leading inset for list-like navigation stacks
- Avoid mixing centered text-only buttons with edge-anchored icon buttons in the same stack unless there is a strong semantic reason and the contrast in treatment is intentional.

### 5.1.3 Large Button Icon Sizing
- For standard large buttons in the `52-64px` height range, icon art should usually read at roughly `18-24px` after padding, depending on shape density.
- Size the rendered icon box from the visible icon content, not from a source asset's empty transparent canvas.
- Source assets for button icons should be tightly cropped. Do not rely on runtime scale increases to compensate for excessive transparent borders.
- Reserve enough inset so the icon does not touch the button edge, but keep the inset smaller than the visual gap caused by a stranded edge-aligned icon.

### 5.1.5 Current Button Icon Inventory Recommendation
- `menu_hamburger`: use for `Main Menu` and compact open-menu / pause-menu HUD controls. This is an established cross-screen icon and should remain the canonical menu-return symbol.
- `inspect_board`: use for `Inspect Board` and other explicit board-inspection toggles. Preferred concept: clean magnifying glass.
- `skip_track_next`: use for `Next Track` controls in pause and audio utility surfaces.
- `settings`: use for the `Settings` entry point. Preferred concept: gear or slider/tuning glyph.
- `back_arrow`: use for `Back`, `Credits Back`, and `Settings Back` buttons.
- `delete_trash`: use for destructive `Delete` actions such as deleting a campaign save.
- `bank_mutation_points`: use for `Bank Points & End Turn` or equivalent mutation-bank utilities. Existing DNA-battery-style art is an acceptable concept direction.
- `time_lapse`: use for the sidebar `Pace: Normal / Time-Lapse` toggle or other presentation-speed utility controls. Existing clock-style art is an acceptable concept direction.
- Do not plan a first-wave button icon for `Resume`, `Restart Level`, `Continue Campaign`, `Start Campaign`, `Resume Campaign`, `Exit Game`, `Credits`, audio-value buttons, tutorial replay, confirmation buttons, or development-testing toggles unless later playtests show a clear scan-speed benefit.

### 5.2 Secondary/Tertiary Buttons
- Prefer lower contrast fill with clear border/label.
- Reserve primary style for the main call to action only.
- Disabled styling should never be used for active controls. If a control is clickable, label contrast must match active button text tokens.
- On dark panels or overlays, secondary buttons should not reuse light primary fills by default. Prefer a dark raised surface treatment such as `Surface.PanelElevated` with `Text.Primary` so compact table actions and dismiss controls remain readable at a glance.
- Runtime-built buttons must receive an explicit active label color after styling passes. Do not assume inherited TMP defaults will remain contrast-safe.
- Interactive card-style controls on dark panels should expose a gentle hover highlight so mouse users can immediately tell they are actionable. Keep the hover state subtle and clearly weaker than the selected state.
- Compact dark utility buttons should still use a clearly visible hover state. If the control is small or sits in a dense header, increase the hover contrast enough that the button reads as clickable at a glance rather than relying on a barely perceptible surface shift.
- For dark utility buttons that keep light labels, do not brighten the hover fill so far toward pale `Accent.Spore` or light neutral button fills that the label loses contrast. Prefer a darker moss-tinted hover that preserves `Text.Primary` readability.

### 5.3 Dropdown/Input Readability
- Style every TMP dropdown with `UIStyleTokens.Dropdown.Apply`: lavender `Button.Bg.Default` fill, bold `Button.Text.Default` labels, `Button.Text.Placeholder` hints. Regular-weight text at dropdown sizes renders mostly as anti-aliased edge pixels and reads gray even in the darkest color.
- Dropdown caption and option text must use `Button.Text.Default` on light dropdown surfaces.
- Placeholder text may use `Text.Disabled`, but selected values must not use disabled/muted colors.
- For TMP dropdowns, verify both caption text and template item text after runtime styling passes.
- Development/testing dropdowns are built in code by `DevelopmentTestingDropdownFactory.Create` (in `DevelopmentTestingCardController.cs`); never clone a scene `TMP_Dropdown` as a template. The factory uses flat token-tinted rects (light `Button` fills, `Surface.PanelElevated` list frame, `Accent.Moss` selection bar and scrollbar handle) and a two-stroke chevron arrow, because built-in UI sprites are unavailable at runtime.

### 5.4 Panels and Sidebars
- Major sidebars: `Surface.PanelPrimary`.
- Nested containers/cards: `Surface.PanelSecondary`.
- Active/expanded subsections: `Surface.PanelElevated`.
- Keep 1–2 panel surface levels per region (avoid rainbow surfaces).

### 5.5 Tooltips
- Background: `Surface.PanelSecondary` with high text contrast.
- Header text: `Text.Primary`; body text: `Text.Secondary`.
- Semantic values may use `State.*` accents sparingly.
- Use tooltips for short, just-in-time clarification only. If the player must stop and read multiple sentences to understand a first-run action, use a modal instead of a tooltip.

### 5.6 Mutation Nodes
- Keep category identity via `Category.*` accents.
- Locked/inactive states must prioritize readability and clear affordance.
- Upgradeable state should be obvious without relying only on hue.

### 5.7 Logs (Human + Global)
- Base rows on panel surfaces, not bright color blocks.
- Category/state highlights should be small strips/icons/text accents.
- Never reduce contrast in long-text rows for style reasons.

### 5.8 Overlays / Endgame / Prompts
- Use `Surface.OverlayDim` behind modal content.
- Primary result text must be high-contrast and concise.
- Reuse semantic tokens (`State.Success/Warning/Danger`) consistently.
- Dismissible read-only modals should expose a visible top-right dismiss control. An `X` button remains the standard desktop convention when paired with backdrop click and `Escape` support.
- Footer `Close` buttons are optional for read-only detail modals. Prefer the top-right dismiss control when vertical space is constrained.
- Use toasts for brief, non-blocking confirmations that can be safely missed, such as lightweight gain notifications or transient mutation feedback.
- Use dismissible modals for first-run onboarding, must-read instructional copy, or any message longer than a short sentence. Do not rely on auto-fading toasts for core gameplay teaching.
- If a first-run modal is shown from within a panel such as the mutation tree, it should remain visible until explicit dismissal and should not reappear again after the player dismisses it.
- Onboarding coachmarks are floating cards and follow section 5.11: built through `CoachmarkLayoutUtility.BuildCard`, draggable, with the grip glyph leading the title.

### 5.9 Ability Icons (Adaptations, Mycovariants, Surges)
Ability icons are drawn in code, not loaded from image files. `FungusToast.Unity/Assets/Scripts/Unity/UI/Icons/` holds the renderer (`IconCanvas`, anti-aliased, 256px with mipmaps), the shared board vocabulary (`IconGlyphs`), and one drawing file per family (`SurgeIcons`, `MycovariantIcons`, `AdaptationIcons`). The `*ArtRepository` classes only cache sprites.

- Every icon shows what the ability does, and where its name refers to a real thing (a plasmid, an ascus, a sporophore, a rhizomorph, a vesicle) it shows that thing too. It is composed from the glyph vocabulary: living cell (a fuzzy, shaded mold colony on a square footprint), resistant cell (cell + bevelled shield), dead cell (grey husk + X), enemy cell (hostile rim around a dark body), toxin (glowing trefoil), toxin drop, empty tile (dotted), starting spore (glossy dot + ring), crust band (toasted, grainy), nutrient patch, surge bolt, mutation point (gold coin stamped with a DNA helix; use it for any gain, saving or cost in mutation points), mutation helix (a mutation's levels as rungs, lit rungs for levels gained), plasmid, ascus, mushroom, rhizomorph, crown, arrows, dashed flight arcs, dashed radius rings.
- Card treatment, shared by all three families: a softly lit radial backdrop with faint grain (`IconGlyphs.Backdrop`), the glyphs drawn on one layer that gets a dark outline and soft drop shadow (`BeginGlyphs`/`EndGlyphs`; paint under 60% alpha, such as glows and hyphal fuzz, gets no outline), then a bevelled frame (`BevelFrame`).
- State reads through shape as well as colour: shield = resistant, X = dead, trefoil = toxin, outline = enemy. Never rely on hue alone.
- Colours come from `UIStyleTokens` only. Adaptations keep per-adaptation background/accent tables; mycovariants tint by category and accent by type; surges use the Mycelial Surges tint with a per-surge accent. Accents are lifted 28% toward `Text.Primary` so strokes stay legible on every tint.
- Family tell, independent of hue: adaptations have rounded frame corners; mycovariants square corners with tier pips (I/II/III) top-right; surges square corners with a bolt notched into the top of the frame.
- Budget: at most three "things" per icon and strokes no thinner than ~4 units of the 100-unit canvas, so the 28px mutation-tree slot still reads. Never draw text; use pips for counts.
- Review loop: `dotnet run` in `tools/icon-preview` renders every icon outside Unity to `TEMP/icon-sheets/icon-review.html` at the real slot sizes and fails if any adaptation, mycovariant or surge lacks a dedicated drawing. In the editor, `Fungus Toast > Icons` exports the same PNGs and runs the same coverage check.
- New content: add a drawer to the family's icon file (keyed by `IconId` for adaptations, by id for mycovariants and surges), run the harness, and look at the sheet. A missing drawer falls back to a generic ring and logs a warning in the editor.

### 5.10 Cursors
Four 32x32 hardware cursors, all generated, all on-palette: fill `Text.Primary`, 1px outline `Text.OnAccent` so they read over both the toast photo and the dark panels, with `Accent.Lichen` reserved for the reticle's centre dot. Silhouettes stay conventional (arrow, pointing hand, crosshair, four-way arrow) with 2px of transparent padding.

- **Arrow** (`cursor_arrow.png`, hotspot 2,2) - the default; also set as the Player Settings default cursor so it applies from the first frame, main menu included.
- **Hand** (`cursor_hand.png`, hotspot 11,2 at the fingertip) - shown over anything a click acts on. `CursorManager` raycasts the pointer through the EventSystem every frame and walks up from the top hit until it meets a surface with an opinion: an interactable `Selectable` asks for the hand, and anything implementing `ICursorSurface` asks for whatever its `PreferredCursor` returns (null defers to the next ancestor, then to the override stack, then the arrow). **Nearest wins**, so a control nested inside a larger surface decides for itself. The rule is **hand = this control's primary action is available right now**. Nothing is wired per widget: a mutation card that turns `upgradeButton.interactable` off for locked/unaffordable/maxed states loses the hand automatically, which is the affordance - no hand means no purchase, even though a locked card can still be pinned. A clickable surface that is not a `Selectable` but whose primary action is a click (the player mold icons, which pin the inspector) returns `Hand` from `ICursorSurface`. A surface whose whole interaction is hover (the compact icon tiles, which only show a tooltip) returns `Arrow`, so it never inherits the move cursor from a draggable panel around it: a hover-only element gets no special cursor.
- **Target** (`cursor_target.png`, hotspot 16,16) - while the board is in a tile-selection mode. The three selection controllers push it via `CursorManager.Push(CursorKind.Target, this)` and pop it on every exit path. It replaces the arrow, not the hand: a live button under the pointer (Auto Placement, Cancel) still shows the hand, because that click is a button press rather than a tile pick. The magnifier lens and the cell inspector tooltip stay available during placement - the player needs them to judge nearby toxins and mold before committing a tile.
- **Move** (`cursor_move.png`, hotspot 16,16) - over the body of a floating card that can be dragged (section 5.11). `DraggableCard` returns it from `ICursorSurface` while the card can take a drag; nearest-wins means the X button inside the card shows the hand and a hover-only icon tile inside it shows the arrow, while the rest of the card shows the move cursor. A drag in progress pushes it through `Push`/`Pop` so it holds even if the pointer outruns the card for a frame. The rule is **move = this surface goes where you drag it**; it never appears over something that only scrolls or pans.
- Assets live in `FungusToast.Unity/Assets/Resources/UI/Cursors/` (Resources because the manager self-bootstraps with no scene reference). `CursorTextureImporter` forces Texture Type = Cursor, alpha-is-transparency, no mipmaps, no compression for that folder - never hand-edit the .meta files.
- Regenerate: `python tools/cursor-gen/generate_cursors.py`. Shapes are signed-distance fields rasterised with 4x4 supersampling; colours are parsed from `UIStyleTokens.cs`, so a palette change plus a rerun keeps the set on-style. The script also writes the review sheet to `TEMP/cursor-preview/preview.html` (1x/2x/4x over toast, panels and real screenshots, 8x with hotspots marked) and rewrites the board highlight sprite (`hover_player_icon_temp_replacement_64x64.png`) as opaque white, because tilemap tints multiply and the old magenta placeholder hid every colour the hover and selection code applied. Hotspots in the script and `CursorManager` must agree.

### 5.11 Floating Cards: Drag to Move
A floating card is any panel that stays open over the board or another surface until the player closes it and is not part of a fixed layout: every onboarding coachmark and the pinned player inspector. Because it always covers something, the player can drag it out of the way rather than having to dismiss it or accept the occlusion. Hover tooltips and previews that close on pointer exit are not floating cards and are never draggable.

- **One implementation.** `DraggableCard` (`UI/DraggableCard.cs`) is added by `CoachmarkLayoutUtility.MakeDraggable`, which `CoachmarkLayoutUtility.BuildCard` calls for every coachmark. All coachmarks are built through `BuildCard`; do not hand-roll a card. A non-coachmark card (the inspector) calls `MakeDraggable` and `AddGrip` itself.
- **The whole card is the drag surface.** Body text is not interactive, and a big target beats a precise title-bar grab. Nested controls keep working: Unity only starts a drag past its pointer threshold, so a click on the X still closes. The cursor follows the nearest surface, not the card: the X shows the hand, a hover-only icon tile shows the arrow (its `ICursorSurface` says so), and only the card's own body shows the move cursor. A drag started on a tile still moves the card; the tile just does not advertise it.
- **Three affordances, in the order the player meets them.**
  1. **Grip glyph**: a 2x3 dot cluster (`GripDotSize` 3px, `GripDotGap` 3px, `Text.Muted`) leading the title row, vertically centred on the title, with `GripToTitleGap` (8px) before the title text. It is drawn from tinted `Image`s, so it needs no glyph in the font and stays on-palette.
  2. **Move cursor** (section 5.10) whenever the pointer is over the card body.
  3. **Lift while dragging**: the outline goes to full-alpha `State.Focus` and the card scales to 1.02, both restored on release. Same language as the buyable mutation card's hover lift. A drag ends the coachmark entrance/pulse animation (`CoachmarkAttentionEffect.Settle`) so the two never fight over scale and outline.
- **No "drag to move" copy on coachmarks.** The grip and cursor carry it; the card's text is teaching something else. The pinned inspector already has a hint line, so its pinned hint mentions dragging.
- **Clamped, not free.** The card stays inside its bounds rect (its parent, normally the root canvas) with `CoachmarkLayoutUtility.DefaultScreenPadding`, using the same clamp the automatic placement uses.
- **A moved card is the player's.** From the moment the first drag starts, `DraggableCard.HasBeenMoved` is true and the host must stop re-placing the card (a host that re-places every frame would otherwise snap it back under the pointer for the whole first drag): the inspector stops following its scoreboard icon, the mutation tree stops re-anchoring the bank-points card on responsive relayout, and the draft and mold-profile cards skip their per-refresh placement. `CoachmarkCard.Show` resets the flag, so a card shown fresh (next round, next game) returns to its anchored position; the inspector resets when pinned on a different player. Nothing is persisted across sessions.
- **Do not add drag to** hover tooltips, the cell inspector, phase banners, toasts, or modal dialogs with a dim backdrop. Those either follow the pointer, close on their own, or are meant to hold attention.

### 5.12 Tinted Chips, Badges, and Two-State Fills

Covers every small filled element that carries a label in a semantic hue: draft-card tags (`Passive`, `One-time`, `Bait`), status pills, count badges, and the "on" state of a two-state control such as the sidebar `Pace` toggle.

**The rule: never put a small label directly on a raw accent.** Accent and state tokens are bright or mid-tones, where light text never works and dark text works only for some. Measured against the palette's own text tokens (Foxfire palette):

| Fill | `Text.OnAccent` (dark) | `Text.Primary` (light) |
|---|---|---|
| `State.Info` | 9.33:1 | 1.61:1 |
| `Accent.Moss` | **4.91:1** | 3.07:1 |
| `Accent.Lichen` | 13.98:1 | 1.08:1 |
| `State.Warning` | 10.69:1 | 1.41:1 |
| `Button.Bg.Selected` | 13.98:1 | 1.08:1 |

Light text is never viable. Dark text works on the bright tokens, but `Accent.Moss` is a mid-tone that clears 4.5:1 by a thin margin, and the category accents vary. A chip that passes today can fail after one hue tweak.

**Use the accent-blended dark fill instead.** This is the same treatment the mutation tree already uses for category accents (section 2.6), generalized:

- Fill: the accent blended into `Surface.Canvas` at no more than **0.26**.
- Border: the raw accent at 1px, so hue identity still reads at a glance.
- Label: `Text.Primary`.

That lands every accent in the palette, including the six category accents, between **7.8:1 and 11.6:1**, and the accent still names the chip. `UIStyleTokens.Badge` implements it (`Badge.Fill(accent)`, `Badge.Border(accent)`, `Badge.Label`); use the helper rather than re-deriving the blend.

**Two-state controls must not lose contrast when switched on.** Hold both states within roughly 2:1 of each other; an "on" state much weaker than "off" reads as muddy even when it passes, because the eye compares it against the crisper off state. With Foxfire, the light neutral fill (14.8:1) and the lime `Button.Bg.Selected` (14.9:1) with dark text are evenly matched. For dark-panel utility toggles such as the sidebar `Pace` toggle, pair the light neutral fill for "off" (14.8:1) with `Surface.PanelSelected` and an `Accent.Lichen` label for "on" (7.5:1).

**Minimum label size.** Chip and badge labels use `Type.Micro` (14px) as the auto-size floor, never lower. An 11px label strains the eye even at 6:1; the size and the contrast compound. If a 14px label does not fit, the chip is too small or the word is too long - shorten the word, do not shrink the text. `UIStyleTokens.Badge.MinimumLabelFontSize` carries this floor.

**Light-on-accent is still fine for large text.** These rules govern small labels. A hero heading at `Type.H1`/`H2` over an accent fill only needs 3:1 and may use whichever text token reads better.

---

---

## 6) Screen-by-Screen Rules (Full UI Pass)

### 6.1 Mode Select / Campaign / Start Setup
- Use one consistent panel + button language across all pre-game screens.
- On the main menu, `Campaign` is the main path and uses the lime affirmative style; `Custom Game` uses the light neutral style, and the remaining actions use the dark secondary style.
- The menu backdrop shows ambient molds at their real colors (alpha about 0.6 at the edges, fainter as they encroach on the buttons) over a `Surface.CanvasGlow` pool and a `Surface.Vignette` edge. Purple and dark-blue colonies are skipped there because they vanish against violet.
- Selected options should share one universal selected style.
- Explanatory helper text uses `Text.Secondary`.
- In large menu-style buttons, prefer centered icon-plus-label groupings over left-edge icon placement unless the entire button stack is intentionally left-aligned like a navigation list.
- Mode select screens may keep peer choices such as `Solo / Hotseat Game` and `Campaign` neutral/light when neither choice is being recommended.
- Campaign entry screens should promote the best forward action with the affirmative green treatment: `Resume Campaign` when a resumable run exists, otherwise `Start Campaign`.
- The campaign hub's moldiness card shares the `500px` action-stack column, so it never widens to use spare screen space; it grows vertically instead. Progress is drawn as the moldiness toast (`UI_MoldinessToastMeter`, 200px on the hub) beside its copy, and that copy stays at `Type.Body`/`Type.Caption` rather than `Type.Micro`, with the next-reward line in `Text.Primary`.
- Pause and post-victory overlays should keep `Resume`, `Continue Campaign`, `Select Adaptation`, or equivalent forward actions as the lone green CTA in their local action stack.
- `Main Menu`, `Exit Game`, `Back`, and similar dismissal/navigation controls should not share the affirmative green treatment on these screens.

### 6.1.1 Settings / Preferences Screens
- Treat settings and preferences surfaces as dark-panel secondary-action screens by default, not as a stack of primary CTA buttons.
- Default control for audio toggles, volume cycling, advanced utilities, and `Back` actions on these screens: `Surface.PanelElevated` background with `Text.Primary` labels via the panel-secondary button style.
- Use the canonical desktop action widths from this guide instead of ad hoc narrow buttons. Default full-width settings action: `500x56px`. Default compact dismiss/cancel action: `330x56px`.
- Unity implementation note: runtime-built menu stacks should route through the shared `UIStyleTokens.Button` menu-action helpers instead of re-declaring per-screen button widths/heights.
- Reserve light primary button styling for an actual high-priority affirmative CTA. Do not use low-contrast muted text on dark raised settings controls.

### 6.2 In-Game HUD + Sidebars
- Left and right sidebars should share the same surface hierarchy.
- Round/phase/occupancy text should use consistent emphasis weights.
- Avoid introducing unique per-widget colors unless semantic.
- The persistent phase tracker is the source of detail for normal Mutation, Growth, and Decay transitions. Routine phase banners should use concise phase-only copy and brief acknowledgement timing; do not repeat instructions the tracker already communicates.
- Keep the standard banner treatment for game start, drafts, endgame, special interruptions, and consequential ability/event presentation. These are exceptions because they introduce a decision, a distinct event outcome, or a major context switch.

### 6.2.1 Board Visual Priority

Board layers must communicate state in this order, from lowest to highest priority:

1. Substrate and other non-interactive board decoration.
2. Mold ownership art, including the alive/dead base silhouette.
3. Exceptional cell state overlays: toxin, resistance, death, nutrient, and chemobeacon information.
4. Hover inspection emphasis.
5. Confirmed selection and active target-selection feedback.

- Do not add decorative or substrate overlays above occupied cells. Dense living colonies should keep ownership art legible; lower-value substrate detail remains beneath the mold layer.
- Toxin, resistance, and death must retain a distinct icon/state treatment in addition to ownership color. Do not communicate any of these states through hue alone.
- Reuse the existing non-interactive hover tilemap for board inspection. Hover emphasis must be visibly stronger than surrounding dense cell art but remain below selected/targeted feedback, and it must not add a collider, raycast target, or new input route.
- Confirmed selection and active target-selection layers always take precedence over hover. Use the established `SelectedTileMap` and `SelectionHighlightTileMap`; do not replace their input/controller ownership with a board-visual feature.
- Before adding a persistent ownership/state inspection mode, first verify that this hierarchy fails in a dense-board playtest. A new overlay is justified only when it improves recognition without hiding selection feedback or increasing per-frame tile churn.

### 6.3 Mutation Tree
- Keep category accents and dark tree baseline; align text/button states with global tokens.
- A mutation card reads on three channels, each with one job:
  - **Hue = category.** Solid accent column header with `Text.OnAccent`, a 4px accent rail on every card (dimmed toward `Surface.PanelPrimary` when locked), and the card fill tinted toward the accent.
  - **Fill brightness + border strength = purchasable now.** Affordable cards use the brightest tint (`AvailableFillBlend`) and a full-strength 2px accent border; owned-but-unaffordable cards use `OwnedFillBlend` and a 60% border; unowned-and-unaffordable cards use the neutral base and a 45% border; locked cards use `LockedNodeBG` with a faint neutral border.
  - **Border color + badge = special state.** Gold border + MAX badge for maxed, `State.Warning` border + hourglass for next-round unlocks and no-target, full-strength accent border + surge glyph and rounds badge for an active surge. These ride on top of the category fill rather than replacing it.
- Store/bank actions use primary action style; less critical actions use secondary.
- Compact mutation-tree header actions such as `Bank Points & End Turn` should auto-size to their icon-plus-label content instead of clipping or relying on ellipsis when the header has room.
- These compact mutation-tree header actions should use the same dark raised secondary treatment as other dark-panel utility controls, with a visible but still subtle hover highlight that clearly reads as interactive.
- First-run mutation-tree guidance should use a dismissible modal, not a toast, because the player is being taught a core turn decision.

### 6.3.1 Draft And Reward Selection Surfaces
- Mycovariant drafts, adaptation drafts, and similar reward-selection overlays should keep the offered cards or choices as the visual center of gravity.
- Optional utilities above the choice row, such as redraw/reroll affordances, should be treated as supporting controls rather than banner-width CTAs.
- Prefer a centered compact utility panel or button with nearby explanatory text over a full-width button spanning the draft content area.
- When extra status text is needed, grow vertical space around the header/blurb/utility region before shrinking the choice cards into unreadable layouts.

### 6.4 Tooltips + Logs
- Unify tooltip/log text sizing and line-height for readability.
- Ensure the same event type is colored the same in both logs.

### 6.5 Endgame + Hotseat + Loading
- Use same overlay, title, and button conventions as other major modal surfaces.
- Keep result hierarchy obvious: winner/outcome first, details second.

### 6.6 Pause Menu / Main Menu Action Stacks
- Treat large pause-menu and main-menu buttons as a menu/action-choice stack, not as a dense enterprise list.
- Default to centered compound icon-plus-label content for these buttons.
- If icons are used for actions like `Main Menu` and `Next Track`, ensure the icons are optically balanced with the text and do not consume only a tiny fraction of the button.
- Keep exported icon art tightly cropped and verify the in-Unity rendered result, not just the source PNG.

---

## 7) Accessibility Baseline (Practical WCAG-Aware)

- Body text on panel surfaces should target ~4.5:1 contrast where practical.
- Large headers should target ~3:1 minimum.
- Never set a label directly on a raw `Accent.*` or `State.*` fill. Mid-tones fail light text outright and clear dark text only barely (`Accent.Moss` measures 4.43:1). Use the accent-blended dark fill from section 5.12, via `UIStyleTokens.Badge`.
- When a control changes state, check contrast in **every** state. A pass in the resting state says nothing about the selected one, and a large drop between them reads as broken even when both pass.
- Compute the ratio rather than eyeballing it. Mid-tone fills are exactly where intuition is least reliable.
- Do not rely on red vs green alone to communicate outcome; use wording/icons/position.
- Disabled controls must look disabled and remain readable.
- Keyboard/gamepad support is future work, but new UI should not block it structurally.

---

## 8) Recommended Asset File Sizes (UI)

Use these as default targets for PNG UI art to balance visual quality, memory, and load time.

Reusable button icons should live under `FungusToast.Unity/Assets/Sprites/UI/Buttons/` and should normally be exported as tightly cropped `256x256` PNGs unless a specific icon requires a different authored size.

- **Small icons (inline, badges, helper icons):** source at `64x64` or `128x128`.
- **Standard UI icons/buttons (most HUD/menu icon use):** source at `256x256`.
- **Primary menu logo (typical start-screen display):** source at `256x256`.
- **Large hero/promo logo (full-width splash, zoomed usage, high-res capture):** source at `1024x1024`.

Practical rule:
- If the on-screen display is roughly `<= 300px` wide/tall, prefer `256x256`.
- If the on-screen display is frequently much larger than `300px`, use `1024x1024`.

Authoring/export notes:
- Keep UI textures to the smallest resolution that still looks crisp at target display size.
- Prefer a single canonical source file per use-case and avoid duplicate near-identical large files.
- Keep transparency clean (tight alpha edges) and avoid unnecessary empty transparent borders.

---

## 9) Copilot Authoring Rules (Important)

When Copilot edits Unity UI code/prefabs:
1. **Reuse existing UI systems first** (`GameUIManager`, tooltip stack, pooled log entries).
2. **Use semantic token names** from this guide in new style-related code/comments/docs.
3. **Avoid new raw color literals** in UI scripts unless unavoidable; if used, add TODO to migrate.
4. **No one-off button styles** if an existing style/prefab can be reused.
5. **Prefer prefab-level consistency** over scene-only overrides.
6. **Keep style changes separate from gameplay logic changes** whenever possible.
7. **Call out required Unity Editor steps** whenever script changes depend on prefab/scene/inspector updates (for example, LayoutGroup, ContentSizeFitter, anchors, or serialized references). Provide concrete follow-up instructions so UI architecture remains scalable and avoids fragile runtime-only hacks.

Soft guidance note:
- Existing legacy styles may remain temporarily, but all new UI work should move toward this guide.

---

## 10) Migration Playbook (Low Risk)

### Stage 1: Shared Reusables
- Normalize: common buttons, tooltip prefab, game log entry/panel, mutation node shells, endgame panel shell.

### Stage 2: Main User Flows
- Pre-game (mode/campaign/start), then in-game HUD + sidebars.

### Stage 3: Mutation Tree + Detail Surfaces
- Align tree states and action buttons with shared tokens.

### Stage 4: Script Hardcode Cleanup
- Replace local color literals and rich-text hex tags with semantic state references where feasible.

### Stage 5: Consistency + Readability Sweep
- Verify readability and state consistency across all major screens in a playtest pass.

---

## 11) Definition of Done for “Style Guide Adopted”

- All major UI surfaces are explicitly covered by this guide.
- New UI PRs reference semantic tokens and shared component recipes.
- No new ad hoc color systems are introduced.
- Visual language is recognizably consistent from start screens to in-game overlays.

---

## 12) Implementation Targets (Current Codebase Anchors)

Use these files as first-pass integration points:
- `FungusToast.Unity/Assets/Scripts/Unity/UI/MutationTree/MutationTreeColors.cs`
- `FungusToast.Unity/Assets/Scripts/Unity/UI/GameLog/GameLogColorSchemes.cs`
- `FungusToast.Unity/Assets/Scripts/Unity/UI/UIEffectConstants.cs`
- `FungusToast.Unity/Assets/Scripts/Unity/UI/Tooltips/TooltipView.cs`
- `FungusToast.Unity/Assets/Scripts/Unity/UI/GameStart/UI_StartGamePanel.cs`
- `FungusToast.Unity/Assets/Scripts/Unity/UI/Campaign/UI_ModeSelectPanelController.cs`
- `FungusToast.Unity/Assets/Scripts/Unity/UI/UI_RightSideBar.cs`
- `FungusToast.Unity/Assets/Scripts/Unity/UI/UI_EndGamePanel.cs`

These are guidance anchors; exact implementation sequence can vary by polish sprint.
