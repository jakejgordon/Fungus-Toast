using TMPro;

namespace FungusToast.Unity.UI
{
    internal static class TMPOverflowUtility
    {
        public static void SetSafeEllipsis(TMP_Text text)
        {
            if (text == null)
            {
                return;
            }

            // LiberationSans SDF currently emits TMP ellipsis glyph warnings on some runtime-created labels.
            // Centralizing the fallback keeps those warnings out of layout / startup code paths.
            text.overflowMode = TextOverflowModes.Truncate;
        }

        /// <summary>
        /// Uses Ellipsis overflow where TextMesh Pro can draw it, and Truncate elsewhere. TMP (com.unity.ugui 2.x)
        /// looks the ellipsis glyph up with the label's base style and never retries the regular face, so a Bold or
        /// Italic label on a font asset without that alternate typeface (LiberationSans SDF has none) logs
        /// "The character used for Ellipsis is not available" and falls back to Truncate on its first render.
        /// Call this after setting the label's font style.
        /// </summary>
        public static void SetEllipsisWhereSupported(TMP_Text text)
        {
            if (text == null)
            {
                return;
            }

            text.overflowMode = SupportsEllipsis(text) ? TextOverflowModes.Ellipsis : TextOverflowModes.Truncate;
        }

        private static bool SupportsEllipsis(TMP_Text text)
        {
            bool needsAlternateTypeface = (text.fontStyle & (FontStyles.Bold | FontStyles.Italic)) != 0
                || text.fontWeight != FontWeight.Regular;
            if (!needsAlternateTypeface)
            {
                return true;
            }

            TMP_FontAsset font = text.font;
            TMP_FontWeightPair[] weights = font != null ? font.fontWeightTable : null;
            if (weights == null)
            {
                return false;
            }

            int index = (text.fontStyle & FontStyles.Bold) != 0 ? (int)FontWeight.Bold / 100 : (int)text.fontWeight / 100;
            if (index < 0 || index >= weights.Length)
            {
                return false;
            }

            bool italic = (text.fontStyle & FontStyles.Italic) != 0;
            TMP_FontAsset typeface = italic ? weights[index].italicTypeface : weights[index].regularTypeface;
            return typeface != null;
        }

        public static float GetPreferredWidthWithoutEllipsis(TMP_Text text, string value = null)
        {
            if (text == null)
            {
                return 0f;
            }

            TextOverflowModes originalOverflow = text.overflowMode;
            if (originalOverflow == TextOverflowModes.Ellipsis)
            {
                text.overflowMode = TextOverflowModes.Truncate;
            }

            try
            {
                return text.GetPreferredValues(value ?? text.text).x;
            }
            finally
            {
                text.overflowMode = originalOverflow;
            }
        }
    }
}
