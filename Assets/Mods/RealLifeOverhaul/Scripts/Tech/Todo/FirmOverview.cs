using System;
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
        private const string Mod = "reallife", Tech = Mod + "_tech_", P = Tech + "fpage_", Over = Tech + "over_", Prod = Tech + "prod_";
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

        /// <summary>The word and tone of a firm's state from its rows: needs you (red now, orange to decide), to do, under way, or fine in green.</summary>
        public static string State(TodoList list, string place, out CellTone tone)
        {
            int rank = Rank(list, place);
            tone = rank == 0 ? CellTone.Red : rank == 1 ? CellTone.Orange : rank == 2 ? CellTone.Plain : rank == 3 ? CellTone.Grey : CellTone.Green;
            return Tech + (rank <= 1 ? "todo_needs" : rank == 2 ? "tab_todo" : rank == 3 ? "todo_under" : "todo_fine");
        }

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
                card.Entry(Words(w, t.What), Words(w, when), t.How, WhenTone(t, when), null, t.Id);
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

        // The tone of the To do tab's When cell (TodoColumns).
        private static CellTone WhenTone(TechTask t, ViewLine when) => t.Urgency == TodoUrgency.UnderWay ? CellTone.Grey : when.Tone == ViewTone.Bad ? CellTone.Red
            : when.Tone == ViewTone.Warn ? CellTone.Orange : t.Day < 0 ? CellTone.Grey : CellTone.Plain;

        // Engineers and designers as far as the firm's work uses them, the owner apart, then support and testers against their need.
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
            if (p.Firm.SupportNeeded > 0)
            {
                Need(card, w, list, p, ShortRole.Support, team.Support, p.Firm.SupportNeeded);
            }
            if (w.Sector == null || CompetitorRules.Makes(kind) == 0)
            {
                return;   // the testers' need is the sector's, and only products have bugs
            }
            Crew crew = p.Ask != null ? p.Ask.Crew : p.Crew;   // a whole working day each, as the product page reads it
            RoleShort none = TodoLines.ShortOf(p, ShortRole.Testers);
            if (crew.Engineering > 0 || none != null)
            {
                TesterNeed n = TeamNeedRules.Testers(crew, team, p.Firm.Focus);
                if (n.Points > 0 || none != null)
                {
                    Need(card, w, list, p, ShortRole.Testers, n.Have, none != null ? Math.Max(n.People, n.Have + 1) : n.People);
                }
            }
        }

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
            if (r == null)
            {
                return;
            }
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

        // Support or testers as a bar of have and need, as the product page draws them: the list's row and count where it has one, else short by the numbers.
        private static void Need(OverCard card, TodoWorld w, TodoList list, TodoPlace p, ShortRole role, long have, long want)
        {
            string label = Prod + (role == ShortRole.Support ? "support" : "testers");
            var of = new ViewLine { Key = Prod + "people_of", Pairs = new[] { "have", TodoLines.Number(have), "need", TodoLines.Number(want) } };
            if (have >= want)
            {
                card.Bar(label, have, want, of, CellTone.Green);
                return;
            }
            RoleShort r = TodoLines.ShortOf(p, role);
            int starting = TechShort.Starters(w.Hiring, p.Place, role, w.Day, out int day);
            TechTask t = null;
            if (r != null)
            {
                TechTask own = TodoMeetings.Role(w, p, r);
                t = own != null ? list.Find(own.Id) ?? own : null;
            }
            int count = r != null ? r.Count : (int)Math.Max(0L, want - have - starting);
            bool under = t != null ? t.Urgency == TodoUrgency.UnderWay : count <= 0;
            CellTone tone = under ? CellTone.Grey : t != null && t.Urgency == TodoUrgency.Now ? CellTone.Red : CellTone.Orange;
            card.Bar(label, have, want, of, tone);
            ViewLine starts = TodoLines.Line("under_starts", "day", TodoLines.Number(day));
            if (under)
            {
                card.Line(t != null ? t.How : starts, CellTone.Grey);
                return;
            }
            string who = TodoLines.People(w.Format, role, count);
            card.Line(new ViewLine { Key = Prod + (role == ShortRole.Support ? "support_why" : "testers_why"), Pairs = new[] { "who", who } }, tone);
            if (starting > 0)
            {
                card.Line(starts);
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
            row.Set(4, ShortWords(w, w.At(place), out CellTone shortTone), shortTone);
            row.Set(5, TodoLines.Number(people), people);
            int contracts = 0, products = FirmsRules.LiveCount(w.Firms, place);
            for (int i = 0; i < w.Firms.Contracts.Count; i++)
            {
                contracts += w.Firms.Contracts[i].Place == place && w.Firms.Contracts[i].Stage == (int)WorkStage.Active ? 1 : 0;
            }
            row.Set(6, TodoLines.Number(contracts), contracts);
            row.Set(7, TodoLines.Number(products), products);
        }

        // The worst role it lacks, as the list counts it: one that harms already first; else help under way; else nothing.
        private static string ShortWords(TodoWorld w, TodoPlace p, out CellTone tone)
        {
            tone = CellTone.Plain;
            RoleShort worst = null;
            bool under = false;
            for (int i = 0; p != null && i < p.Short.Count; i++)
            {
                RoleShort r = p.Short[i];
                under |= r.UnderWay;
                if (!r.UnderWay && (worst == null || r.Harm && !worst.Harm))
                {
                    worst = r;
                }
            }
            if (worst != null)
            {
                tone = worst.Harm ? CellTone.Red : CellTone.Orange;
                return TodoLines.People(w.Format, worst.Role, worst.Count);
            }
            if (under)
            {
                tone = CellTone.Grey;
                return w.Format.Text(Tech + "todo_under");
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
