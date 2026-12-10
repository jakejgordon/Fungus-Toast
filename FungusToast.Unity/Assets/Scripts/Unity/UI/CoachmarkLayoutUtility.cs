using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FungusToast.Unity.UI.MutationTree;
using FungusToast.Unity.UI.Onboarding;

namespace FungusToast.Unity.UI
{
    /// <summary>Where a coachmark card sits in its canvas's draw order.</summary>
    internal enum CoachmarkLayer
    {
        /// <summary>
        /// Teaches the board or the always-on HUD. Drawn just beneath the mutation tree, so the
        /// tree - and every panel layered above it (results screen, selection prompt, pause
        /// menu, draft) - covers the card instead of the card covering them.
        /// </summary>
        Hud,

        /// <summary>
        /// Teaches a control that is itself drawn over the HUD (the tree's point buttons, the
        /// draft, the placement prompt). Drawn on top of everything in its canvas.
        /// </summary>
        Overlay,
    }

    /// <summary>Tags a <see cref="CoachmarkLayer.Hud"/> card so a drag keeps it in that layer.</summary>
    internal sealed class HudLayerCoachmark : MonoBehaviour
    {
    }

    internal static class CoachmarkLayoutUtility
    {
        internal static readonly Vector2 DefaultScreenPadding = new Vector2(8f, 8f);

        // Dismiss control shared by every onboarding coachmark. Sized up 30% from the
        // original 34px square so the X is an easy click target.
        internal const float CloseButtonSize = 44f;
        internal const float CloseButtonFontSize = 26f;
        internal const float CloseButtonInset = 8f;
        // Title text stops short of the close button; body text starts below it.
        internal const float TitleRightInset = CloseButtonInset + CloseButtonSize + 10f;
        internal const float BodyTopInset = CloseButtonInset + CloseButtonSize + 2f;

        // Drag grip: a 2x3 dot cluster leading the title row, the same "this moves" glyph
        // as a desktop toolbar or kanban card. Drawn from tinted Images so it needs no font
        // support and stays on-palette.
        internal const float ContentInset = 14f;
        internal const float GripDotSize = 3f;
        internal const float GripDotGap = 3f;
        internal const int GripColumns = 2;
        internal const int GripRows = 3;
        internal const float GripWidth = (GripColumns * GripDotSize) + ((GripColumns - 1) * GripDotGap);
        internal const float GripHeight = (GripRows * GripDotSize) + ((GripRows - 1) * GripDotGap);
        internal const float GripToTitleGap = 8f;
        // Title text starts after the grip.
        internal const float TitleLeftInset = ContentInset + GripWidth + GripToTitleGap;
        internal const float TitleTopInset = 12f;
        internal const float TitleHeight = 36f;
        internal const float TitleMinFontScale = 0.8f;
        // The body's last line sits a little further from the bottom edge than the text does
        // from the sides; an equal inset reads as cramped under a paragraph.
        internal const float BodyBottomExtraInset = 6f;

        // HUD cards built so far, so a hold can reach every one of them. Destroyed cards are
        // pruned when the hold changes.
        private static readonly System.Collections.Generic.List<CoachmarkCard> hudCards = new System.Collections.Generic.List<CoachmarkCard>();
        private static object hudHoldOwner;

        // Every card built so far, and the HUD cards waiting for the screen to clear, oldest first.
        // Only one teaching card is on screen at a time (UX audit 2026-12-09, A05): a HUD card shown
        // while another card is up waits here and appears when that one closes. Overlay cards teach
        // the task in front of the player (the open tree, the draft), so they never wait.
        private static readonly System.Collections.Generic.List<CoachmarkCard> allCards = new System.Collections.Generic.List<CoachmarkCard>();
        private static readonly System.Collections.Generic.List<CoachmarkCard> queuedCards = new System.Collections.Generic.List<CoachmarkCard>();

        /// <summary>Gap kept between a board-placed coachmark and the colony it must not cover.</summary>
        internal const float ColonyClearanceMargin = 48f;

        /// <summary>True while a modal task (the draft) has taken the HUD cards off screen.</summary>
        internal static bool AreHudCoachmarksHeld => hudHoldOwner != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetHudHold()
        {
            hudCards.Clear();
            hudHoldOwner = null;
            allCards.Clear();
            queuedCards.Clear();
        }

        private static bool IsAnotherCardOnScreen(CoachmarkCard except)
        {
            allCards.RemoveAll(card => card.Root == null);
            foreach (var card in allCards)
            {
                if (!ReferenceEquals(card, except) && card.IsOnScreen)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Shows the oldest waiting HUD card once nothing else is on screen.</summary>
        private static void RevealNextQueuedCard()
        {
            queuedCards.RemoveAll(card => card.Root == null);
            if (queuedCards.Count == 0 || AreHudCoachmarksHeld || IsAnotherCardOnScreen(null))
            {
                return;
            }

            CoachmarkCard next = queuedCards[0];
            queuedCards.RemoveAt(0);
            next.RevealFromQueue();
        }

        /// <summary>
        /// Nudges a placed card up or down (whichever is shorter and stays on screen) so it does
        /// not cover <paramref name="screenRect"/>, typically the player's own colony. A card that
        /// already clears the rect, or that cannot clear it vertically, stays where it is.
        /// </summary>
        internal static void KeepClearOfScreenRect(RectTransform coachmarkRect, Rect screenRect, float margin)
        {
            if (coachmarkRect == null || coachmarkRect.parent is not RectTransform boundsRect)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            Canvas canvas = coachmarkRect.GetComponentInParent<Canvas>();
            Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            float scale = canvas != null ? Mathf.Max(0.0001f, canvas.rootCanvas.scaleFactor) : 1f;

            Vector3[] corners = new Vector3[4];
            coachmarkRect.GetWorldCorners(corners);
            Vector2 cardMin = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[0]);
            Vector2 cardMax = RectTransformUtility.WorldToScreenPoint(uiCamera, corners[2]);
            float screenMargin = margin * scale;
            Rect avoid = Rect.MinMaxRect(
                screenRect.xMin - screenMargin,
                screenRect.yMin - screenMargin,
                screenRect.xMax + screenMargin,
                screenRect.yMax + screenMargin);

            bool overlaps = cardMin.x < avoid.xMax && cardMax.x > avoid.xMin
                && cardMin.y < avoid.yMax && cardMax.y > avoid.yMin;
            if (!overlaps)
            {
                return;
            }

            float moveUp = avoid.yMax - cardMin.y;
            float moveDown = cardMax.y - avoid.yMin;
            bool canMoveUp = cardMax.y + moveUp <= Screen.height;
            bool canMoveDown = cardMin.y - moveDown >= 0f;
            float delta;
            if (canMoveUp && (!canMoveDown || moveUp <= moveDown))
            {
                delta = moveUp;
            }
            else if (canMoveDown)
            {
                delta = -moveDown;
            }
            else
            {
                return;
            }

            SetAnchoredPositionClamped(
                coachmarkRect,
                boundsRect,
                coachmarkRect.anchoredPosition + new Vector2(0f, delta / scale),
                DefaultScreenPadding);
        }

        /// <summary>
        /// Takes every <see cref="CoachmarkLayer.Hud"/> card off screen while a modal task owns
        /// the player's attention, so only the task and its own teaching card are asking for it.
        /// Held cards are not dismissed: <see cref="ReleaseHudCoachmarks"/> brings back the ones
        /// still unread, and a card a host shows during the hold waits for the release.
        /// Overlay cards are unaffected - they teach the task itself.
        /// </summary>
        internal static void HoldHudCoachmarks(object owner)
        {
            if (owner == null || hudHoldOwner != null)
            {
                return;
            }

            hudHoldOwner = owner;
            hudCards.RemoveAll(card => card.Root == null);
            foreach (var card in hudCards)
            {
                card.Hold();
            }
        }

        /// <summary>
        /// Ends a hold taken by <paramref name="owner"/>; a no-op for anyone else. With
        /// <paramref name="reveal"/> false the held cards stay hidden (a scene teardown), and
        /// their hosts see them as closed.
        /// </summary>
        internal static void ReleaseHudCoachmarks(object owner, bool reveal = true)
        {
            if (owner == null || !ReferenceEquals(hudHoldOwner, owner))
            {
                return;
            }

            hudHoldOwner = null;
            hudCards.RemoveAll(card => card.Root == null);
            foreach (var card in hudCards)
            {
                card.Release(reveal);
            }

            if (reveal)
            {
                RevealNextQueuedCard();
            }
        }

        internal static void PlayAttention(RectTransform coachmarkRect)
        {
            if (coachmarkRect == null)
            {
                return;
            }

            var effect = coachmarkRect.GetComponent<CoachmarkAttentionEffect>();
            if (effect == null)
            {
                effect = coachmarkRect.gameObject.AddComponent<CoachmarkAttentionEffect>();
            }

            effect.Play();
        }

        /// <summary>
        /// Raises a coachmark to the top of its layer: the end of its parent's children for an
        /// overlay card, or just beneath the mutation tree for a HUD card. Falls back to the end
        /// when the tree is not a sibling (a card parented somewhere else).
        /// </summary>
        internal static void BringToFront(RectTransform coachmarkRect)
        {
            if (coachmarkRect == null)
            {
                return;
            }

            Transform ceiling = coachmarkRect.GetComponent<HudLayerCoachmark>() != null
                ? FindHudLayerCeiling(coachmarkRect.parent)
                : null;
            if (ceiling == null)
            {
                coachmarkRect.SetAsLastSibling();
                return;
            }

            // Moving a card that is already below the tree shifts the tree down one slot.
            int ceilingIndex = ceiling.GetSiblingIndex();
            coachmarkRect.SetSiblingIndex(coachmarkRect.GetSiblingIndex() < ceilingIndex ? ceilingIndex - 1 : ceilingIndex);
        }

        private static Transform FindHudLayerCeiling(Transform parent)
        {
            if (parent == null)
            {
                return null;
            }

            for (int childIndex = 0; childIndex < parent.childCount; childIndex++)
            {
                Transform child = parent.GetChild(childIndex);
                if (child.GetComponent<UI_MutationTreePanelMarker>() != null)
                {
                    return child;
                }
            }

            return null;
        }

        internal static void PrepareAttentionEntrance(RectTransform coachmarkRect)
        {
            if (coachmarkRect == null)
            {
                return;
            }

            var effect = coachmarkRect.GetComponent<CoachmarkAttentionEffect>();
            if (effect == null)
            {
                effect = coachmarkRect.gameObject.AddComponent<CoachmarkAttentionEffect>();
            }

            effect.PrepareEntrance();
        }

        /// <summary>
        /// The pieces of a runtime-built coachmark card that a host needs to drive it.
        /// </summary>
        internal sealed class CoachmarkCard
        {
            public RectTransform Root;
            public CanvasGroup CanvasGroup;
            public TextMeshProUGUI Title;
            public TextMeshProUGUI Body;
            public Button CloseButton;
            public DraggableCard Draggable;

            internal bool IsHudLayer;
            // Showing, but kept off screen by a HUD hold until it is released.
            private bool isHeld;
            // Showing, but waiting off screen for another card to close first.
            private bool isQueued;

            /// <summary>Actually on screen now: not held, not waiting in the queue.</summary>
            internal bool IsOnScreen => Root != null && !isHeld && !isQueued && Root.gameObject.activeInHierarchy;

            // Vertical space above and below the body, recorded by BuildCard so Show can size
            // the card to its copy.
            internal float BodyTopSpace;
            internal float BodyBottomSpace;
            internal float BodySideSpace;

            /// <summary>
            /// Whether the card is up as far as its host is concerned. A card held off screen by
            /// a HUD hold still counts, so hosts neither re-show it nor treat it as dismissed.
            /// </summary>
            public bool IsVisible => Root != null && CanvasGroup != null
                && (isHeld || isQueued || (Root.gameObject.activeSelf && CanvasGroup.alpha > 0f));

            /// <summary>
            /// Like <see cref="IsVisible"/>, but also true during the entrance, before the card
            /// has faded in.
            /// </summary>
            public bool IsShowing => Root != null && (isHeld || isQueued || Root.gameObject.activeSelf);

            public void Show(NewPlayerTooltipDefinition definition)
            {
                if (definition == null || Root == null || CanvasGroup == null)
                {
                    return;
                }

                Title.text = definition.Title;
                Body.text = definition.Body;
                FitHeightToBody();
                Draggable?.ResetMoved();
                if (IsHudLayer && AreHudCoachmarksHeld)
                {
                    isHeld = true;
                    return;
                }

                if (isQueued)
                {
                    return;
                }

                if (IsHudLayer && !IsOnScreen && IsAnotherCardOnScreen(this))
                {
                    isQueued = true;
                    queuedCards.Add(this);
                    return;
                }

                Reveal();
            }

            internal void RevealFromQueue()
            {
                if (!isQueued || Root == null)
                {
                    return;
                }

                isQueued = false;
                Reveal();
            }

            /// <summary>Plays the card's entrance and makes it interactive.</summary>
            private void Reveal()
            {
                PrepareAttentionEntrance(Root);
                Root.gameObject.SetActive(true);
                BringToFront(Root);
                CanvasGroup.blocksRaycasts = true;
                CanvasGroup.interactable = true;
                PlayAttention(Root);
            }

            /// <summary>
            /// Sizes the card to its body copy so every card keeps the same bottom margin,
            /// whatever height its host authored. Hosts place the card after Show, so they
            /// see the fitted size.
            /// </summary>
            private void FitHeightToBody()
            {
                if (Root == null || Body == null)
                {
                    return;
                }

                float bodyWidth = Mathf.Max(1f, Root.sizeDelta.x - (2f * BodySideSpace));
                float bodyHeight = Body.GetPreferredValues(Body.text, bodyWidth, 0f).y;
                Root.sizeDelta = new Vector2(Root.sizeDelta.x, BodyTopSpace + bodyHeight + BodyBottomSpace);
            }

            internal void Hold()
            {
                if (isHeld || Root == null || !Root.gameObject.activeSelf)
                {
                    return;
                }

                isHeld = true;
                CanvasGroup.blocksRaycasts = false;
                CanvasGroup.interactable = false;
                Root.gameObject.SetActive(false);
            }

            /// <summary>
            /// Brings a held card back with its entrance, where the player left it: a card the
            /// player dragged keeps its spot, and the host placed an undragged one when shown.
            /// </summary>
            internal void Release(bool reveal)
            {
                if (!isHeld || Root == null)
                {
                    return;
                }

                isHeld = false;
                if (reveal)
                {
                    Reveal();
                }
            }

            public void HideImmediate()
            {
                bool wasOnScreen = IsOnScreen;
                isHeld = false;
                if (isQueued)
                {
                    isQueued = false;
                    queuedCards.Remove(this);
                }

                if (CanvasGroup != null)
                {
                    CanvasGroup.alpha = 0f;
                    CanvasGroup.blocksRaycasts = false;
                    CanvasGroup.interactable = false;
                }

                if (Root != null)
                {
                    Root.gameObject.SetActive(false);
                }

                if (wasOnScreen)
                {
                    RevealNextQueuedCard();
                }
            }
        }

        /// <summary>
        /// Builds the standard onboarding coachmark card (tinted panel, drag grip, bold title,
        /// wrapped body, X close button) under <paramref name="parent"/>, hidden and draggable
        /// within that parent. The default pivot is top-left so <see cref="TryPlaceAtWorldPoint"/>
        /// can drop it below an anchor control; hosts that place the card by another corner pass
        /// <paramref name="pivot"/>. A card set in larger type passes a taller
        /// <paramref name="titleRowHeight"/> and a roomier <paramref name="contentInset"/>.
        /// Cards default to <see cref="CoachmarkLayer.Hud"/>; one that points at a control
        /// drawn over the HUD passes <see cref="CoachmarkLayer.Overlay"/>.
        /// </summary>
        internal static CoachmarkCard BuildCard(
            string name,
            Transform parent,
            Vector2 size,
            Action onDismissed,
            float titleFontSize = 22f,
            float bodyFontSize = 17f,
            Vector2? pivot = null,
            float titleRowHeight = TitleHeight,
            float contentInset = ContentInset,
            CoachmarkLayer layer = CoachmarkLayer.Hud)
        {
            var card = new CoachmarkCard();
            float titleLeftInset = contentInset + GripWidth + GripToTitleGap;
            float bodyTopInset = Mathf.Max(BodyTopInset, TitleTopInset + titleRowHeight + 6f);
            float bodyBottomInset = contentInset + BodyBottomExtraInset;
            card.BodyTopSpace = bodyTopInset;
            card.BodyBottomSpace = bodyBottomInset;
            card.BodySideSpace = contentInset;

            var rootObject = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Outline));
            rootObject.transform.SetParent(parent, false);
            allCards.Add(card);
            if (layer == CoachmarkLayer.Hud)
            {
                rootObject.AddComponent<HudLayerCoachmark>();
                card.IsHudLayer = true;
                hudCards.Add(card);
            }

            card.Root = rootObject.GetComponent<RectTransform>();
            card.Root.anchorMin = new Vector2(0.5f, 0.5f);
            card.Root.anchorMax = new Vector2(0.5f, 0.5f);
            card.Root.pivot = pivot ?? new Vector2(0f, 1f);
            card.Root.anchoredPosition = Vector2.zero;
            card.Root.sizeDelta = size;

            card.CanvasGroup = rootObject.GetComponent<CanvasGroup>();
            card.CanvasGroup.alpha = 0f;
            card.CanvasGroup.blocksRaycasts = false;
            card.CanvasGroup.interactable = false;

            var background = rootObject.GetComponent<Image>();
            var backgroundColor = Color.Lerp(UIStyleTokens.Surface.PanelSecondary, UIStyleTokens.State.Info, 0.16f);
            backgroundColor.a = 0.98f;
            background.color = backgroundColor;
            background.raycastTarget = true;

            var outline = rootObject.GetComponent<Outline>();
            outline.effectColor = UIStyleTokens.WithAlpha(UIStyleTokens.State.Focus, UIStyleTokens.Alpha.FocusOutline);
            outline.effectDistance = new Vector2(1f, -1f);

            AddGrip(card.Root, contentInset, TitleTopInset, titleRowHeight);

            var titleObject = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObject.transform.SetParent(rootObject.transform, false);
            var titleRect = titleObject.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.offsetMin = new Vector2(titleLeftInset, -(TitleTopInset + titleRowHeight));
            titleRect.offsetMax = new Vector2(-TitleRightInset, -TitleTopInset);

            card.Title = titleObject.GetComponent<TextMeshProUGUI>();
            card.Title.text = string.Empty;
            card.Title.color = UIStyleTokens.Text.Primary;
            card.Title.fontStyle = FontStyles.Bold;
            card.Title.fontSize = titleFontSize;
            card.Title.alignment = TextAlignmentOptions.Left;
            card.Title.textWrappingMode = TextWrappingModes.NoWrap;
            // A title a little too long for its row shrinks to fit rather than losing its
            // last letters; truncation only kicks in past the floor.
            card.Title.enableAutoSizing = true;
            card.Title.fontSizeMax = titleFontSize;
            card.Title.fontSizeMin = titleFontSize * TitleMinFontScale;
            TMPOverflowUtility.SetSafeEllipsis(card.Title);
            card.Title.raycastTarget = false;

            var bodyObject = new GameObject("Body", typeof(RectTransform), typeof(TextMeshProUGUI));
            bodyObject.transform.SetParent(rootObject.transform, false);
            var bodyRect = bodyObject.GetComponent<RectTransform>();
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.offsetMin = new Vector2(contentInset, bodyBottomInset);
            bodyRect.offsetMax = new Vector2(-contentInset, -bodyTopInset);

            card.Body = bodyObject.GetComponent<TextMeshProUGUI>();
            card.Body.color = UIStyleTokens.Text.Primary;
            card.Body.fontSize = bodyFontSize;
            card.Body.alignment = TextAlignmentOptions.TopLeft;
            card.Body.textWrappingMode = TextWrappingModes.Normal;
            card.Body.overflowMode = TextOverflowModes.Overflow;
            card.Body.raycastTarget = false;

            var closeObject = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
            closeObject.transform.SetParent(rootObject.transform, false);
            var closeRect = closeObject.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(1f, 1f);
            closeRect.sizeDelta = new Vector2(CloseButtonSize, CloseButtonSize);
            closeRect.anchoredPosition = new Vector2(-CloseButtonInset, -CloseButtonInset);
            closeObject.GetComponent<Image>().color = UIStyleTokens.Surface.PanelElevated;

            card.CloseButton = closeObject.GetComponent<Button>();
            UIStyleTokens.Button.ApplyStyle(card.CloseButton);
            card.CloseButton.onClick.RemoveAllListeners();
            if (onDismissed != null)
            {
                card.CloseButton.onClick.AddListener(() => onDismissed());
            }

            var closeLabelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            closeLabelObject.transform.SetParent(closeObject.transform, false);
            var closeLabelRect = closeLabelObject.GetComponent<RectTransform>();
            closeLabelRect.anchorMin = Vector2.zero;
            closeLabelRect.anchorMax = Vector2.one;
            closeLabelRect.offsetMin = Vector2.zero;
            closeLabelRect.offsetMax = Vector2.zero;

            var closeLabel = closeLabelObject.GetComponent<TextMeshProUGUI>();
            closeLabel.text = "X";
            closeLabel.color = UIStyleTokens.Text.Primary;
            closeLabel.fontStyle = FontStyles.Bold;
            closeLabel.fontSize = CloseButtonFontSize;
            closeLabel.alignment = TextAlignmentOptions.Center;
            closeLabel.raycastTarget = false;

            if (TMP_Settings.defaultFontAsset != null)
            {
                card.Title.font = TMP_Settings.defaultFontAsset;
                card.Body.font = TMP_Settings.defaultFontAsset;
                closeLabel.font = TMP_Settings.defaultFontAsset;
            }

            card.Draggable = MakeDraggable(card.Root);

            rootObject.SetActive(false);
            return card;
        }

        /// <summary>
        /// Adds the drag grip to the leading edge of a card's title row, vertically centred
        /// on the title. Callers lay the title out from <paramref name="leftInset"/> +
        /// <see cref="GripWidth"/> + <see cref="GripToTitleGap"/> (<see cref="TitleLeftInset"/>
        /// for the defaults).
        /// </summary>
        internal static void AddGrip(
            RectTransform cardRoot,
            float leftInset = ContentInset,
            float titleTopInset = TitleTopInset,
            float titleHeight = TitleHeight)
        {
            var gripObject = new GameObject("Grip", typeof(RectTransform));
            gripObject.transform.SetParent(cardRoot, false);
            var gripRect = gripObject.GetComponent<RectTransform>();
            gripRect.anchorMin = new Vector2(0f, 1f);
            gripRect.anchorMax = new Vector2(0f, 1f);
            gripRect.pivot = new Vector2(0f, 1f);
            gripRect.sizeDelta = new Vector2(GripWidth, GripHeight);
            float titleCentre = titleTopInset + (titleHeight * 0.5f);
            gripRect.anchoredPosition = new Vector2(leftInset, -(titleCentre - (GripHeight * 0.5f)));

            for (int row = 0; row < GripRows; row++)
            {
                for (int column = 0; column < GripColumns; column++)
                {
                    var dotObject = new GameObject("Dot", typeof(RectTransform), typeof(Image));
                    dotObject.transform.SetParent(gripObject.transform, false);
                    var dotRect = dotObject.GetComponent<RectTransform>();
                    dotRect.anchorMin = new Vector2(0f, 1f);
                    dotRect.anchorMax = new Vector2(0f, 1f);
                    dotRect.pivot = new Vector2(0f, 1f);
                    dotRect.sizeDelta = new Vector2(GripDotSize, GripDotSize);
                    dotRect.anchoredPosition = new Vector2(
                        column * (GripDotSize + GripDotGap),
                        -row * (GripDotSize + GripDotGap));

                    var dotImage = dotObject.GetComponent<Image>();
                    dotImage.color = UIStyleTokens.Text.Muted;
                    dotImage.raycastTarget = false;
                }
            }
        }

        /// <summary>
        /// Makes a floating card draggable within <paramref name="bounds"/> (its parent when
        /// null). The card root must be a raycast target so the drag has a surface to start on.
        /// </summary>
        internal static DraggableCard MakeDraggable(RectTransform cardRoot, RectTransform bounds = null, Vector2? padding = null)
        {
            var draggable = cardRoot.GetComponent<DraggableCard>();
            if (draggable == null)
            {
                draggable = cardRoot.gameObject.AddComponent<DraggableCard>();
            }

            draggable.Configure(bounds, padding);
            return draggable;
        }

        internal static bool TryPlaceAtWorldPoint(
            RectTransform coachmarkRect,
            RectTransform boundsRect,
            Canvas canvas,
            Vector3 worldPoint,
            Vector2 offset,
            Vector2 padding)
        {
            if (coachmarkRect == null || boundsRect == null || canvas == null)
            {
                return false;
            }

            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(uiCamera, worldPoint);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boundsRect, screenPoint, uiCamera, out Vector2 localPoint))
            {
                return false;
            }

            Vector2 desiredAnchoredPosition = LocalPointToAnchoredPosition(coachmarkRect, boundsRect, localPoint) + offset;
            SetAnchoredPositionClamped(coachmarkRect, boundsRect, desiredAnchoredPosition, padding);
            return true;
        }

        internal static void SetAnchoredPositionClamped(
            RectTransform coachmarkRect,
            RectTransform boundsRect,
            Vector2 desiredAnchoredPosition,
            Vector2 padding)
        {
            if (coachmarkRect == null || boundsRect == null)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(coachmarkRect);
            coachmarkRect.anchoredPosition = ClampAnchoredPosition(coachmarkRect, boundsRect, desiredAnchoredPosition, padding);
        }

        internal static Vector2 LocalPointToAnchoredPosition(RectTransform coachmarkRect, RectTransform boundsRect, Vector2 localPoint)
        {
            return localPoint - GetAnchorReference(coachmarkRect, boundsRect);
        }

        internal static Vector2 ClampAnchoredPosition(
            RectTransform coachmarkRect,
            RectTransform boundsRect,
            Vector2 desiredAnchoredPosition,
            Vector2 padding)
        {
            Rect bounds = boundsRect.rect;
            Vector2 safePadding = new Vector2(Mathf.Max(0f, padding.x), Mathf.Max(0f, padding.y));
            Vector2 size = coachmarkRect.rect.size;
            Vector2 pivot = coachmarkRect.pivot;
            Vector2 anchorReference = GetAnchorReference(coachmarkRect, boundsRect);

            float desiredPivotX = anchorReference.x + desiredAnchoredPosition.x;
            float desiredPivotY = anchorReference.y + desiredAnchoredPosition.y;

            float minPivotX = bounds.xMin + safePadding.x + (pivot.x * size.x);
            float maxPivotX = bounds.xMax - safePadding.x - ((1f - pivot.x) * size.x);
            float minPivotY = bounds.yMin + safePadding.y + (pivot.y * size.y);
            float maxPivotY = bounds.yMax - safePadding.y - ((1f - pivot.y) * size.y);

            float clampedPivotX = ClampOrCenter(desiredPivotX, minPivotX, maxPivotX);
            float clampedPivotY = ClampOrCenter(desiredPivotY, minPivotY, maxPivotY);

            return new Vector2(clampedPivotX - anchorReference.x, clampedPivotY - anchorReference.y);
        }

        private static Vector2 GetAnchorReference(RectTransform coachmarkRect, RectTransform boundsRect)
        {
            Rect bounds = boundsRect.rect;
            Vector2 anchor = coachmarkRect.anchorMin;
            if ((coachmarkRect.anchorMax - coachmarkRect.anchorMin).sqrMagnitude > 0.0001f)
            {
                Vector2 anchorMin = coachmarkRect.anchorMin;
                Vector2 anchorMax = coachmarkRect.anchorMax;
                Vector2 pivot = coachmarkRect.pivot;
                anchor = new Vector2(
                    Mathf.Lerp(anchorMin.x, anchorMax.x, pivot.x),
                    Mathf.Lerp(anchorMin.y, anchorMax.y, pivot.y));
            }

            return new Vector2(
                bounds.xMin + (bounds.width * anchor.x),
                bounds.yMin + (bounds.height * anchor.y));
        }

        private static float ClampOrCenter(float value, float min, float max)
        {
            return max >= min ? Mathf.Clamp(value, min, max) : (min + max) * 0.5f;
        }
    }

    /// <summary>
    /// Gives every onboarding coachmark the same finite entrance emphasis without
    /// drawing attention toward its dismiss control or blocking the surrounding UI.
    /// </summary>
    internal sealed class CoachmarkAttentionEffect : MonoBehaviour
    {
        private RectTransform coachmarkRect;
        private CanvasGroup canvasGroup;
        private Outline outline;
        private RectTransform backdropRect;
        private Image backdropImage;
        private Coroutine animationCoroutine;
        private Vector3 restingScale;
        private Color restingOutlineColor;
        private Vector2 restingOutlineDistance;
        private float backdropStartAlpha;
        private bool hasCapturedRestingVisuals;
        private bool isEntrancePrepared;

        internal void Play()
        {
            ResolveComponents();
            if (coachmarkRect == null || canvasGroup == null || outline == null)
            {
                return;
            }

            if (animationCoroutine != null)
            {
                StopCoroutine(animationCoroutine);
            }

            if (!isEntrancePrepared)
            {
                PrepareEntrance();
            }

            EnsureBackdrop();
            animationCoroutine = StartCoroutine(PlayAttentionAnimation());
            isEntrancePrepared = false;
        }

        /// <summary>
        /// Ends the entrance/pulse animation early, leaving the card at rest with the
        /// backdrop settled. A drag calls this so it owns scale and outline outright.
        /// </summary>
        internal void Settle()
        {
            if (animationCoroutine == null)
            {
                return;
            }

            StopCoroutine(animationCoroutine);
            animationCoroutine = null;
            RestoreCoachmarkVisuals();
            SetBackdropAlpha(UIEffectConstants.CoachmarkBackdropAlpha);
        }

        internal void PrepareEntrance()
        {
            ResolveComponents();
            if (coachmarkRect == null || canvasGroup == null || outline == null)
            {
                return;
            }

            RestoreCoachmarkVisuals();
            canvasGroup.alpha = 0f;
            coachmarkRect.localScale = restingScale * UIEffectConstants.CoachmarkEntranceStartScale;
            isEntrancePrepared = true;
        }

        private void ResolveComponents()
        {
            coachmarkRect ??= GetComponent<RectTransform>();
            canvasGroup ??= GetComponent<CanvasGroup>();
            outline ??= GetComponent<Outline>();

            if (!hasCapturedRestingVisuals && coachmarkRect != null && outline != null)
            {
                restingScale = coachmarkRect.localScale;
                restingOutlineColor = outline.effectColor;
                restingOutlineDistance = outline.effectDistance * UIEffectConstants.CoachmarkBorderWidthMultiplier;
                hasCapturedRestingVisuals = true;
            }
        }

        private void EnsureBackdrop()
        {
            if (coachmarkRect == null || coachmarkRect.parent == null)
            {
                return;
            }

            if (backdropRect == null)
            {
                Transform existingBackdrop = coachmarkRect.parent.Find("CoachmarkAttentionBackdrop");
                GameObject backdropObject = existingBackdrop != null
                    ? existingBackdrop.gameObject
                    : new GameObject("CoachmarkAttentionBackdrop", typeof(RectTransform), typeof(Image));

                if (existingBackdrop == null)
                {
                    backdropObject.layer = gameObject.layer;
                    backdropObject.transform.SetParent(coachmarkRect.parent, false);
                }

                backdropRect = backdropObject.GetComponent<RectTransform>();
                backdropRect.anchorMin = Vector2.zero;
                backdropRect.anchorMax = Vector2.one;
                backdropRect.offsetMin = Vector2.zero;
                backdropRect.offsetMax = Vector2.zero;

                backdropImage = backdropObject.GetComponent<Image>();
                backdropImage.raycastTarget = false;
            }

            int firstCoachmarkSiblingIndex = coachmarkRect.GetSiblingIndex();
            for (int childIndex = 0; childIndex < coachmarkRect.parent.childCount; childIndex++)
            {
                Transform sibling = coachmarkRect.parent.GetChild(childIndex);
                var siblingEffect = sibling.GetComponent<CoachmarkAttentionEffect>();
                if (siblingEffect != null && siblingEffect.isActiveAndEnabled)
                {
                    firstCoachmarkSiblingIndex = Mathf.Min(firstCoachmarkSiblingIndex, sibling.GetSiblingIndex());
                }
            }

            backdropStartAlpha = backdropRect.gameObject.activeSelf && backdropImage != null
                ? backdropImage.color.a
                : 0f;
            // Directly beneath the lowest card. A backdrop that already sits below it vacates a
            // slot when moved, so it lands one index lower than one moving down from above.
            int backdropIndex = backdropRect.GetSiblingIndex();
            backdropRect.SetSiblingIndex(backdropIndex < firstCoachmarkSiblingIndex
                ? firstCoachmarkSiblingIndex - 1
                : firstCoachmarkSiblingIndex);
            backdropRect.gameObject.SetActive(true);
            SetBackdropAlpha(backdropStartAlpha);
        }

        private IEnumerator PlayAttentionAnimation()
        {
            float entranceDuration = Mathf.Max(0.01f, UIEffectConstants.CoachmarkEntranceDurationSeconds);
            float entranceElapsed = 0f;
            Vector3 entranceScale = restingScale * UIEffectConstants.CoachmarkEntranceStartScale;

            canvasGroup.alpha = 0f;
            coachmarkRect.localScale = entranceScale;

            yield return new WaitForSecondsRealtime(UIEffectConstants.CoachmarkEntranceDelaySeconds);

            while (entranceElapsed < entranceDuration)
            {
                float progress = Mathf.Clamp01(entranceElapsed / entranceDuration);
                float eased = Mathf.SmoothStep(0f, 1f, progress);
                canvasGroup.alpha = eased;
                coachmarkRect.localScale = Vector3.LerpUnclamped(entranceScale, restingScale, eased);
                SetBackdropAlpha(Mathf.Lerp(backdropStartAlpha, UIEffectConstants.CoachmarkBackdropAlpha, eased));
                yield return null;
                entranceElapsed += Time.unscaledDeltaTime;
            }

            canvasGroup.alpha = 1f;
            coachmarkRect.localScale = restingScale;
            SetBackdropAlpha(UIEffectConstants.CoachmarkBackdropAlpha);

            float pulseDuration = Mathf.Max(0.01f, UIEffectConstants.CoachmarkBorderPulseDurationSeconds);
            for (int pulseIndex = 0; pulseIndex < UIEffectConstants.CoachmarkBorderPulseCount; pulseIndex++)
            {
                float pulseElapsed = 0f;
                while (pulseElapsed < pulseDuration)
                {
                    pulseElapsed += Time.unscaledDeltaTime;
                    float progress = Mathf.Clamp01(pulseElapsed / pulseDuration);
                    float strength = Mathf.Sin(progress * Mathf.PI);
                    ApplyOutlinePulse(strength);
                    yield return null;
                }
            }

            RestoreCoachmarkVisuals();
            SetBackdropAlpha(UIEffectConstants.CoachmarkBackdropAlpha);
            animationCoroutine = null;
        }

        private void ApplyOutlinePulse(float strength)
        {
            Color pulseColor = restingOutlineColor;
            pulseColor.a = Mathf.Lerp(restingOutlineColor.a, 1f, strength);
            outline.effectColor = pulseColor;

            float xSign = Mathf.Approximately(restingOutlineDistance.x, 0f) ? 1f : Mathf.Sign(restingOutlineDistance.x);
            float ySign = Mathf.Approximately(restingOutlineDistance.y, 0f) ? -1f : Mathf.Sign(restingOutlineDistance.y);
            float restingMagnitude = Mathf.Max(Mathf.Abs(restingOutlineDistance.x), Mathf.Abs(restingOutlineDistance.y));
            float distance = Mathf.Lerp(restingMagnitude, UIEffectConstants.CoachmarkBorderPulsePeakDistance, strength);
            outline.effectDistance = new Vector2(xSign * distance, ySign * distance);
        }

        private void SetBackdropAlpha(float alpha)
        {
            if (backdropImage == null)
            {
                return;
            }

            Color backdropColor = UIStyleTokens.Surface.OverlayDim;
            backdropColor.a = Mathf.Clamp01(alpha);
            backdropImage.color = backdropColor;
        }

        private void RestoreCoachmarkVisuals()
        {
            if (coachmarkRect != null)
            {
                coachmarkRect.localScale = restingScale;
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
            }

            if (outline != null)
            {
                outline.effectColor = restingOutlineColor;
                outline.effectDistance = restingOutlineDistance;
            }
        }

        private void OnDisable()
        {
            if (animationCoroutine != null)
            {
                StopCoroutine(animationCoroutine);
                animationCoroutine = null;
            }

            RestoreCoachmarkVisuals();
            isEntrancePrepared = false;
            if (backdropRect != null && !HasOtherVisibleCoachmark())
            {
                backdropRect.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (backdropRect != null && !HasOtherVisibleCoachmark())
            {
                backdropRect.gameObject.SetActive(false);
            }
        }

        private bool HasOtherVisibleCoachmark()
        {
            if (coachmarkRect == null || coachmarkRect.parent == null)
            {
                return false;
            }

            for (int childIndex = 0; childIndex < coachmarkRect.parent.childCount; childIndex++)
            {
                var siblingEffect = coachmarkRect.parent.GetChild(childIndex).GetComponent<CoachmarkAttentionEffect>();
                if (siblingEffect != null && siblingEffect != this && siblingEffect.isActiveAndEnabled)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
