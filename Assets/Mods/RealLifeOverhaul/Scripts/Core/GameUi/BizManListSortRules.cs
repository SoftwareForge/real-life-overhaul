using System.Collections.Generic;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// When BizManListSort presses the game's head of BizMan's business list again: the game refills the rows without its
    /// sort (an open, a filter, the search), while the head still shows its arrow. The rows' keys are compared as the game's
    /// own sort compares them (BaTable.ChangeSortOrder: OrderBy on the boxed field, so Comparer&lt;object&gt;.Default); ties
    /// are in order. A press of the same head flips the order, so the wanted head and direction are the ones shown before the
    /// first press, and the list is right only when the head shows them again and the rows follow. Game-free (EconomyCheck
    /// --biz-sort). COST: once a settled refill, one comparison a row; nothing allocated.
    /// </summary>
    public static class BizManListSortRules
    {
        /// <summary>The most presses a refill: one that flips the order the wrong way, one that flips it back.</summary>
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

        /// <summary>Seconds a filter's or the search's refill settles before the check, so quick typing is checked once.</summary>
        public const float Settle = 0.3f;

        /// <summary>Whether a refill heard is one: the keeper's own press never is, so a press never starts another round.</summary>
        public static bool Counts(bool pressing) => !pressing;

        /// <summary>
        /// Whether the last refill (heard at <paramref name="last"/>) is ready to be checked at <paramref name="now"/>: an
        /// open's own at once (the caller waits a frame), any other once no refill came for <see cref="Settle"/> seconds.
        /// </summary>
        public static bool Settled(float now, float last, bool opening) => opening || now - last >= Settle;

        /// <summary>
        /// Whether to press the wanted head now: a head showed an arrow before the first press, fewer than
        /// <see cref="MostPresses"/> so far, and the head no longer shows the wanted direction or the rows do not follow it.
        /// </summary>
        public static bool Press(string wanted, bool wantedDown, string shown, bool shownDown, bool inOrder, int presses)
        {
            if (wanted == null || presses >= MostPresses)
            {
                return false;
            }
            return shown != wanted || shownDown != wantedDown || !inOrder;
        }
    }
}
