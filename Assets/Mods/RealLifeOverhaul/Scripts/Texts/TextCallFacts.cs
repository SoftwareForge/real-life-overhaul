using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// What is true on a call, for Your own AI's card (TextRequest.ServiceFacts): when the birthday spoken of is, the speaker's or a friend's (the
    /// model took the day from an old call), and whose business a name is (it took a shop's name for a person's). Only what the talk is about, so nothing is
    /// brought up by the card itself; in words, as the facts carry no figure. Game-free. COST: a search of the last lines a typed message.
    /// </summary>
    public static class TextCallFacts
    {
        public const int Businesses = 2;   // businesses named on a card at most
        private const int NearDays = 14;   // days either side of the birthday that are counted out

        private static readonly string[] Days =
        {
            "today", "one day", "two days", "three days", "four days", "five days", "six days", "seven days", "eight days", "nine days", "ten days", "eleven days", "twelve days",
            "thirteen days", "fourteen days"
        };

        // How a birthday is spoken of in the languages the service is asked in (TextLanguages), without accents that a player leaves out.
        private static readonly string[] BirthdayWords =
        {
            "birthday", "bday", "year older", "geburtstag", "anivers", "cumplea", "anniversaire", "生日", "рожден"
        };

        /// <summary>
        /// A birthday as a fact, by the name of whose it is ("you" is the player in some lines of the card), or null when neither line speaks of one.
        /// <paramref name="inDays"/>: days until the next, 0 today.
        /// </summary>
        public static string Birthday(string whose, string asked, string said, int inDays, int yearDays)
        {
            if (!Speaks(asked) && !Speaks(said))
            {
                return null;
            }
            int ago = yearDays - inDays;
            return whose + "'s birthday " + (inDays == 0 ? "is today"
                : inDays == 1 ? "is tomorrow"
                : ago == 1 ? "was yesterday"
                : inDays <= NearDays && inDays <= ago ? "is in " + Days[inDays]
                : ago > 0 && ago <= NearDays ? "was " + Days[ago] + " ago"
                : "is weeks away");
        }

        /// <summary>
        /// A fact for each of the player's businesses the lines name, the newest line first, at most <see cref="Businesses"/>: whose it is, and that the
        /// speaker has no part in it (a small model spoke of its orders and staff as its own), left out where the fact would be cut.
        /// </summary>
        public static void Owned(IReadOnlyList<string> names, string player, string speaker, IReadOnlyList<string> newestFirst, List<string> into)
        {
            int added = 0;
            for (int l = 0; l < newestFirst.Count && added < Businesses; l++)
            {
                for (int n = 0; n < names.Count && added < Businesses; n++)
                {
                    string own = names[n] + " is " + player + "'s own business", fact = own + ", " + speaker + " has no part in it";
                    fact = fact.Length <= TextServiceExtras.ItemMost ? fact : own;
                    if (Named(newestFirst[l], names[n]) && !into.Contains(fact))
                    {
                        into.Add(fact);
                        added++;
                    }
                }
            }
        }

        private static bool Speaks(string line)
        {
            for (int i = 0; line != null && i < BirthdayWords.Length; i++)
            {
                if (line.IndexOf(BirthdayWords[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        // The whole name in the line, any case: "Threads II" is not in "Threads III".
        private static bool Named(string line, string name)
        {
            if (string.IsNullOrEmpty(line) || string.IsNullOrEmpty(name))
            {
                return false;
            }
            for (int at = line.IndexOf(name, StringComparison.OrdinalIgnoreCase); at >= 0; at = line.IndexOf(name, at + 1, StringComparison.OrdinalIgnoreCase))
            {
                int end = at + name.Length;
                if ((at == 0 || !char.IsLetterOrDigit(line[at - 1])) && (end == line.Length || !char.IsLetterOrDigit(line[end])))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
