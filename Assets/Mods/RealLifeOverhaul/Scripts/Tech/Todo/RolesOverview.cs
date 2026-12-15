using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Tech
{
    /// <summary>One line of Open Roles' "Missing now": a role short at a firm, what for, and what is being done about it.</summary>
    public sealed class MissingLine
    {
        public RoleShort Short;
        public string Who;                      // "2 engineers", in words
        public ViewLine For;                    // the firm and what the people are wanted for
        public ViewLine State;                  // what is being done: nothing yet, the ad, the manager looking
        public CellTone Tone;
        public TodoPress Press;                 // a new ad for it (TodoAct.NewAd), or the applicants or ads of the help under way
    }

    /// <summary>One line of Open Roles' "Waiting for you": a kind of answer the player owes, how many people wait for it, and the first of them.</summary>
    public sealed class WaitLine
    {
        public string Key;
        public int Count;                       // people, not rows: a group row counts its parts
        public CellTone Tone;
        public TodoPress Press;                 // the first person's page, or the applicants
    }

    /// <summary>
    /// Who on the whole team waits for the player's answer, by the to do list's own people rules run at every business and data centre (TodoPeople.Waits,
    /// TodoHiring.Waits): one source for Open Roles' "Waiting for you" and the team table's pins, so the two never disagree. At the tech firms it gives the list's rows.
    /// </summary>
    public sealed class TeamWaits
    {
        public readonly TodoList Rows = new TodoList();   // ungrouped: one row a person or applicant
        private readonly Dictionary<string, int> _days = new Dictionary<string, int>(64, StringComparer.Ordinal);

        public void Read(TodoWorld w, IReadOnlyList<TodoPerson> people)
        {
            Rows.Tasks.Clear();
            Rows.Handled = 0;
            _days.Clear();
            for (int i = 0; i < people.Count; i++)
            {
                int from = Rows.Tasks.Count;
                TodoPeople.Waits(w, people[i], Rows);
                for (int k = from; k < Rows.Tasks.Count; k++)
                {
                    TechTask t = Rows.Tasks[k];
                    if (RolesOverview.Waits(t))
                    {
                        string id = people[i].File.Id;
                        int day = t.Day > 0 ? t.Day : RolesOverview.NoDay;
                        _days[id] = _days.TryGetValue(id, out int was) ? Math.Min(was, day) : day;
                    }
                }
            }
            TodoHiring.Waits(w, Rows);
        }

        /// <summary>The day somebody waits for an answer by, as their row gives it (<see cref="RolesOverview.NoDay"/> without one); -1 for somebody who waits for nothing.</summary>
        public int DayOf(string id) => id != null && _days.TryGetValue(id, out int day) ? day : -1;
    }

    /// <summary>
    /// What Open Roles shows with nothing picked, read off the to do list so the two never disagree: the roles short (the very RoleShort values the rows ask
    /// for), the answers that wait, the order of the team table, and the ad a shortage opens. Game-free: EconomyCheck compiles this file.
    /// </summary>
    public static class RolesOverview
    {
        public const int NoDay = int.MaxValue;   // WaitDay of somebody who waits without a last day

        /// <summary>
        /// Keeps the roles short that the rows ask for or wait on, each row's with its own number (the same shortage once). Called by TodoRules.Finish before
        /// it groups, since a group keeps no part's buttons; safe to call again. A replacement for somebody leaving is no role short yet.
        /// </summary>
        public static void Gather(TodoList list)
        {
            for (int i = 0; i < list.Tasks.Count; i++)
            {
                TechTask t = list.Tasks[i];
                if (t.Kind == TodoKind.Leaving)
                {
                    continue;
                }
                Keep(list.Missing, t.Main?.Short);
                Keep(list.Missing, t.Other?.Short);
            }
        }

        private static void Keep(List<RoleShort> into, RoleShort r)
        {
            if (r == null || r.Count <= 0)
            {
                return;
            }
            for (int i = 0; i < into.Count; i++)
            {
                RoleShort k = into[i];
                if (k == r || k.Place == r.Place && k.Role == r.Role && k.Count == r.Count && k.Contract == r.Contract && k.Product == r.Product)
                {
                    return;
                }
            }
            into.Add(r);
        }

        // Support and testers short by the numbers where the firm's list has no entry for them, as the Firms table's Short of reads them (FirmOverview.Gaps).
        private static void Gaps(TodoWorld w, TodoList list, TodoPlace p, List<RoleShort> into)
        {
            List<TeamGap> gaps = FirmOverview.Gaps(w, list, p, p.File != null ? p.File.Kind : p.Firm.Kind);
            for (int i = 0; i < gaps.Count; i++)
            {
                TeamGap g = gaps[i];
                if (g.State != GapState.Short || g.Count <= 0 || TodoLines.ShortOf(p, g.Role) != null || into.Exists(r => r.Place == p.Place && r.Role == g.Role))
                {
                    continue;
                }
                into.Add(new RoleShort { Role = g.Role, Place = p.Place, Firm = p.Name, Count = g.Count, Harm = g.Tone == CellTone.Red });
            }
        }

        /// <summary>The lines of "Missing now": what nobody looks for yet first, the harmful of those first, then the help under way, each in the list's order.</summary>
        public static void Missing(TodoWorld w, TodoList list, List<MissingLine> into)
        {
            IStudioFormat fmt = w.Format;
            FirmsFile firms = w.Firms;
            var all = new List<RoleShort>(list.Missing);
            for (int i = 0; i < w.Places.Count; i++)
            {
                Gaps(w, list, w.Places[i], all);   // a gap with no row: testers short with some there
            }
            for (int pass = 0; pass < 3; pass++)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    RoleShort r = all[i];
                    int kind = r.UnderWay ? 2 : r.Harm ? 0 : 1;
                    if (kind == pass)
                    {
                        into.Add(Line(r, fmt, firms));
                    }
                }
            }
        }

        private static MissingLine Line(RoleShort r, IStudioFormat fmt, FirmsFile firms)
        {
            var m = new MissingLine { Short = r, Who = TodoLines.People(fmt, r.Role, r.Count), For = ForWhat(r, firms) };
            if (!r.UnderWay)
            {
                m.State = new ViewLine { Key = "reallife_roles_missing_find" };
                m.Tone = r.Harm ? CellTone.Red : CellTone.Orange;
                m.Press = new TodoPress { Act = TodoAct.NewAd, Place = r.Place, Tab = TodoRules.TabRoles, Short = r };
                return m;
            }
            // as the row under way says it and opens it (TodoLines.UnderWay)
            m.State = r.AdUntil > 0 ? TodoLines.AdWords(r) : TodoLines.Line("under_looks", "name", r.LooksName);
            m.Tone = CellTone.Grey;
            m.Press = new TodoPress { Act = TodoAct.Applicants, Place = r.Place, Tab = TodoRules.TabRoles, Arg = r.Applicants > 0 ? 0 : TodoLines.AdsOnly, Short = r };
            return m;
        }

        // The firm, and what the people are wanted for: the client whose day is missed, the product nobody builds, or what the role does there.
        private static ViewLine ForWhat(RoleShort r, FirmsFile firms)
        {
            string client = r.Contract != 0 ? firms?.ContractOf(r.Contract)?.Client : null, product = r.Product != 0 ? firms?.ProductOf(r.Product)?.Name : null;
            if (!string.IsNullOrEmpty(client))
            {
                return Says("reallife_roles_missing_client", "firm", r.Firm, "client", client);
            }
            if (!string.IsNullOrEmpty(product))
            {
                return Says("reallife_roles_missing_product", "firm", r.Firm, "product", product);
            }
            switch (r.Role)
            {
                case ShortRole.Support: return Says("reallife_roles_missing_support", "firm", r.Firm);
                case ShortRole.Reliability:
                case ShortRole.Security: return Says("reallife_roles_missing_customers", "firm", r.Firm);
                case ShortRole.Testers: return Says("reallife_roles_missing_testers", "firm", r.Firm);
                case ShortRole.Sellers: return Says("reallife_roles_missing_sellers", "firm", r.Firm);
                default: return Says("reallife_roles_missing_work", "firm", r.Firm);
            }
        }

        /// <summary>
        /// The line at the top of a new ad opened from a shortage: "For Northside Web: 2 engineers short for Harlow &amp; Sons." The client or product only where
        /// the shortage has one. Without a shortage (<paramref name="r"/> null: an ad that ended empty, somebody to replace) the firm alone.
        /// </summary>
        public static ViewLine Reason(IStudioFormat fmt, FirmsFile firms, RoleShort r, string firm)
        {
            if (r == null)
            {
                return Says("reallife_roles_ad_reason_firm", "firm", firm);
            }
            string who = TodoLines.People(fmt, r.Role, r.Count);
            string client = r.Contract != 0 ? firms?.ContractOf(r.Contract)?.Client : null, product = r.Product != 0 ? firms?.ProductOf(r.Product)?.Name : null;
            return !string.IsNullOrEmpty(client) ? Says("reallife_roles_ad_reason_client", "firm", r.Firm, "who", who, "client", client)
                : !string.IsNullOrEmpty(product) ? Says("reallife_roles_ad_reason_product", "firm", r.Firm, "who", who, "product", product)
                : Says("reallife_roles_ad_reason", "firm", r.Firm, "who", who);
        }

        /// <summary>The level a new ad for a role starts at: the middle one, within the role's levels.</summary>
        public static int AdLevel(int role)
        {
            RoleDef r = TalentCatalogue.Role(role);
            return TalentCatalogue.Clamp(TalentCatalogue.Mid, r.LeastLevel, r.MostLevel);
        }

        private static ViewLine Says(string key, params string[] pairs) => new ViewLine { Key = key, Pairs = pairs };

        // ---------------------------------------------------------------- waiting for you

        private static readonly string[] WaitKeys =
        {
            "reallife_roles_wait_offers", "reallife_roles_wait_raises", "reallife_roles_wait_seats", "reallife_roles_wait_applicants"
        };

        // Which line a kind of row counts on: the offers (the sector's and the game's own), raises, no desk or shift, applicants who wait for an answer; -1 none.
        private static int WaitOf(TodoKind kind)
        {
            switch (kind)
            {
                case TodoKind.RivalOffer:
                case TodoKind.GameOffer: return 0;
                case TodoKind.Raise: return 1;
                case TodoKind.NoSeat: return 2;
                case TodoKind.Applicants:
                case TodoKind.CounterOffer:
                case TodoKind.RivalBid: return 3;
                default: return -1;
            }
        }

        /// <summary>A row of somebody waiting for the player's answer, not yet taken care of.</summary>
        public static bool Waits(TechTask t) => WaitOf(t.Kind) >= 0 && t.Urgency != TodoUrgency.UnderWay;

        /// <summary>
        /// The lines of "Waiting for you", in that order and only those with somebody: each counts the people the list's rows of its kinds stand for (a group row as many
        /// as its parts), and opens the first of them in the list's order, the applicants on their tab.
        /// </summary>
        public static void Waiting(TodoList list, List<WaitLine> into)
        {
            var lines = new WaitLine[WaitKeys.Length];
            for (int i = 0; i < list.Tasks.Count; i++)
            {
                TechTask t = list.Tasks[i];
                if (!Waits(t))
                {
                    continue;
                }
                int w = WaitOf(t.Kind);
                if (lines[w] == null)
                {
                    lines[w] = new WaitLine { Key = WaitKeys[w], Tone = w == 0 ? CellTone.Red : w < 3 ? CellTone.Orange : CellTone.Plain };
                    lines[w].Press = w == 3 ? new TodoPress { Act = TodoAct.Applicants, Place = t.Place, Tab = TodoRules.TabRoles }
                        : new TodoPress { Act = TodoAct.Person, Place = t.Place, Tab = TodoRules.TabRoles, Pick = t.Pick ?? (t.Picks.Count > 0 ? t.Picks[0] : null) };
                }
                lines[w].Count += Math.Max(1, t.Count);
            }
            for (int w = 0; w < lines.Length; w++)
            {
                if (lines[w] != null)
                {
                    into.Add(lines[w]);
                }
            }
        }

        // ---------------------------------------------------------------- the team table

        /// <summary>
        /// The day by which somebody waits for an answer, as their row says it: a rival's offer its last day, a raise the day before it counts as refused (as the
        /// to do list has it), a promotion none (<see cref="NoDay"/>); -1 for somebody who waits for nothing.
        /// </summary>
        public static int WaitDay(Profile p, int day, bool promote)
        {
            if (TalentRules.OfferOpen(p, day))
            {
                return p.PoachDay;
            }
            if (p.RaiseAsk > 0)
            {
                return p.AskEnd > 0 ? p.AskEnd - 1 : NoDay;
            }
            return promote ? NoDay : -1;
        }

        /// <summary>The order the team's rows are written in: who waits first, the earliest day on top, then everybody else as they come. <paramref name="days"/> by WaitDay.</summary>
        public static void Order(List<int> days, List<int> into)
        {
            into.Clear();
            for (int i = 0; i < days.Count; i++)
            {
                if (days[i] >= 0)
                {
                    into.Add(i);
                }
            }
            into.Sort((a, b) => days[a] != days[b] ? days[a].CompareTo(days[b]) : a.CompareTo(b));
            for (int i = 0; i < days.Count; i++)
            {
                if (days[i] < 0)
                {
                    into.Add(i);
                }
            }
        }
    }
}
