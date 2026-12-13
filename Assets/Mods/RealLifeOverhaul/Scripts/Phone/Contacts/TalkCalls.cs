using System.Collections.Generic;

namespace RealLifeOverhaul
{
    /// <summary>A run of a contact's lines: where it starts in the list, how many lines, and the minute of its first line.</summary>
    public struct TalkCall
    {
        public int From;
        public int Count;
        public int Minute;
    }

    /// <summary>
    /// Splits a contact's lines (<see cref="TalkLog.Of"/>) into calls: a new call starts where the gap to the line before is over
    /// <see cref="GapMinutes"/>. Also picks the whole earlier calls that fit a budget, for the AI's context. Game-free.
    /// </summary>
    public static class TalkCalls
    {
        public const int GapMinutes = 30;    // a gap longer than this between two lines is a new call
        public const int EarlierMost = 80;   // lines of earlier calls handed on, at the most

        /// <summary>The lines with a minute before <paramref name="before"/> as calls, oldest first. <c>int.MaxValue</c> for all.</summary>
        public static List<TalkCall> Split(IReadOnlyList<TalkLine> lines, int before)
        {
            var calls = new List<TalkCall>(4);
            if (lines == null)
            {
                return calls;
            }
            int prev = 0;
            for (int i = 0; i < lines.Count && lines[i].Minute < before; i++)
            {
                if (calls.Count == 0 || lines[i].Minute - prev > GapMinutes)
                {
                    calls.Add(new TalkCall { From = i, Count = 0, Minute = lines[i].Minute });
                }
                TalkCall c = calls[calls.Count - 1];
                c.Count++;
                calls[calls.Count - 1] = c;
                prev = lines[i].Minute;
            }
            return calls;
        }

        /// <summary>
        /// The whole calls before <paramref name="callStart"/> that fit <paramref name="tokens"/> (characters / 4) and
        /// <see cref="EarlierMost"/> lines, picked newest first and stopping at the first that does not fit so what is kept never
        /// has a gap; returned oldest first. Empty for no tokens.
        /// </summary>
        public static List<TalkCall> Earlier(IReadOnlyList<TalkLine> lines, int callStart, int tokens)
        {
            var picked = new List<TalkCall>(4);
            if (tokens <= 0 || lines == null)
            {
                return picked;
            }
            List<TalkCall> calls = Split(lines, callStart);
            int chars = 0, count = 0;
            for (int k = calls.Count - 1; k >= 0; k--)
            {
                TalkCall c = calls[k];
                int callChars = 0;
                for (int i = c.From; i < c.From + c.Count; i++)
                {
                    callChars += lines[i].Text == null ? 0 : lines[i].Text.Length;
                }
                if (count + c.Count > EarlierMost || (chars + callChars + 3) / 4 > tokens)
                {
                    break;
                }
                chars += callChars;
                count += c.Count;
                picked.Add(c);
            }
            picked.Reverse();
            return picked;
        }

        /// <summary>The estimated tokens of a text: four characters each, rounded up; none for no text.</summary>
        public static int Tokens(string text) => text == null ? 0 : (text.Length + 3) / 4;
    }
}
