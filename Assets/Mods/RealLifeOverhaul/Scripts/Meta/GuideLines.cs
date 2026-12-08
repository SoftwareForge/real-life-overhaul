namespace RealLifeOverhaul.Meta
{
    /// <summary>
    /// A line a feature adds to its guide page after the line that holds one of its facts, so a text added later stands where
    /// its subject is without changing the page's own text in every language. Game-free. COST: a search of the page's text.
    /// </summary>
    public static class GuideLines
    {
        /// <summary>The page with <paramref name="line"/> put after the line holding {<paramref name="fact"/>}; at the end when none holds it.</summary>
        public static string Insert(string page, string fact, string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return page;
            }
            page = page ?? string.Empty;
            int at = string.IsNullOrEmpty(fact) ? -1 : page.IndexOf("{" + fact + "}", System.StringComparison.Ordinal);
            if (at < 0)
            {
                return page.Length == 0 || page.EndsWith("\n", System.StringComparison.Ordinal) ? page + line : page + "\n" + line;
            }
            int end = page.IndexOf('\n', at);
            return end < 0 ? page + "\n" + line : page.Substring(0, end + 1) + line + "\n" + page.Substring(end + 1);
        }
    }
}
