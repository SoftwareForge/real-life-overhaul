using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Tech;

// The to do list's words: every key the rows of the checks before came across is written in all three languages, with exactly the names the row gives it, and no
// key of the list is left that no row uses. Run with --tech-todo.
internal static partial class Program
{
    private static readonly SortedDictionary<string, string[]> TodoKeysSeen = new SortedDictionary<string, string[]>(StringComparer.Ordinal);   // key, and its pairs' names
    private static readonly HashSet<string> TodoLongKeys = new HashSet<string>(StringComparer.Ordinal), TodoTextsAsked = new HashSet<string>(StringComparer.Ordinal);
    private static readonly HashSet<TodoKind> TodoKindsSeen = new HashSet<TodoKind>();

    /// <summary>The checks' words: the key itself. What is asked for by key is noted, for TodoWorkTexts.</summary>
    private sealed class TodoWords : IStudioFormat
    {
        public string Money(long cents) => "$" + cents / 100;

        public string Whole(long n) => n.ToString();

        public string Mille(int thousandths) => thousandths / 10 + "%";

        public string Day(int day) => "day " + day;

        public string Text(string key)
        {
            TodoTextsAsked.Add(key);
            return key;
        }
    }

    private static void TodoNote(TechTask t)
    {
        TodoKindsSeen.Add(t.Kind);
        Check(t.What != null && t.How != null && t.Who != null && t.About != null && t.Leave != null && t.Main != null && t.Main.Key != null && !string.IsNullOrEmpty(t.Firm)
            && (t.Main.Act != TodoAct.Open || t.Main.Tab >= 0), "todo texts: " + t.Id + " says what, how, who, about and what happens if it is left, and has a button");
        TodoNote(t.What, false);
        TodoNote(t.How, false);
        TodoNote(t.Who, false);
        TodoNote(t.About, true);
        TodoNote(t.Leave, true);
        foreach (ViewLine l in t.WhoLines)
        {
            TodoNote(l, true);
        }
        foreach (TodoPress p in new[] { t.Main, t.Other, t.Refuse })
        {
            if (p != null)
            {
                TodoNote(new ViewLine { Key = p.Key, Pairs = p.Pairs }, false);
            }
        }
    }

    private static void TodoNote(ViewLine l, bool sentence)
    {
        if (l == null)
        {
            return;
        }
        var names = new string[(l.Pairs?.Length ?? 0) / 2];
        for (int i = 0; i < names.Length; i++)
        {
            names[i] = l.Pairs[2 * i];
            Check(!string.IsNullOrEmpty(l.Pairs[2 * i + 1]), "todo texts: " + l.Key + " has a value for " + names[i]);
        }
        Array.Sort(names, StringComparer.Ordinal);
        if (TodoKeysSeen.TryGetValue(l.Key, out string[] before))
        {
            Check(string.Join(",", before) == string.Join(",", names), "todo texts: " + l.Key + " is always given the same names");
        }
        TodoKeysSeen[l.Key] = names;
        if (sentence)
        {
            TodoLongKeys.Add(l.Key);
        }
    }

    private static string[] TodoNamesIn(string text)
    {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, @"\{(\w+)\}"))
        {
            names.Add(m.Groups[1].Value);
        }
        var all = new string[names.Count];
        names.CopyTo(all);
        return all;
    }

    private static void TodoWorkTexts()
    {
        var keys = new SortedDictionary<string, string[]>(TodoKeysSeen, StringComparer.Ordinal);
        foreach (TodoKind kind in TodoKindsSeen)
        {
            if (!TodoRules.Never(kind))
            {
                keys[TodoRules.ManyKey(kind)] = new[] { "count", "firm" };
            }
        }
        foreach (ShortRole role in (ShortRole[])Enum.GetValues(typeof(ShortRole)))
        {
            string name = "reallife_todo_role_" + role.ToString().ToLowerInvariant();
            keys[name + "_one"] = new string[0];
            keys[name + "_many"] = new[] { "count" };
            if (role <= ShortRole.Designers)
            {
                keys[name + "_most"] = new string[0];
            }
        }
        foreach (string asked in TodoTextsAsked)
        {
            if (!keys.ContainsKey(asked))
            {
                keys[asked] = new string[0];
            }
        }
        TodoKind[] collected =
        {
            TodoKind.Offer, TodoKind.Tender, TodoKind.NobodyCanWork, TodoKind.ContractLate, TodoKind.ContractFailing, TodoKind.ContractUnhappy, TodoKind.ContractSlipping, TodoKind.SupportShort,
            TodoKind.NobodyBuilds, TodoKind.TicketsUnanswered, TodoKind.Milestone, TodoKind.HitBonus, TodoKind.ReadyToLaunch, TodoKind.NoProduct, TodoKind.ConceptWaits, TodoKind.Playtest,
            TodoKind.Register, TodoKind.RoleLacking, TodoKind.SessionOutage, TodoKind.SessionIncident, TodoKind.SessionSpike, TodoKind.SessionScope, TodoKind.SessionRevision, TodoKind.SessionDue,
            TodoKind.SessionFounding, TodoKind.SessionNoDesks, TodoKind.NoSeat, TodoKind.Leaving, TodoKind.RivalOffer, TodoKind.GameOffer, TodoKind.Raise, TodoKind.GameComplaint, TodoKind.Promotion,
            TodoKind.Burnout, TodoKind.HireCannotStart, TodoKind.CounterOffer, TodoKind.RivalBid, TodoKind.Applicants, TodoKind.AdEndedEmpty, TodoKind.RepayDemand, TodoKind.TargetMissed,
            TodoKind.SaleNotDone, TodoKind.ListingBlocked, TodoKind.Strike, TodoKind.HandOverStuck, TodoKind.TermSheet, TodoKind.RoundOpen, TodoKind.BoardQuestion, TodoKind.DirectorLoan,
            TodoKind.OfferToBuy, TodoKind.BakeOff, TodoKind.Roadshow, TodoKind.FoundersAsk, TodoKind.FollowOn, TodoKind.CentreDown, TodoKind.CostsUnpaid, TodoKind.LicenceEnded, TodoKind.LicenceEnds,
            TodoKind.TooFewTechnicians, TodoKind.ReviewDue, TodoKind.GrowthBlocked
        };
        Check(TodoKindsSeen.SetEquals(collected), "todo texts: the checks before came across every kind (" + TodoKindsSeen.Count + " of " + collected.Length + ")");
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("todo texts", words, codes))
        {
            return;
        }
        for (int l = 0; l < codes.Length; l++)
        {
            foreach (KeyValuePair<string, string[]> k in keys)
            {
                bool there = words[l].TryGetValue(k.Key, out string text) && !string.IsNullOrWhiteSpace(text);
                if (l >= ModLanguages.Required)
                {
                    continue;   // a language of the community falls back to English
                }
                Check(there, "todo texts: " + k.Key + " is written in " + codes[l]);
                if (!there)
                {
                    continue;
                }
                Check(string.Join(",", TodoNamesIn(text)) == string.Join(",", k.Value),
                    "todo texts: " + k.Key + " in " + codes[l] + " uses exactly the names it is given, " + string.Join(", ", k.Value) + " (" + text + ")");
                if (!k.Key.StartsWith("reallife_todo_", StringComparison.Ordinal))
                {
                    continue;
                }
                string bare = System.Text.RegularExpressions.Regex.Replace(text, @"\{\w+\}", "00");
                Check(text.IndexOf('\u2013') < 0 && text.IndexOf('\u2014') < 0 && bare.Length <= (TodoLongKeys.Contains(k.Key) ? 190 : 32),
                    "todo texts: " + k.Key + " in " + codes[l] + " is short (" + text + ")");
                bool same = codes[l] == "pt" && k.Key.StartsWith("reallife_todo_role_designers_", StringComparison.Ordinal);   // a designer is called so in Portuguese too
                Check(l == 0 || same || text != words[0][k.Key], "todo texts: " + k.Key + " in " + codes[l] + " is no English copy (" + text + ")");
            }
        }
        // no text of these pieces that no row uses; those of the list's own rules are TodoWhenTexts'
        foreach (string key in words[0].Keys)
        {
            if (key.StartsWith("reallife_todo_", StringComparison.Ordinal) && !key.StartsWith("reallife_todo_when_", StringComparison.Ordinal) && key != "reallife_todo_open"
                && key != "reallife_todo_applicants")
            {
                Check(keys.ContainsKey(key), "todo texts: " + key + " is used by a row");
            }
        }
    }
}
