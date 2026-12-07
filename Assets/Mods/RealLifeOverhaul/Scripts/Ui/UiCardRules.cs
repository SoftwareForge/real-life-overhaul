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

        /// <summary>
        /// Counts the cards stretched to their room (chrome) that have no reason to be: a card is as tall as what it holds, so a stretched one
        /// holds a scroll region whose rows run past it, or is an empty state filling the room it is given.
        /// </summary>
        public static int StretchedWithoutReason(UiScene s, Action<string> say)
        {
            int found = 0;
            for (int i = 0; i < s.ItemCount; i++)
            {
                ref UiItem card = ref s.Items[i];
                if (card.Kind != UiKind.Box || card.Edge != UiRole.CardEdge || (card.Flags & UiFlags.Chrome) == 0 || Scrolls(s, i) || IsEmptyState(s, i))
                {
                    continue;
                }
                found++;
                say?.Invoke("stretched card at " + card.X.ToString("0") + "," + card.Y.ToString("0") + " (" + card.W.ToString("0") + " x " + card.H.ToString("0")
                    + ") holds neither a list that scrolls nor an empty state");
            }
            return found;
        }

        // A scroll region inside the card whose content is taller than its viewport.
        private static bool Scrolls(UiScene s, int card)
        {
            ref UiItem c = ref s.Items[card];
            for (int k = 0; k < s.ClipCount; k++)
            {
                ref UiClip clip = ref s.Clips[k];
                if (clip.X >= c.X - 0.5f && clip.X + clip.W <= c.X + c.W + 0.5f && clip.Y >= c.Y - 0.5f && clip.Y + clip.H <= c.Y + c.H + 0.5f && clip.ContentHeight > clip.H + 0.5f)
                {
                    return true;
                }
            }
            return false;
        }

        // The card's room given to the kit's empty state: its title (Title style, centred) stands somewhere inside it.
        private static bool IsEmptyState(UiScene s, int card)
        {
            for (int i = card + 1; i < s.ItemCount; i++)
            {
                ref UiItem it = ref s.Items[i];
                if (it.Kind == UiKind.Text && it.Style == UiStyle.Title && (it.Flags & UiFlags.Centre) != 0 && (it.Flags & UiFlags.Wrap) != 0 && Inside(s, i, card))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool Inside(UiScene s, int item, int ancestor)
        {
            for (int p = s.Items[item].Parent, hops = 0; p >= 0 && hops < s.ItemCount; p = s.Items[p].Parent, hops++)
            {
                if (p == ancestor)
                {
                    return true;
                }
            }
            return false;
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
