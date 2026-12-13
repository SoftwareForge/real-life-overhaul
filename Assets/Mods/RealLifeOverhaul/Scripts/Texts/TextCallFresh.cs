using System;
using System.Collections.Generic;
using System.Text;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// Your own AI's answer on a call without what does not belong in one: a sentence the speaker has already said on the card's calls (a small model
    /// writes an old line again), and a question at its end (the game goes on to the next topic or hangs up, so the player can never answer it). Never
    /// used on the pack's words or another card's. Game-free. COST: the answer's few sentences against the card's lines, once an answer.
    /// </summary>
    public static class TextCallFresh
    {
        private const int WordsLeast = 4;   // words in a row that make a repeat: fewer are how anybody talks ("How are you?")

        /// <summary>
        /// The words with the speaker's own earlier sentences and the questions at the end left out; empty when all of it was said before. An answer
        /// that is nothing but a new question stays: it still answers. The same string when there is nothing to leave out.
        /// </summary>
        public static string Of(string words, IReadOnlyList<TextSaid> history, string label)
        {
            if (string.IsNullOrEmpty(words))
            {
                return words;
            }
            List<string> parts = Sentences(words);
            int all = parts.Count;
            var said = new List<string>();
            for (int i = 0; history != null && i < history.Count; i++)
            {
                if (string.Equals(history[i].Who, label, StringComparison.Ordinal))
                {
                    foreach (string sentence in Sentences(history[i].Said))
                    {
                        string plain = Plain(sentence, out int count);
                        if (count >= WordsLeast)
                        {
                            said.Add(plain);
                        }
                    }
                }
            }
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                if (Repeats(Plain(parts[i], out int count), count, said))
                {
                    parts.RemoveAt(i);
                }
            }
            while (parts.Count > 1 && Asks(parts[parts.Count - 1]))
            {
                parts.RemoveAt(parts.Count - 1);
            }
            return parts.Count == all ? words : string.Join(" ", parts);
        }

        private static bool Repeats(string plain, int count, List<string> said)
        {
            for (int i = 0; i < said.Count; i++)
            {
                if (plain.Contains(said[i]) || (count >= WordsLeast && said[i].Contains(plain)))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool Asks(string sentence) => sentence.EndsWith("?", StringComparison.Ordinal) || sentence.EndsWith("\uFF1F", StringComparison.Ordinal);

        // Lower-case words between single spaces, one at each end too, so that only whole words match; apostrophes left out.
        private static string Plain(string sentence, out int count)
        {
            var b = new StringBuilder(sentence.Length + 2).Append(' ');
            count = 0;
            for (int i = 0; i < sentence.Length; i++)
            {
                char c = sentence[i];
                if (c == '\'' || c == '\u2019')
                {
                    continue;
                }
                if (char.IsLetterOrDigit(c))
                {
                    count += b[b.Length - 1] == ' ' ? 1 : 0;
                    b.Append(char.ToLowerInvariant(c));
                }
                else if (b[b.Length - 1] != ' ')
                {
                    b.Append(' ');
                }
            }
            return b[b.Length - 1] == ' ' ? b.ToString() : b.Append(' ').ToString();
        }

        // Cut after ".", "?", "!" and their full-width forms where a space or the end follows.
        private static List<string> Sentences(string words)
        {
            var parts = new List<string>(4);
            int from = 0;
            for (int i = 0; words != null && i < words.Length; i++)
            {
                bool wide = words[i] == '\u3002' || words[i] == '\uFF1F' || words[i] == '\uFF01';
                if (i == words.Length - 1 || wide || ((words[i] == '.' || words[i] == '?' || words[i] == '!') && words[i + 1] == ' '))
                {
                    string part = words.Substring(from, i + 1 - from).Trim();
                    from = i + 1;
                    if (part.Length > 0)
                    {
                        parts.Add(part);
                    }
                }
            }
            return parts;
        }
    }
}
