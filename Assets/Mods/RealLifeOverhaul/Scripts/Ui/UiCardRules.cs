using System;

namespace RealLifeOverhaul.Ui
{
    /// <summary>The rule for carded windows: nothing is laid bare on the surface, every word and glyph stands in a card. Game-free.</summary>
    public static class UiCardRules
    {
        /// <summary>
        /// Counts the text and icon items whose nearest filled box above them is the window's surface (chrome, the title
        /// strip and status bar, excluded) and says what each one is.
        /// </summary>
        public static int BareOnSurface(UiScene s, Action<string> say)
        {
            int bare = 0;
            for (int i = 0; i < s.ItemCount; i++)
            {
                ref UiItem it = ref s.Items[i];
                if ((it.Kind != UiKind.Text && it.Kind != UiKind.Icon) || (it.Flags & UiFlags.Chrome) != 0 || NearestFill(s, i) != UiRole.Surface)
                {
                    continue;
                }
                bare++;
                say?.Invoke("bare on the surface: " + (it.Kind == UiKind.Text ? "\"" + it.Text + "\"" : it.Icon + " icon") + " at " + it.X.ToString("0") + "," + it.Y.ToString("0"));
            }
            return bare;
        }

        // The fill of the first box up the parent chain that has one, or None.
        private static UiRole NearestFill(UiScene s, int item)
        {
            int p = s.Items[item].Parent;
            for (int hops = 0; p >= 0 && p < s.ItemCount && hops < s.ItemCount; hops++)
            {
                ref UiItem up = ref s.Items[p];
                if (up.Kind == UiKind.Box && up.Fill != UiRole.None)
                {
                    return up.Fill;
                }
                p = up.Parent;
            }
            return UiRole.None;
        }
    }
}
