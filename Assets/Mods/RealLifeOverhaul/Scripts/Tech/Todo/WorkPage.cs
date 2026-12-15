using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Tech
{
    /// <summary>Who worked yesterday on a contract's kind of work, as its page reads it; with nobody, why.</summary>
    public sealed class WorkedOn
    {
        public readonly List<KeyValuePair<string, int>> People = new List<KeyValuePair<string, int>>(8);   // names and hours, the owner first
        public string Why;      // a whole sentence, with nobody
        public bool DayOff;     // it was no working day of theirs, which is nothing to worry about
    }

    /// <summary>
    /// A contract's first page and its row in the table: where it stands, when it is done, what it lacks. What it lacks is read off the contract's task (<see cref="TodoWork.Of"/>),
    /// so the page, the table and the to do list never say different things. Game-free. COST: for the page of an offer or a tender two forecasts, else only the firm's kept one.
    /// </summary>
    public static class WorkPage
    {
        private const string Mod = "reallife", Tech = Mod + "_tech_", P = Tech + "over_";   // the keys' start, written so the source holds no key prefix as a literal
        private const string None = "-";
        private const int MostNames = 4;
        private const int Never = -1, Unknown = -2;      // a finish day that is none
        private const double NeverKey = 100000;          // by Expected: after every day there is

        private enum Lack
        {
            Unknown,     // the usual week is not known yet
            Nothing,
            Idle,        // nobody at the firm can work
            UnderWay,    // help is on its way
            People,
            Weekend,     // of a service: somebody must work on weekends too
            Work,        // of a service: it gets less than it needs, and its client is still content
            Time         // more people would not help
        }

        // ---------------------------------------------------------------- the page

        /// <summary>
        /// The page of a contract. <paramref name="p"/> is the firm that does it, is offered it or would bid for it, null for none; <paramref name="work"/> the kind of work in words;
        /// <paramref name="worked"/> who worked on it yesterday, null where that is not asked.
        /// </summary>
        public static OverPage Of(TodoWorld w, TodoList list, TodoPlace p, Contract c, string work, WorkedOn worked)
        {
            string pick = TodoRules.ContractPick + TodoLines.Number(c.Id);
            TechTask t = TaskOf(w, list, p, c);
            // a tender is no firm's yet: the firm it would be bid by stands only in the card on whether it can do it
            string subtitle = p != null && c.At != WorkStage.Tender ? work + ", " + p.Name : work;
            var page = new OverPage { Title = c.Client, Subtitle = subtitle, Other = OverPage.Details(P + "details", TodoRules.TabContracts, pick) };
            page.Chip = Chip(w, p, c, t, out page.ChipTone);
            OverCard stands = page.Card(P + "stands");
            switch (c.At)
            {
                case WorkStage.Active:
                    Runs(stands, w, p, c, t);
                    if (p != null)
                    {
                        Needs(page.Card(P + "needs"), w, p, c, t);
                        page.Main = OverPage.Press(t ?? (p.Idle != Idle.None ? list.Find(TodoRules.Id(TodoKind.NobodyCanWork, p.Place)) : null));
                    }
                    if (worked != null && c.Start < w.Day)
                    {
                        Worked(page.Card(P + "worked"), worked, p != null && p.Idle != Idle.None);
                    }
                    break;
                case WorkStage.Offered:
                case WorkStage.Tender:
                case WorkStage.Bid:
                    Asked(stands, w, c);
                    if (p != null)
                    {
                        Could(page.Card(P + "could"), w, p, c);
                    }
                    page.Main = OverPage.Press(t);
                    page.Refuse = c.At != WorkStage.Bid ? new TodoPress { Key = Tech + "button_decline", Act = TodoAct.Decline, Place = c.Place, Pick = pick } : null;
                    break;
                default:
                    Ended(stands, w, c);
                    break;
            }
            return page;
        }

        // The contract's own task: the list's row where it stands by itself, else the same row made for this contract alone.
        private static TechTask TaskOf(TodoWorld w, TodoList list, TodoPlace p, Contract c)
        {
            TechTask own = p != null ? TodoWork.Of(w, p, c) : null;
            return own != null ? list.Find(own.Id) ?? own : null;
        }

        private static string Chip(TodoWorld w, TodoPlace p, Contract c, TechTask t, out CellTone tone)
        {
            if (c.At != WorkStage.Active)
            {
                tone = Waits(c) ? CellTone.Orange : c.At == WorkStage.Done ? CellTone.Green : c.At == WorkStage.Failed ? CellTone.Red : CellTone.Plain;
                return Stage(c);
            }
            tone = CellTone.Red;
            if (Late(w, c))
            {
                return P + "late";
            }
            if (p != null && p.Idle != Idle.None)
            {
                return P + "idle";
            }
            if (t != null && t.Kind != TodoKind.ContractSlipping)
            {
                return P + (t.Kind == TodoKind.ContractFailing ? "failing" : "unhappy");
            }
            if (t != null)
            {
                tone = CellTone.Orange;
                return P + "slips";
            }
            int finish = c.Monthly || p == null ? Unknown : Finish(p, c);
            bool good = c.Monthly ? p != null && LackOf(w, p, c, null) == Lack.Nothing : finish >= 0 && finish <= c.Due;
            tone = good ? CellTone.Green : CellTone.Plain;
            return good && !c.Monthly ? P + "on_time" : Stage(c);
        }

        private static void Runs(OverCard card, TodoWorld w, TodoPlace p, Contract c, TechTask t)
        {
            if (c.Monthly)
            {
                card.Bar(Tech + "col_satisfaction", c.Satisfaction, 1000, w.Format.Mille(c.Satisfaction), t != null ? CellTone.Red : CellTone.Plain);
                card.Row(P + "month", w.Format.Money(c.Value));
                card.Row(P + "until", w.Format.Day(c.End));
                return;
            }
            bool late = Late(w, c);
            card.Bar(Tech + "col_progress", c.Done, c.Points, DoneOf(w, c), late ? CellTone.Orange : CellTone.Plain);
            int days = w.Day - c.Due;
            if (late)
            {
                card.Row(Tech + "col_due", days == 1 ? Line("day_late_one", "day", w.Format.Day(c.Due)) : Line("day_late", "day", w.Format.Day(c.Due), "days", TodoLines.Number(days)), CellTone.Red);
            }
            else
            {
                card.Row(Tech + "col_due", w.Format.Day(c.Due));
            }
            if (p == null)
            {
                return;
            }
            int finish = Finish(p, c);
            CellTone tone = ExpectedTone(w, c, finish);
            if (finish >= 0)
            {
                card.Row(Tech + "col_expected", w.Format.Day(finish), tone);
            }
            else
            {
                card.Row(Tech + "col_expected", Line(finish == Never ? "never" : "unknown"), tone);
            }
        }

        private static void Needs(OverCard card, TodoWorld w, TodoPlace p, Contract c, TechTask t)
        {
            Lack lack = LackOf(w, p, c, t);
            CellTone tone = LackTone(lack, t);
            WorkAhead a = p.Forecast.Of(c.Id);
            bool enough = a.PerDay >= a.InTimePerDay;   // the bar's own numbers: the next two weeks' average against what is left to its target
            if (lack != Lack.Idle && lack != Lack.Unknown)
            {
                CellTone bar = enough ? CellTone.Green : lack == Lack.Nothing ? CellTone.Grey : tone;
                card.Bar(P + "gets", a.PerDay, a.InTimePerDay, Line("gets_of", "got", TodoLines.Number(a.PerDay), "need", TodoLines.Number(a.InTimePerDay)), bar);
            }
            switch (lack)
            {
                case Lack.Idle:
                    card.Line(TodoLines.Line("about_idle", "why", p.IdleWords), tone);
                    break;
                case Lack.Unknown:
                    if (c.Monthly)   // a project's expected day says it already
                    {
                        card.Line(Line("unknown"), tone);
                    }
                    break;
                case Lack.UnderWay:
                case Lack.Weekend:
                    card.Line(t.How, tone);
                    break;
                case Lack.People:
                    card.Line(Line("short", t.Main.Pairs), tone);
                    Uneven(card, c, enough);
                    break;
                default:
                    card.Line(Line(lack == Lack.Nothing ? "covered" : lack == Lack.Work ? "less_why" : "time_why"), tone);
                    if (lack == Lack.Nothing && !c.Monthly && !Late(w, c) && Finish(p, c) != Unknown && Finish(p, c) > c.Due)
                    {
                        card.Line(Line("time_why"));   // due on a weekend: the list is silent, and the day after is nobody's fault
                    }
                    if (lack == Lack.Nothing && !enough)
                    {
                        card.Line(Line("more_why"));   // done in time, so the points come later: when the work before it needs less, or its own day comes nearer
                    }
                    if (lack == Lack.Time)
                    {
                        Uneven(card, c, enough);
                    }
                    break;
            }
            card.Note(TodoWork.Does(c.K));
        }

        // A project short of its day with as many points as it needs: the average of two weeks hides days with fewer (weekends, the work before it, rounding).
        private static void Uneven(OverCard card, Contract c, bool enough)
        {
            if (enough && !c.Monthly)
            {
                card.Line(Line("even_why"));
            }
        }

        private static void Worked(OverCard card, WorkedOn y, bool idle)
        {
            int n = y.People.Count;
            for (int i = 0; i < n && i < MostNames; i++)
            {
                card.Named(y.People[i].Key, Line("hours", "hours", TodoLines.Number(y.People[i].Value)));
            }
            if (n > MostNames)
            {
                card.Note(new ViewLine { Key = Tech + "work_more", Pairs = new[] { "count", TodoLines.Number(n - MostNames) } });
            }
            else if (n == 0 && idle)
            {
                card.Line(Line("nobody"));   // the card above says why
            }
            else if (n == 0)
            {
                card.Line(new ViewLine { Key = Tech + "contract_nobody", Pairs = new[] { "why", y.Why } }, y.DayOff ? CellTone.Plain : CellTone.Orange);
            }
        }

        // An offer, a tender or a bid that is in: what it pays, how much work it is, the last day to answer.
        private static void Asked(OverCard card, TodoWorld w, Contract c)
        {
            bool bid = c.At == WorkStage.Bid;
            if (bid)
            {
                card.Row(P + "bid", w.Format.Money(c.Bid));
            }
            card.Row(c.Monthly ? P + "month" : Tech + "col_value", w.Format.Money(c.Value));
            card.Row(Tech + "col_work", c.Monthly ? Line("points_day", "points", TodoLines.Number(FirmsCatalogue.ManagedPoints)) : Line("points", "points", TodoLines.Number(c.Points)));
            card.Row(P + (bid ? "decided" : "answer"), w.Format.Day(c.End), bid ? CellTone.Plain : AnswerTone(w, c));
        }

        private static void Could(OverCard card, TodoWorld w, TodoPlace p, Contract c)
        {
            var lines = new List<ViewLine>(4);
            TodoWork.Could(w, p, c, lines);
            for (int i = 0; i < lines.Count; i++)
            {
                card.Line(lines[i], lines[i].Tone == ViewTone.Good ? CellTone.Green : lines[i].Tone == ViewTone.Warn ? CellTone.Orange : CellTone.Plain);
            }
        }

        private static void Ended(OverCard card, TodoWorld w, Contract c)
        {
            bool worked = c.At == WorkStage.Done || c.At == WorkStage.Failed;
            if (worked && c.Monthly)
            {
                card.Row(Tech + "col_satisfaction", w.Format.Mille(c.Satisfaction));
            }
            else if (worked)
            {
                card.Row(Tech + "col_progress", DoneOf(w, c));
            }
            if (c.At == WorkStage.Lost && c.Bid > 0)
            {
                card.Row(P + "bid", w.Format.Money(c.Bid));
            }
            card.Row(c.Monthly ? P + "month" : Tech + "col_value", w.Format.Money(c.Value));
            if (worked)
            {
                card.Row(P + "paid", w.Format.Money(c.Paid));
            }
            if (c.Owed > 0)
            {
                card.Row(P + "owed", w.Format.Money(c.Owed));
            }
        }

        // ---------------------------------------------------------------- the table

        /// <summary>A contract's cells but for its value, the last: the money of a row is the app's to write.</summary>
        public static void Cells(TableRow row, TodoWorld w, TodoList list, TodoPlace p, Contract c, string work, string firm)
        {
            bool active = c.At == WorkStage.Active, asked = Waits(c) || c.At == WorkStage.Bid;
            row.Set(0, c.Client);
            row.Set(1, work);
            row.Set(2, firm);
            if (!active)
            {
                // by progress what waits comes first and what has ended last
                row.Set(3, w.Format.Text(Stage(c)), asked ? c.Stage - 10 : 1000 + c.Stage, Waits(c) ? CellTone.Orange : CellTone.Plain);
            }
            else
            {
                int done = c.Monthly ? -1 : Share(c);
                row.Set(3, done < 0 ? None : w.Format.Mille(done), done);
            }
            if (c.Monthly && !asked)
            {
                row.Set(4, w.Format.Text(P + "monthly"), 0);
            }
            else
            {
                row.Set(4, w.Format.Day(asked ? c.End : c.Due), asked ? c.End : c.Due, active && Late(w, c) ? CellTone.Red : Waits(c) ? AnswerTone(w, c) : CellTone.Plain);
            }
            int finish = active && !c.Monthly && p != null ? Finish(p, c) : Unknown;
            if (finish == Unknown)
            {
                row.Set(5, None);
            }
            else
            {
                row.Set(5, finish >= 0 ? w.Format.Day(finish) : w.Format.Text(P + "never"), finish >= 0 ? finish : NeverKey, ExpectedTone(w, c, finish));
            }
            if (!active || p == null)
            {
                row.Set(6, None);
                return;
            }
            TechTask t = TaskOf(w, list, p, c);
            Lack lack = LackOf(w, p, c, t);
            row.Set(6, LackWords(w, lack, t), LackTone(lack, t));
        }

        private static string LackWords(TodoWorld w, Lack lack, TechTask t)
        {
            switch (lack)
            {
                case Lack.Unknown: return None;
                case Lack.UnderWay: return w.Format.Text(Tech + "todo_under");
                case Lack.People: return t.Main.Pairs[1];   // "2 engineers"
                case Lack.Idle: return w.Format.Text(P + "idle");
                case Lack.Weekend: return w.Format.Text(P + "weekend");
                case Lack.Work: return w.Format.Text(P + "less");
                case Lack.Time: return w.Format.Text(P + "time");
                default: return w.Format.Text(P + "covered");
            }
        }

        // ---------------------------------------------------------------- what both read

        // What a contract under way lacks, by its task and the button the task has.
        private static Lack LackOf(TodoWorld w, TodoPlace p, Contract c, TechTask t)
        {
            if (p.Idle != Idle.None)
            {
                return Lack.Idle;
            }
            if (t != null && t.Urgency == TodoUrgency.UnderWay)
            {
                return Lack.UnderWay;
            }
            if (t != null && t.Main.Act == TodoAct.NewAd)
            {
                return Lack.People;
            }
            if (!p.Forecast.Known)
            {
                return Lack.Unknown;
            }
            if (c.Monthly)
            {
                WorkAhead a = p.Forecast.Of(c.Id);
                return t != null && t.Main.Act == TodoAct.Rota ? Lack.Weekend : t == null && a.PerDay < a.InTimePerDay ? Lack.Work : Lack.Nothing;
            }
            return t == null || TodoWork.SoonDone(w, p, c) ? Lack.Nothing : Lack.Time;
        }

        private static CellTone LackTone(Lack lack, TechTask t)
        {
            switch (lack)
            {
                case Lack.Unknown: return CellTone.Plain;
                case Lack.Nothing: return CellTone.Green;
                case Lack.UnderWay: return CellTone.Grey;
                case Lack.Idle: return CellTone.Red;
                default: return t != null && t.Urgency == TodoUrgency.Now ? CellTone.Red : CellTone.Orange;
            }
        }

        // The day a project is done at today's pace: while nobody can work there is none. A firm without staff of its own may still have its owner at a desk,
        // whose hours the forecast counts (FirmFacts.Staff does not): then the forecast's day stands.
        private static int Finish(TodoPlace p, Contract c) => p.Idle != Idle.None && !OwnerWorks(p) ? Never : !p.Forecast.Known ? Unknown : p.Forecast.Of(c.Id).Finish;

        private static bool OwnerWorks(TodoPlace p) => (p.Idle == Idle.NoStaff || p.Idle == Idle.NoWorkers) && p.Forecast.Known && p.Forecast.Brings;

        private static CellTone ExpectedTone(TodoWorld w, Contract c, int finish) => finish == Unknown ? CellTone.Plain
            : Late(w, c) ? CellTone.Red : finish < 0 || finish > c.Due ? CellTone.Orange : CellTone.Plain;

        // Today or tomorrow is the last day to answer.
        private static CellTone AnswerTone(TodoWorld w, Contract c) => c.End <= w.Day + 1 ? CellTone.Orange : CellTone.Plain;

        private static bool Waits(Contract c) => c.At == WorkStage.Offered || c.At == WorkStage.Tender;

        private static bool Late(TodoWorld w, Contract c) => !c.Monthly && w.Day > c.Due;

        private static int Share(Contract c) => c.Points > 0 ? (int)((long)c.Done * 1000 / c.Points) : 0;

        private static ViewLine DoneOf(TodoWorld w, Contract c) => Line("done_of", "share", w.Format.Mille(Share(c)), "done", TodoLines.Number(c.Done), "points", TodoLines.Number(c.Points));

        private static string Stage(Contract c) => Tech + "stage_" + c.At.ToString().ToLowerInvariant();

        private static ViewLine Line(string key, params string[] pairs) => new ViewLine { Key = P + key, Pairs = pairs.Length == 0 ? null : pairs };
    }
}
