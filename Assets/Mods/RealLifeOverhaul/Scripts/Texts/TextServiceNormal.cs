using System;
using System.Text;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// Your own AI's words mended before the check, where a model's habits would get a good line refused: only the first line
    /// with words kept (a small model writes the card on after it), a "Message:" in front taken off, "!" made a full stop, a
    /// dash a comma, quotes around the whole line taken off, sentence starts made capitals (a poster not writing in lowercase), and a line too long (or stopped at its most tokens) cut back to its
    /// last whole sentence that fits. It only takes away or swaps marks, so it never makes a figure the card lacks; numbers,
    /// filter words and repeats are still the checker's. Never used on the pack's words. Game-free.
    /// COST: nothing for one line with none of these; else a string or two, for a service answer only.
    /// </summary>
    public static class TextServiceNormal
    {
        /// <summary>
        /// The words mended; <paramref name="cut"/> says the reply stopped at its most tokens and is cleared when a whole
        /// sentence was kept. <paramref name="most"/> is the card's most in units (TextLanguages.MostUnits). Empty when the first
        /// line is a field of the card ("history:", "who: ..."): the model wrote the card, not a message, so the checker refuses it.
        /// <paramref name="capitals"/>: the poster is not one who writes in lowercase, so each sentence start is made a capital.
        /// </summary>
        public static string Normal(string words, int most, string lang, ref bool cut, bool capitals = false)
        {
            if (string.IsNullOrEmpty(words))
            {
                return words;
            }
            string first = FirstLine(words, out bool more);
            if (first.Length == 0)
            {
                return first;
            }
            if (more)
            {
                if (Open(first[first.Length - 1]))
                {
                    return string.Empty;   // "Hey Noor," then more: a line that goes on below, never whole alone
                }
                cut = false;   // the model ended this line itself and went on: only what came after it ran out of tokens
            }
            bool han = TextLanguages.Script(lang) == TextScript.Han;
            string s = Needs(first) ? Marks(Unquoted(first), han) : first;
            if (cut || TextLanguages.Units(s) > most)
            {
                int end = SentenceEnd(s, most, han);
                if (end > 0)
                {
                    s = s.Substring(0, end).TrimEnd();
                    cut = false;
                }
            }
            return capitals && !han && TextLanguages.Cased(lang) && !TextCheck.Capitals(s) ? Capitalled(s) : s;
        }

        // Each sentence start a capital, by the checker's own rule (TextCheck.Capitals).
        private static string Capitalled(string w)
        {
            char[] c = w.ToCharArray();
            bool start = true;
            for (int i = 0; i < c.Length; i++)
            {
                if (start)
                {
                    if (char.IsWhiteSpace(c[i]) || c[i] == '"' || c[i] == '\'' || c[i] == '“' || c[i] == '‘' || c[i] == '(' || c[i] == '[' || c[i] == '¡' || TextCheck.Opens(c[i]))
                    {
                        continue;
                    }
                    if (char.IsLetter(c[i]) && char.IsLower(c[i]))
                    {
                        c[i] = char.ToUpperInvariant(c[i]);
                    }
                    start = false;
                }
                if ((c[i] == '.' || c[i] == '?' || c[i] == '!' || c[i] == '…') && i + 1 < c.Length && c[i + 1] == ' ')
                {
                    start = true;
                }
            }
            return new string(c);
        }

        // The card's fields as TextCard writes them, and "card" of the old examples: a first line that is one was never a message.
        private static readonly string[] Fields = { "who", "role", "traits", "mood", "style", "player", "when", "news", "facts", "memory", "history", "write", "must", "lang", "card" };

        private const string Label = "message";

        /// <summary>
        /// The first line with words, a "Message:" in front taken off; empty when it is a field of the card, or there is none.
        /// <paramref name="more"/>: words follow it on a line of their own. The same string when the words are one line as they are.
        /// </summary>
        public static string FirstLine(string w, out bool more)
        {
            more = false;
            int at = 0;
            while (at < w.Length)
            {
                int end = at;
                while (end < w.Length && !Break(w[end]))
                {
                    end++;
                }
                string line = at == 0 && end == w.Length ? w : w.Substring(at, end - at);
                at = end + 1;
                int colon = FieldEnd(line, out string field);
                if (colon > 0 && field != Label)
                {
                    return string.Empty;   // "history:", "who: Nora", "facts: topic: tech"
                }
                line = colon > 0 ? line.Substring(colon).Trim() : line.Trim();
                if (line.Length == 0)
                {
                    continue;   // an empty line, or "Message:" alone with the message below it
                }
                for (int i = at; i < w.Length && !more; i++)
                {
                    more = !char.IsWhiteSpace(w[i]);
                }
                return line;
            }
            return string.Empty;
        }

        // A mark that leaves a line open: a first line ending on one, with more below, was only the start of the message.
        private static bool Open(char c) => c == ',' || c == ';' || c == ':' || c == '，' || c == '；' || c == '：' || c == '、';

        // The line breaks TextCheck refuses (Lines).
        private static bool Break(char c) => c == '\n' || c == '\r' || c == '\u0085' || c == '\u2028' || c == '\u2029' || c == '\v' || c == '\f';

        // Just past the colon when the line begins with a field of the card or "Message", any case, before a colon; else 0.
        private static int FieldEnd(string line, out string field)
        {
            field = null;
            int start = 0;
            while (start < line.Length && Space(line[start]))
            {
                start++;
            }
            int end = start;
            while (end < line.Length && line[end] >= 'A' && line[end] <= 'z' && char.IsLetter(line[end]))
            {
                end++;
            }
            if (end == start || end >= line.Length || (line[end] != ':' && line[end] != '：') || end - start > 8)
            {
                return 0;
            }
            string word = line.Substring(start, end - start).ToLowerInvariant();
            if (word != Label && Array.IndexOf(Fields, word) < 0)
            {
                return 0;
            }
            field = word;
            return end + 1;
        }

        // True when a mark this mends is in the words, or they are quoted whole.
        private static bool Needs(string w)
        {
            for (int i = 0; i < w.Length; i++)
            {
                char c = w[i];
                if (c == '!' || c == '！' || c == '¡' || c == '‼' || Dash(c) || c == '‐' || c == '‑' || c == '-')
                {
                    return true;
                }
            }
            return Quoted(w);
        }

        private static bool Dash(char c) => c == '–' || c == '—' || c == '‒' || c == '―' || c == '−';

        private static bool Quote(char c) => c == '"' || c == '“' || c == '”';

        private static bool Quoted(string w)
        {
            if (w.Length < 3 || !Quote(w[0]) || !Quote(w[w.Length - 1]))
            {
                return false;
            }
            for (int i = 1; i < w.Length - 1; i++)
            {
                if (Quote(w[i]))
                {
                    return false;   // a quote inside: the marks belong to it
                }
            }
            return true;
        }

        private static string Unquoted(string w) => Quoted(w) ? w.Substring(1, w.Length - 2).Trim() : w;

        private static bool Ends(char c) => c == '.' || c == '?' || c == '…' || c == '。' || c == '？';

        private static bool Space(char c) => c == ' ' || c == ' ' || c == ' ' || c == '\t';

        private static bool Closing(char c) => Quote(c) || c == '\'' || c == '’' || c == ')' || c == '）' || c == '」' || c == '』' || c == '»';

        private static bool Stop(char c) => Ends(c) || c == ',' || c == ';' || c == ':' || c == '!' || c == '，' || c == '！' || c == '；' || c == '：';

        // A hyphen used as a dash, as TextCheck reads it: two together, or one standing alone.
        private static bool LoneHyphen(string w, int i)
        {
            return (w[i] == '-' || w[i] == '‐' || w[i] == '‑') && !Minus(w, i)
                   && ((i + 1 < w.Length && w[i + 1] == '-') || i == 0 || Space(w[i - 1]) || i == w.Length - 1 || Space(w[i + 1]));
        }

        // A minus before a figure ("-5"): kept, the checker judges it.
        private static bool Minus(string w, int i) => w[i] == '-' && i + 1 < w.Length && char.IsDigit(w[i + 1]);

        private static string Marks(string w, bool han)
        {
            var b = new StringBuilder(w.Length + 8);
            int i = 0;
            while (i < w.Length)
            {
                char c = w[i];
                if (c == '!' || c == '！' || c == '‼')
                {
                    bool asks = false;
                    while (i < w.Length && (w[i] == '!' || w[i] == '！' || w[i] == '‼' || w[i] == '?' || w[i] == '？'))
                    {
                        asks |= w[i] == '?' || w[i] == '？';
                        i++;
                    }
                    TrimSpaces(b);   // French puts a space before "!", none before "."
                    if (b.Length > 0 && !Ends(b[b.Length - 1]))
                    {
                        b.Append(asks ? (han ? '？' : '?') : (han ? '。' : '.'));
                    }
                    if (!han && i < w.Length && !Space(w[i]) && !Closing(w[i]))
                    {
                        b.Append(' ');   // "Wow!That"
                    }
                    Gap(b, w, i);
                    continue;
                }
                if (c == '¡')
                {
                    if (b.Length > 0 && !Space(b[b.Length - 1]))
                    {
                        b.Append(' ');   // "3¡5" never becomes "35"
                    }
                    i++;
                    continue;
                }
                if (Dash(c) || LoneHyphen(w, i))
                {
                    while (i < w.Length && (Dash(w[i]) || (w[i] == '-' && !Minus(w, i)) || w[i] == '‐' || w[i] == '‑' || Space(w[i])))
                    {
                        i++;
                    }
                    while (b.Length > 0 && (Space(b[b.Length - 1]) || b[b.Length - 1] == ',' || b[b.Length - 1] == '，'))
                    {
                        b.Length--;
                    }
                    if (b.Length == 0 || i >= w.Length || Stop(w[i]) || Closing(w[i]))
                    {
                        if (b.Length > 0 && i < w.Length && char.IsDigit(b[b.Length - 1]))
                        {
                            b.Append(' ');   // "3 — .5" never becomes "3.5"
                        }
                        Gap(b, w, i);
                        continue;   // a dash at the start or the end, or before a stop: dropped
                    }
                    if (Ends(b[b.Length - 1]) || b[b.Length - 1] == ';' || b[b.Length - 1] == ':')
                    {
                        b.Append(han ? string.Empty : " ");
                        Gap(b, w, i);
                    }
                    else
                    {
                        b.Append(han ? "，" : ", ");
                    }
                    continue;
                }
                b.Append(c == '‐' || c == '‑' ? '-' : c);   // a Unicode hyphen inside a word: the plain one
                i++;
            }
            return b.ToString().Trim();
        }

        // A space where a mark taken out would join two figures into one the words never had ("3.!5", "3.—5").
        private static void Gap(StringBuilder b, string w, int i)
        {
            if (i < w.Length && char.IsDigit(w[i]) && b.Length > 0)
            {
                char last = b[b.Length - 1];
                if (char.IsDigit(last) || last == '.' || last == ',' || last == ':' || last == '$')
                {
                    b.Append(' ');
                }
            }
        }

        private static void TrimSpaces(StringBuilder b)
        {
            while (b.Length > 0 && Space(b[b.Length - 1]))
            {
                b.Length--;
            }
        }

        // The end of the last whole sentence within the most units, closing quotes kept; 0 for none.
        private static int SentenceEnd(string s, int most, bool han)
        {
            int best = 0, units = 0;
            for (int i = 0; i < s.Length; i++)
            {
                units += TextLanguages.Wide(s[i]) ? 2 : 1;
                if (units > most)
                {
                    break;
                }
                if (!Ends(s[i]))
                {
                    continue;
                }
                int end = i + 1;
                int u = units;
                while (end < s.Length && (Ends(s[end]) || Closing(s[end])))
                {
                    u += TextLanguages.Wide(s[end]) ? 2 : 1;
                    end++;
                }
                bool after = end == s.Length || Space(s[end]) || ((han || s[i] == '。' || s[i] == '？') && !char.IsDigit(s[end]));   // never "18." of "18.832"
                bool trails = Trails(s, i, end) && end < s.Length;   // "…" or "..." ends a sentence only at the very end
                if (u <= most && after && !trails && !Abbreviated(s, i) && HasLetter(s, end))
                {
                    best = end;
                }
            }
            return best;
        }

        // Titles written short, whose full stop never ends a sentence ("Mr. Smith"); places and suffixes, whose full stop ends
        // one only before a capital ("Baker St. at noon", but "on 5th Ave. Are you").
        private static readonly string[] Titles = { "Mr", "Mrs", "Ms", "Dr", "Prof", "Sgt", "Capt", "Rev", "Mt", "vs" };
        private static readonly string[] Places = { "St", "Ave", "Rd", "Blvd", "Jr", "Sr" };

        private static bool Abbreviated(string s, int dot)
        {
            if (s[dot] != '.')
            {
                return false;
            }
            int start = dot;
            while (start > 0 && char.IsLetter(s[start - 1]))
            {
                start--;
            }
            if (start == dot || (start > 0 && s[start - 1] == '.'))
            {
                return start != dot;   // "e.g." and the like
            }
            string word = s.Substring(start, dot - start);
            if (Array.IndexOf(Titles, word) >= 0)
            {
                return true;
            }
            int next = dot + 1;
            while (next < s.Length && Space(s[next]))
            {
                next++;
            }
            return Array.IndexOf(Places, word) >= 0 && next < s.Length && !char.IsUpper(s[next]);
        }

        // An ellipsis: "…", or two full stops or more, in the end marks from i to end or just before them.
        private static bool Trails(string s, int i, int end)
        {
            int dots = i > 0 && s[i - 1] == '.' ? 1 : 0;
            for (int k = i; k < end; k++)
            {
                if (s[k] == '…')
                {
                    return true;
                }
                dots += s[k] == '.' ? 1 : 0;
            }
            return dots >= 2;
        }

        private static bool HasLetter(string s, int end)
        {
            for (int i = 0; i < end; i++)
            {
                if (char.IsLetter(s[i]))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
