using System.Text.RegularExpressions;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// A numbered street ("on 5th and 42nd", "7th Street") is no figure the card has to give: this city's streets are called so. A day of a month, a
    /// place in a row, a time and a price stay figures. Game-free. COST: one pass of a regular expression over a line.
    /// </summary>
    public static partial class TextCheck
    {
        private const string Ordinal = @"(?<![\w.,:$])\d{0,2}(?:1st|2nd|3rd|[04-9]th|(?<=1)[1-3]th)(?!\w)";
        private const string NoDay = @"(?!\s+(?:of|jan|feb|mar|apr|may|jun|jul|aug|sep|oct|nov|dec|floor|place|birthday|time|day))";

        private static readonly Regex Street = new Regex(
            @"(?<=\b(?:on|at|near|along|down|off|past|between|across|around|corner\s+of)\s+(?:(?:east|west|e|w)\s+)?)" + Ordinal + NoDay + @"(?:\s+(?:and|&)\s+" + Ordinal + NoDay + ")?"
            + "|" + Ordinal + @"(?=\s+(?:st|street|ave|avenue)\b)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // The words with the numbers of numbered streets taken out, for the check of figures; the same string when there are none.
        private static string NoStreets(string words) => Street.Replace(words, string.Empty);
    }
}
