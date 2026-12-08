using System.Collections.Generic;
using RealLifeOverhaul.Population;
using RealLifeOverhaul.Texts;

namespace RealLifeOverhaul.Flare
{
    /// <summary>Where a resident lives, in a word.</summary>
    public enum FlareHome
    {
        Unknown = 0,
        Alone = 1,
        Partner = 2,   // with a partner (and children if any)
        Parents = 3,   // still with their parents
        Shared = 4     // with others who are neither
    }

    /// <summary>What is known of a city person for their persona; filled by the director, read by <see cref="FlareTextsPersona"/>.</summary>
    public struct FlarePersonaFacts
    {
        public FlarePersona Kind;
        public int Age;              // years, the card's own (the face's); 0 not known. Never the resident's real age: the card says this one
        public bool Resident;        // a real resident of Living population stands behind them
        public Status Status;
        public Field Field;
        public string Employer;      // the employer's name; null for none
        public FlareHome Home;
        public int Children;         // children under age at home
        public uint Tastes;          // the household's interest bits
        public string Regular;       // the shop they follow; null for none
        public string EmployerKey;   // the population's key of the employer's business, for the director to name
        public string RegularKey;    // ...of the shop they follow
    }

    /// <summary>
    /// The persona of a city person in the words only your own AI's card carries: a few items about who they are, digit-free and three at most,
    /// from the real resident when there is one, else from the persona kind. What the card's who and style lines already say (age, district,
    /// grumpy) is left out, and so is an item that does not fit the card's age. Game-free. COST: a few short strings a request.
    /// </summary>
    public static partial class FlareTextsPersona
    {
        public const int Most = 3;

        // The card's age against the resident's real status and household: an item that would contradict the age is dropped.
        public const int RetiredLeast = 55;     // "retired" from this age
        public const int StudentBelow = 35;     // "a student" and "at school" below this age
        public const int ParentsBelow = 40;     // "lives with their parents" below this age
        public const int ChildrenLeast = 20;    // children (and "a parent") from this age

        private static readonly string[] KindWords =
        {
            "commutes to work", "loves eating out", "a parent", "a student", "retired", "into fitness", "grumpy", "likes a night out"
        };

        private static readonly string[] FieldWords =
        {
            "works in a job", "works in service", "works in the trades", "works in an office", "works in a professional job", "works in tech",
            "works in a creative job", "works in the public sector", "works in management"
        };

        // By the taste's bit (GenerateRules.TasteKinds); "" for one with no words.
        private static readonly string[] TasteWords =
        {
            "fashion", "gadgets", "books", "nights out", "fitness", "the theatre", "the cinema", "gaming", "eating out", "home decor", "flowers",
            "jewellery", string.Empty, string.Empty, "the casino", "coffee", "self-care"
        };

        private static readonly string[] NicheWords = { "food", "fashion", "fitness", "nightlife", "tech", "local news", "business" };

        /// <summary>
        /// The words of a city person, up to <see cref="Most"/> items appended to the list: a resident's work, household and tastes, else the
        /// persona kind. Items that do not fit <c>f.Age</c> (the card's) are left out; none at all is a fine answer.
        /// </summary>
        public static void Words(in FlarePersonaFacts f, int seed, List<string> into)
        {
            int from = into.Count;
            if (f.Resident)
            {
                Add(into, from, Fits(WorkWords(f), f.Age));
                Add(into, from, Fits(HomeWords(f.Home, f.Age >= ChildrenLeast || f.Age <= 0 ? f.Children : 0), f.Age));
                Add(into, from, LikeWords(f, seed));
                if (into.Count > from)
                {
                    return;
                }
            }
            Add(into, from, Fits(KindOf(f.Kind), f.Age));
        }

        /// <summary>A friend's words from their own job and tastes; two tastes at most.</summary>
        public static void FriendWords(string job, FlareTaste taste, List<string> into)
        {
            int from = into.Count;
            if (!string.IsNullOrWhiteSpace(job))
            {
                string j = job.Trim();
                if (char.IsUpper(j[0]) && (j.Length == 1 || !char.IsUpper(j[1])))
                {
                    j = char.ToLowerInvariant(j[0]) + j.Substring(1);
                }
                Add(into, from, "works as " + ("aeiou".IndexOf(j[0]) >= 0 ? "an " : "a ") + j);
            }
            int tastes = 0;
            tastes += AddTaste(into, from, taste, FlareTaste.Sport, "into fitness", tastes);
            tastes += AddTaste(into, from, taste, FlareTaste.Food, "loves eating out", tastes);
            tastes += AddTaste(into, from, taste, FlareTaste.Night, "likes a night out", tastes);
            AddTaste(into, from, taste, FlareTaste.Cheers, "kind-hearted", tastes);
        }

        /// <summary>An influencer's niche: "posts about fashion".</summary>
        public static void InfluencerWords(FlareNiche niche, List<string> into)
        {
            int n = (int)niche;
            if (n >= 0 && n < NicheWords.Length)
            {
                Add(into, into.Count, "posts about " + NicheWords[n]);
            }
        }

        // The item unless it contradicts the card's age; an age not told (0) contradicts nothing.
        private static string Fits(string item, int age)
        {
            if (item == null || age <= 0)
            {
                return item;
            }
            switch (item)
            {
                case "retired": return age >= RetiredLeast ? item : null;
                case "a student":
                case "at school": return age < StudentBelow ? item : null;
                case "lives with their parents": return age < ParentsBelow ? item : null;
                case "a parent": return age >= ChildrenLeast ? item : null;
                default: return item;
            }
        }

        // The kind's words; none for the grumpy: the card's style line says grumpy already.
        private static string KindOf(FlarePersona kind) => (int)kind >= 0 && (int)kind < KindWords.Length && kind != FlarePersona.Grumpy ? KindWords[(int)kind] : null;

        private static string WorkWords(in FlarePersonaFacts f)
        {
            switch (f.Status)
            {
                case Status.Pupil: return "at school";
                case Status.Student: return "a student";
                case Status.Unemployed: return "out of work and looking";
                case Status.Retired: return "retired";
                case Status.Home: return "stays at home";
                case Status.Worker:
                    string employer = Name(f.Employer);
                    string work = (int)f.Field > 0 && (int)f.Field < FieldWords.Length ? FieldWords[(int)f.Field] : null;
                    string plain = work ?? FieldWords[0];
                    string at = employer == null ? null : work == null ? "works at " + employer : work + " at " + employer;
                    return at != null && at.Length <= TextServiceExtras.ItemMost ? at : plain;   // a name too long for the item is left out, not cut
                default: return null;
            }
        }

        private static string HomeWords(FlareHome home, int children)
        {
            string kids = children <= 0 ? null : children == 1 ? "a child" : children == 2 ? "two children" : children == 3 ? "three children" : "many children";
            switch (home)
            {
                case FlareHome.Partner: return kids != null ? "lives with a partner and " + kids : "lives with a partner";
                case FlareHome.Parents: return "lives with their parents";
                case FlareHome.Alone:
                case FlareHome.Shared:
                    return kids != null ? "a parent of " + kids : home == FlareHome.Alone ? "lives alone" : "shares a home";
                default: return null;
            }
        }

        // Up to two of the household's tastes, starting at a seed's bit so one person is not always the first kind; with the shop they are a regular at.
        private static string LikeWords(in FlarePersonaFacts f, int seed)
        {
            string first = null, second = null;
            int start = (seed & int.MaxValue) % TasteWords.Length;
            for (int k = 0; k < TasteWords.Length && second == null; k++)
            {
                int bit = (start + k) % TasteWords.Length;
                if ((f.Tastes & (1u << bit)) == 0 || TasteWords[bit].Length == 0)
                {
                    continue;
                }
                if (first == null)
                {
                    first = TasteWords[bit];
                }
                else
                {
                    second = TasteWords[bit];
                }
            }
            string regular = Name(f.Regular);
            string likes = first == null ? null : "likes " + first + (second != null ? " and " + second : string.Empty);
            if (regular == null)
            {
                return likes;
            }
            string shop = "a regular at " + regular;
            return likes == null ? shop : likes.Length + 2 + shop.Length <= TextServiceExtras.ItemMost ? likes + ", " + shop : likes;
        }

        private static int AddTaste(List<string> into, int from, FlareTaste has, FlareTaste taste, string words, int added)
        {
            if ((has & taste) == 0 || added >= 2)
            {
                return 0;
            }
            int before = into.Count;
            Add(into, from, words);
            return into.Count - before;
        }

        // A name without a figure in it, or null.
        private static string Name(string name)
        {
            return string.IsNullOrWhiteSpace(name) || TextServiceExtras.HasDigit(name) ? null : name.Trim();
        }

        private static void Add(List<string> into, int from, string item)
        {
            if (item != null && item.Length > 0 && into.Count - from < Most && !TextServiceExtras.HasDigit(item))
            {
                into.Add(item);
            }
        }
    }
}
