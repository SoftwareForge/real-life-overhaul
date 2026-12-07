using System.Collections.Generic;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// When BizManListSort presses the game's head of BizMan's business list again: the game rebuilds the rows on each open
    /// without its sort, while the head still shows its arrow. The rows' keys are compared as the game's own sort compares
    /// them (BaTable.ChangeSortOrder: OrderBy on the boxed field, so Comparer&lt;object&gt;.Default); ties are in order.
    /// A press of the same head flips the order, so the wanted head and direction are the ones shown at the open, and the
    /// list is right only when the head shows them again and the rows follow. Game-free (EconomyCheck --biz-sort).
    /// COST: once an open, one comparison a row; nothing allocated.
    /// </summary>
    public static class BizManListSortRules
    {
        /// <summary>The most presses in one open: one that flips the order the wrong way, one that flips it back.</summary>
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

        /// <summary>
        /// Whether the player is typing: a field takes the keyboard and has words in it (null: a field whose words are not
        /// read). The list's search focuses itself, empty, a frame after each open (KeyboardInputHandler), which is not typing.
        /// </summary>
        public static bool Typing(bool focused, string text) => focused && (text == null || text.Length > 0);

        /// <summary>
        /// Whether to press the wanted head now: a head was shown at the open, the player is not typing, fewer than
        /// <see cref="MostPresses"/> so far, and the head no longer shows the wanted direction or the rows do not follow it.
        /// </summary>
        public static bool Press(string wanted, bool wantedDown, string shown, bool shownDown, bool inOrder, int presses, bool typing)
        {
            if (wanted == null || typing || presses >= MostPresses)
            {
                return false;
            }
            return shown != wanted || shownDown != wantedDown || !inOrder;
        }
    }
}
