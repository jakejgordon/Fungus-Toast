using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FungusToast.Unity.UI
{
    /// <summary>
    /// Canonical UI style tokens for Fungus Toast.
    ///
    /// This class is intentionally infrastructure-only in its initial rollout:
    /// adding tokens does not change visuals until consumers adopt them.
    /// </summary>
    public static class UIStyleTokens
    {
        /// <summary>
        /// "Foxfire" palette: deep ink-violet chrome that sits opposite the tan boards, breads and cheeses on
        /// the color wheel, with a bioluminescent lime (the glow of Panellus and Mycena) marking what is
        /// interactive. See UI_STYLE_GUIDE.md section 2 for the measured contrast of every pairing.
        /// </summary>
        public static class Surface
        {
            public static readonly Color Canvas = Hex("#14111D");
            public static readonly Color PanelPrimary = Hex("#221C31");
            public static readonly Color PanelSecondary = Hex("#2C2440");
            public static readonly Color PanelElevated = Hex("#3A3052");
            public static readonly Color OverlayDim = Hex("#0B0912CC");

            /// <summary>
            /// Opaque backdrop for full-screen moments that replace the game (stage results,
            /// adaptation secured). A 95% dim still left the gameplay HUD readable behind them at 1920x1080.
            /// </summary>
            public static readonly Color ModalBackdrop = Hex("#0B0912");

            /// <summary>Lighter pool of Canvas behind the main-menu logo and buttons.</summary>
            public static readonly Color CanvasGlow = Hex("#342A52");

            /// <summary>Edge darkening for full-screen backdrops; always darker than Canvas.</summary>
            public static readonly Color Vignette = Hex("#07050C");

            /// <summary>
            /// Selected, "on", or your-row state on dark panels, paired with a lime strip, border, or label.
            /// Lime blended weakly into violet mixes to olive, so dark selections lift the violet instead.
            /// </summary>
            public static readonly Color PanelSelected = Hex("#4E4078");
        }

        public static class Accent
        {
            public static readonly Color Moss = Hex("#5E9A1F");
            public static readonly Color Lichen = Hex("#B8FF3C");
            public static readonly Color Spore = Hex("#C9FF6E");
            public static readonly Color Hyphae = Hex("#E4FFB8");

            /// <summary>Bread-crust brown for icon art; not a chrome color.</summary>
            public static readonly Color Putrefaction = Hex("#7F6242");
        }

        public static class Text
        {
            public static readonly Color Primary = Hex("#F4F0FF");
            public static readonly Color Secondary = Hex("#D9D2EC");
            public static readonly Color Muted = Hex("#A9A1C2");
            public static readonly Color Disabled = Hex("#6F6789");
            public static readonly Color OnAccent = Hex("#16200A");
        }

        public static class Typography
        {
            public const float MicroMinimum = 14f;
            public const float CaptionMinimum = 16f;
        }

        public static class Interaction
        {
            public const float MinimumTargetSize = 36f;
            public const float PreferredTargetSize = 40f;
        }

        public static class State
        {
            public static readonly Color Success = Hex("#8EE05A");
            public static readonly Color Info = Hex("#5FD0E3");
            public static readonly Color Warning = Hex("#FFC53D");
            public static readonly Color Danger = Hex("#FF7A92");
            public static readonly Color Focus = Hex("#B8FF3C");
        }

        public static class Player
        {
            public static readonly Color Blue = Hex("#0072D1");
            public static readonly Color Orange = Hex("#FF8A00");
            public static readonly Color Sky = Hex("#00AEEF");
            public static readonly Color Purple = Hex("#8E5DFF");
            public static readonly Color Yellow = Hex("#7EA000");
            public static readonly Color Teal = Hex("#008F7A");
            public static readonly Color Vermillion = Hex("#C73E1D");

            public static Color GetByIndex(int index)
            {
                switch (Mathf.Abs(index) % 7)
                {
                    case 0: return Blue;
                    case 1: return Orange;
                    case 2: return Sky;
                    case 3: return Purple;
                    case 4: return Yellow;
                    case 5: return Teal;
                    default: return Vermillion;
                }
            }
        }

        /// <summary>
        /// Mutation category accents. Each is a pigment found in a real fungus so the
        /// palette stays on-theme while spreading the six lanes at least 39 degrees
        /// apart on the hue wheel. Category hue is a stable identity signal: the
        /// mutation tree never swaps it for a state color, only dims it.
        /// </summary>
        public static class Category
        {
            public static readonly Color Growth = Hex("#6FCB5E");             // moss
            public static readonly Color CellularResilience = Hex("#5EAEF5"); // indigo milk cap
            public static readonly Color Fungicide = Hex("#B27DF2");          // amethyst deceiver
            public static readonly Color GeneticDrift = Hex("#F5A343");       // orange peel fungus
            public static readonly Color MycelialSurges = Hex("#F26FB5");     // coral fungus
            public static readonly Color SubstrateEcology = Hex("#3DC9B0");   // turquoise elf cup
        }

        /// <summary>
        /// Shared presentation primitives for the launch-to-game setup flow.
        /// Screen controllers remain responsible for composition and content.
        /// </summary>
        public static class Startup
        {
            public const float ContentWidth = 760f;
            public const float CardWidth = 620f;
            public const float SectionSpacing = 16f;
            public const float ControlSpacing = 12f;

            public static void ApplyCard(Image card, bool elevated = false, float alpha = 0.9f)
            {
                if (card == null)
                {
                    return;
                }

                card.color = WithAlpha(elevated ? Surface.PanelSecondary : Surface.PanelPrimary, alpha);
            }

            public static void ApplyScreenHeading(TextMeshProUGUI label)
            {
                ApplyText(label, Text.Primary, FontStyles.Bold);
            }

            public static void ApplySectionHeading(TextMeshProUGUI label)
            {
                ApplyText(label, Accent.Hyphae, FontStyles.Bold);
            }

            public static void ApplySupportingCopy(TextMeshProUGUI label)
            {
                ApplyText(label, Text.Secondary, FontStyles.Normal);
            }

            public static void ApplyMutedCopy(TextMeshProUGUI label)
            {
                ApplyText(label, Text.Muted, FontStyles.Normal);
            }

            public static void ApplyChoice(
                UnityEngine.UI.Button button,
                bool isSelected,
                bool isAvailable = true,
                Image selectionOverlay = null)
            {
                if (button == null)
                {
                    return;
                }

                button.interactable = isAvailable;
                var colors = Button.BuildChoiceColorBlock(isSelected);
                button.colors = colors;
                Button.SetButtonLabelColor(
                    button,
                    isAvailable ? Button.TextDefault : Button.TextDisabled);

                if (selectionOverlay != null)
                {
                    // Keep the overlay behind the button's label; drawn on top it tints dark text lime.
                    if (selectionOverlay.transform.parent == button.transform)
                    {
                        selectionOverlay.transform.SetAsFirstSibling();
                    }

                    selectionOverlay.color = WithAlpha(Accent.Lichen, Alpha.SelectionFill);
                    selectionOverlay.enabled = isSelected;
                    selectionOverlay.gameObject.SetActive(isSelected);
                }
            }

            private static void ApplyText(TextMeshProUGUI label, Color color, FontStyles style)
            {
                if (label == null)
                {
                    return;
                }

                label.color = color;
                label.fontStyle = style;
                KeepEllipsisDrawable(label);
            }
        }

        /// <summary>
        /// Tinted chips, badges, and two-state control fills. See UI_STYLE_GUIDE.md section 5.12.
        ///
        /// A raw accent is a mid-tone: it sits too dark for dark text and too light for light text,
        /// so a label placed straight onto one lands between 2:1 and 4.5:1 whichever way you go.
        /// The fix is the same one the mutation tree already uses for category accents - blend the
        /// accent into a dark surface, keep the accent as the border for hue identity, and set the
        /// label in <see cref="Text.Primary"/>. That measures 8-9:1 for every accent in the palette.
        /// </summary>
        public static class Badge
        {
            /// <summary>
            /// Accent share of a chip fill. Matches the mutation-tree category ceiling, which is the
            /// point past which <see cref="Text.Primary"/> drops below 5:1 on the brightest accents.
            /// </summary>
            public const float AccentFillBlend = 0.26f;

            /// <summary>Chip labels never auto-size below Type.Micro, however tight the chip is.</summary>
            public const float MinimumLabelFontSize = Typography.MicroMinimum;

            public const float MaximumLabelFontSize = 16f;

            public static Color Fill(Color accent) => Color.Lerp(Surface.Canvas, accent, AccentFillBlend);

            public static Color Border(Color accent) => accent;

            public static Color Label => Text.Primary;
        }

        public static class Button
        {
            public const float DesktopPrimaryMenuActionWidth = 500f;
            public const float DesktopCompactMenuActionWidth = 330f;
            public const float NarrowMenuActionWidth = 470f;
            public const float DesktopMenuActionHeight = 56f;
            public const float NarrowMenuActionHeight = 52f;
            public const float MinimumMenuActionHeight = 48f;

            public static readonly Color BackgroundDefault = Hex("#EDE6FF");
            public static readonly Color BackgroundHover = Hex("#F7F3FF");
            public static readonly Color BackgroundPressed = Hex("#D6CCF0");
            public static readonly Color BackgroundSelected = Hex("#B8FF3C");
            public static readonly Color BackgroundDisabled = Hex("#9C95B4");

            /// <summary>Hover and press on dark (panel-colored) buttons: lift or sink the violet, never tint it green.</summary>
            public static readonly Color DarkHover = Color.Lerp(Surface.PanelElevated, Surface.PanelSelected, 0.7f);
            public static readonly Color DarkPressed = Color.Lerp(Surface.PanelPrimary, Surface.PanelSelected, 0.3f);

            /// <summary>Hover on an already-selected (lime) button: lifted toward pale Spore so it still reads.</summary>
            public static readonly Color BackgroundSelectedHover = Color.Lerp(BackgroundSelected, Accent.Spore, 0.4f);

            public static readonly Color TextDefault = Hex("#1A1426");

            /// <summary>Hint text such as "Select Mycovariant..." on light controls: 7.7:1, still lighter than a value.</summary>
            public static readonly Color TextPlaceholder = Hex("#4A4262");
            public static readonly Color TextDisabled = Hex("#3A3450");

            public static ColorBlock BuildColorBlock(float colorMultiplier = 1f, float fadeDuration = 0.1f)
            {
                return new ColorBlock
                {
                    normalColor = BackgroundDefault,
                    highlightedColor = BackgroundHover,
                    pressedColor = BackgroundPressed,
                    selectedColor = BackgroundSelected,
                    disabledColor = BackgroundDisabled,
                    colorMultiplier = colorMultiplier,
                    fadeDuration = fadeDuration
                };
            }

            public static ColorBlock BuildChoiceColorBlock(bool useSelectedAsNormal, float fadeDuration = 0.1f)
            {
                Color normal = useSelectedAsNormal ? BackgroundSelected : BackgroundDefault;
                Color hover = useSelectedAsNormal
                    ? BackgroundSelectedHover
                    : BackgroundHover;

                return new ColorBlock
                {
                    normalColor = normal,
                    highlightedColor = hover,
                    pressedColor = BackgroundPressed,
                    selectedColor = BackgroundSelected,
                    disabledColor = BackgroundDisabled,
                    colorMultiplier = 1f,
                    fadeDuration = fadeDuration
                };
            }

            public static void ApplyStyle(UnityEngine.UI.Button button, bool useSelectedAsNormal = false)
            {
                if (button == null)
                {
                    return;
                }

                var colors = BuildColorBlock();
                if (useSelectedAsNormal)
                {
                    colors.normalColor = BackgroundSelected;
                }

                button.colors = colors;
                SetButtonLabelColor(button, TextDefault);
            }

            public static void ConfigureMenuActionLayout(
                UnityEngine.UI.Button button,
                float width,
                float preferredHeight = DesktopMenuActionHeight,
                float minHeight = MinimumMenuActionHeight)
            {
                if (button == null)
                {
                    return;
                }

                var layoutElement = button.GetComponent<LayoutElement>();
                if (layoutElement == null)
                {
                    layoutElement = button.gameObject.AddComponent<LayoutElement>();
                }

                layoutElement.minWidth = width;
                layoutElement.preferredWidth = width;
                layoutElement.minHeight = minHeight;
                layoutElement.preferredHeight = preferredHeight;
                layoutElement.flexibleWidth = 0f;
                layoutElement.flexibleHeight = 0f;

                var rectTransform = button.GetComponent<RectTransform>();
                if (rectTransform != null)
                {
                    rectTransform.sizeDelta = new Vector2(width, preferredHeight);
                }
            }

            public static void ApplyPrimaryMenuAction(
                UnityEngine.UI.Button button,
                float width = DesktopPrimaryMenuActionWidth,
                bool useSelectedAsNormal = false,
                float preferredHeight = DesktopMenuActionHeight,
                float minHeight = MinimumMenuActionHeight)
            {
                ConfigureMenuActionLayout(button, width, preferredHeight, minHeight);
                ApplyStyle(button, useSelectedAsNormal);
            }

            public static void ApplyAffirmativeMenuAction(
                UnityEngine.UI.Button button,
                float width = DesktopPrimaryMenuActionWidth,
                float preferredHeight = DesktopMenuActionHeight,
                float minHeight = MinimumMenuActionHeight)
            {
                ApplyPrimaryMenuAction(button, width, useSelectedAsNormal: true, preferredHeight: preferredHeight, minHeight: minHeight);
            }

            public static void ApplyNeutralMenuAction(
                UnityEngine.UI.Button button,
                float width = DesktopPrimaryMenuActionWidth,
                float preferredHeight = DesktopMenuActionHeight,
                float minHeight = MinimumMenuActionHeight)
            {
                ApplyPrimaryMenuAction(button, width, useSelectedAsNormal: false, preferredHeight: preferredHeight, minHeight: minHeight);
            }

            public static void ApplySecondaryMenuAction(
                UnityEngine.UI.Button button,
                float width = DesktopPrimaryMenuActionWidth,
                float preferredHeight = DesktopMenuActionHeight,
                float minHeight = MinimumMenuActionHeight)
            {
                ConfigureMenuActionLayout(button, width, preferredHeight, minHeight);
                ApplyPanelSecondaryStyle(button);
            }

            public static void ApplyPanelSecondaryStyle(UnityEngine.UI.Button button)
            {
                if (button == null)
                {
                    return;
                }

                Color hoverColor = DarkHover;
                Color pressedColor = DarkPressed;

                button.colors = new ColorBlock
                {
                    normalColor = Surface.PanelElevated,
                    highlightedColor = hoverColor,
                    pressedColor = pressedColor,
                    selectedColor = hoverColor,
                    disabledColor = WithAlpha(Surface.PanelPrimary, Alpha.PanelDisabled),
                    colorMultiplier = 1f,
                    fadeDuration = 0.1f
                };

                SetButtonLabelColor(button, Text.Primary);
            }

            public static void ApplyStartupUtilityAction(UnityEngine.UI.Button button)
            {
                if (button == null)
                {
                    return;
                }

                Color normal = Color.Lerp(Surface.PanelSecondary, Accent.Hyphae, 0.08f);
                Color hover = Color.Lerp(normal, Accent.Spore, 0.18f);
                Color pressed = Color.Lerp(normal, Surface.PanelPrimary, 0.18f);

                button.colors = new ColorBlock
                {
                    normalColor = normal,
                    highlightedColor = hover,
                    pressedColor = pressed,
                    selectedColor = Color.Lerp(normal, Accent.Spore, 0.24f),
                    disabledColor = WithAlpha(
                        Color.Lerp(Surface.PanelSecondary, Surface.PanelPrimary, 0.5f),
                        Alpha.PanelDisabled),
                    colorMultiplier = 1f,
                    fadeDuration = 0.1f
                };

                SetButtonLabelColor(button, Text.Primary);
            }

            public static void ApplyDangerMenuAction(
                UnityEngine.UI.Button button,
                float width = DesktopPrimaryMenuActionWidth,
                float preferredHeight = DesktopMenuActionHeight,
                float minHeight = MinimumMenuActionHeight)
            {
                if (button == null)
                {
                    return;
                }

                ConfigureMenuActionLayout(button, width, preferredHeight, minHeight);
                Color normal = Color.Lerp(Surface.PanelElevated, State.Danger, 0.2f);
                Color hover = Color.Lerp(normal, State.Danger, 0.28f);
                button.colors = new ColorBlock
                {
                    normalColor = normal,
                    highlightedColor = hover,
                    pressedColor = Color.Lerp(Surface.PanelPrimary, State.Danger, 0.3f),
                    selectedColor = hover,
                    disabledColor = WithAlpha(Surface.PanelPrimary, Alpha.PanelDisabled),
                    colorMultiplier = 1f,
                    fadeDuration = 0.1f
                };
                SetButtonLabelColor(button, Text.Primary);
            }

            public static void SetButtonLabelColor(UnityEngine.UI.Button button, Color color)
            {
                if (button == null)
                {
                    return;
                }

                var tmpLabels = button.GetComponentsInChildren<TextMeshProUGUI>(true);
                for (int i = 0; i < tmpLabels.Length; i++)
                {
                    tmpLabels[i].color = color;
                    tmpLabels[i].fontStyle = FontStyles.Bold;
                    KeepEllipsisDrawable(tmpLabels[i]);
                }

                var labels = button.GetComponentsInChildren<UnityEngine.UI.Text>(true);
                for (int i = 0; i < labels.Length; i++)
                {
                    labels[i].color = color;
                    labels[i].fontStyle = FontStyle.Bold;
                }
            }
        }

        /// <summary>
        /// One look for every TMP dropdown: the light lavender button fill with bold dark labels. Regular-weight
        /// text at dropdown sizes renders mostly as anti-aliased edge pixels and reads gray, so labels are bold.
        /// </summary>
        public static class Dropdown
        {
            public static void Apply(TMP_Dropdown dropdown, float fontSize, float scrollSensitivity)
            {
                if (dropdown == null)
                {
                    return;
                }

                if (dropdown.targetGraphic != null)
                {
                    dropdown.targetGraphic.color = Color.white;
                }

                dropdown.colors = Button.BuildColorBlock();

                var labels = dropdown.GetComponentsInChildren<TextMeshProUGUI>(true);
                for (int i = 0; i < labels.Length; i++)
                {
                    StyleLabel(labels[i], fontSize, IsPlaceholder(labels[i]));
                }

                StyleLabel(dropdown.captionText as TextMeshProUGUI, fontSize, isPlaceholder: false);
                StyleLabel(dropdown.itemText as TextMeshProUGUI, fontSize, isPlaceholder: false);

                if (dropdown.template == null)
                {
                    return;
                }

                var scrollRect = dropdown.template.GetComponentInChildren<ScrollRect>(true);
                if (scrollRect != null)
                {
                    scrollRect.scrollSensitivity = scrollSensitivity;
                }

                var templateBackground = dropdown.template.GetComponent<Image>();
                if (templateBackground != null)
                {
                    templateBackground.color = Button.BackgroundDefault;
                }

                var itemToggles = dropdown.template.GetComponentsInChildren<Toggle>(true);
                for (int i = 0; i < itemToggles.Length; i++)
                {
                    if (itemToggles[i] != null)
                    {
                        itemToggles[i].colors = Button.BuildColorBlock();
                    }
                }

                var templateLabels = dropdown.template.GetComponentsInChildren<TextMeshProUGUI>(true);
                for (int i = 0; i < templateLabels.Length; i++)
                {
                    StyleLabel(templateLabels[i], fontSize, isPlaceholder: false);
                }
            }

            private static bool IsPlaceholder(TextMeshProUGUI label)
            {
                return label != null && label.name.IndexOf("Placeholder", System.StringComparison.OrdinalIgnoreCase) >= 0;
            }

            private static void StyleLabel(TextMeshProUGUI label, float fontSize, bool isPlaceholder)
            {
                if (label == null)
                {
                    return;
                }

                label.color = isPlaceholder ? Button.TextPlaceholder : Button.TextDefault;
                label.fontStyle = isPlaceholder ? FontStyles.Normal : FontStyles.Bold;
                label.enableAutoSizing = false;
                label.fontSize = fontSize;
                label.fontSizeMin = fontSize;
                label.fontSizeMax = fontSize;
                KeepEllipsisDrawable(label);
            }
        }

        /// <summary>
        /// Call after changing a label's font style: an Ellipsis label that turned bold or italic switches to
        /// Truncate, since TMP cannot draw the ellipsis there (see <see cref="TMPOverflowUtility.SetEllipsisWhereSupported"/>).
        /// </summary>
        private static void KeepEllipsisDrawable(TMP_Text label)
        {
            if (label != null && label.overflowMode == TextOverflowModes.Ellipsis)
            {
                TMPOverflowUtility.SetEllipsisWhereSupported(label);
            }
        }

        public static class Alpha
        {
            public const float PanelDisabled = 0.6f;
            public const float InactivePanel = 0.52f;
            public const float PerspectiveHighlight = 0.38f;
            public const float FocusOutline = 0.8f;
            public const float AccentOutline = 0.35f;
            public const float BadgeTint = 0.18f;
            public const float DetailsOverlay = 0.88f;
            public const float ScrollSurface = 0.22f;
            public const float SelectionFill = 0.7f;
            public const float MutedFill = 0.45f;
            public const float ViewportChrome = 0.04f;
            public const float ToggleChrome = 0.12f;
            public const float InvisibleViewport = 0.01f;
            public const float InvisibleHitbox = 0.001f;
        }

        public static void ApplyPanelSurface(GameObject panelRoot, Color color)
        {
            if (panelRoot == null)
            {
                return;
            }

            var image = panelRoot.GetComponent<Image>();
            if (image != null)
            {
                image.color = color;
            }
        }

        public static void ApplyNonButtonTextPalette(GameObject root, float headingSizeThreshold = 34f)
        {
            if (root == null)
            {
                return;
            }

            var tmpLabels = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < tmpLabels.Length; i++)
            {
                if (IsInsideButton(tmpLabels[i].transform))
                {
                    continue;
                }

                tmpLabels[i].color = tmpLabels[i].fontSize >= headingSizeThreshold ? Text.Primary : Text.Secondary;
            }

            var labels = root.GetComponentsInChildren<UnityEngine.UI.Text>(true);
            for (int i = 0; i < labels.Length; i++)
            {
                if (IsInsideButton(labels[i].transform))
                {
                    continue;
                }

                labels[i].color = Text.Secondary;
            }
        }

        private static bool IsInsideButton(Transform target)
        {
            return target.GetComponentInParent<UnityEngine.UI.Button>() != null;
        }

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        public static string ToHtmlRgb(Color color)
        {
            return ColorUtility.ToHtmlStringRGB(color);
        }

        private static Color Hex(string html)
        {
            if (ColorUtility.TryParseHtmlString(html, out var color))
            {
                return color;
            }

            Debug.LogWarning($"UIStyleTokens could not parse color '{html}'. Falling back to magenta.");
            return Color.magenta;
        }
    }
}
