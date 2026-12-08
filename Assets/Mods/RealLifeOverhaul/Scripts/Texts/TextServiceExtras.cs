using System.Collections.Generic;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// What only the AI service's card carries on top of the pack's: the speaker's persona (traits line) and extra facts (facts
    /// line), capped so the whole request stays small. Called by <c>TextsHub.ToService</c> alone; the pack's card, its fallback and
    /// the spec writer never read them. COST: a few short strings a request.
    /// </summary>
    public static class TextServiceExtras
    {
        public const int PersonaMost = 3;   // persona items on the traits line
        public const int FactsMost = 3;     // service facts on the facts line
        public const int ItemMost = 80;     // characters of each item

        /// <summary>Appends the request's persona to the sheet's traits and its service facts to the sheet's facts.</summary>
        public static void Add(TextRequest r, TextSheet sheet)
        {
            Append(r.Who.Persona, PersonaMost, sheet.Traits);
            Append(r.ServiceFacts, FactsMost, sheet.Facts);
        }

        private static void Append(List<string> from, int most, List<string> to)
        {
            if (from == null)
            {
                return;
            }
            int added = 0;
            for (int i = 0; i < from.Count && added < most; i++)
            {
                string item = Cut(TextIntents.Plain(from[i]).Trim());
                if (item.Length > 0 && !HasDigit(item))
                {
                    to.Add(item);
                    added++;
                }
            }
        }

        // A figure on the card would let a made-up one through the checker; the words never carry one.
        public static bool HasDigit(string item)
        {
            for (int i = 0; i < item.Length; i++)
            {
                if (char.IsDigit(item[i]))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>An item cut to <see cref="ItemMost"/> characters, never in the middle of a surrogate pair.</summary>
        public static string Cut(string item)
        {
            if (item.Length <= ItemMost)
            {
                return item;
            }
            int end = ItemMost;
            if (char.IsHighSurrogate(item[end - 1]))
            {
                end--;
            }
            return item.Substring(0, end).TrimEnd();
        }
    }
}
