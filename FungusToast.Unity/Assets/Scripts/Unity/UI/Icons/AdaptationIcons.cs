using System;
using System.Collections.Generic;
using UnityEngine;

namespace FungusToast.Unity.UI.Icons
{
    /// <summary>
    /// Drawings for the Adaptation icons, keyed by <c>AdaptationDefinition.IconId</c>. Each icon
    /// is a small diagram of what the adaptation does, built from <see cref="IconGlyphs"/>.
    /// Adaptations keep their per-adaptation background and accent colours from the original
    /// icon set, and are the one family drawn with rounded frame corners.
    ///
    /// Pure drawing (no textures) so the <c>tools/icon-preview</c> harness can render it;
    /// <c>AdaptationArtRepository</c> owns the sprite cache.
    /// </summary>
    public static class AdaptationIcons
    {
        public const float FrameThickness = 5f;
        public const float FrameCornerRadius = 14f;

        private static readonly Dictionary<string, Action<IconCanvas, Palette>> Drawers = new()
        {
            ["conidial_relay"] = DrawConidialRelay,
            ["hyphal_economy"] = DrawHyphalEconomy,
            ["mycotoxic_halo"] = DrawMycotoxicHalo,
            ["mycotoxic_lash"] = DrawMycotoxicLash,
            ["retrograde_bloom"] = DrawRetrogradeBloom,
            ["aegis_hyphae"] = DrawAegisHyphae,
            ["saprophage_ring"] = DrawSaprophageRing,
            ["marginal_clamp"] = DrawMarginalClamp,
            ["apical_yield"] = DrawApicalYield,
            ["crustal_callus"] = DrawCrustalCallus,
            ["distal_spore"] = DrawDistalSpore,
            ["ascus_primacy"] = DrawAscusPrimacy,
            ["spore_salvo"] = DrawSporeSalvo,
            ["hyphal_bridge"] = DrawHyphalBridge,
            ["vesicle_burst"] = DrawVesicleBurst,
            ["rhizomorphic_hunger"] = DrawRhizomorphicHunger,
            ["mycelial_crescendo"] = DrawMycelialCrescendo,
            ["ossified_advance"] = DrawOssifiedAdvance,
            ["conidia_ascent"] = DrawConidiaAscent,
            ["hyphal_priming"] = DrawHyphalPriming,
            ["tropic_lysis"] = DrawTropicLysis,
            ["prime_pulse"] = DrawPrimePulse,
            ["hyphal_echo"] = DrawHyphalEcho,
            ["oblique_filament"] = DrawObliqueFilament,
            ["thanatrophic_rebound"] = DrawThanatrophicRebound,
            ["toxin_primacy"] = DrawToxinPrimacy,
            ["centripetal_germination"] = DrawCentripetalGermination,
            ["signal_economy"] = DrawSignalEconomy,
            ["liminal_sporemeal"] = DrawLiminalSporemeal,
            ["putrefactive_resilience"] = DrawPutrefactiveResilience,
            ["compound_reserve"] = DrawCompoundReserve
        };

        /// <summary>The colours handed to every drawer.</summary>
        public readonly struct Palette
        {
            public Palette(Color background, Color accent)
            {
                Background = background;
                Accent = accent;
                Highlight = Color.Lerp(accent, Color.white, 0.32f);
                Mark = IconGlyphs.MarkFor(accent);
            }

            public Color Background { get; }
            public Color Accent { get; }
            public Color Highlight { get; }
            public Color Mark { get; }
        }

        public static IEnumerable<string> KnownIconIds => Drawers.Keys;

        public static bool HasDedicatedIcon(string iconId) => iconId != null && Drawers.ContainsKey(iconId);

        public static Color Background(string iconId) => Color.Lerp(ResolveBackground(iconId), UIStyleTokens.Text.Secondary, 0.24f);

        public static Color Accent(string iconId) => Color.Lerp(ResolveAccent(iconId), UIStyleTokens.Text.Primary, 0.28f);

        public static void Draw(IconCanvas canvas, string iconId)
        {
            var palette = new Palette(Background(iconId), Accent(iconId));
            IconGlyphs.Backdrop(canvas, palette.Background);
            IconGlyphs.BeginGlyphs(canvas);
            if (iconId != null && Drawers.TryGetValue(iconId, out var drawer))
            {
                drawer(canvas, palette);
            }
            else
            {
                DrawFallback(canvas, palette);
            }

            IconGlyphs.EndGlyphs(canvas);
            IconGlyphs.BevelFrame(canvas, palette.Accent, FrameThickness, FrameCornerRadius);
        }

        // ------------------------------------------------------------------ drawings

        /// <summary>The starting spore takes flight to a fresh tile.</summary>
        private static void DrawConidialRelay(IconCanvas canvas, Palette p)
        {
            IconGlyphs.Spore(canvas, 26f, 72f, 11f, p.Accent, p.Highlight);
            IconGlyphs.FlightArc(canvas, 36f, 62f, 68f, 34f, 12f, 2.5f, p.Highlight);
            IconGlyphs.EmptyTile(canvas, 72f, 30f, 20f, IconGlyphs.Palette.Faint);
            IconGlyphs.Spore(canvas, 72f, 30f, 8f, p.Highlight, p.Accent);
        }

        /// <summary>A surge bolt with a discounted mutation point: surges cost less.</summary>
        private static void DrawHyphalEconomy(IconCanvas canvas, Palette p)
        {
            IconGlyphs.SurgeChevron(canvas, 38f, 46f, 52f, p.Accent);
            IconGlyphs.MutationPoint(canvas, 68f, 68f, 13f);
            canvas.Line(60f, 30f, 80f, 30f, 5f, p.Highlight);
        }

        /// <summary>A toxin's halo reaching the four rival cells around it.</summary>
        private static void DrawMycotoxicHalo(IconCanvas canvas, Palette p)
        {
            canvas.Glow(50f, 52f, 34f, new Color(p.Accent.r, p.Accent.g, p.Accent.b, 0.45f));
            canvas.Ring(50f, 52f, 21f, 4f, p.Highlight);
            foreach (var (x, y) in new[] { (20f, 52f), (80f, 52f), (50f, 22f), (50f, 82f) })
            {
                IconGlyphs.EnemyCell(canvas, x, y, 16f, IconGlyphs.Palette.Enemy);
            }

            IconGlyphs.Toxin(canvas, 50f, 52f, 13f, IconGlyphs.Palette.Toxin);
        }

        /// <summary>A fresh toxin cracking a whip-like lash into the first rival cell beside it.</summary>
        private static void DrawMycotoxicLash(IconCanvas canvas, Palette p)
        {
            IconGlyphs.Toxin(canvas, 24f, 70f, 13f, IconGlyphs.Palette.Toxin);
            var whip = new List<Vector2>();
            for (int i = 0; i <= 24; i++)
            {
                float k = i / 24f;
                whip.Add(new Vector2(32f + 40f * k, 60f - 34f * k + (float)Math.Sin(k * Math.PI * 2.5f) * 8f * (1f - k)));
            }

            for (int i = 0; i < whip.Count - 1; i++)
            {
                float k = i / (float)(whip.Count - 1);
                canvas.Line(whip[i].x, whip[i].y, whip[i + 1].x, whip[i + 1].y, 5f - 2.5f * k, p.Highlight);
            }

            IconGlyphs.Sparkle(canvas, 74f, 26f, 8f, 3f, p.Highlight);
            IconGlyphs.EnemyCell(canvas, 76f, 54f, 22f, IconGlyphs.Palette.Enemy);
            IconGlyphs.KillMark(canvas, 76f, 54f, 6f, 3.5f, IconGlyphs.Palette.Enemy);
        }

        /// <summary>Retrograde: a U-turn arrow takes levels off the bottom of a mutation helix and blooms them at its top.</summary>
        private static void DrawRetrogradeBloom(IconCanvas canvas, Palette p)
        {
            IconGlyphs.Helix(canvas, 58f, 30f, 84f, 11f, 5, p.Accent, IconGlyphs.Palette.Faint, UIStyleTokens.State.Warning, 4, 5);
            canvas.Arc(36f, 56f, 20f, 90f, 270f, 4.5f, IconGlyphs.Palette.Enemy);
            canvas.ArrowHead(48f, 36f, 1f, 0f, 10f, IconGlyphs.Palette.Enemy);
            canvas.Glow(58f, 20f, 16f, new Color(1f, 0.85f, 0.4f, 0.6f));
            IconGlyphs.Sparkle(canvas, 58f, 18f, 10f, 3f, UIStyleTokens.State.Warning);
        }

        /// <summary>The first cells grown each round come out shielded.</summary>
        private static void DrawAegisHyphae(IconCanvas canvas, Palette p)
        {
            IconGlyphs.ResistantCell(canvas, 22f, 44f, 18f, p.Accent, p.Mark);
            IconGlyphs.LivingCell(canvas, 42f, 44f, 18f, p.Accent);
            IconGlyphs.LivingCell(canvas, 62f, 44f, 18f, p.Accent);
            IconGlyphs.LivingCell(canvas, 82f, 44f, 14f, p.Accent);
            canvas.Arrow(16f, 72f, 84f, 72f, 4f, 10f, p.Highlight);
        }

        /// <summary>A dead cell beside a resistant one is eaten, leaving the tile empty.</summary>
        private static void DrawSaprophageRing(IconCanvas canvas, Palette p)
        {
            // A resistant cell ringed by cleared tiles: sized to fill the frame so it stays legible at HUD size.
            foreach (var (dx, dy) in new[] { (0f, -1f), (1f, 0f), (0f, 1f), (-1f, 0f) })
            {
                IconGlyphs.DissolvingCell(canvas, 50f + dx * 30f, 52f + dy * 30f, 20f, IconGlyphs.Palette.Dead);
            }

            IconGlyphs.ResistantCell(canvas, 50f, 52f, 30f, p.Accent, p.Mark);
        }

        /// <summary>Border threats on the crust cleared the moment your cell grows beside them.</summary>
        private static void DrawMarginalClamp(IconCanvas canvas, Palette p)
        {
            IconGlyphs.Crust(canvas, CrustEdge.Bottom, 10f, 9f, Color.Lerp(UIStyleTokens.Accent.Putrefaction, UIStyleTokens.Text.Primary, 0.2f));
            IconGlyphs.LivingCell(canvas, 30f, 66f, 16f, p.Accent);
            IconGlyphs.EnemyCell(canvas, 52f, 66f, 16f, IconGlyphs.Palette.Enemy);
            IconGlyphs.KillMark(canvas, 52f, 66f, 6f, 3f, p.Highlight);
            IconGlyphs.Toxin(canvas, 74f, 66f, 8f, IconGlyphs.Palette.Toxin);
            IconGlyphs.KillMark(canvas, 74f, 66f, 8f, 3f, p.Highlight);
            canvas.Line(44f, 50f, 84f, 50f, 3f, p.Highlight);
            canvas.Line(44f, 50f, 44f, 56f, 3f, p.Highlight);
            canvas.Line(84f, 50f, 84f, 56f, 3f, p.Highlight);
        }

        /// <summary>A fully lit mutation helix topped out, spilling mutation points from its tip.</summary>
        private static void DrawApicalYield(IconCanvas canvas, Palette p)
        {
            IconGlyphs.Helix(canvas, 34f, 24f, 84f, 11f, 5, p.Accent, IconGlyphs.Palette.Faint, p.Highlight, 0, 5);
            IconGlyphs.Crown(canvas, 34f, 22f, 18f, UIStyleTokens.State.Warning);
            IconGlyphs.MutationPoint(canvas, 66f, 46f, 10f);
            IconGlyphs.MutationPoint(canvas, 72f, 70f, 10f);
        }

        /// <summary>Cells that reach the crust harden.</summary>
        private static void DrawCrustalCallus(IconCanvas canvas, Palette p)
        {
            IconGlyphs.Crust(canvas, CrustEdge.Right, 10f, 11f, Color.Lerp(UIStyleTokens.Accent.Putrefaction, UIStyleTokens.Text.Primary, 0.2f));
            IconGlyphs.LivingCell(canvas, 38f, 52f, 18f, p.Accent);
            foreach (float y in new[] { 28f, 52f, 76f })
            {
                IconGlyphs.ResistantCell(canvas, 64f, y, 19f, p.Accent, p.Mark);
            }
        }

        /// <summary>A resistant cell arching from the spore into the far corner.</summary>
        private static void DrawDistalSpore(IconCanvas canvas, Palette p)
        {
            IconGlyphs.Spore(canvas, 24f, 76f, 10f, p.Accent, p.Highlight);
            IconGlyphs.FlightArc(canvas, 32f, 68f, 66f, 34f, 16f, 3f, p.Highlight);
            IconGlyphs.ResistantCell(canvas, 74f, 26f, 20f, p.Accent, p.Mark);
        }

        /// <summary>A crowned ascus at the head of a queue of smaller asci: you draft first.</summary>
        private static void DrawAscusPrimacy(IconCanvas canvas, Palette p)
        {
            Color back = Color.Lerp(p.Highlight, p.Background, 0.45f);
            IconGlyphs.Ascus(canvas, 78f, 62f, 8f, 16f, 3, back, Color.Lerp(p.Accent, p.Background, 0.4f));
            IconGlyphs.Ascus(canvas, 60f, 60f, 9f, 18f, 3, back, Color.Lerp(p.Accent, p.Background, 0.3f));
            IconGlyphs.Ascus(canvas, 32f, 56f, 13f, 26f, 4, p.Highlight, p.Accent);
            IconGlyphs.Crown(canvas, 32f, 27f, 26f, UIStyleTokens.State.Warning);
        }

        /// <summary>The starting spore firing a toxin beside each enemy spore.</summary>
        private static void DrawSporeSalvo(IconCanvas canvas, Palette p)
        {
            IconGlyphs.Spore(canvas, 50f, 54f, 8f, p.Accent, p.Highlight);
            foreach (var (ex, ey, tx, ty) in new[] { (22f, 26f, 32f, 36f), (80f, 30f, 70f, 40f), (72f, 80f, 62f, 70f) })
            {
                canvas.DashedLine(50f, 54f, tx, ty, 2f, 3.5f, 3f, p.Highlight);
                IconGlyphs.EnemySpore(canvas, ex, ey, 6f, IconGlyphs.Palette.Enemy);
                IconGlyphs.Toxin(canvas, tx, ty, 5f, IconGlyphs.Palette.Toxin);
            }
        }

        /// <summary>Four cells dropped at even intervals between your spore and the nearest rival's.</summary>
        private static void DrawHyphalBridge(IconCanvas canvas, Palette p)
        {
            IconGlyphs.Spore(canvas, 16f, 52f, 9f, p.Accent, p.Highlight);
            IconGlyphs.EnemySpore(canvas, 84f, 52f, 9f, IconGlyphs.Palette.Enemy);
            for (int k = 1; k <= 4; k++)
            {
                IconGlyphs.LivingCell(canvas, 16f + 68f * k / 5f, 52f, 12f, p.Accent);
            }
        }

        /// <summary>A toxin vesicle (bubble) popping and splashing toxin onto the tiles around it.</summary>
        private static void DrawVesicleBurst(IconCanvas canvas, Palette p)
        {
            Color toxin = IconGlyphs.Palette.Toxin;
            for (int i = 0; i < 8; i++)
            {
                float angle = (22.5f + 45f * i) * (float)Math.PI / 180f;
                float cos = (float)Math.Cos(angle), sin = (float)Math.Sin(angle);
                canvas.Line(50f + cos * 21f, 52f + sin * 21f, 50f + cos * 28f, 52f + sin * 28f, 3f, p.Highlight);
            }

            canvas.FillCircle(50f, 52f, 17f, new Color(toxin.r, toxin.g, toxin.b, 0.35f));
            canvas.Ring(50f, 52f, 17f, 3f, IconGlyphs.Lighten(toxin, 0.3f));
            canvas.Arc(50f, 52f, 12f, 200f, 260f, 2.5f, new Color(1f, 1f, 1f, 0.8f));
            IconGlyphs.Toxin(canvas, 50f, 54f, 8f, toxin);
            foreach (var (x, y, r) in new[] { (18f, 24f, 4f), (84f, 26f, 3.5f), (82f, 80f, 4.5f), (18f, 80f, 3.5f) })
            {
                IconGlyphs.ToxinDrop(canvas, x, y + r, r, toxin);
            }
        }

        /// <summary>Root-like rhizomorphs reaching into a nutrient patch.</summary>
        private static void DrawRhizomorphicHunger(IconCanvas canvas, Palette p)
        {
            IconGlyphs.Rhizomorph(canvas, 14f, 24f, 54f, 46f, 6f, 5f, p.Accent);
            IconGlyphs.Rhizomorph(canvas, 14f, 80f, 54f, 58f, -6f, 5f, p.Accent);
            IconGlyphs.Rhizomorph(canvas, 16f, 52f, 50f, 52f, 3f, 5f, p.Accent);
            IconGlyphs.NutrientPatch(canvas, 66f, 52f, 18f, IconGlyphs.Palette.Nutrient);
        }

        /// <summary>Rising swell bars building to a lit surge bolt: surges fire on their own.</summary>
        private static void DrawMycelialCrescendo(IconCanvas canvas, Palette p)
        {
            for (int i = 0; i < 3; i++)
            {
                float h = 12f + i * 12f;
                canvas.FillRect(14f + i * 12f, 80f - h, 8f, h, p.Highlight, 3f);
            }

            canvas.Glow(70f, 50f, 26f, new Color(p.Accent.r, p.Accent.g, p.Accent.b, 0.6f));
            IconGlyphs.SurgeChevron(canvas, 70f, 50f, 54f, p.Accent);
            IconGlyphs.Sparkle(canvas, 86f, 22f, 6f, 2.5f, p.Highlight);
        }

        /// <summary>A resistant cell pushing harder in all four orthogonal directions.</summary>
        private static void DrawOssifiedAdvance(IconCanvas canvas, Palette p)
        {
            foreach (var (dx, dy) in new[] { (0f, -1f), (1f, 0f), (0f, 1f), (-1f, 0f) })
            {
                canvas.Arrow(50f + dx * 15f, 52f + dy * 15f, 50f + dx * 34f, 52f + dy * 34f, 4f, 9f, p.Highlight);
            }

            IconGlyphs.ResistantCell(canvas, 50f, 52f, 22f, p.Accent, p.Mark);
        }

        /// <summary>A 3x3 block dissolving and a fresh 2x2 colony landing elsewhere.</summary>
        private static void DrawConidiaAscent(IconCanvas canvas, Palette p)
        {
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    IconGlyphs.DissolvingCell(canvas, 20f + col * 12f, 56f + row * 12f, 9f, p.Accent);
                }
            }

            IconGlyphs.FlightArc(canvas, 46f, 50f, 68f, 32f, 12f, 2.5f, p.Highlight);
            foreach (var (x, y) in new[] { (72f, 24f), (84f, 24f), (72f, 36f), (84f, 36f) })
            {
                IconGlyphs.LivingCell(canvas, x, y, 9.5f, p.Accent);
            }
        }

        /// <summary>Priming: a mutation helix with its two lowest-but-one rungs pre-filled in gold.</summary>
        private static void DrawHyphalPriming(IconCanvas canvas, Palette p)
        {
            IconGlyphs.Helix(canvas, 50f, 18f, 86f, 16f, 5, p.Highlight, IconGlyphs.Palette.Faint, UIStyleTokens.State.Warning, 1, 3);
            canvas.Glow(50f, 58f, 22f, new Color(1f, 0.8f, 0.35f, 0.45f));
        }

        /// <summary>Everything within reach of the spore swept clear after a draft.</summary>
        private static void DrawTropicLysis(IconCanvas canvas, Palette p)
        {
            canvas.Ring(50f, 52f, 30f, 4.5f, p.Highlight);
            IconGlyphs.EmptyTile(canvas, 36f, 38f, 14f, IconGlyphs.Palette.Faint);
            IconGlyphs.EmptyTile(canvas, 66f, 68f, 14f, IconGlyphs.Palette.Faint);
            IconGlyphs.EnemyCell(canvas, 88f, 20f, 12f, IconGlyphs.Palette.Enemy);
            IconGlyphs.Spore(canvas, 50f, 52f, 11f, p.Accent, p.Highlight);
        }

        /// <summary>A heartbeat pulse line with a mutation point riding one of its peaks.</summary>
        private static void DrawPrimePulse(IconCanvas canvas, Palette p)
        {
            var beat = new[]
            {
                new Vector2(12f, 64f), new Vector2(28f, 64f), new Vector2(34f, 54f), new Vector2(40f, 74f),
                new Vector2(48f, 34f), new Vector2(56f, 80f), new Vector2(62f, 64f), new Vector2(88f, 64f)
            };
            canvas.Polyline(beat, 4f, p.Highlight);
            IconGlyphs.MutationPoint(canvas, 70f, 34f, 12f);
        }

        /// <summary>A surge bolt with a hollow echo of itself and an echo wave: it lingers a round longer.</summary>
        private static void DrawHyphalEcho(IconCanvas canvas, Palette p)
        {
            IconGlyphs.SurgeChevron(canvas, 34f, 52f, 50f, p.Accent);
            canvas.Arc(36f, 52f, 26f, -45f, 45f, 4.5f, p.Highlight);
            canvas.Arc(36f, 52f, 38f, -38f, 38f, 4f, Color.Lerp(p.Highlight, p.Background, 0.35f));
        }

        /// <summary>A colony climbing corner to corner while the side tiles stay empty: diagonal growth up, orthogonal growth down.</summary>
        /// <remarks>One staircase instead of four diagonal arrows, which read as a close or error "X" at HUD size.</remarks>
        private static void DrawObliqueFilament(IconCanvas canvas, Palette p)
        {
            foreach (var (x, y) in new[] { (30f, 52f), (52f, 74f), (52f, 30f), (74f, 52f) })
            {
                IconGlyphs.EmptyTile(canvas, x, y, 17f, IconGlyphs.Palette.Faint);
            }

            foreach (var (x, y) in new[] { (30f, 74f), (52f, 52f), (74f, 30f) })
            {
                IconGlyphs.LivingCell(canvas, x, y, 23f, p.Mark);
            }

            IconGlyphs.LivingCell(canvas, 30f, 74f, 19f, p.Accent);
            IconGlyphs.LivingCell(canvas, 52f, 52f, 19f, p.Accent);
            IconGlyphs.LivingCell(canvas, 74f, 30f, 19f, p.Highlight);
            canvas.Arrow(82f, 22f, 90f, 14f, 3.5f, 7f, p.Highlight);
        }

        /// <summary>A dying cell caught by a cycle arrow and reborn resistant.</summary>
        private static void DrawThanatrophicRebound(IconCanvas canvas, Palette p)
        {
            canvas.Arc(50f, 52f, 30f, 200f, 470f, 4.5f, p.Highlight);
            float end = 470f * (float)Math.PI / 180f;
            canvas.ArrowHead(50f + (float)Math.Cos(end) * 30f, 52f + (float)Math.Sin(end) * 30f, -(float)Math.Sin(end), (float)Math.Cos(end), 11f, p.Highlight);
            IconGlyphs.KillMark(canvas, 22f, 40f, 6f, 3.5f, IconGlyphs.Palette.Enemy);
            IconGlyphs.ResistantCell(canvas, 50f, 52f, 30f, p.Accent, p.Mark);
        }

        /// <summary>A toxin beside a mutation helix that starts with three rungs lit.</summary>
        private static void DrawToxinPrimacy(IconCanvas canvas, Palette p)
        {
            IconGlyphs.Toxin(canvas, 34f, 54f, 15f, IconGlyphs.Palette.Toxin);
            IconGlyphs.Helix(canvas, 72f, 22f, 84f, 10f, 5, p.Accent, IconGlyphs.Palette.Faint, p.Highlight, 0, 3);
        }

        /// <summary>The starting spore pulled in from the edge toward the board's centre.</summary>
        private static void DrawCentripetalGermination(IconCanvas canvas, Palette p)
        {
            canvas.StrokeRect(14f, 14f, 72f, 72f, 2f, IconGlyphs.Palette.Faint, 2f);
            canvas.FillCircle(50f, 50f, 2.5f, IconGlyphs.Palette.Faint);
            canvas.DashedRing(22f, 78f, 6f, 2f, 3f, 2.5f, p.Highlight);
            canvas.Arrow(28f, 72f, 36f, 64f, 3f, 7f, p.Highlight);
            IconGlyphs.Spore(canvas, 42f, 58f, 7f, p.Accent, p.Highlight);
        }

        /// <summary>A Tier 2 surge signal: a bolt on a two-rung step broadcasting, with a discounted mutation point.</summary>
        private static void DrawSignalEconomy(IconCanvas canvas, Palette p)
        {
            canvas.FillRect(14f, 72f, 20f, 10f, p.Highlight, 3f);
            canvas.FillRect(36f, 62f, 20f, 20f, p.Highlight, 3f);
            IconGlyphs.SurgeChevron(canvas, 46f, 36f, 36f, p.Accent);
            canvas.Arc(46f, 36f, 22f, -150f, -30f, 3.5f, p.Highlight);
            IconGlyphs.MutationPoint(canvas, 74f, 70f, 12f);
            canvas.Line(66f, 30f, 86f, 30f, 5f, p.Highlight);
        }

        /// <summary>A nutrient patch laid down against the edge nearest your spore.</summary>
        private static void DrawLiminalSporemeal(IconCanvas canvas, Palette p)
        {
            IconGlyphs.Crust(canvas, CrustEdge.Bottom, 10f, 9f, Color.Lerp(UIStyleTokens.Accent.Putrefaction, UIStyleTokens.Text.Primary, 0.2f));
            IconGlyphs.Spore(canvas, 30f, 58f, 7f, p.Accent, p.Highlight);
            IconGlyphs.NutrientPatch(canvas, 64f, 62f, 14f, IconGlyphs.Palette.Nutrient);
        }

        /// <summary>A colony sheltering under a shield while rot toxins glance off it.</summary>
        private static void DrawPutrefactiveResilience(IconCanvas canvas, Palette p)
        {
            IconGlyphs.LivingCell(canvas, 40f, 70f, 26f, p.Accent);
            IconGlyphs.Shield(canvas, 40f, 40f, 17f, p.Highlight);
            IconGlyphs.Toxin(canvas, 76f, 26f, 10f, IconGlyphs.Palette.Toxin);
            canvas.Arrow(68f, 36f, 78f, 58f, 3.5f, 9f, p.Highlight);
        }

        /// <summary>A stacked pile of banked mutation points with a bonus coin landing on top.</summary>
        private static void DrawCompoundReserve(IconCanvas canvas, Palette p)
        {
            Color edge = IconGlyphs.Darken(UIStyleTokens.State.Warning, 0.3f);
            for (int i = 0; i < 4; i++)
            {
                float y = 80f - i * 9f;
                canvas.FillRect(24f, y - 5f, 40f, 10f, edge, 5f);
                canvas.FillRect(24f, y - 7f, 40f, 8f, IconGlyphs.Lighten(UIStyleTokens.State.Warning, 0.15f), 4f);
            }

            IconGlyphs.MutationPoint(canvas, 70f, 34f, 12f);
            canvas.Line(36f, 30f, 50f, 30f, 4.5f, p.Highlight);
            canvas.Line(43f, 23f, 43f, 37f, 4.5f, p.Highlight);
        }

        private static void DrawFallback(IconCanvas canvas, Palette p)
        {
            canvas.Ring(50f, 50f, 22f, 5f, p.Accent);
            canvas.FillCircle(50f, 50f, 8f, p.Highlight);
        }

        // ------------------------------------------------------------------ colour tables

        private static Color ResolveBackground(string adaptationId)
        {
            return adaptationId switch
            {
                "conidial_relay" => UIStyleTokens.Surface.PanelSecondary,
                "hyphal_economy" => Color.Lerp(UIStyleTokens.Accent.Moss, UIStyleTokens.Surface.PanelPrimary, 0.45f),
                "mycotoxic_halo" => Color.Lerp(UIStyleTokens.Category.Fungicide, UIStyleTokens.Surface.PanelPrimary, 0.4f),
                "mycotoxic_lash" => Color.Lerp(UIStyleTokens.Category.Fungicide, UIStyleTokens.Surface.PanelPrimary, 0.52f),
                "retrograde_bloom" => Color.Lerp(UIStyleTokens.Category.MycelialSurges, UIStyleTokens.Surface.PanelPrimary, 0.42f),
                "aegis_hyphae" => Color.Lerp(UIStyleTokens.State.Info, UIStyleTokens.Surface.PanelPrimary, 0.58f),
                "saprophage_ring" => Color.Lerp(UIStyleTokens.Accent.Putrefaction, UIStyleTokens.Surface.PanelPrimary, 0.6f),
                "marginal_clamp" => Color.Lerp(UIStyleTokens.State.Danger, UIStyleTokens.Surface.PanelPrimary, 0.55f),
                "apical_yield" => Color.Lerp(UIStyleTokens.State.Success, UIStyleTokens.Surface.PanelPrimary, 0.48f),
                "crustal_callus" => Color.Lerp(UIStyleTokens.Accent.Moss, UIStyleTokens.Surface.PanelPrimary, 0.5f),
                "distal_spore" => Color.Lerp(UIStyleTokens.State.Info, UIStyleTokens.Surface.PanelPrimary, 0.52f),
                "ascus_primacy" => Color.Lerp(UIStyleTokens.State.Warning, UIStyleTokens.Surface.PanelPrimary, 0.5f),
                "spore_salvo" => Color.Lerp(UIStyleTokens.Category.Fungicide, UIStyleTokens.Surface.PanelPrimary, 0.48f),
                "hyphal_bridge" => Color.Lerp(UIStyleTokens.Accent.Moss, UIStyleTokens.Surface.PanelPrimary, 0.42f),
                "rhizomorphic_hunger" => Color.Lerp(UIStyleTokens.Accent.Putrefaction, UIStyleTokens.Surface.PanelPrimary, 0.46f),
                "vesicle_burst" => Color.Lerp(UIStyleTokens.Category.Fungicide, UIStyleTokens.Accent.Putrefaction, 0.3f),
                "mycelial_crescendo" => Color.Lerp(UIStyleTokens.Category.MycelialSurges, UIStyleTokens.Surface.PanelPrimary, 0.40f),
                "ossified_advance" => Color.Lerp(UIStyleTokens.State.Info, UIStyleTokens.Surface.PanelPrimary, 0.45f),
                "conidia_ascent" => Color.Lerp(UIStyleTokens.State.Info, UIStyleTokens.Surface.PanelPrimary, 0.35f),
                "oblique_filament" => Color.Lerp(UIStyleTokens.Category.MycelialSurges, UIStyleTokens.Surface.PanelPrimary, 0.55f),
                "thanatrophic_rebound" => Color.Lerp(UIStyleTokens.Accent.Putrefaction, UIStyleTokens.Surface.PanelPrimary, 0.5f),
                "toxin_primacy" => Color.Lerp(UIStyleTokens.Category.Fungicide, UIStyleTokens.Surface.PanelPrimary, 0.38f),
                "centripetal_germination" => Color.Lerp(UIStyleTokens.State.Info, UIStyleTokens.Surface.PanelPrimary, 0.4f),
                "signal_economy" => Color.Lerp(UIStyleTokens.State.Success, UIStyleTokens.Surface.PanelPrimary, 0.44f),
                "liminal_sporemeal" => Color.Lerp(UIStyleTokens.State.Warning, UIStyleTokens.Surface.PanelPrimary, 0.46f),
                "putrefactive_resilience" => Color.Lerp(UIStyleTokens.Accent.Putrefaction, UIStyleTokens.Surface.PanelPrimary, 0.42f),
                "compound_reserve" => Color.Lerp(UIStyleTokens.State.Success, UIStyleTokens.Surface.PanelPrimary, 0.34f),
                "hyphal_priming" => Color.Lerp(UIStyleTokens.State.Success, UIStyleTokens.Surface.PanelPrimary, 0.28f),
                "tropic_lysis" => Color.Lerp(UIStyleTokens.Accent.Putrefaction, UIStyleTokens.Surface.PanelPrimary, 0.34f),
                "prime_pulse" => Color.Lerp(UIStyleTokens.State.Info, UIStyleTokens.Surface.PanelPrimary, 0.3f),
                "hyphal_echo" => Color.Lerp(UIStyleTokens.Category.MycelialSurges, UIStyleTokens.Surface.PanelPrimary, 0.46f),
                _ => UIStyleTokens.Surface.PanelPrimary
            };
        }

        private static Color ResolveAccent(string adaptationId)
        {
            return adaptationId switch
            {
                "conidial_relay" => UIStyleTokens.State.Info,
                "hyphal_economy" => UIStyleTokens.State.Success,
                "mycotoxic_halo" => UIStyleTokens.State.Warning,
                "mycotoxic_lash" => Color.Lerp(UIStyleTokens.State.Warning, UIStyleTokens.State.Danger, 0.45f),
                "retrograde_bloom" => Color.Lerp(UIStyleTokens.Category.MycelialSurges, UIStyleTokens.State.Warning, 0.2f),
                "aegis_hyphae" => Color.Lerp(UIStyleTokens.State.Info, UIStyleTokens.Text.Primary, 0.15f),
                "saprophage_ring" => Color.Lerp(UIStyleTokens.Accent.Putrefaction, UIStyleTokens.State.Warning, 0.25f),
                "marginal_clamp" => Color.Lerp(UIStyleTokens.State.Danger, UIStyleTokens.State.Warning, 0.2f),
                "apical_yield" => Color.Lerp(UIStyleTokens.State.Success, UIStyleTokens.State.Warning, 0.25f),
                "crustal_callus" => Color.Lerp(UIStyleTokens.Accent.Moss, UIStyleTokens.State.Info, 0.2f),
                "distal_spore" => Color.Lerp(UIStyleTokens.State.Info, UIStyleTokens.Text.Primary, 0.08f),
                "ascus_primacy" => Color.Lerp(UIStyleTokens.State.Warning, UIStyleTokens.Text.Primary, 0.12f),
                "spore_salvo" => Color.Lerp(UIStyleTokens.State.Warning, UIStyleTokens.State.Danger, 0.35f),
                "hyphal_bridge" => Color.Lerp(UIStyleTokens.State.Success, UIStyleTokens.State.Info, 0.25f),
                "rhizomorphic_hunger" => Color.Lerp(UIStyleTokens.State.Warning, UIStyleTokens.Accent.Moss, 0.32f),
                "vesicle_burst" => Color.Lerp(UIStyleTokens.State.Warning, UIStyleTokens.Accent.Putrefaction, 0.35f),
                "mycelial_crescendo" => Color.Lerp(UIStyleTokens.Category.MycelialSurges, UIStyleTokens.State.Warning, 0.25f),
                "ossified_advance" => Color.Lerp(UIStyleTokens.State.Info, UIStyleTokens.Text.Primary, 0.18f),
                "conidia_ascent" => Color.Lerp(UIStyleTokens.State.Warning, UIStyleTokens.State.Info, 0.45f),
                "oblique_filament" => Color.Lerp(UIStyleTokens.Category.MycelialSurges, UIStyleTokens.Text.Primary, 0.15f),
                "thanatrophic_rebound" => Color.Lerp(UIStyleTokens.State.Success, UIStyleTokens.Accent.Putrefaction, 0.32f),
                "toxin_primacy" => Color.Lerp(UIStyleTokens.State.Warning, UIStyleTokens.Text.Primary, 0.14f),
                "centripetal_germination" => Color.Lerp(UIStyleTokens.State.Info, UIStyleTokens.State.Warning, 0.28f),
                "signal_economy" => Color.Lerp(UIStyleTokens.State.Success, UIStyleTokens.State.Info, 0.22f),
                "liminal_sporemeal" => Color.Lerp(UIStyleTokens.State.Warning, UIStyleTokens.State.Success, 0.18f),
                "putrefactive_resilience" => Color.Lerp(UIStyleTokens.State.Success, UIStyleTokens.State.Info, 0.3f),
                "compound_reserve" => Color.Lerp(UIStyleTokens.State.Success, UIStyleTokens.State.Warning, 0.18f),
                "hyphal_priming" => Color.Lerp(UIStyleTokens.State.Warning, UIStyleTokens.Text.Primary, 0.12f),
                "tropic_lysis" => Color.Lerp(UIStyleTokens.State.Warning, UIStyleTokens.Accent.Putrefaction, 0.3f),
                "prime_pulse" => Color.Lerp(UIStyleTokens.State.Warning, UIStyleTokens.State.Info, 0.35f),
                "hyphal_echo" => Color.Lerp(UIStyleTokens.State.Info, UIStyleTokens.Category.MycelialSurges, 0.45f),
                _ => UIStyleTokens.Text.Primary
            };
        }
    }
}
