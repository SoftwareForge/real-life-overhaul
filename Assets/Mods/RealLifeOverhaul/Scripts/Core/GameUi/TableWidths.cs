using System;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// How a table's columns share its row: each asks for its widest words (need) and gives way to its least. Fit is what
    /// the row's layout makes of least, need and need as weight. Game-free (EconomyCheck: TableWidthChecks.cs).
    /// </summary>
    public static class TableWidths
    {
        public const float PadLeft = 40f, PadRight = 30f, Gap = 20f;   // a row's layout and the header's (AppShell.RowLayout)
        public const float Slack = 24f;            // beyond the widest words
        public const float ArrowRoom = 50f;        // a header that sorts shows an arrow beside its title
        public const float FlexibleLeast = 120f;   // the column that took the rest before gives way so far, as it did
        public const float CapTimes = 4f, CapLeast = 900f;
        public const int Longest = 4;              // the longest words of a column that are measured

        /// <summary>The most a column asks for, so that one long cell does not take the row.</summary>
        public static float Cap(float width)
        {
            return Math.Max(CapTimes * width, CapLeast);
        }

        /// <summary>How far a column gives way: its declared width, the flexible one down to 120.</summary>
        public static float Least(float width, bool flexible)
        {
            return flexible ? Math.Min(FlexibleLeast, width) : width;
        }

        /// <summary>What a column asks for, from its declared width and its widest words measured (NaN or 0: none).</summary>
        public static float Need(float width, float measured)
        {
            float words = float.IsNaN(measured) || measured <= 0f ? 0f : measured + Slack;
            return Math.Max(width, Math.Min(words, Cap(width)));
        }

        /// <summary>The room a row of that width leaves its cells, without its padding and the gaps between them.</summary>
        public static float Room(float rowWidth, int columns)
        {
            return rowWidth - PadLeft - PadRight - Gap * Math.Max(0, columns - 1);
        }

        /// <summary>The widths of the columns in that room; an unknown room (0 or less) gives each its need.</summary>
        public static float[] Fit(float[] needs, float[] mins, float available)
        {
            int count = needs != null ? needs.Length : 0;
            var widths = new float[count];
            Fit(needs, mins, available, widths, count);
            return widths;
        }

        /// <summary>The same into an array of the caller's, for the first count columns: nothing allocated.</summary>
        public static void Fit(float[] needs, float[] mins, float available, float[] into, int count)
        {
            float least = 0f, wanted = 0f;
            for (int i = 0; i < count; i++)
            {
                float min = Plain(mins != null && i < mins.Length ? mins[i] : 0f);
                into[i] = Math.Max(Plain(needs[i]), min);
                least += min;
                wanted += into[i];
            }
            if (float.IsNaN(available) || available <= 0f || count == 0)
            {
                return;
            }
            if (available >= wanted)
            {
                float spare = available - wanted;
                for (int i = 0; i < count; i++)
                {
                    into[i] += wanted > 0f ? spare * into[i] / wanted : spare / count;
                }
                return;
            }
            float share = available <= least ? 0f : (available - least) / (wanted - least);
            for (int i = 0; i < count; i++)
            {
                float min = Plain(mins != null && i < mins.Length ? mins[i] : 0f);
                into[i] = min + (into[i] - min) * share;
            }
        }

        private static float Plain(float value)
        {
            return float.IsNaN(value) || value < 0f ? 0f : value;
        }

        /// <summary>A measure of words that show something came back as nothing: the ruler does not work.</summary>
        public static bool Blind(string words, float measured)
        {
            if (measured > 0f || string.IsNullOrEmpty(words))
            {
                return false;   // a real width (NaN and 0 go on to the words)
            }
            for (int i = 0; i < words.Length; i++)
            {
                int close = words[i] == '<' ? words.IndexOf('>', i + 1) : -1;
                if (close > i)
                {
                    i = close;
                }
                else if (!char.IsWhiteSpace(words[i]))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>How many characters of the words are shown: tags such as &lt;b&gt; left out.</summary>
        public static int Visible(string words)
        {
            if (string.IsNullOrEmpty(words))
            {
                return 0;
            }
            int shown = 0;
            for (int i = 0; i < words.Length; i++)
            {
                int close = words[i] == '<' ? words.IndexOf('>', i + 1) : -1;
                if (close > i)
                {
                    i = close;
                    continue;
                }
                shown++;
            }
            return shown;
        }

        /// <summary>Keeps a column's longest words in its slots from <paramref name="at"/>, longest first; empty slots are null, -1.</summary>
        public static void Offer(string words, string[] top, int[] lengths, int at, int slots)
        {
            int length = Visible(words);
            if (length == 0)
            {
                return;
            }
            int place = at + slots;
            while (place > at && (top[place - 1] == null || lengths[place - 1] < length))
            {
                place--;
            }
            if (place >= at + slots)
            {
                return;
            }
            for (int i = at + slots - 1; i > place; i--)
            {
                top[i] = top[i - 1];
                lengths[i] = lengths[i - 1];
            }
            top[place] = words;
            lengths[place] = length;
        }
    }
}
