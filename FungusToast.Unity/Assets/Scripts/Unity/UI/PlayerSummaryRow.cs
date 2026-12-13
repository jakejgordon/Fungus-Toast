using FungusToast.Core.Players;
using FungusToast.Unity.Grid; // Needed for GridVisualizer
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FungusToast.Unity.UI.PlayerInspector;
using System.Globalization;

namespace FungusToast.Unity.UI
{
    public class PlayerSummaryRow : MonoBehaviour
    {
        private const float StatTextScale = 1.05f;
        private const float StatColumnWidth = 50f;
        private const float ToxinColumnWidth = 62f;
        // The icon column holds only the mold icon and its badges; the name has
        // its own flexible column beside it, so long AI names get the row's
        // spare width instead of shrinking under an 84px icon.
        private const float IdentityColumnWidth = 60f;
        private const float NameFontSize = UIStyleTokens.Typography.CaptionMinimum;
        private const float ColumnSpacing = 4f;
        private const float RowPreferredHeight = 64f;
        private const float YouBadgeWidth = 44f;
        private const float YouBadgeHeight = 20f;
        private const float RankBadgeWidth = 34f;
        private const float RankBadgeHeight = 20f;
        // Bottom-left of the icon, under the rank badge, so the two chips never touch.
        private static readonly Vector2 YouBadgeOffset = new Vector2(2f, 2f);
        private static readonly Color InactiveRowBackground = UIStyleTokens.WithAlpha(
            UIStyleTokens.Surface.PanelPrimary,
            UIStyleTokens.Alpha.InactivePanel);

        [SerializeField] private Image moldIconImage;
        [SerializeField] private TextMeshProUGUI livingCellsText;
        [SerializeField] private TextMeshProUGUI deadCellsText;
        [SerializeField] private TextMeshProUGUI toxinCellsText;

        // Add this field to keep reference if needed
        private PlayerMoldIconHoverHandler hoverHandler;
        private Image rowBackground;
        private Image leftAccentStrip;
        private GameObject youBadgeRoot;
        private TextMeshProUGUI playerIdentityText;
        private TextMeshProUGUI rankBadgeText;
        private GameObject rankBadgeRoot;
        private int currentRank;
        private Coroutine rankPulseCoroutine;

        public int PlayerId { get; set; } // <-- Add this property

        private void Awake()
        {
            ApplyStyle();
            EnsurePerspectiveIndicatorVisuals();
            EnsureIdentityVisuals();
            SetPerspectivePlayer(false);
        }

        private void ApplyStyle()
        {
            var rowLayout = GetComponent<HorizontalLayoutGroup>();
            if (rowLayout != null)
            {
                rowLayout.spacing = ColumnSpacing;
                rowLayout.childForceExpandWidth = false;
            }

            if (livingCellsText != null)
            {
                livingCellsText.color = UIStyleTokens.Text.Primary;
                livingCellsText.fontStyle = FontStyles.Bold;
                ApplyTextScale(livingCellsText, StatTextScale);
                ConfigureNumericColumn(livingCellsText);
                ApplyColumnWidth(livingCellsText.transform, StatColumnWidth);
            }
            if (deadCellsText != null)
            {
                deadCellsText.color = UIStyleTokens.Text.Secondary;
                deadCellsText.fontStyle = FontStyles.Bold;
                ApplyTextScale(deadCellsText, StatTextScale);
                ConfigureNumericColumn(deadCellsText);
                ApplyColumnWidth(deadCellsText.transform, StatColumnWidth);
            }
            if (toxinCellsText != null)
            {
                toxinCellsText.color = UIStyleTokens.Text.Secondary;
                toxinCellsText.fontStyle = FontStyles.Bold;
                ApplyTextScale(toxinCellsText, StatTextScale);
                ConfigureNumericColumn(toxinCellsText);
                ApplyColumnWidth(toxinCellsText.transform, ToxinColumnWidth);
            }

            if (moldIconImage != null)
            {
                ApplyColumnWidth(moldIconImage.transform, IdentityColumnWidth);
                var iconLayout = moldIconImage.GetComponent<LayoutElement>();
                if (iconLayout != null)
                {
                    iconLayout.minHeight = RowPreferredHeight;
                    iconLayout.preferredHeight = RowPreferredHeight;
                }
                moldIconImage.preserveAspect = true;
            }

            var rowLayoutElement = GetComponent<LayoutElement>();
            if (rowLayoutElement == null)
            {
                rowLayoutElement = gameObject.AddComponent<LayoutElement>();
            }
            rowLayoutElement.minHeight = RowPreferredHeight;
            rowLayoutElement.preferredHeight = RowPreferredHeight;
            rowLayoutElement.flexibleWidth = 1f;
        }

        private static void ApplyColumnWidth(Transform cell, float width)
        {
            if (cell == null)
            {
                return;
            }

            var layout = cell.GetComponent<LayoutElement>();
            if (layout == null)
            {
                layout = cell.gameObject.AddComponent<LayoutElement>();
            }

            layout.preferredWidth = width;
            layout.minWidth = width;
            layout.flexibleWidth = -1f;
        }

        private static void ConfigureNumericColumn(TextMeshProUGUI label)
        {
            if (label == null) return;

            // Centred under the centred column headers.
            label.alignment = TextAlignmentOptions.Midline;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            TMPOverflowUtility.SetSafeEllipsis(label);
            float maxSize = label.enableAutoSizing ? label.fontSizeMax : label.fontSize;
            label.enableAutoSizing = true;
            label.fontSizeMax = maxSize;
            label.fontSizeMin = Mathf.Max(10f, maxSize * 0.70f);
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

        private void EnsurePerspectiveIndicatorVisuals()
        {
            rowBackground = GetComponent<Image>();
            if (rowBackground == null)
            {
                rowBackground = gameObject.AddComponent<Image>();
            }

            rowBackground.raycastTarget = false;

            var rowRect = transform as RectTransform;
            if (rowRect != null)
            {
                var stripObject = new GameObject("UI_YouAccentStrip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
                stripObject.transform.SetParent(rowRect, false);

                var stripRect = stripObject.GetComponent<RectTransform>();
                stripRect.anchorMin = new Vector2(0f, 0f);
                stripRect.anchorMax = new Vector2(0f, 1f);
                stripRect.pivot = new Vector2(0f, 0.5f);
                stripRect.anchoredPosition = Vector2.zero;
                stripRect.sizeDelta = new Vector2(4f, 0f);

                var stripLayout = stripObject.GetComponent<LayoutElement>();
                stripLayout.ignoreLayout = true;

                leftAccentStrip = stripObject.GetComponent<Image>();
                leftAccentStrip.raycastTarget = false;
                leftAccentStrip.color = UIStyleTokens.Accent.Lichen;
            }

            if (moldIconImage == null)
            {
                return;
            }

            var badgeObject = new GameObject(
                "UI_YouBadge",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Outline),
                typeof(LayoutElement));
            badgeObject.transform.SetParent(moldIconImage.transform, false);

            var badgeRect = badgeObject.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0f, 0f);
            badgeRect.anchorMax = new Vector2(0f, 0f);
            badgeRect.pivot = new Vector2(0f, 0f);
            badgeRect.anchoredPosition = YouBadgeOffset;
            badgeRect.sizeDelta = new Vector2(YouBadgeWidth, YouBadgeHeight);

            var badgeLayout = badgeObject.GetComponent<LayoutElement>();
            badgeLayout.ignoreLayout = true;

            var badgeBackground = badgeObject.GetComponent<Image>();
            badgeBackground.raycastTarget = false;
            // Style guide 5.12: a chip label never sits on a raw accent fill.
            badgeBackground.color = UIStyleTokens.Badge.Fill(UIStyleTokens.Accent.Lichen);

            var badgeOutline = badgeObject.GetComponent<Outline>();
            badgeOutline.effectColor = UIStyleTokens.Badge.Border(UIStyleTokens.Accent.Lichen);
            badgeOutline.effectDistance = new Vector2(1f, -1f);
            badgeOutline.useGraphicAlpha = true;

            var badgeTextObject = new GameObject("UI_YouBadgeText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            badgeTextObject.transform.SetParent(badgeObject.transform, false);

            var badgeTextRect = badgeTextObject.GetComponent<RectTransform>();
            badgeTextRect.anchorMin = Vector2.zero;
            badgeTextRect.anchorMax = Vector2.one;
            badgeTextRect.offsetMin = Vector2.zero;
            badgeTextRect.offsetMax = Vector2.zero;

            var badgeText = badgeTextObject.GetComponent<TextMeshProUGUI>();
            badgeText.text = "YOU";
            badgeText.color = UIStyleTokens.Badge.Label;
            badgeText.alignment = TextAlignmentOptions.Center;
            badgeText.fontStyle = FontStyles.Bold;
            badgeText.enableAutoSizing = false;
            badgeText.fontSize = UIStyleTokens.Typography.MicroMinimum;
            badgeText.margin = new Vector4(4f, 0f, 4f, 0f);
            badgeText.textWrappingMode = TextWrappingModes.NoWrap;
            badgeText.raycastTarget = false;

            if (livingCellsText != null)
            {
                badgeText.font = livingCellsText.font;
            }
            FungusToast.Unity.UI.TMPOverflowUtility.SetEllipsisWhereSupported(badgeText);

            youBadgeRoot = badgeObject;
        }

        private void EnsureIdentityVisuals()
        {
            if (moldIconImage == null)
            {
                return;
            }

            var identityObject = new GameObject("UI_PlayerIdentity", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            identityObject.transform.SetParent(transform, false);
            identityObject.transform.SetSiblingIndex(moldIconImage.transform.GetSiblingIndex() + 1);
            var identityLayout = identityObject.GetComponent<LayoutElement>();
            identityLayout.minWidth = 0f;
            identityLayout.flexibleWidth = 1f;
            identityLayout.minHeight = RowPreferredHeight;
            identityLayout.preferredHeight = RowPreferredHeight;

            playerIdentityText = identityObject.GetComponent<TextMeshProUGUI>();
            playerIdentityText.font = livingCellsText != null ? livingCellsText.font : TMP_Settings.defaultFontAsset;
            playerIdentityText.fontSize = NameFontSize;
            playerIdentityText.color = UIStyleTokens.Text.Primary;
            playerIdentityText.alignment = TextAlignmentOptions.MidlineLeft;
            playerIdentityText.fontStyle = FontStyles.Bold;
            // Two lines before an ellipsis: the roster's two-word AI names wrap
            // cleanly on a narrow sidebar and stay on one line on a wide one.
            playerIdentityText.textWrappingMode = TextWrappingModes.Normal;
            playerIdentityText.maxVisibleLines = 2;
            TMPOverflowUtility.SetSafeEllipsis(playerIdentityText);
            playerIdentityText.enableAutoSizing = true;
            playerIdentityText.fontSizeMax = NameFontSize;
            playerIdentityText.fontSizeMin = UIStyleTokens.Typography.MicroMinimum;
            playerIdentityText.raycastTarget = false;

            var rankObject = new GameObject("UI_PlayerRank", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline), typeof(LayoutElement));
            rankObject.transform.SetParent(moldIconImage.transform, false);
            var rankRect = rankObject.GetComponent<RectTransform>();
            rankRect.anchorMin = new Vector2(0f, 1f);
            rankRect.anchorMax = new Vector2(0f, 1f);
            rankRect.pivot = new Vector2(0f, 1f);
            rankRect.anchoredPosition = new Vector2(2f, -2f);
            rankRect.sizeDelta = new Vector2(RankBadgeWidth, RankBadgeHeight);
            rankObject.GetComponent<LayoutElement>().ignoreLayout = true;

            var rankBackground = rankObject.GetComponent<Image>();
            rankBackground.color = UIStyleTokens.Surface.PanelElevated;
            rankBackground.raycastTarget = false;
            var rankOutline = rankObject.GetComponent<Outline>();
            rankOutline.effectColor = UIStyleTokens.WithAlpha(UIStyleTokens.Text.Primary, 0.35f);
            rankOutline.effectDistance = new Vector2(1f, -1f);

            var rankTextObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            rankTextObject.transform.SetParent(rankObject.transform, false);
            var rankTextRect = rankTextObject.GetComponent<RectTransform>();
            rankTextRect.anchorMin = Vector2.zero;
            rankTextRect.anchorMax = Vector2.one;
            rankTextRect.offsetMin = Vector2.zero;
            rankTextRect.offsetMax = Vector2.zero;

            rankBadgeText = rankTextObject.GetComponent<TextMeshProUGUI>();
            rankBadgeText.font = playerIdentityText.font;
            rankBadgeText.fontSize = UIStyleTokens.Typography.MicroMinimum;
            rankBadgeText.color = UIStyleTokens.Text.Primary;
            rankBadgeText.alignment = TextAlignmentOptions.Center;
            rankBadgeText.fontStyle = FontStyles.Bold;
            rankBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
            rankBadgeText.raycastTarget = false;
            rankBadgeRoot = rankObject;
        }

        public void SetPlayerIdentity(string playerName)
        {
            if (playerIdentityText != null)
            {
                playerIdentityText.text = string.IsNullOrWhiteSpace(playerName) ? $"Player {PlayerId + 1}" : playerName;
            }
        }

        public void SetRank(int rank)
        {
            rank = Mathf.Max(1, rank);
            bool rankChanged = currentRank > 0 && currentRank != rank;
            currentRank = rank;

            if (rankBadgeText != null)
            {
                rankBadgeText.text = $"#{rank}";
            }

            if (rankChanged && rankBadgeRoot != null && gameObject.activeInHierarchy)
            {
                if (rankPulseCoroutine != null)
                {
                    StopCoroutine(rankPulseCoroutine);
                }
                rankPulseCoroutine = StartCoroutine(PulseRankBadge());
            }
        }

        private System.Collections.IEnumerator PulseRankBadge()
        {
            const float duration = 0.28f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float pulse = Mathf.Sin((elapsed / duration) * Mathf.PI);
                float scale = 1f + (pulse * 0.12f);
                rankBadgeRoot.transform.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            if (rankBadgeRoot != null)
            {
                rankBadgeRoot.transform.localScale = Vector3.one;
            }
            rankPulseCoroutine = null;
        }

        public void SetPerspectivePlayer(bool isPerspectivePlayer)
        {
            if (rowBackground != null)
            {
                rowBackground.color = isPerspectivePlayer
                    ? UIStyleTokens.Surface.PanelSelected
                    : InactiveRowBackground;
            }

            if (leftAccentStrip != null)
            {
                leftAccentStrip.gameObject.SetActive(isPerspectivePlayer);
            }

            if (youBadgeRoot != null)
            {
                youBadgeRoot.SetActive(isPerspectivePlayer);
            }
        }

        /// <summary>
        /// Sets the mold icon sprite.
        /// </summary>
        public void SetIcon(Sprite sprite)
        {
            if (moldIconImage != null)
                moldIconImage.sprite = sprite;
        }

        public void SetCounts(int living, int dead, int toxins)
        {
            if (livingCellsText != null)
                livingCellsText.text = FormatCount(living); // No label, just the number
            if (deadCellsText != null)
                deadCellsText.text = FormatCount(dead);     // No label, just the number
            if (toxinCellsText != null)
                toxinCellsText.text = FormatCount(toxins);
        }

        private static string FormatCount(int value)
        {
            return value.ToString("N0", CultureInfo.CurrentCulture);
        }


        /// <summary>
        /// Call this after instantiating the row to wire up hover highlighting!
        /// </summary>
        public void SetHoverHighlight(int playerId, FungusToast.Unity.Grid.GridVisualizer gridVisualizer)
        {
            if (moldIconImage == null)
                return;

            hoverHandler = PlayerMoldIconHoverHandler.Attach(moldIconImage.gameObject, playerId, gridVisualizer);

            // The icon's only inspection surface is the player inspector: hover previews it,
            // click pins it. It deliberately does not also get a TooltipTrigger, because the
            // shared tooltip is text-only and cannot host the trait icons, and having both
            // meant hovering one row stacked the tooltip over a panel pinned on another.
            var board = GameManager.Instance?.Board;
            var player = board?.Players?.Find(p => p.PlayerId == playerId);
            if (player != null)
            {
                var launcher = moldIconImage.GetComponent<PlayerInspectorLauncher>();
                if (launcher == null)
                    launcher = moldIconImage.gameObject.AddComponent<PlayerInspectorLauncher>();
                launcher.Initialize(player);
            }
        }

    }
}
