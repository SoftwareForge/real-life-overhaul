using System.Text;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// A line with its explanations under it, as one text of the white card (InfoBox.LineWith): the line's label up to its colon
    /// in bold, each explanation on a line of its own, indented, smaller and muted. Game-free; checked offline (ContractCheck TeamLinesChecks).
    /// </summary>
    public static class LineGroupRules
    {
        public const string Indent = "1.6em";   // an explanation's left edge, wrapped lines included
        public const string Size = "90%";
        public const int LongestLabel = 60;     // a colon further in is a sentence's, not a label's

        /// <summary>The words up to the first colon (":" or the full-width "：") in bold; the line as it is without such a label.</summary>
        public static string Lead(string head)
        {
            if (string.IsNullOrEmpty(head))
            {
                return string.Empty;
            }
            int colon = -1;
            for (int i = 0; i < head.Length && i <= LongestLabel; i++)
            {
                char c = head[i];
                if (c == '<')
                {
                    return head;   // marks of its own before the label: left alone
                }
                if (c == ':' || c == '：')
                {
                    colon = i;
                    break;
                }
            }
            if (colon <= 0)
            {
                return head;
            }
            return "<b>" + head.Substring(0, colon + 1) + "</b>" + head.Substring(colon + 1);
        }

        /// <summary>One explanation: indented, smaller, in its colour (hex without '#': the muted one, or its tone's).</summary>
        public static string Under(string words, string hex)
        {
            return "<indent=" + Indent + "><size=" + Size + "><color=#" + hex + ">" + words + "</color></size></indent>";
        }

        /// <summary>The line (<see cref="Lead"/>) and the first <paramref name="count"/> explanations, each in its colour; empty ones left out.</summary>
        public static string Compose(string head, string[] under, string[] hex, int count)
        {
            var sb = new StringBuilder(Lead(head));
            for (int i = 0; under != null && i < count && i < under.Length; i++)
            {
                if (!string.IsNullOrEmpty(under[i]))
                {
                    sb.Append('\n').Append(Under(under[i], hex != null && i < hex.Length && !string.IsNullOrEmpty(hex[i]) ? hex[i] : "808080"));
                }
            }
            return sb.ToString();
        }
    }
}
