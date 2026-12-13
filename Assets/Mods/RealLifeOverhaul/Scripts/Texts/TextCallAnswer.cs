using System;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// Your own AI's answer on a call, where a small model writes the card's history on: its own label ("Victor:") and the notes
    /// (TextCallNotes) are taken off, and an answer that begins with the player's label is known for what it is. Never used on the pack's
    /// words or another card's. Game-free. COST: a look at the first words; a string for an answer with a label.
    /// </summary>
    public static class TextCallAnswer
    {
        /// <summary>The name a speaker's lines carry on a call's card: the first name, or Mom.</summary>
        public static string LabelOf(TextFace face, TextWho who) => face == TextFace.Mom ? "Mom" : who.First;

        /// <summary>The words without the notes and the speaker's label (or whole name) in front; empty when nothing is left. The same string when there is neither.</summary>
        public static string Own(string words, string label, string name)
        {
            string s = words;
            while (!string.IsNullOrEmpty(s))
            {
                if (LabelEnd(s, TextCallNotes.Speaker) > 0)
                {
                    int line = s.IndexOfAny(Breaks);
                    s = line < 0 ? string.Empty : s.Substring(line).TrimStart();
                    continue;
                }
                int end = Math.Max(LabelEnd(s, label), LabelEnd(s, name));
                if (end == 0)
                {
                    break;
                }
                s = (Quote(s[0]) ? s.Substring(0, 1) : string.Empty) + s.Substring(end).TrimStart();   // the quote kept: it may close at the end
            }
            return s;
        }

        /// <summary>True when the words begin with the player's label, as a line of theirs does: the model spoke for the player.</summary>
        public static bool ForPlayer(string words, string player) => LabelEnd(words, player) > 0;

        private static readonly char[] Breaks = { '\n', '\r', '\u0085', '\u2028', '\u2029', '\v', '\f' };

        private static bool Quote(char c) => c == '"' || c == '“' || c == '”' || c == '„' || c == '«';

        // Just past the colon when the words begin with the name and a colon, any case, an opening quote and a bold label's stars passed over; else 0.
        private static int LabelEnd(string s, string name)
        {
            if (string.IsNullOrEmpty(s) || string.IsNullOrEmpty(name))
            {
                return 0;
            }
            int i = Stars(s, Quote(s[0]) ? 1 : 0);
            if (string.Compare(s, i, name, 0, name.Length, StringComparison.OrdinalIgnoreCase) != 0)
            {
                return 0;
            }
            i = Stars(s, i + name.Length);
            return i < s.Length && (s[i] == ':' || s[i] == '：') ? Stars(s, i + 1) : 0;
        }

        private static int Stars(string s, int i)
        {
            while (i < s.Length && (s[i] == '*' || s[i] == ' ' || s[i] == '\u00A0'))
            {
                i++;
            }
            return i;
        }
    }
}
