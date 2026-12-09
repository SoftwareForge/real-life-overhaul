namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The arrow keys in the apps' tables (GameUi/TableKeys): which row is next, where the scroll must go so that it shows, and
    /// when a held key steps again. Game-free; checked offline (ContractCheck TableKeysChecks).
    /// </summary>
    public static class TableKeysRules
    {
        public const float RepeatAfter = 0.35f;   // seconds a key is held before it steps again
        public const float RepeatEvery = 0.07f;   // seconds between the steps of a held key

        /// <summary>
        /// The first index to look at from the selected one in the direction (-1 up, +1 down): the next one, or with nothing
        /// selected the first row down / the last row up. -1 when there is nothing that way.
        /// </summary>
        public static int Start(int selected, int by, int count)
        {
            if (count <= 0 || by == 0)
            {
                return -1;
            }
            int step = by > 0 ? 1 : -1;
            int at = selected < 0 || selected >= count ? (step > 0 ? 0 : count - 1) : selected + step;
            return at >= 0 && at < count ? at : -1;
        }

        /// <summary>
        /// The scroll that shows the whole row from <paramref name="top"/> to <paramref name="top"/> + <paramref name="size"/> in
        /// a view of <paramref name="view"/> scrolled to <paramref name="at"/>: the same scroll when it shows already, the row's
        /// top at the view's top when it is above, its bottom at the view's bottom when it is below. Never below 0.
        /// </summary>
        public static float Scroll(float top, float size, float at, float view)
        {
            if (!(view > 0f) || !(size >= 0f))
            {
                return at;
            }
            float bottom = top + size;
            float to = at;
            if (top < at)
            {
                to = top;
            }
            else if (bottom > at + view)
            {
                to = bottom - view;
            }
            return to > 0f ? to : 0f;
        }

        /// <summary>Whether a key held for <paramref name="held"/> seconds steps again now, its last step <paramref name="since"/> seconds ago.</summary>
        public static bool Repeats(float held, float since)
        {
            return held >= RepeatAfter && since >= RepeatEvery;
        }
    }
}
