using System;
using System.Text;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The game-free part of a table cell's tooltip (<see cref="CellTip"/>): whether a cell wants one, and the words it shows.
    /// ContractCheck compiles this part alone (CellTipChecks.cs). Cost: nothing a frame; asked only as the pointer comes to a cell.
    /// </summary>
    internal sealed partial class CellTip
    {
        /// <summary>True for a cut text with something to read: not empty, not a dash, not tags alone.</summary>
        internal static bool Wants(bool truncated, string text)
        {
            if (!truncated || string.IsNullOrEmpty(text))
            {
                return false;
            }
            int seen = 0;
            char first = ' ';
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<')
                {
                    int end = text.IndexOf('>', i + 1);
                    if (end > 0)
                    {
                        i = end;   // a tag shows nothing of itself
                        continue;
                    }
                }
                if (char.IsWhiteSpace(c))
                {
                    continue;
                }
                if (seen++ == 0)
                {
                    first = c;
                }
            }
            return seen > 1 || (seen == 1 && first != '-' && first != '\u2013' && first != '\u2014');
        }

        /// <summary>The cell's words without sprite tags (the tooltip cannot draw the cell's icons); other rich text is kept.</summary>
        internal static string Plain(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }
            if (text.IndexOf("<sprite", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return text;
            }
            var words = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                int end = Sprite(text, i) ? text.IndexOf('>', i) : -1;
                if (end < 0)
                {
                    words.Append(text[i]);
                    i++;
                    continue;
                }
                i = end + 1;
                if (words.Length > 0 && words[words.Length - 1] == ' ' && i < text.Length && text[i] == ' ')
                {
                    i++;   // the spaces on either side of the icon become one
                }
            }
            return words.ToString().Trim();
        }

        // "<sprite" followed by '=', a space or '>', in any case.
        private static bool Sprite(string text, int at)
        {
            const string open = "<sprite";
            if (at + open.Length >= text.Length || string.Compare(text, at, open, 0, open.Length, StringComparison.OrdinalIgnoreCase) != 0)
            {
                return false;
            }
            char next = text[at + open.Length];
            return next == '=' || next == ' ' || next == '>';
        }
    }
}
