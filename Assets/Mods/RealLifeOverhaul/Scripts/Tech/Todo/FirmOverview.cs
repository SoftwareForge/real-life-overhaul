using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// A firm's first page and its row in the Firms table: its tasks as the to do list has them, its team on a usual working day with what the list says it lacks, and where a
    /// day's work goes (FirmToday). Every figure it shares with the list or the other pages is read from the same place: the list's rows, the firm's missing roles (RoleShort)
    /// and its kept forecast. Game-free. COST: a pass over the list and one over the firm's contracts and products; the forecast is the one the list was built with.
    /// </summary>
    public static class FirmOverview
    {
        // the keys' start, so the source holds no key prefix as a literal
        private const string Mod = "reallife", Tech = Mod + "_tech_", P = Tech + "fpage_", Over = Tech + "over_";
        private const string None = "-";
        public const int MostTasks = 5;

        // ---------------------------------------------------------------- the page

        /// <summary>The page of a firm. <paramref name="kind"/> is its kind in words; with no entry for it in the world the page has only its tasks and its buttons.</summary>
        public static OverPage Of(TodoWorld w, TodoList list, string place, string name, string kind)
        {
            TodoPlace p = w.At(place);
            string address = p != null ? p.Firm.Address : null;
            var page = new OverPage
            {
                Title = name, Subtitle = string.IsNullOrEmpty(address) ? kind : kind + ", " + address,
                Other = OverPage.Details(Over + "details", TodoRules.TabFirms, TodoRules.FirmPick + place)
            };
            page.Chip = State(list, place, out page.ChipTone);
            Tasks(page.Card(P + "todo"), w, list, place);
            if (p != null)
            {
                int firmKind = p.File != null ? p.File.Kind : p.Firm.Kind;
                bool builds = Builds(firmKind), draws = Draws(firmKind);
                DayGoes g = FirmToday.Of(p.Ask, builds, draws);
                Team(page.Card(P + "team"), w, list, p, g, firmKind, builds, draws);
                Goes(page.Card(P + "goes"), w, p, g, firmKind);
                Standing(page.Card(P + "firm"), w, p);
            }
            page.Main = Main(list, place);
            return page;
        }

        /// <summary>The word and tone of a firm's state from its rows, by the To do overview's rule (TodoBrief.State).</summary>
        public static string State(TodoList list, string place, out CellTone tone) => TodoBrief.State(Rank(list, place), out tone);

        /// <summary>The firm's rows in the list, a group counted once.</summary>
        public static int TaskCount(TodoList list, string place)
        {
            int n = 0;
            for (int i = 0; i < list.Tasks.Count; i++)
            {
                n += Here(list.Tasks[i], place) ? 1 : 0;
            }
            return n;
        }

        // The most urgent of its rows: 0 now, 1 to decide, 2 when you can, 3 under way, 4 none.
        private static int Rank(TodoList list, string place)
        {
            int rank = 4;
            for (int i = 0; i < list.Tasks.Count; i++)
            {
                if (Here(list.Tasks[i], place))
                {
                    rank = Math.Min(rank, (int)list.Tasks[i].Urgency);
                }
            }
            return rank;
        }

        // The first rows in the list's order with the To do tab's words, each opening its row there; how many more, leading to the tab.
        private static void Tasks(OverCard card, TodoWorld w, TodoList list, string place)
        {
            int shown = 0, more = 0;
            for (int i = 0; i < list.Tasks.Count; i++)
            {
                TechTask t = list.Tasks[i];
                if (!Here(t, place))
                {
                    continue;
                }
                if (shown == MostTasks)
                {
                    more++;
                    continue;
                }
                ViewLine when = TodoRules.When(t, w.Day);
                CellTone tone = t.Urgency == TodoUrgency.UnderWay ? CellTone.Grey : TodoColumns.WhenTone(t, when.Tone);   // the To do tab's When cell
                card.Entry(Words(w, t.What), Words(w, when), t.How, tone, null, t.Id);
                shown++;
            }
            if (more > 0)
            {
                string label = more == 1 ? w.Format.Text(P + "more_one") : StudioViews.Cell(w.Format, P + "more_many", "count", TodoLines.Number(more));
                card.Entry(label, string.Empty, Line("more_how"), CellTone.Plain, new TodoPress { Key = Tech + "tab_todo", Act = TodoAct.Open, Tab = TodoRules.TabTodo });
            }
            else if (shown == 0)
            {
                card.Line(new ViewLine { Key = Tech + "todo_none" }, CellTone.Green);
            }
        }

        // Engineers and designers as far as the firm's work uses them, the owner apart, then support and testers against their need, then any other role the list lacks.
        private static void Team(OverCard card, TodoWorld w, TodoList list, TodoPlace p, DayGoes g, int kind, bool builds, bool draws)
        {
            SectorTeam team = p.Firm.Team;
            if (builds)
            {
                People(card, w, p, g, ShortRole.Builders, team.Builders + team.Ml, g.Engineering, g.LeftEngineering);
            }
            if (draws)
            {
                People(card, w, p, g, ShortRole.Designers, team.Designers, g.Design, g.LeftDesign);
            }
            if (g.OwnEngineering + g.OwnDesign > 0)
            {
                card.Row(Tech + "work_you", new ViewLine { Key = Over + "points_day", Pairs = new[] { "points", TodoLines.Number(g.OwnEngineering + g.OwnDesign) } });
            }
            List<TeamGap> gaps = Gaps(w, list, p, kind);
            for (int i = 0; i < gaps.Count; i++)
            {
                TeamGaps.Bar(card, gaps[i]);   // as the product page draws them
                TeamGaps.Lines(card, w, gaps[i]);
            }
            for (int i = 0; i < p.Short.Count; i++)
            {
                RoleShort r = p.Short[i];
                bool shown = r.Role == ShortRole.Builders && builds || r.Role == ShortRole.Designers && draws || GapOf(gaps, r.Role) != null;
                if (!shown)
                {
                    Lack(card, w, p, g, r, 0);   // sellers, reliability, security: the number the table shows
                }
            }
        }

        // Support and testers as the product page reads them (TeamGaps); testers only where the firm makes products, whose bugs they test.
        internal static List<TeamGap> Gaps(TodoWorld w, TodoList list, TodoPlace p, int kind)
        {
            var gaps = new List<TeamGap>(2);
            TeamGap support = TeamGaps.Support(w, list, p), testers = CompetitorRules.Makes(kind) != 0 ? TeamGaps.Testers(w, list, p) : null;
            if (support != null)
            {
                gaps.Add(support);
            }
            if (testers != null)
            {
                gaps.Add(testers);
            }
            return gaps;
        }

        private static TeamGap GapOf(List<TeamGap> gaps, ShortRole role) => gaps.Find(x => x.Role == role);

        // A role's people and their points; then what the list says it lacks, or that help is on its way.
        private static void People(OverCard card, TodoWorld w, TodoPlace p, DayGoes g, ShortRole role, int people, int points, int left)
        {
            string label = P + (role == ShortRole.Builders ? "engineers" : "designers");
            if (people == 0)
            {
                card.Row(label, Line("nobody"));
            }
            else if (!p.Forecast.Known)
            {
                card.Row(label, new ViewLine { Key = Over + "unknown" });
            }
            else
            {
                card.Row(label, people == 1 ? Line("crew_one", "points", TodoLines.Number(points))
                    : Line("crew_many", "count", TodoLines.Number(people), "points", TodoLines.Number(points)));
            }
            RoleShort r = TodoLines.ShortOf(p, role);
            if (r != null)
            {
                Lack(card, w, p, g, r, left);
            }
        }

        // What the list says the firm lacks of a role, or that help is on its way; why a contract is short with points left today.
        private static void Lack(OverCard card, TodoWorld w, TodoPlace p, DayGoes g, RoleShort r, int left)
        {
            ShortRole role = r.Role;
            if (r.UnderWay)
            {
                var t = new TechTask();
                TodoLines.UnderWay(t, w, p, role, r);   // the list's own words for it
                card.Line(t.How, CellTone.Grey);
            }
            else
            {
                string who = TodoLines.People(w.Format, role, r.Count);
                Contract c = r.Contract != 0 ? w.Firms.ContractOf(r.Contract) : null;
                string one = r.Count == 1 ? "_one" : "_many";   // Portuguese says it in the singular for one
                card.Line(c != null ? Line("short_contract" + one, "who", who, "client", c.Client) : Line("short" + one, "who", who), r.Harm ? CellTone.Red : CellTone.Orange);
                if (c != null && g.Found && left > 0)
                {
                    card.Line(Line("later_why"));   // points left today: every contract got all it asked for, so the gap is on later days
                }
            }
            if (r.Starting > 0)
            {
                card.Line(TodoLines.Line("under_starts", "day", TodoLines.Number(r.StartDay)));
            }
        }

        // The day taken apart, once it is known and somebody can work; the sentence on how the work is shared, always.
        private static void Goes(OverCard card, TodoWorld w, TodoPlace p, DayGoes g, int kind)
        {
            if (p.Idle != Idle.None)
            {
                card.Line(TodoLines.Line("about_idle", "why", p.IdleWords), CellTone.Red);
            }
            else if (!p.Forecast.Known)
            {
                card.Line(new ViewLine { Key = Over + "unknown" });
            }
            else if (!g.Found)
            {
                card.Line(Line("no_points"));
            }
            else
            {
                if (g.Worked != w.Day)
                {
                    card.Line(Line("next_day", "day", w.Format.Day(g.Worked)));
                }
                int products = FirmsRules.LiveCount(w.Firms, p.Place);
                if (CompetitorRules.Takes(kind) != 0 || g.Contracted > 0)
                {
                    card.Row(Tech + "col_contracts", Split("contracts", g.Contracts, g.Contracted));
                }
                if (CompetitorRules.Makes(kind) != 0 || products > 0)
                {
                    card.Row(Tech + "col_products", Split("products", g.Products, products));
                }
                card.Row(P + "left", new ViewLine { Key = Over + "points", Pairs = new[] { "points", TodoLines.Number(g.Left) } });
                if (g.LeftDesign > 0 && products > 0)
                {
                    card.Note(Line("design_appeal"));   // points no contract takes are not wasted where there are products
                }
            }
            card.Note(Line("one_team"));
        }

        private static ViewLine Split(string what, int points, int count) => count == 0 ? Line("none")
            : count == 1 ? Line(what + "_one", "points", TodoLines.Number(points)) : Line(what + "_many", "points", TodoLines.Number(points), "count", TodoLines.Number(count));

        // What the table showed of the firm beside: its recurring revenue and its reputation.
        private static void Standing(OverCard card, TodoWorld w, TodoPlace p)
        {
            card.Row(Tech + "col_recurring", w.Format.Money(FirmsRules.Arr(w.Firms, p.Place) / 12));
            if (p.File != null)
            {
                card.Row(Tech + "col_reputation", w.Format.Mille(p.File.Reputation), p.File.Reputation < 350 ? CellTone.Red : CellTone.Plain);
            }
        }

        // The button of the firm's first row that does something, in the list's order: the To do tab's most urgent step for the firm, never this page itself.
        private static TodoPress Main(TodoList list, string place)
        {
            for (int i = 0; i < list.Tasks.Count; i++)
            {
                TodoPress m = Here(list.Tasks[i], place) ? list.Tasks[i].Main : null;
                if (m != null && !(m.Act == TodoAct.Open && m.Tab == TodoRules.TabFirms))
                {
                    return m;
                }
            }
            return null;
        }

        // ---------------------------------------------------------------- the table

        /// <summary>A firm's cells but for its takings over 30 days, the last: the money of a row is the app's to write. <paramref name="people"/> as the app counts them.</summary>
        public static void Cells(TableRow row, TodoWorld w, TodoList list, string place, string name, string kind, int people)
        {
            row.Set(0, name);
            row.Set(1, kind);
            row.Set(2, w.Format.Text(State(list, place, out CellTone tone)), Rank(list, place), tone);
            int tasks = TaskCount(list, place);
            row.Set(3, TodoLines.Number(tasks), tasks);
            row.Set(4, ShortWords(w, list, w.At(place), out CellTone shortTone), shortTone);
            row.Set(5, TodoLines.Number(people), people);
            int contracts = 0, products = FirmsRules.LiveCount(w.Firms, place);
            for (int i = 0; i < w.Firms.Contracts.Count; i++)
            {
                contracts += w.Firms.Contracts[i].Place == place && w.Firms.Contracts[i].Stage == (int)WorkStage.Active ? 1 : 0;
            }
            row.Set(6, TodoLines.Number(contracts), contracts);
            row.Set(7, TodoLines.Number(products), products);
        }

        // The worst it lacks, as the page says it: the list's missing roles in its order, then support and testers read as their bars (TeamGaps); one that costs now first,
        // then any shortage; else help under way; else nothing.
        private static string ShortWords(TodoWorld w, TodoList list, TodoPlace p, out CellTone tone)
        {
            tone = CellTone.Plain;
            if (p == null)
            {
                return None;
            }
            List<TeamGap> gaps = Gaps(w, list, p, p.File != null ? p.File.Kind : p.Firm.Kind);
            int best = 3, count = 0;
            ShortRole role = ShortRole.Builders;
            void Seen(int rank, ShortRole r, int n)
            {
                if (rank < best)
                {
                    best = rank;
                    role = r;
                    count = n;
                }
            }
            for (int i = 0; i < p.Short.Count; i++)
            {
                RoleShort r = p.Short[i];
                if (GapOf(gaps, r.Role) == null)
                {
                    Seen(r.UnderWay ? 2 : r.Harm ? 0 : 1, r.Role, r.Count);
                }
            }
            for (int i = 0; i < gaps.Count; i++)
            {
                TeamGap g = gaps[i];
                CellTone t = g.Tone;
                Seen(t == CellTone.Red ? 0 : t == CellTone.Orange ? 1 : t == CellTone.Grey ? 2 : 3, g.Role, g.Count);
            }
            if (best == 2)
            {
                tone = CellTone.Grey;
                return w.Format.Text(Tech + "todo_under");
            }
            if (best < 2)
            {
                tone = best == 0 ? CellTone.Red : CellTone.Orange;
                return TodoLines.People(w.Format, role, count);
            }
            return None;
        }

        // ---------------------------------------------------------------- what both read

        private static bool Here(TechTask t, string place) => string.Equals(t.Place, place, StringComparison.Ordinal);

        // Engineers do every kind of work but branding, and build the products; designers do branding and help with websites.
        private static bool Builds(int kind) => CompetitorRules.Makes(kind) != 0 || (CompetitorRules.Takes(kind) & ~(1 << (int)WorkKind.Branding)) != 0;

        private static bool Draws(int kind) => (CompetitorRules.Takes(kind) & ((1 << (int)WorkKind.Branding) | (1 << (int)WorkKind.Website))) != 0;

        private static string Words(TodoWorld w, ViewLine l) => l == null ? string.Empty : StudioViews.Cell(w.Format, l.Key, l.Pairs ?? Array.Empty<string>());

        private static ViewLine Line(string key, params string[] pairs) => new ViewLine { Key = P + key, Pairs = pairs.Length == 0 ? null : pairs };
    }
}
