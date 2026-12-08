using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The white box's selector, game-free: its options written once a page, the choice kept among them, an arrow's step that
    /// does not wrap round, which arrow is grey, and which pick from the list changes the choice. Checked by ContractCheck
    /// (SelectorChecks.cs). Cost: one string per option when a page writes the selector.
    /// </summary>
    public static class SelectorRules
    {
        /// <summary>The words of options 0 to count - 1 into <paramref name="into"/>, emptied first; missing words are empty.</summary>
        public static void Options(int count, Func<int, string> text, List<string> into)
        {
            into.Clear();
            for (int i = 0; i < count; i++)
            {
                into.Add((text != null ? text(i) : null) ?? string.Empty);
            }
        }

        /// <summary>The choice among <paramref name="count"/> options: the first or the last for one outside them.</summary>
        public static int Clamp(int index, int count)
        {
            return count < 1 || index < 0 ? 0 : index >= count ? count - 1 : index;
        }

        /// <summary>An arrow's step: one option on or back, never round past either end.</summary>
        public static int Step(int at, int by, int count)
        {
            return Clamp(at + by, count);
        }

        /// <summary>The arrow back is usable (not grey).</summary>
        public static bool CanBack(int at)
        {
            return at > 0;
        }

        /// <summary>The arrow on is usable (not grey).</summary>
        public static bool CanOn(int at, int count)
        {
            return at < count - 1;
        }

        /// <summary>A pick from the list that changes the choice: another option, one of the list's.</summary>
        public static bool Changes(int at, int to, int count)
        {
            return to >= 0 && to < count && to != at;
        }
    }
}
