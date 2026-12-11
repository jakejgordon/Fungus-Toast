using System;
using System.Collections.Generic;
using UnityEngine;

namespace FungusToast.Unity.UI.Icons
{
    /// <summary>
    /// The shared board vocabulary every ability icon is composed from, so a living cell, a
    /// resistant cell, a toxin or a starting spore looks the same on a surge card as on an
    /// adaptation tile. Coordinates are <see cref="IconCanvas"/> logical units (0..100).
    ///
    /// State is always conveyed by shape as well as colour (shield = resistant, X = dead,
    /// trefoil = toxin, outline = enemy), matching the style guide rule that toxin, resistance
    /// and death never read through hue alone.
    /// </summary>
    public static class IconGlyphs
    {
        /// <summary>Colours the glyphs share regardless of which family's accent is in play.</summary>
        public static class Palette
        {
            public static Color Toxin => Color.Lerp(UIStyleTokens.Category.Fungicide, UIStyleTokens.Text.Primary, 0.55f);
            public static Color Dead => UIStyleTokens.Text.Muted;
            public static Color Enemy => Color.Lerp(UIStyleTokens.State.Danger, UIStyleTokens.Text.Primary, 0.15f);
            public static Color Nutrient => UIStyleTokens.State.Success;
            public static Color Mark => UIStyleTokens.Text.Primary;
            public static Color Faint => UIStyleTokens.Text.Disabled;
            public static Color MutationPoint => UIStyleTokens.State.Warning;
        }

        public const float CellCornerRatio = 0.18f;

        /// <summary>Hyphal hairs around each living cell's rim.</summary>
        private const int HairCount = 22;

        /// <summary>Thinnest stroke for marks that must survive the 28px slot: X marks, dashed arcs and radius rings.</summary>
        public const float MinSlotStroke = 3.4f;

        /// <summary>Per-position seed so neighbouring cells get different lobes and fringes, deterministically.</summary>
        private static int Seed(float cx, float cy) => (int)(cx * 31f) * 7919 + (int)(cy * 17f);

        /// <summary>Mark colour (shield, X) that stays legible on a cell of the given fill.</summary>
        public static Color MarkFor(Color fill)
        {
            float luminance = 0.299f * fill.r + 0.587f * fill.g + 0.114f * fill.b;
            return luminance > 0.6f ? UIStyleTokens.Surface.Canvas : Palette.Mark;
        }

        // ------------------------------------------------------------------ card treatment

        /// <summary>Glyph outline width, in logical units: wide enough to survive the 28px slot.</summary>
        public const float GlyphOutlineWidth = 1.3f;
        public const float GlyphShadowOffsetX = 0.8f;
        public const float GlyphShadowOffsetY = 1.8f;
        public const float GlyphShadowBlur = 3f;
        public const float BackdropGrain = 0.035f;

        /// <summary>The icon's background: a softly lit radial gradient with faint grain.</summary>
        public static void Backdrop(IconCanvas canvas, Color background)
        {
            canvas.FillBackdrop(Lighten(background, 0.12f), Darken(background, 0.32f), BackdropGrain);
        }

        /// <summary>Starts the glyph layer; everything drawn until <see cref="EndGlyphs"/> gets a dark outline and drop shadow.</summary>
        public static void BeginGlyphs(IconCanvas canvas) => canvas.PushLayer();

        public static void EndGlyphs(IconCanvas canvas)
        {
            Color ink = UIStyleTokens.Surface.Canvas;
            canvas.PopLayer(new Color(ink.r, ink.g, ink.b, 0.9f), GlyphOutlineWidth, new Color(0f, 0f, 0f, 0.5f), GlyphShadowOffsetX, GlyphShadowOffsetY, GlyphShadowBlur);
        }

        /// <summary>The family frame, bevelled: lit along the top, shaded along the bottom.</summary>
        public static void BevelFrame(IconCanvas canvas, Color accent, float thickness, float cornerRadius = 0f)
        {
            Color ink = UIStyleTokens.Surface.Canvas;
            float inner = thickness + 0.6f;
            canvas.Frame(new Color(ink.r, ink.g, ink.b, 0.55f), inner + 1.2f, cornerRadius);
            canvas.FrameShaded(Lighten(accent, 0.3f), Darken(accent, 0.28f), thickness, cornerRadius);
        }

        /// <summary>A four-point sparkle.</summary>
        public static void Sparkle(IconCanvas canvas, float cx, float cy, float radius, float thickness, Color color)
        {
            canvas.Line(cx - radius, cy, cx + radius, cy, thickness, color);
            canvas.Line(cx, cy - radius, cx, cy + radius, thickness, color);
            float d = radius * 0.45f;
            canvas.Line(cx - d, cy - d, cx + d, cy + d, thickness * 0.8f, color);
            canvas.Line(cx - d, cy + d, cx + d, cy - d, thickness * 0.8f, color);
        }

        /// <summary>A mutation-tier ladder: two rails with count rungs, bottom rung first.</summary>
        public static void Ladder(IconCanvas canvas, float left, float right, float bottom, float rungSpacing, int count, Color rail)
        {
            float top = bottom - rungSpacing * (count - 1);
            canvas.Line(left, top - 4f, left, bottom + 4f, 3f, rail);
            canvas.Line(right, top - 4f, right, bottom + 4f, 3f, rail);
            for (int i = 0; i < count; i++)
            {
                float y = bottom - rungSpacing * i;
                canvas.Line(left, y, right, y, 3f, rail);
            }
        }

        /// <summary>Lighter tone of a colour, for lit faces and highlights.</summary>
        public static Color Lighten(Color c, float t) => Color.Lerp(c, Color.white, t);

        /// <summary>Darker tone of a colour, pulled toward the canvas so shadows stay on-palette.</summary>
        public static Color Darken(Color c, float t) => Color.Lerp(c, UIStyleTokens.Surface.Canvas, t);

        /// <summary>
        /// A living mold colony on one tile: a squarish, slightly lobed body shaded like a lit
        /// cushion, with a fuzzy fringe of hyphae around its edge. It keeps the square tile
        /// footprint so a row of them still reads as board cells.
        /// </summary>
        public static void LivingCell(IconCanvas canvas, float cx, float cy, float size, Color fill)
        {
            int seed = Seed(cx, cy);
            float half = size * 0.5f;
            float corner = size * 0.3f;
            float wobble = size * 0.035f;
            float fringe = size * 0.13f;
            float reach = half + fringe + 1f;

            Func<float, float, float> body = (x, y) =>
            {
                float dx = x - cx, dy = y - cy;
                float a = (float)Math.Atan2(dy, dx);
                return IconCanvas.RoundBox(dx, dy, half, half, corner) - wobble * IconCanvas.AngularNoise(a, 7, seed);
            };

            // Hyphal fringe: a faint halo plus fine hairs radiating from the rim. Both stay below
            // the layer's outline threshold so they read as fuzz, not as more hard shapes.
            Color fuzz = Lighten(fill, 0.3f);
            canvas.FillShape(cx - reach, cy - reach, cx + reach, cy + reach,
                (x, y) => body(x, y) - fringe * 0.45f,
                (x, y) => new Color(fuzz.r, fuzz.g, fuzz.b, 0.3f),
                size * 0.04f);
            Color hairColor = new Color(fuzz.r, fuzz.g, fuzz.b, 0.5f);
            float hairWidth = Math.Max(0.5f, size * 0.035f);
            for (int i = 0; i < HairCount; i++)
            {
                float a = (360f * (i + IconCanvas.ValueNoise(i * 1.7f, 0.5f, seed)) / HairCount) * (float)Math.PI / 180f;
                float c = (float)Math.Cos(a), sn = (float)Math.Sin(a);
                // Start on the square-ish rim: scale the unit direction so its larger component hits the body edge.
                float rim = half / Math.Max(Math.Abs(c), Math.Abs(sn));
                rim = Math.Min(rim, half * 1.18f) - size * 0.06f;
                float len = fringe * (0.7f + 0.8f * IconCanvas.ValueNoise(i * 3.1f, 2.5f, seed + 1));
                canvas.Line(cx + c * rim, cy + sn * rim, cx + c * (rim + len), cy + sn * (rim + len), hairWidth, hairColor);
            }

            Color lit = Lighten(fill, 0.32f);
            Color shade = Darken(fill, 0.38f);
            float hx = cx - half * 0.45f, hy = cy - half * 0.5f;
            canvas.FillShape(cx - half - wobble, cy - half - wobble, cx + half + wobble, cy + half + wobble, body,
                (x, y) =>
                {
                    float t = IconCanvas.Clamp01(IconCanvas.Length(x - hx, y - hy) / (size * 1.15f));
                    Color c = Color.Lerp(lit, shade, t);
                    float mottle = (IconCanvas.ValueNoise(x * 9f / size, y * 9f / size, seed) - 0.5f) * 0.07f;
                    return new Color(IconCanvas.Clamp01(c.r + mottle), IconCanvas.Clamp01(c.g + mottle), IconCanvas.Clamp01(c.b + mottle), 1f);
                });
        }


        /// <summary>A living cell that carries Resistance: the cell plus a bevelled shield.</summary>
        public static void ResistantCell(IconCanvas canvas, float cx, float cy, float size, Color fill, Color mark)
        {
            LivingCell(canvas, cx, cy, size, fill);
            Shield(canvas, cx, cy + size * 0.02f, size * 0.34f, mark);
        }


        /// <summary>A dead cell: a shrivelled grey husk, crossed out.</summary>
        public static void DeadCell(IconCanvas canvas, float cx, float cy, float size, Color color)
        {
            int seed = Seed(cx, cy) + 3;
            float half = size * 0.44f;
            float stroke = Math.Max(2f, size * 0.12f);
            Color lit = Darken(color, 0.35f);
            Color shade = Darken(color, 0.7f);
            canvas.FillShape(cx - half - 2f, cy - half - 2f, cx + half + 2f, cy + half + 2f,
                (x, y) =>
                {
                    float dx = x - cx, dy = y - cy;
                    float a = (float)Math.Atan2(dy, dx);
                    return IconCanvas.RoundBox(dx, dy, half, half, size * 0.22f) - size * 0.07f * IconCanvas.AngularNoise(a, 6, seed);
                },
                (x, y) => Color.Lerp(lit, shade, IconCanvas.Clamp01((y - cy + half) / (half * 2f))));
            float inset = size * 0.26f;
            canvas.Line(cx - inset, cy - inset, cx + inset, cy + inset, stroke, color);
            canvas.Line(cx - inset, cy + inset, cx + inset, cy - inset, stroke, color);
        }


        /// <summary>A rival's living cell: a thick hostile rim around a dark, lobed body.</summary>
        public static void EnemyCell(IconCanvas canvas, float cx, float cy, float size, Color color)
        {
            int seed = Seed(cx, cy) + 5;
            float half = size * 0.5f;
            float stroke = Math.Max(2f, size * 0.16f);
            float wobble = size * 0.04f;
            Func<float, float, float> body = (x, y) =>
            {
                float dx = x - cx, dy = y - cy;
                float a = (float)Math.Atan2(dy, dx);
                return IconCanvas.RoundBox(dx, dy, half - stroke * 0.5f, half - stroke * 0.5f, size * 0.26f) - wobble * IconCanvas.AngularNoise(a, 7, seed);
            };

            Color inner = Color.Lerp(UIStyleTokens.Surface.Canvas, color, 0.32f);
            canvas.FillShape(cx - half, cy - half, cx + half, cy + half, body, (x, y) => inner);
            Color lit = Lighten(color, 0.2f);
            Color shade = Darken(color, 0.25f);
            canvas.FillShape(cx - half - wobble, cy - half - wobble, cx + half + wobble, cy + half + wobble,
                (x, y) => Math.Abs(body(x, y)) - stroke * 0.5f,
                (x, y) => Color.Lerp(lit, shade, IconCanvas.Clamp01((y - cy + half) / size)));
        }


        /// <summary>A rival's resistant cell: outline plus shield.</summary>
        public static void EnemyResistantCell(IconCanvas canvas, float cx, float cy, float size, Color color)
        {
            EnemyCell(canvas, cx, cy, size, color);
            Shield(canvas, cx, cy, size * 0.32f, color);
        }

        /// <summary>An empty tile: faint dotted outline.</summary>
        public static void EmptyTile(IconCanvas canvas, float cx, float cy, float size, Color color)
        {
            float half = size * 0.5f;
            float stroke = Math.Max(1.5f, size * 0.08f);
            var corners = new[]
            {
                new Vector2(cx - half, cy - half),
                new Vector2(cx + half, cy - half),
                new Vector2(cx + half, cy + half),
                new Vector2(cx - half, cy + half),
                new Vector2(cx - half, cy - half)
            };
            canvas.DashPath(corners, stroke, size * 0.22f, size * 0.16f, color);
        }

        /// <summary>A cell in the act of dissolving: dashed outline in the owner's colour.</summary>
        public static void DissolvingCell(IconCanvas canvas, float cx, float cy, float size, Color color)
        {
            EmptyTile(canvas, cx, cy, size, color);
        }

        /// <summary>A toxin: a glowing biohazard trefoil, echoing the board's toxin overlay.</summary>
        public static void Toxin(IconCanvas canvas, float cx, float cy, float radius, Color color)
        {
            canvas.Glow(cx, cy, radius * 1.7f, new Color(color.r, color.g, color.b, 0.55f));
            float lobeRadius = radius * 0.5f;
            float lobeOffset = radius * 0.56f;
            Color lit = Lighten(color, 0.45f);
            Color shade = Darken(color, 0.3f);
            for (int i = 0; i < 3; i++)
            {
                float angle = (-90f + 120f * i) * (float)Math.PI / 180f;
                canvas.FillSphere(cx + (float)Math.Cos(angle) * lobeOffset, cy + (float)Math.Sin(angle) * lobeOffset, lobeRadius, lit, shade);
            }

            canvas.FillSphere(cx, cy, radius * 0.36f, lit, color);
            canvas.Ring(cx, cy, radius * 0.36f, Math.Max(1.2f, radius * 0.1f), Darken(color, 0.6f));
            canvas.FillCircle(cx, cy, radius * 0.15f, Darken(color, 0.75f));
        }


        /// <summary>The starting spore: a glossy sphere with an orbit ring.</summary>
        public static void Spore(IconCanvas canvas, float cx, float cy, float radius, Color fill, Color ring)
        {
            canvas.Ring(cx, cy, radius, Math.Max(2f, radius * 0.26f), ring);
            canvas.FillSphere(cx, cy, radius * 0.6f, Lighten(fill, 0.45f), Darken(fill, 0.3f));
            canvas.FillCircle(cx - radius * 0.2f, cy - radius * 0.22f, radius * 0.14f, new Color(1f, 1f, 1f, 0.75f));
        }


        /// <summary>A rival's starting spore: ring only.</summary>
        public static void EnemySpore(IconCanvas canvas, float cx, float cy, float radius, Color color)
        {
            canvas.Ring(cx, cy, radius, Math.Max(2f, radius * 0.24f), color);
            canvas.FillCircle(cx, cy, radius * 0.22f, color);
        }

        /// <summary>A small bevelled shield, the board's resistance mark.</summary>
        public static void Shield(IconCanvas canvas, float cx, float cy, float halfHeight, Color color)
        {
            float w = halfHeight * 0.85f;
            var outline = new[]
            {
                new Vector2(cx - w, cy - halfHeight),
                new Vector2(cx + w, cy - halfHeight),
                new Vector2(cx + w, cy + halfHeight * 0.15f),
                new Vector2(cx, cy + halfHeight),
                new Vector2(cx - w, cy + halfHeight * 0.15f)
            };
            canvas.FillPolygon(outline, color);
            // Right half a shade darker: a centre ridge catching the light from the upper left.
            bool darkMark = color.r + color.g + color.b < 1.2f;
            Color facet = darkMark ? Lighten(color, 0.18f) : Darken(color, 0.22f);
            canvas.FillPolygon(new[]
            {
                new Vector2(cx, cy - halfHeight),
                new Vector2(cx + w, cy - halfHeight),
                new Vector2(cx + w, cy + halfHeight * 0.15f),
                new Vector2(cx, cy + halfHeight)
            }, facet);
        }


        /// <summary>The crust: a thick, toasted band along one canvas edge, inside the frame.</summary>
        public static void Crust(IconCanvas canvas, CrustEdge edge, float inset, float thickness, Color color)
        {
            float span = IconCanvas.Extent - inset * 2f;
            float x, y, w, h;
            switch (edge)
            {
                case CrustEdge.Top: x = inset; y = inset; w = span; h = thickness; break;
                case CrustEdge.Bottom: x = inset; y = IconCanvas.Extent - inset - thickness; w = span; h = thickness; break;
                case CrustEdge.Left: x = inset; y = inset; w = thickness; h = span; break;
                default: x = IconCanvas.Extent - inset - thickness; y = inset; w = thickness; h = span; break;
            }

            CrustBlock(canvas, x, y, w, h, color);
        }

        /// <summary>A rectangle of toasted crust: browned, grainy, darker toward the outer edge.</summary>
        public static void CrustBlock(IconCanvas canvas, float x, float y, float width, float height, Color color)
        {
            float cx = x + width * 0.5f, cy = y + height * 0.5f;
            float hw = width * 0.5f, hh = height * 0.5f;
            Color lit = Lighten(color, 0.12f);
            Color shade = Darken(color, 0.35f);
            canvas.FillShape(x, y, x + width, y + height,
                (px, py) => IconCanvas.RoundBox(px - cx, py - cy, hw, hh, Math.Min(hw, hh) * 0.35f),
                (px, py) =>
                {
                    float n = IconCanvas.ValueNoise(px * 0.6f, py * 0.6f, 41) * 0.65f + IconCanvas.ValueNoise(px * 2.2f, py * 2.2f, 43) * 0.35f;
                    return Color.Lerp(lit, shade, n);
                });
        }


        /// <summary>Nutrient patch: a loose cluster of glossy granules.</summary>
        public static void NutrientPatch(IconCanvas canvas, float cx, float cy, float radius, Color color)
        {
            float dot = radius * 0.32f;
            Color lit = Lighten(color, 0.4f);
            Color shade = Darken(color, 0.35f);
            canvas.FillSphere(cx - radius * 0.62f, cy - radius * 0.2f, dot * 0.85f, lit, shade);
            canvas.FillSphere(cx + radius * 0.55f, cy - radius * 0.45f, dot * 0.8f, lit, shade);
            canvas.FillSphere(cx + radius * 0.35f, cy + radius * 0.6f, dot * 0.9f, lit, shade);
            canvas.FillSphere(cx - radius * 0.4f, cy + radius * 0.62f, dot * 0.7f, lit, shade);
            canvas.FillSphere(cx, cy, dot, lit, shade);
        }


        /// <summary>The Mycelial Surge mark: a bolt-like chevron.</summary>
        public static void SurgeChevron(IconCanvas canvas, float cx, float cy, float size, Color color)
        {
            float h = size * 0.5f;
            float w = size * 0.32f;
            canvas.FillPolygon(new[]
            {
                new Vector2(cx + w * 0.35f, cy - h),
                new Vector2(cx - w, cy + h * 0.15f),
                new Vector2(cx - w * 0.1f, cy + h * 0.15f),
                new Vector2(cx - w * 0.35f, cy + h),
                new Vector2(cx + w, cy - h * 0.15f),
                new Vector2(cx + w * 0.1f, cy - h * 0.15f)
            }, color);
        }

        /// <summary>
        /// A mutation point: a gold coin stamped with a DNA helix, the game's mutation motif.
        /// Use it wherever an icon gains, saves or spends mutation points.
        /// </summary>
        public static void MutationPoint(IconCanvas canvas, float cx, float cy, float radius)
        {
            Color gold = Palette.MutationPoint;
            Color lit = Lighten(gold, 0.45f);
            Color shade = Darken(gold, 0.35f);
            canvas.FillSphere(cx, cy, radius, lit, shade);
            canvas.Ring(cx, cy, radius * 0.78f, Math.Max(1f, radius * 0.1f), Darken(gold, 0.2f));
            Color engrave = Darken(gold, 0.55f);
            float h = radius * 0.55f;
            float w = radius * 0.28f;
            float t = Math.Max(1f, radius * 0.13f);
            var left = new List<Vector2>();
            var right = new List<Vector2>();
            for (int i = 0; i <= 16; i++)
            {
                float k = i / 16f;
                float y = cy - h + 2f * h * k;
                float x = (float)Math.Sin(k * Math.PI * 2f) * w;
                left.Add(new Vector2(cx + x, y));
                right.Add(new Vector2(cx - x, y));
            }

            canvas.Polyline(left, t, engrave);
            canvas.Polyline(right, t, engrave);
            foreach (float k in new[] { 0.125f, 0.375f, 0.625f, 0.875f })
            {
                float y = cy - h + 2f * h * k;
                float x = (float)Math.Abs(Math.Sin(k * Math.PI * 2f)) * w;
                canvas.Line(cx - x, y, cx + x, y, t * 0.7f, engrave);
            }
        }

        /// <summary>A toxin droplet falling: teardrop with its tip up.</summary>
        public static void ToxinDrop(IconCanvas canvas, float cx, float cy, float radius, Color color)
        {
            float tipY = cy - radius * 2.1f;
            canvas.FillShape(cx - radius, tipY, cx + radius, cy + radius,
                (x, y) =>
                {
                    float circle = IconCanvas.Length(x - cx, y - cy) - radius;
                    // Cone from the tip, tangent to the circle.
                    float dy = y - tipY;
                    float span = cy - tipY;
                    float halfWidth = dy <= 0f ? 0f : radius * 0.92f * Math.Min(1f, dy / span);
                    float cone = Math.Max(Math.Abs(x - cx) - halfWidth, Math.Max(tipY - y, y - cy));
                    return Math.Min(circle, cone);
                },
                (x, y) => Color.Lerp(Lighten(color, 0.4f), Darken(color, 0.3f), IconCanvas.Clamp01(IconCanvas.Length(x - cx + radius * 0.4f, y - cy + radius * 0.3f) / (radius * 1.8f))));
            canvas.FillCircle(cx - radius * 0.35f, cy - radius * 0.2f, radius * 0.22f, new Color(1f, 1f, 1f, 0.6f));
        }

        /// <summary>A plasmid: a closed loop of DNA whose two strands twist around each other, with base-pair rungs.</summary>
        public static void Plasmid(IconCanvas canvas, float cx, float cy, float radius, Color strand, Color rung)
        {
            const int twists = 6;
            const int steps = 120;
            float amplitude = radius * 0.14f;
            float t = Math.Max(4f, radius * 0.17f);
            var front = new List<Vector2>();
            var back = new List<Vector2>();
            for (int i = 0; i <= steps; i++)
            {
                float a = 2f * (float)Math.PI * i / steps;
                float w = (float)Math.Sin(a * twists) * amplitude;
                float c = (float)Math.Cos(a), sn = (float)Math.Sin(a);
                front.Add(new Vector2(cx + c * (radius + w), cy + sn * (radius + w)));
                back.Add(new Vector2(cx + c * (radius - w), cy + sn * (radius - w)));
            }

            for (int i = 0; i < twists * 2; i++)
            {
                // Rungs where the strands are furthest apart.
                float a = 2f * (float)Math.PI * (i + 0.5f) / (twists * 2);
                float c = (float)Math.Cos(a), sn = (float)Math.Sin(a);
                canvas.Line(cx + c * (radius - amplitude * 0.8f), cy + sn * (radius - amplitude * 0.8f), cx + c * (radius + amplitude * 0.8f), cy + sn * (radius + amplitude * 0.8f), t * 0.55f, rung);
            }

            canvas.Polyline(back, t, Darken(strand, 0.25f));
            canvas.Polyline(front, t, strand);
        }

        /// <summary>
        /// A vertical DNA helix standing for a mutation's levels: two twisting strands with
        /// <paramref name="rungs"/> base-pair rungs, bottom rung first. Rungs whose index is in
        /// [<paramref name="litFrom"/>, <paramref name="litTo"/>) glow in <paramref name="lit"/>;
        /// the rest use <paramref name="rungColor"/>.
        /// </summary>
        public static void Helix(IconCanvas canvas, float cx, float top, float bottom, float halfWidth, int rungs, Color strand, Color rungColor, Color lit, int litFrom, int litTo)
        {
            const int steps = 60;
            float turns = Math.Max(1f, rungs * 0.5f);
            float t = Math.Max(2.5f, halfWidth * 0.26f);
            var a = new List<Vector2>();
            var b = new List<Vector2>();
            for (int i = 0; i <= steps; i++)
            {
                float k = i / (float)steps;
                float y = bottom + (top - bottom) * k;
                float x = (float)Math.Sin(k * turns * Math.PI * 2f) * halfWidth;
                a.Add(new Vector2(cx + x, y));
                b.Add(new Vector2(cx - x, y));
            }

            for (int r = 0; r < rungs; r++)
            {
                float k = (r + 0.5f) / rungs;
                float y = bottom + (top - bottom) * k;
                float x = (float)Math.Abs(Math.Sin(k * turns * Math.PI * 2f)) * halfWidth;
                bool on = r >= litFrom && r < litTo;
                canvas.Line(cx - x, y, cx + x, y, on ? t * 1.1f : t * 0.65f, on ? lit : rungColor);
            }

            canvas.Polyline(b, t, Darken(strand, 0.25f));
            canvas.Polyline(a, t, strand);
        }

        /// <summary>A rhizomorph: a root-like cord of hyphae from (x0,y0) to (x1,y1) with two side branches.</summary>
        public static void Rhizomorph(IconCanvas canvas, float x0, float y0, float x1, float y1, float bend, float thickness, Color color)
        {
            float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f;
            float dx = x1 - x0, dy = y1 - y0;
            float len = IconCanvas.Length(dx, dy);
            if (len <= 0f)
            {
                return;
            }

            float nx = -dy / len, ny = dx / len;
            float qx = mx + nx * bend, qy = my + ny * bend;
            var path = IconCanvas.FlattenBezier(x0, y0, qx, qy, x1, y1);
            // Taper from thick at the base to fine at the tip.
            for (int i = 0; i < path.Count - 1; i++)
            {
                float k = i / (float)(path.Count - 1);
                canvas.Line(path[i].x, path[i].y, path[i + 1].x, path[i + 1].y, thickness * (1f - 0.55f * k), color);
            }

            foreach (float k in new[] { 0.35f, 0.62f })
            {
                Vector2 p = path[(int)(k * (path.Count - 1))];
                float side = k < 0.5f ? 1f : -1f;
                float bx = p.x + (dx / len) * len * 0.16f + nx * side * len * 0.18f;
                float by = p.y + (dy / len) * len * 0.16f + ny * side * len * 0.18f;
                canvas.Line(p.x, p.y, bx, by, thickness * 0.45f, color);
            }
        }

        /// <summary>An ascus: the elongated sac that holds a row of spores.</summary>
        public static void Ascus(IconCanvas canvas, float cx, float cy, float halfWidth, float halfHeight, int spores, Color sac, Color spore)
        {
            canvas.FillShape(cx - halfWidth, cy - halfHeight, cx + halfWidth, cy + halfHeight,
                (x, y) => IconCanvas.RoundBox(x - cx, y - cy, halfWidth, halfHeight, halfWidth),
                (x, y) =>
                {
                    float k = IconCanvas.Clamp01((x - cx + halfWidth) / (halfWidth * 2f));
                    Color body = Color.Lerp(Lighten(sac, 0.25f), Darken(sac, 0.3f), k);
                    return new Color(body.r, body.g, body.b, 0.92f);
                });
            float spacing = (halfHeight * 2f - halfWidth * 0.9f) / Math.Max(1, spores);
            float startY = cy - halfHeight + halfWidth * 0.45f + spacing * 0.5f;
            for (int i = 0; i < spores; i++)
            {
                canvas.FillSphere(cx, startY + spacing * i, Math.Min(halfWidth * 0.55f, spacing * 0.42f), Lighten(spore, 0.4f), Darken(spore, 0.3f));
            }
        }

        /// <summary>A mushroom (sporophore): domed, shaded cap over gills and a stem. Alpha below 1 draws it ghostly.</summary>
        public static void Mushroom(IconCanvas canvas, float cx, float capY, float capHalfWidth, float stemHeight, Color cap, Color stem, float alpha)
        {
            float capH = capHalfWidth * 0.8f;
            float stemHalf = capHalfWidth * 0.3f;
            Color stemLit = Lighten(stem, 0.25f), stemShade = Darken(stem, 0.25f);
            canvas.FillShape(cx - stemHalf, capY, cx + stemHalf, capY + stemHeight,
                (x, y) => IconCanvas.RoundBox(x - cx, y - (capY + stemHeight * 0.5f), stemHalf * (0.85f + 0.15f * (y - capY) / stemHeight), stemHeight * 0.5f, stemHalf * 0.5f),
                (x, y) => WithAlpha(Color.Lerp(stemLit, stemShade, IconCanvas.Clamp01((x - cx + stemHalf) / (stemHalf * 2f))), alpha));
            Color capLit = Lighten(cap, 0.3f), capShade = Darken(cap, 0.3f);
            float hx = cx - capHalfWidth * 0.35f, hy = capY - capH * 0.7f;
            canvas.FillShape(cx - capHalfWidth, capY - capH, cx + capHalfWidth, capY + 3f,
                (x, y) =>
                {
                    float ex = (x - cx) / capHalfWidth, ey = (y - capY) / capH;
                    float ellipse = ((float)Math.Sqrt(ex * ex + ey * ey) - 1f) * Math.Min(capHalfWidth, capH);
                    return Math.Max(ellipse, y - capY - 2f);
                },
                (x, y) => WithAlpha(Color.Lerp(capLit, capShade, IconCanvas.Clamp01(IconCanvas.Length(x - hx, y - hy) / (capHalfWidth * 1.6f))), alpha));
            Color gill = WithAlpha(Darken(cap, 0.5f), alpha);
            for (int i = -2; i <= 2; i++)
            {
                canvas.Line(cx + i * capHalfWidth * 0.18f, capY + 1f, cx + i * capHalfWidth * 0.32f, capY + 1f, 1.5f, gill);
            }

            canvas.FillCircle(cx - capHalfWidth * 0.35f, capY - capH * 0.5f, capHalfWidth * 0.12f, WithAlpha(Lighten(cap, 0.6f), alpha));
            canvas.FillCircle(cx + capHalfWidth * 0.3f, capY - capH * 0.62f, capHalfWidth * 0.09f, WithAlpha(Lighten(cap, 0.6f), alpha));
        }

        private static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);

        /// <summary>A small crown, for "first" or "top".</summary>
        public static void Crown(IconCanvas canvas, float cx, float baseY, float width, Color color)
        {
            float h = width * 0.55f;
            float w = width * 0.5f;
            canvas.FillPolygon(new[]
            {
                new Vector2(cx - w, baseY), new Vector2(cx - w * 0.85f, baseY - h), new Vector2(cx - w * 0.4f, baseY - h * 0.45f),
                new Vector2(cx, baseY - h * 1.1f), new Vector2(cx + w * 0.4f, baseY - h * 0.45f), new Vector2(cx + w * 0.85f, baseY - h),
                new Vector2(cx + w, baseY)
            }, color);
            canvas.FillRect(cx - w, baseY - h * 0.08f, w * 2f, h * 0.28f, Darken(color, 0.2f), 1f);
        }

        /// <summary>A horizontal row of count pips, centred on (cx, cy).</summary>
        public static void Pips(IconCanvas canvas, float cx, float cy, int count, float radius, float spacing, Color color)
        {
            if (count <= 0)
            {
                return;
            }

            float start = cx - spacing * (count - 1) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                canvas.FillCircle(start + spacing * i, cy, radius, color);
            }
        }

        /// <summary>An X stroke over a target: the kill / clear mark.</summary>
        public static void KillMark(IconCanvas canvas, float cx, float cy, float halfSize, float thickness, Color color)
        {
            thickness = Math.Max(thickness, MinSlotStroke);
            canvas.Line(cx - halfSize, cy - halfSize, cx + halfSize, cy + halfSize, thickness, color);
            canvas.Line(cx - halfSize, cy + halfSize, cx + halfSize, cy - halfSize, thickness, color);
        }

        /// <summary>
        /// Dashed flight arc from one point to another, bulging perpendicular to the chord by
        /// <paramref name="bulge"/> (positive bulges to the left of travel, i.e. upward on a
        /// left-to-right arc), ending in an arrow head at the destination.
        /// </summary>
        public static void FlightArc(IconCanvas canvas, float x0, float y0, float x1, float y1, float bulge, float thickness, Color color, bool arrowHead = true)
        {
            thickness = Math.Max(thickness, MinSlotStroke);
            float mx = (x0 + x1) * 0.5f;
            float my = (y0 + y1) * 0.5f;
            float dx = x1 - x0;
            float dy = y1 - y0;
            float length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length <= 0f)
            {
                return;
            }

            float nx = dy / length;
            float ny = -dx / length;
            float controlX = mx + nx * bulge * 2f;
            float controlY = my + ny * bulge * 2f;
            canvas.DashedBezier(x0, y0, controlX, controlY, x1, y1, thickness, thickness * 1.6f, thickness * 1.3f, color);
            if (arrowHead)
            {
                float tx = x1 - controlX;
                float ty = y1 - controlY;
                float tangentLength = (float)Math.Sqrt(tx * tx + ty * ty);
                if (tangentLength > 0f)
                {
                    canvas.ArrowHead(x1, y1, tx / tangentLength, ty / tangentLength, thickness * 2.6f, color);
                }
            }
        }

        /// <summary>A dashed ring showing an effect radius.</summary>
        public static void Radius(IconCanvas canvas, float cx, float cy, float radius, float thickness, Color color)
        {
            thickness = Math.Max(thickness, MinSlotStroke);
            canvas.DashedRing(cx, cy, radius, thickness, thickness * 1.8f, thickness * 1.4f, color);
        }
    }

    public enum CrustEdge
    {
        Top,
        Bottom,
        Left,
        Right
    }
}
