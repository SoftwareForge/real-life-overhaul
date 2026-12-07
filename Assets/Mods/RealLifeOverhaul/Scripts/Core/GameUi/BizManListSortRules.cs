using System.Collections.Generic;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// When BizManListSort sorts BizMan's business list again: the game refills the rows without its sort (an open, a filter,
    /// the search), while the head still shows its arrow. The rows' keys are compared as the game's own sort compares them
    /// (BaTable.ChangeSortOrder: OrderBy on the boxed field, so Comparer&lt;object&gt;.Default); ties are in order. The wanted
    /// head and direction are the ones shown before the first step, and the list is right only when the head shows them again
    /// and the rows follow. Game-free (EconomyCheck --biz-sort). COST: a refill, one comparison a row; nothing allocated.
    /// </summary>
    public static class BizManListSortRules
    {
        /// <summary>The most presses a refill, in a game without its own sort: one flips the order the wrong way, one flips it back.</summary>
        public const int MostPresses = 2;

        /// <summary>Whether the rows' sort keys stand in the head's order: going up none falls, going down none rises.</summary>
        public static bool InOrder(IReadOnlyList<object> keys, bool down)
        {
            Comparer<object> compare = Comparer<object>.Default;
            for (int i = 1; keys != null && i < keys.Count; i++)
            {
                int c = compare.Compare(keys[i - 1], keys[i]);
                if (down ? c < 0 : c > 0)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Seconds a filter's or the search's refill settles before a press, so quick typing is pressed for once.</summary>
        public const float Settle = 0.3f;

        /// <summary>Whether a refill heard is one: the keeper's own sort or press never is, so it never starts another round.</summary>
        public static bool Counts(bool pressing) => !pressing;

        /// <summary>
        /// Whether the last refill (heard at <paramref name="last"/>) is ready to be checked at <paramref name="now"/>: an
        /// open's own at once (the caller waits a frame), any other once no refill came for <see cref="Settle"/> seconds.
        /// </summary>
        public static bool Settled(float now, float last, bool opening) => opening || now - last >= Settle;

        /// <summary>What the keeper does next: nothing, the game's own sort with no flip, or a press of the head.</summary>
        public enum SortStep
        {
            None,
            Resort,
            Press
        }

        /// <summary>
        /// Whether a refill waits to settle before its check: only for the presses (two clicks a key would flip the rows to
        /// and fro); the game's own sort runs at the refill itself, so no frame shows the rows unsorted.
        /// </summary>
        public static bool Waits(bool canResort) => !canResort;

        /// <summary>
        /// The next step after <paramref name="tries"/> steps for one refill. None when no arrow showed before the first step, or
        /// the head shows the wanted direction and the rows follow it. Otherwise the game's sort, once (it keeps the direction,
        /// so it never needs a second call, and is never followed by a press); in a game without it a press, at most
        /// <see cref="MostPresses"/> times, since a press of the sorted head flips the order.
        /// </summary>
        public static SortStep Next(string wanted, bool wantedDown, string shown, bool shownDown, bool inOrder, bool canResort, int tries)
        {
            if (wanted == null || (shown == wanted && shownDown == wantedDown && inOrder))
            {
                return SortStep.None;
            }
            if (canResort)
            {
                return tries == 0 ? SortStep.Resort : SortStep.None;
            }
            return tries < MostPresses ? SortStep.Press : SortStep.None;
        }
    }
}
