using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The to do list's rows of a firm's money: what its board and its investors want, the founder's loan, a round under way and a head to head for a big customer.
    /// The sale and the listing are TodoExits', the startups the player has money in TodoStartups'. Game-free: EconomyCheck compiles this file.
    /// </summary>
    public static class TodoMoney
    {
        /// <summary>The desk sessions that do the same as a row's page, by their id.</summary>
        public const string BoardDesk = "tech_board", BakeDesk = "tech_bakeoff";

        private const int Ahead = 14;           // days before the target's or the loan's day that it is a task
        private const int EntriesMost = 4;      // firms of the player's in one head to head (RivalryRules.Enter)

        public static void Add(TodoWorld w, TodoList into)
        {
            for (int i = 0; i < w.Places.Count; i++)
            {
                TodoPlace p = w.Places[i];
                Bake(w, p, into);
                TermDeal deal = w.Terms?.BossOf(p.Place);
                if (deal != null)
                {
                    TodoExits.Contract(w, p, deal, into);   // the firm is another's: it raises, lists and sells nothing
                    continue;
                }
                Cap c = w.Venture?.CapOf(p.Place);
                if (StartupMoney.Has(c))
                {
                    Board(w, p, c, into);
                    Loan(w, p, c, into);
                }
                if (c != null && !c.Acc.Wound)
                {
                    Target(w, p, c, into);
                    if (w.Exits?.Exit(p.Place, false)?.Listed != true)
                    {
                        Round(w, p, c, into);
                    }
                }
                TodoExits.Add(w, p, c, into);
            }
            TodoStartups.Add(w, into);
        }

        /// <summary>A row of the Funding tab with the page it opens: the firm's account or its exits.</summary>
        internal static TechTask Row(TodoPlace p, TodoKind kind, TodoUrgency urgency, string word, int day, string button, string page = TodoRules.CapPick, string subject = null)
        {
            TechTask t = TodoLines.Row(kind, urgency, p, subject, TodoRules.TabFunding, page + p.Place);
            t.Day = day;
            TodoLines.What(t, "what_" + word);
            t.How = TodoLines.Line("how_" + word);
            t.Leave = TodoLines.Line("leave_" + word);
            t.Main = TodoLines.Open(t, p, button);
            return t;
        }

        /// <summary>The meeting that settles the same: part of this row, and its second button where the office can hold it.</summary>
        internal static void Desk(TodoWorld w, TechTask t, TodoPlace p, string session)
        {
            SessionWait s = w.Waits(p.Place, session);
            w.Take(s);
            if (TodoLines.Holds(s))
            {
                t.Other = TodoLines.Desk(s, p);
            }
        }

        // ---------------------------------------------------------------- the board

        // Both steps end on a morning (StartupMoney.Next), so the day before it is the last to act; a step that stands longer keeps its row.
        private static void Board(TodoWorld w, TodoPlace p, Cap c, TodoList into)
        {
            string amount = w.Format.Money(c.Acc.Taken);
            if (c.Acc.Step == StartupMoney.StepAsked)
            {
                int last = Math.Max(w.Day, c.Acc.AskDay + MoneyCatalogue.QuestionDays - 1);
                TechTask t = Row(p, TodoKind.BoardQuestion, TodoUrgency.Decide, "question", last, "answer");
                t.About = TodoLines.Line("about_question", "amount", amount);
                t.Leave = TodoLines.Line("leave_question", "day", TodoLines.Number(last));
                Desk(w, t, p, BoardDesk);
                into.Tasks.Add(t);
            }
            else if (c.Acc.Step == StartupMoney.StepDemand)
            {
                int last = Math.Max(w.Day, c.Acc.StepDay + MoneyCatalogue.DemandDays - 1);
                TechTask t = Row(p, TodoKind.RepayDemand, TodoUrgency.Now, "repay", last, "repay");
                TodoLines.What(t, "what_repay", "amount", amount);
                t.About = TodoLines.Line("about_repay", "amount", amount);
                t.Leave = TodoLines.Line("leave_repay", "day", TodoLines.Number(last));
                into.Tasks.Add(t);
            }
        }

        private static void Loan(TodoWorld w, TodoPlace p, Cap c, TodoList into)
        {
            int last = c.Acc.LoanDay + MoneyCatalogue.LoanDays;
            if (c.Acc.Loan <= 0 || last - w.Day > Ahead)
            {
                return;
            }
            string amount = w.Format.Money(StartupMoney.LoanOwed(c, w.Day));
            TechTask t = Row(p, TodoKind.DirectorLoan, TodoUrgency.Decide, "loan", last, "repay_loan");
            TodoLines.What(t, "what_loan", "amount", amount);
            t.About = TodoLines.Line("about_loan", "amount", amount, "day", TodoLines.Number(last));
            into.Tasks.Add(t);
        }

        // The board looks on the morning of its day (VentureRules.Review), at the same month's revenue.
        private static void Target(TodoWorld w, TodoPlace p, Cap c, TodoList into)
        {
            int last = c.TargetDay - 1;
            long month = FirmsRules.Arr(w.Firms, p.Place) / 12;
            if (c.VcSeats == 0 || c.TargetDay <= 0 || last - w.Day > Ahead || last < w.Day || month >= c.TargetMrr)
            {
                return;
            }
            TechTask t = Row(p, TodoKind.TargetMissed, TodoUrgency.Now, "target", last, "open");
            t.About = TodoLines.Line("about_target", "revenue", w.Format.Money(month), "target", w.Format.Money(c.TargetMrr), "missing", w.Format.Money(c.TargetMrr - month), "day",
                TodoLines.Number(last));
            if (c.Misses + 1 >= VentureCatalogue.MissesToReplace && c.VcSeats * 2 > c.BoardSeats)
            {
                t.Leave = TodoLines.Line("leave_target_ceo");
            }
            into.Tasks.Add(t);
        }

        // ---------------------------------------------------------------- a round

        // Term sheets in hand are one row, the first to lapse in front; without any, the investors still to be met.
        private static void Round(TodoWorld w, TodoPlace p, Cap c, TodoList into)
        {
            TermSheet first = null;
            int open = 0;
            for (int i = 0; i < c.Sheets.Count; i++)
            {
                TermSheet s = c.Sheets[i];
                if (w.Day <= s.Lapse)
                {
                    open++;
                    first = first == null || s.Lapse < first.Lapse ? s : first;
                }
            }
            if (first != null)
            {
                TechTask t = Row(p, TodoKind.TermSheet, TodoUrgency.Decide, "sheet", first.Lapse, "sheet");
                t.About = TodoLines.Line("about_sheet", "investor", VentureCatalogue.Firms[Math.Max(0, Math.Min(first.Vc, VentureCatalogue.Firms.Length - 1))].Name, "amount",
                    w.Format.Money(first.Amount), "day", TodoLines.Number(first.Lapse));
                if (open > 1)
                {
                    t.WhoLines.Add(TodoLines.Line("sheets_more", "count", TodoLines.Number(open - 1)));
                }
                into.Tasks.Add(t);
            }
            else if (c.RaiseUntil > 0 && w.Day <= c.RaiseUntil && c.Meetings < VentureCatalogue.VcMeetingsMost && p.VcMeets)
            {
                TechTask t = Row(p, TodoKind.RoundOpen, TodoUrgency.Decide, "round", c.RaiseUntil, "investor");
                t.About = TodoLines.Line("about_round", "day", TodoLines.Number(c.RaiseUntil), "left", TodoLines.Number(VentureCatalogue.VcMeetingsMost - c.Meetings));
                into.Tasks.Add(t);
            }
        }

        // ---------------------------------------------------------------- a head to head

        // Decided on the morning it closes. The Tech app has no way to enter in the game's own look, so there is a row only while the meeting for it waits, with the
        // desk as its button. One a manager holds is counted with the meetings.
        private static void Bake(TodoWorld w, TodoPlace p, TodoList into)
        {
            BakeOff b = p.Bake;
            if (b == null || b.State != BakeState.Open || w.Day >= b.Closes || b.EntryOf(p.Place) != null || b.Entries.Count >= EntriesMost)
            {
                return;
            }
            SessionWait s = w.Waits(p.Place, BakeDesk);
            if (s == null || TodoLines.Held(s))
            {
                return;
            }
            w.Take(s);
            TechTask t = Row(p, TodoKind.BakeOff, TodoUrgency.Decide, "bake", b.Closes - 1, "open");
            t.Names.Add(b.Customer);
            TodoLines.What(t, "what_bake", "customer", b.Customer);
            t.About = TodoLines.Line("about_bake", "customer", b.Customer, "amount", w.Format.Money(b.Value));
            t.Leave = TodoLines.Line("leave_bake", "day", TodoLines.Number(b.Closes));
            TodoLines.Meeting(t, s, p);
            into.Tasks.Add(t);
        }
    }
}
