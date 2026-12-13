using System.Collections.Generic;
using FungusToast.Core.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FungusToast.Unity.UI
{
    public class UI_PhaseProgressTracker : MonoBehaviour
    {
        private const float PhaseLabelScale = 1.10f;
        private const float CycleLabelScale = 1.12f;
        // Full Text.Muted: at 0.52 alpha the upcoming steps measured about 2.8:1 on the
        // sidebar, under WCAG 4.5:1. Muted (5.0:1) still sits clearly below the lit step.
        private const float InactiveAlpha = 1f;
        private const float CompletedAlpha = 0.90f;
        private const float SecondaryScaleMultiplier = 1.04f;
        private const float PrimaryScaleMultiplier = 1.12f;
        private const float PrimaryPulseAmplitude = 0.045f;
        private const float PrimaryPulseSpeed = 8f;
        private const float PrimaryOutlineWidth = 0.28f;
        private const float SecondaryOutlineWidth = 0.12f;
        private const float PrimaryCharacterSpacing = 2.5f;
        private const float SecondaryCharacterSpacing = 0.8f;
        private const float CompletionStrikeThickness = 2f;
        private const float CompletionStrikeWidthMultiplier = 0.85f;
        private const string GrowthPhaseText = "GROWTH";

        [SerializeField] private TextMeshProUGUI mutationPhaseLabel;
        [SerializeField] private TextMeshProUGUI growthPhaseLabel;
        [SerializeField] private List<TextMeshProUGUI> growthCycleLabels; // Should be exactly 5
        [SerializeField] private TextMeshProUGUI decayPhaseLabel;

        private Color normalColor;
        private readonly Dictionary<TextMeshProUGUI, Vector3> baseScales = new();
        private readonly Dictionary<TextMeshProUGUI, Vector4> baseMargins = new();
        private readonly Dictionary<TextMeshProUGUI, Image> completionStrikes = new();
        private TextMeshProUGUI activePulseLabel;
        private TextMeshProUGUI growthCycleAdvancePulseLabel;
        private float growthCycleAdvancePulseStartTime;

        private void Awake()
        {
            normalColor = WithAlpha(UIStyleTokens.Text.Muted, InactiveAlpha);
            ApplyReadabilityScale();
            CacheBaseScales();
            ResetAllStyles();
        }

        private void Update()
        {
            UpdatePulse();
        }

        private void ApplyReadabilityScale()
        {
            ApplyTextScale(mutationPhaseLabel, PhaseLabelScale);
            ApplyTextScale(growthPhaseLabel, PhaseLabelScale);
            ApplyTextScale(decayPhaseLabel, PhaseLabelScale);

            ConfigureSingleLineFit(mutationPhaseLabel);
            ConfigureGrowthPhaseLabel();
            ConfigureSingleLineFit(decayPhaseLabel);

            foreach (var cycleLabel in growthCycleLabels)
                ApplyTextScale(cycleLabel, CycleLabelScale);
        }

        private void CacheBaseScales()
        {
            baseScales.Clear();

            CacheBaseScale(mutationPhaseLabel);
            CacheBaseScale(growthPhaseLabel);
            CacheBaseScale(decayPhaseLabel);

            foreach (var cycleLabel in growthCycleLabels)
            {
                CacheBaseScale(cycleLabel);
            }
        }

        private void CacheBaseScale(TextMeshProUGUI label)
        {
            if (label == null)
            {
                return;
            }

            baseScales[label] = label.rectTransform.localScale;
            baseMargins[label] = label.margin;
        }

        private static void ApplyTextScale(TextMeshProUGUI label, float scale)
        {
            if (label == null || scale <= 1f) return;

            if (label.enableAutoSizing)
            {
                label.fontSizeMin *= scale;
                label.fontSizeMax *= scale;
            }
            else
            {
                label.fontSize *= scale;
            }
        }

        private static void ConfigureSingleLineFit(TextMeshProUGUI label)
        {
            if (label == null) return;

            float targetSize = label.enableAutoSizing ? label.fontSizeMax : label.fontSize;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            TMPOverflowUtility.SetSafeEllipsis(label);
            label.enableAutoSizing = true;
            label.fontSizeMax = targetSize;
            label.fontSizeMin = Mathf.Max(10f, targetSize * 0.70f);
        }

        private void ConfigureGrowthPhaseLabel()
        {
            if (growthPhaseLabel == null)
            {
                return;
            }

            float targetSize = growthPhaseLabel.enableAutoSizing
                ? growthPhaseLabel.fontSizeMax
                : growthPhaseLabel.fontSize;
            growthPhaseLabel.textWrappingMode = TextWrappingModes.NoWrap;
            growthPhaseLabel.overflowMode = TextOverflowModes.Overflow;
            growthPhaseLabel.enableAutoSizing = true;
            growthPhaseLabel.fontSizeMax = targetSize;
            growthPhaseLabel.fontSizeMin = Mathf.Max(12f, targetSize * 0.70f);
            growthPhaseLabel.alignment = TextAlignmentOptions.Center;
        }

        public void ResetTracker()
        {
            ResetAllStyles();
            HighlightPrimary(mutationPhaseLabel, UIStyleTokens.Accent.Spore);
        }

        public void HighlightMutationPhase()
        {
            ResetAllStyles();
            HighlightPrimary(mutationPhaseLabel, UIStyleTokens.Accent.Spore);
        }

        public void AdvanceToNextGrowthCycle(int cycle)
        {
            ResetAllStyles();
            HighlightSecondary(growthPhaseLabel, UIStyleTokens.State.Success);

            if (cycle >= 1 && cycle <= growthCycleLabels.Count)
            {
                SetGrowthPhaseText($"{GrowthPhaseText}\nCYCLE {cycle} OF {GameBalance.TotalGrowthCycles}");

                for (int i = 0; i < cycle - 1; i++)
                {
                    SetCompletedGrowthCycle(growthCycleLabels[i], i + 1, UIStyleTokens.State.Success);
                }

                TextMeshProUGUI activeCycleLabel = growthCycleLabels[cycle - 1];
                activeCycleLabel.text = $"[{cycle}]";
                HighlightPrimary(activeCycleLabel, UIStyleTokens.State.Success);
                StartGrowthCycleAdvancePulse(activeCycleLabel);
            }
            else
            {
                SetGrowthPhaseText($"{GrowthPhaseText}\nSTARTING");
            }
        }


        public void HighlightDecayPhase()
        {
            ResetAllStyles();
            HighlightPrimary(decayPhaseLabel, UIStyleTokens.State.Warning);
        }

        public void HighlightDraftPhase()
        {
            ResetAllStyles();
            HighlightPrimary(mutationPhaseLabel, UIStyleTokens.Accent.Hyphae);
        }


        private void ResetAllStyles()
        {
            activePulseLabel = null;
            growthCycleAdvancePulseLabel = null;
            SetGrowthPhaseText(GrowthPhaseText);
            SetDim(mutationPhaseLabel);
            SetDim(growthPhaseLabel);
            SetDim(decayPhaseLabel);

            for (int i = 0; i < growthCycleLabels.Count; i++)
            {
                TextMeshProUGUI cycleLabel = growthCycleLabels[i];
                cycleLabel.text = (i + 1).ToString();
                SetDim(cycleLabel);
            }
        }


        private void HighlightPrimary(TextMeshProUGUI label, Color accentColor)
        {
            if (label == null) return;

            ApplyStyledState(
                label,
                UIStyleTokens.Text.Primary,
                accentColor,
                PrimaryOutlineWidth,
                FontStyles.Bold,
                PrimaryScaleMultiplier,
                PrimaryCharacterSpacing,
                enablePulse: true);
        }

        private void HighlightSecondary(TextMeshProUGUI label, Color accentColor)
        {
            if (label == null) return;

            ApplyStyledState(
                label,
                Blend(accentColor, UIStyleTokens.Text.Primary, 0.30f),
                accentColor,
                SecondaryOutlineWidth,
                FontStyles.Bold,
                SecondaryScaleMultiplier,
                SecondaryCharacterSpacing,
                enablePulse: false);
        }

        private void SetCompletedGrowthCycle(TextMeshProUGUI label, int cycle, Color accentColor)
        {
            if (label == null) return;

            label.text = cycle.ToString();
            Color completedColor = WithAlpha(
                Blend(accentColor, UIStyleTokens.Text.Primary, 0.45f),
                CompletedAlpha);
            ApplyStyledState(
                label,
                completedColor,
                Color.clear,
                0f,
                FontStyles.Bold,
                1f,
                0f,
                enablePulse: false);
            SetCompletionStrike(label, true, completedColor);
        }

        private void SetDim(TextMeshProUGUI label)
        {
            if (label == null) return;

            label.color = normalColor;
            label.fontStyle = FontStyles.Normal;
            label.characterSpacing = 0f;
            label.outlineWidth = 0f;
            label.outlineColor = Color.clear;
            label.extraPadding = false;
            label.rectTransform.localScale = GetBaseScale(label);
            InsetForScale(label, 1f);
            SetCompletionStrike(label, false, Color.clear);
            label.ForceMeshUpdate();
        }

        private void SetCompletionStrike(TextMeshProUGUI label, bool visible, Color color)
        {
            if (label == null)
            {
                return;
            }

            if (!completionStrikes.TryGetValue(label, out Image strike))
            {
                if (!visible)
                {
                    return;
                }

                var strikeObject = new GameObject("Completion Strike", typeof(RectTransform), typeof(Image));
                strikeObject.transform.SetParent(label.rectTransform, false);
                strike = strikeObject.GetComponent<Image>();
                strike.raycastTarget = false;
                completionStrikes[label] = strike;
            }

            strike.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            strike.color = color;
            RectTransform strikeTransform = strike.rectTransform;
            strikeTransform.anchorMin = new Vector2(0.5f, 0.5f);
            strikeTransform.anchorMax = new Vector2(0.5f, 0.5f);
            strikeTransform.pivot = new Vector2(0.5f, 0.5f);
            strikeTransform.anchoredPosition = Vector2.zero;
            strikeTransform.sizeDelta = new Vector2(
                Mathf.Max(label.preferredWidth * CompletionStrikeWidthMultiplier, label.fontSize * 0.5f),
                CompletionStrikeThickness);
            strikeTransform.SetAsLastSibling();
        }

        private void SetGrowthPhaseText(string text)
        {
            if (growthPhaseLabel == null)
            {
                return;
            }

            growthPhaseLabel.text = text;
            growthPhaseLabel.ForceMeshUpdate();
        }

        private void ApplyStyledState(
            TextMeshProUGUI label,
            Color faceColor,
            Color outlineColor,
            float outlineWidth,
            FontStyles fontStyle,
            float scaleMultiplier,
            float characterSpacing,
            bool enablePulse)
        {
            label.color = faceColor;
            label.fontStyle = fontStyle;
            label.characterSpacing = characterSpacing;
            label.outlineWidth = outlineWidth;
            label.outlineColor = outlineWidth > 0f ? WithAlpha(Darken(outlineColor, 0.55f), 0.95f) : Color.clear;
            label.extraPadding = outlineWidth > 0f;
            label.rectTransform.localScale = GetBaseScale(label) * scaleMultiplier;
            InsetForScale(label, scaleMultiplier * (enablePulse ? 1f + PrimaryPulseAmplitude : 1f));

            if (enablePulse)
            {
                activePulseLabel = label;
            }

            label.ForceMeshUpdate();
        }

        private void UpdatePulse()
        {
            if (activePulseLabel == null)
            {
                return;
            }

            Vector3 baseScale = GetBaseScale(activePulseLabel);
            float pulse = 1f + PrimaryPulseAmplitude * Mathf.Sin(Time.unscaledTime * PrimaryPulseSpeed);
            float scaleMultiplier = PrimaryScaleMultiplier * pulse;

            if (activePulseLabel == growthCycleAdvancePulseLabel)
            {
                float elapsed = Time.unscaledTime - growthCycleAdvancePulseStartTime;
                if (elapsed < UIEffectConstants.GrowthCycleProgressPulseDurationSeconds)
                {
                    float progress = elapsed / UIEffectConstants.GrowthCycleProgressPulseDurationSeconds;
                    float pulseStrength = Mathf.Sin(progress * Mathf.PI);
                    scaleMultiplier *= Mathf.Lerp(
                        1f,
                        UIEffectConstants.GrowthCycleProgressPulsePeakScaleMultiplier,
                        pulseStrength);
                }
                else
                {
                    growthCycleAdvancePulseLabel = null;
                }
            }

            activePulseLabel.rectTransform.localScale = baseScale * scaleMultiplier;
        }

        private void StartGrowthCycleAdvancePulse(TextMeshProUGUI cycleLabel)
        {
            if (cycleLabel == null)
            {
                return;
            }

            growthCycleAdvancePulseLabel = cycleLabel;
            growthCycleAdvancePulseStartTime = Time.unscaledTime;
        }

        /// <summary>
        /// A highlighted label is scaled up around its centre, which pushed "MUTATION" into the arrow
        /// beside it. Inset the text by the growth so the scaled text still fits the label's own rect
        /// (auto-sizing shrinks the font to the inset width).
        /// </summary>
        private void InsetForScale(TextMeshProUGUI label, float maxScale)
        {
            Vector4 margin = baseMargins.TryGetValue(label, out Vector4 baseMargin) ? baseMargin : Vector4.zero;
            if (maxScale > 1f)
            {
                float inset = label.rectTransform.rect.width * (1f - (1f / maxScale)) * 0.5f;
                margin.x += inset;
                margin.z += inset;
            }

            label.margin = margin;
        }

        private Vector3 GetBaseScale(TextMeshProUGUI label)
        {
            if (label != null && baseScales.TryGetValue(label, out Vector3 scale))
            {
                return scale;
            }

            return Vector3.one;
        }

        private static Color Blend(Color from, Color to, float amount)
        {
            return Color.Lerp(from, to, Mathf.Clamp01(amount));
        }

        private static Color Darken(Color color, float amount)
        {
            return Color.Lerp(color, UIStyleTokens.Surface.Canvas, Mathf.Clamp01(amount));
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            return color;
        }

        public void SetMutationPhaseLabel(string text)
        {
            if (mutationPhaseLabel != null)
            {
                mutationPhaseLabel.text = text;
                mutationPhaseLabel.ForceMeshUpdate(); // ensure text updates immediately
            }
        }

    }
}
