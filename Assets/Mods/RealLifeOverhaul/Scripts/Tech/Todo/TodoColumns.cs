using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Tech
{
    /// <summary>The order of the Tech app's tabs: To do stands first and has the last number, so the numbers that notices and the calendar use keep their meaning.</summary>
    public static class TodoTabs
    {
        private static readonly int[] Order =
        {
            TodoRules.TabTodo, TodoRules.TabFirms, TodoRules.TabProducts, TodoRules.TabContracts, TodoRules.TabStartups, TodoRules.TabFunding, TodoRules.TabInfra
        };

        public static int Count => Order.Length;

        /// <summary>The tab that stands at a place in the row.</summary>
        public static int TabAt(int place) => Order[place];

        /// <summary>Where in the row a tab stands.</summary>
        public static int PlaceOf(int tab) => Math.Max(0, Array.IndexOf(Order, tab));
    }

    /// <summary>The to do list's table, its rows' cells and a task's chip. Game-free: EconomyCheck compiles this file.</summary>
    public static class TodoColumns
    {
        // row kinds: how soon a task needs the player; what is under way stands with what can wait
        public const int Now = 0, Decide = 1, Later = 2;
        private const string NowKey = "reallife_tech_todo_now", DecideKey = "reallife_tech_todo_decide", LaterKey = "reallife_tech_todo_later";
        private static readonly string[] Kinds = { NowKey, DecideKey, LaterKey };

        private const double OngoingKey = 100000, FreeKey = 100001;   // by When: after every day there is

        /// <summary>To do: 0 what, 1 firm, 2 when, 3 what to do, 4 who. Opened in the list's own order.</summary>
        public static readonly TableSpec Todo = new TableSpec("Tech", "Todo")
            .Column("reallife_tech_col_what", 460f, TableSort.Text, flexible: true)
            .Column("reallife_tech_col_firm", 330f, TableSort.Text)
            .Column("reallife_tech_col_when", 230f, TableSort.Number)
            .Column("reallife_tech_col_how", 440f, TableSort.Text)
            .Column("reallife_tech_col_who", 380f, TableSort.Text, right: true)
            .Filter("reallife_tech_all_tasks", Kinds)
            .Empty("reallife_tech_empty_todo");

        /// <summary>A task's cells; <paramref name="words"/> writes a line in the player's language.</summary>
        public static void Write(TableRow row, TechTask t, int day, Func<ViewLine, string> words)
        {
            bool under = t.Urgency == TodoUrgency.UnderWay;
            CellTone plain = under ? CellTone.Grey : CellTone.Plain;
            ViewLine when = TodoRules.When(t, day);
            row.Set(0, words(t.What), plain);
            row.Set(1, t.Firm, plain);
            row.Set(2, words(when), WhenKey(t, day), under ? CellTone.Grey : WhenTone(t, when.Tone));
            row.Set(3, words(t.How), plain);
            row.Set(4, words(t.Who), plain);
            row.Kind = t.Urgency == TodoUrgency.Now ? Now : t.Urgency == TodoUrgency.Decide ? Decide : Later;
        }

        // Days from today, the late below 0; a late row with no day counts as one day, as its words do.
        private static double WhenKey(TechTask t, int day)
        {
            if (t.Late)
            {
                return t.Day < 0 ? -1 : Math.Min(-1, t.Day - day);
            }
            return t.Day >= 0 ? Math.Max(0, t.Day - day) : t.Ongoing ? OngoingKey : FreeKey;
        }

        internal static CellTone WhenTone(TechTask t, ViewTone tone) => tone == ViewTone.Bad ? CellTone.Red : tone == ViewTone.Warn ? CellTone.Orange
            : t.Day < 0 ? CellTone.Grey : CellTone.Plain;

        /// <summary>The word and the tone of a task's chip.</summary>
        public static string Chip(TechTask t, out CellTone tone)
        {
            tone = CellTone.Plain;
            switch (t.Urgency)
            {
                case TodoUrgency.Now:
                    tone = CellTone.Red;
                    return NowKey;
                case TodoUrgency.Decide:
                    tone = CellTone.Orange;
                    return DecideKey;
                case TodoUrgency.UnderWay:
                    return "reallife_tech_todo_under";
            }
            if (t.Kind != TodoKind.ReadyToLaunch)
            {
                return LaterKey;
            }
            tone = CellTone.Green;
            return "reallife_tech_todo_ready";
        }
    }

    /// <summary>What the box says with nothing picked: how many tasks of each urgency, and the player's firms with their state. Game-free.</summary>
    public sealed class TodoBrief
    {
        public int Now, Decide, Later, Handled;                           // what is under way is in none of them
        public readonly List<TodoFirm> Firms = new List<TodoFirm>(8);     // the firms alone, not the startups and data centres the list also names

        public bool Nothing => Now + Decide + Later == 0;

        public static TodoBrief Of(TodoList list, Func<string, bool> firm)
        {
            var b = new TodoBrief { Handled = list.Handled };
            for (int i = 0; i < list.Tasks.Count; i++)
            {
                TodoUrgency u = list.Tasks[i].Urgency;
                b.Now += u == TodoUrgency.Now ? 1 : 0;
                b.Decide += u == TodoUrgency.Decide ? 1 : 0;
                b.Later += u == TodoUrgency.Later ? 1 : 0;
            }
            for (int i = 0; i < list.Firms.Count; i++)
            {
                if (firm(list.Firms[i].Place))
                {
                    b.Firms.Add(list.Firms[i]);
                }
            }
            return b;
        }

        /// <summary>The word and the tone of a firm's state.</summary>
        public static string State(TodoFirm f, out CellTone tone) => State(Rank(f), out tone);

        /// <summary>A firm's most urgent row in TodoUrgency's order: 0 now, 1 to decide, 2 when you can, 3 under way, 4 none.</summary>
        public static int Rank(TodoFirm f) => f.Now > 0 ? 0 : f.Decide > 0 ? 1 : f.Later > 0 ? 2 : f.Other > 0 ? 3 : 4;

        /// <summary>
        /// The one rule of a firm's state, for this overview, the firm's page and the Firms table: needs you (red now, orange to decide), to do, under way, and fine in
        /// green only with no row at all.
        /// </summary>
        public static string State(int rank, out CellTone tone)
        {
            tone = rank == 0 ? CellTone.Red : rank == 1 ? CellTone.Orange : rank == 2 ? CellTone.Plain : rank == 3 ? CellTone.Grey : CellTone.Green;
            return rank <= 1 ? "reallife_tech_todo_needs" : rank == 2 ? "reallife_tech_tab_todo" : rank == 3 ? "reallife_tech_todo_under" : "reallife_tech_todo_fine";
        }
    }
}
