using System;

namespace RealLifeOverhaul.Texts
{
    /// <summary>
    /// How a citizen's post for Your own AI begins. A small model opened half its posts with Just and told of its traits instead of the
    /// topic, whatever the rules said; a line of the card it does follow. Each post is given the next way, so neighbours in the feed begin
    /// differently, and one trait at most. The pack's card never has the line. Game-free. COST: none, the ways are constants.
    /// </summary>
    public static class TextOpenings
    {
        private static readonly string[] Ways =
        {
            "the thing itself and what is right or wrong with it", "a question to the neighbours", "a complaint", "a sight in the street", "an opinion",
            "what a neighbour said about it", "a small wish", "something good about it, for once", "a small thing nobody else noticed"
        };

        public static int Count => Ways.Length;

        /// <summary>True for the cards that get an opening: a citizen's post on a topic of the city.</summary>
        public static bool Has(TextIntent intent)
        {
            return intent != null && intent.Data >= TextIntents.DataV6 && intent.Key.StartsWith("citizen.post.", StringComparison.Ordinal);
        }

        /// <summary>Writes the opening of the <paramref name="n"/>th post on its card, and leaves every other post one of its traits, the rest none.</summary>
        public static void Put(TextSheet sheet, int n)
        {
            n &= int.MaxValue;
            sheet.Opening = Ways[n % Ways.Length];
            string trait = n % 2 == 0 && sheet.Traits.Count > 0 ? sheet.Traits[n / 2 % sheet.Traits.Count] : null;
            sheet.Traits.Clear();
            if (trait != null)
            {
                sheet.Traits.Add(trait);
            }
        }
    }
}
