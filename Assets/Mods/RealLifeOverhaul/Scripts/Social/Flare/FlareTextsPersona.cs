using System.Collections.Generic;
using RealLifeOverhaul.Population;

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
        public int Age;              // years; 0 not known
        public string District;      // in words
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
    /// from the real resident when there is one, else from the persona kind, the age band and the district. Game-free.
    /// COST: a few short strings a request.
    /// </summary>
    public static partial class FlareTextsPersona
    {
        public const int Most = 3;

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

        /// <summary>The words of a city person, up to <see cref="Most"/> items appended to the list (a resident's work, household, tastes; else the kind, age band, district).</summary>
        public static void Words(in FlarePersonaFacts f, int seed, List<string> into)
        {
            int from = into.Count;
            if (f.Resident)
            {
                Add(into, from, WorkWords(f));
                Add(into, from, HomeWords(f.Home, f.Children));
                Add(into, from, LikeWords(f, seed));
                if (f.Kind == FlarePersona.Grumpy)
                {
                    Add(into, from, KindWords[(int)FlarePersona.Grumpy]);
                }
                if (into.Count == from)
                {
                    Add(into, from, KindOf(f.Kind));
                    Add(into, from, Band(f.Age));
                }
                return;
            }
            Add(into, from, KindOf(f.Kind));
            Add(into, from, Band(f.Age));
            Add(into, from, string.IsNullOrWhiteSpace(f.District) ? null : "lives in " + f.District.Trim());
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

        /// <summary>An age as its decade in words ("in their thirties"); null when not told.</summary>
        public static string Band(int age)
        {
            if (age <= 0)
            {
                return null;
            }
            if (age < 13)
            {
                return "a child";
            }
            if (age < 20)
            {
                return "in their teens";
            }
            string[] decades = { "twenties", "thirties", "forties", "fifties", "sixties", "seventies" };
            return age >= 80 ? "in their eighties or older" : "in their " + decades[age / 10 - 2];
        }

        private static string KindOf(FlarePersona kind) => (int)kind >= 0 && (int)kind < KindWords.Length ? KindWords[(int)kind] : null;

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
                    return work == null ? (employer != null ? "works at " + employer : FieldWords[0]) : employer != null ? work + " at " + employer : work;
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
            return likes == null ? shop : likes.Length + 2 + shop.Length <= TextsMost ? likes + ", " + shop : likes;
        }

        private const int TextsMost = 80;   // an item's length the card keeps (TextServiceExtras.ItemMost)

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
            return string.IsNullOrWhiteSpace(name) || HasDigit(name) ? null : name.Trim();
        }

        private static void Add(List<string> into, int from, string item)
        {
            if (item != null && item.Length > 0 && into.Count - from < Most && !HasDigit(item))
            {
                into.Add(item);
            }
        }

        private static bool HasDigit(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                if (char.IsDigit(s[i]))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
