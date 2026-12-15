using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The to do list's rows of contracts: offers and tenders with the pitch that answers them, late, slipping and unhappy ones, and the firm where nobody can work.
    /// The products' rows are <see cref="TodoProducts"/>. Game-free. COST: a forecast for each offer and tender, so it is asked when the list is built, never per frame.
    /// </summary>
    public static class TodoWork
    {
        private const int Unhappy = 450;       // thousandths of satisfaction under which a managed service is a task; the rules end it under 300
        private const int FailSoon = 14;       // a service that falls under 300 within these days is about to fail, not only unhappy
        private const int Lost = 300;

        public static void Add(TodoWorld w, TodoList into)
        {
            var answered = new HashSet<int>();   // tenders that have their row, or that a manager answers
            for (int i = 0; i < w.Places.Count; i++)
            {
                TodoPlace p = w.Places[i];
                Offers(w, p, answered, into);
                int first = Contracts(w, p, into, out Contract which);
                NobodyCanWork(w, p, first, which, into);
                TodoProducts.Add(w, p, into);
            }
            for (int i = 0; i < w.Firms.Contracts.Count; i++)
            {
                Contract t = w.Firms.Contracts[i];
                TodoPlace p = t.Stage == (int)WorkStage.Tender && w.Day <= t.End && !answered.Contains(t.Id) ? Bidder(w, t) : null;
                if (p != null)
                {
                    into.Tasks.Add(Offer(w, p, t, null));
                }
            }
        }

        /// <summary>
        /// The row of one contract as it would stand by itself, for its own page: also where the list has it in a group, or leaves it to a manager. Null when it needs nothing,
        /// for a bid and for what has ended. COST: for an offer or a tender a forecast.
        /// </summary>
        internal static TechTask Of(TodoWorld w, TodoPlace p, Contract c)
        {
            return c.At == WorkStage.Active ? (c.Monthly ? Service(w, p, c) : Project(w, p, c)) : c.At == WorkStage.Offered || c.At == WorkStage.Tender ? Offer(w, p, c, null) : null;
        }

        /// <summary>Who does this kind of work, in a sentence.</summary>
        internal static ViewLine Does(WorkKind kind) => TodoLines.Line(kind == WorkKind.Branding ? "does_designers" : kind == WorkKind.Website ? "does_web" : "does_builders");

        // ---------------------------------------------------------------- offers and tenders

        // A firm's offers in their order, then the tender its pitch answers when it has none. The pitch answers the first (TechDirector.PitchFor), one each time it is held.
        private static void Offers(TodoWorld w, TodoPlace p, HashSet<int> answered, TodoList into)
        {
            SessionWait pitch = Pitch(w, p, out int slot, out int every);
            w.Take(pitch);
            bool first = true;
            for (int i = 0; i < w.Firms.Contracts.Count; i++)
            {
                Contract o = w.Firms.Contracts[i];
                if (o.Stage != (int)WorkStage.Offered || o.Place != p.Place || w.Day > o.End)
                {
                    continue;
                }
                if (Held(o, ref slot, every))
                {
                    into.Handled++;
                }
                else
                {
                    into.Tasks.Add(Offer(w, p, o, first ? pitch : null));
                }
                first = false;
            }
            for (int i = 0; p.File.K == FirmKind.Consultancy && i < w.Firms.Contracts.Count; i++)
            {
                Contract t = w.Firms.Contracts[i];
                if (t.Stage != (int)WorkStage.Tender || w.Day > t.End || !FirmsRules.Takes(p.File.K, t.K))
                {
                    continue;
                }
                if (answered.Contains(t.Id))
                {
                    first = false;   // another firm's pitch speaks of it already
                    continue;
                }
                if (Held(t, ref slot, every))
                {
                    into.Handled++;
                    answered.Add(t.Id);
                }
                else if (first && pitch != null)
                {
                    into.Tasks.Add(Offer(w, p, t, pitch));
                    answered.Add(t.Id);
                }
                first = false;
            }
        }

        // The firm's pitch if it waits, and the day a manager at work there next holds one by itself: int.MaxValue when nobody does.
        private static SessionWait Pitch(TodoWorld w, TodoPlace p, out int slot, out int every)
        {
            slot = int.MaxValue;
            every = 0;
            int kind = p.File.K == FirmKind.Consultancy ? SectorRules.DeskPitch : p.File.K == FirmKind.WebAgency ? SectorRules.DeskClientPitch : -1;
            if (kind < 0)
            {
                return null;
            }
            every = Math.Max(1, SectorRules.DeskEvery[kind]);
            SessionWait s = w.Waits(p.Place, SectorRules.DeskIds[kind]);
            if (s != null)
            {
                slot = TodoLines.Held(s) ? w.Day : int.MaxValue;
                return s;
            }
            for (int i = 0; p.DeskManager != null && i < p.Firm.Due.Count; i++)
            {
                SectorDue d = p.Firm.Due[i];
                if (d.Kind == kind && d.Delegated)
                {
                    slot = w.Day + Math.Max(0, d.Days);
                }
            }
            return null;
        }

        // The manager answers it before its last day. One it would reach only on the last day is the player's as well, and still takes the manager's turn.
        private static bool Held(Contract o, ref int slot, int every)
        {
            if (slot > o.End)
            {
                return false;
            }
            bool held = slot < o.End;
            slot += every;
            return held;
        }

        // The first of the firms that would finish a tender in time, else the first that takes such work.
        /// <summary>The firm a tender's row and page speak of: the first that takes such work and is done in time, else the first that takes it. COST: a forecast each.</summary>
        internal static TodoPlace Bidder(TodoWorld w, Contract t)
        {
            TodoPlace first = null;
            for (int i = 0; i < w.Places.Count; i++)
            {
                TodoPlace p = w.Places[i];
                if (!FirmsRules.Takes(p.File.K, t.K))
                {
                    continue;
                }
                first = first ?? p;
                if (TechClientRules.Short(t, p.Crew) == 0 && p.Forecast.Known)
                {
                    WorkAhead a = FirmForecast.With(p.Ask, t, out _).Of(t.Id);
                    if (t.Monthly ? a.PerDay >= FirmsCatalogue.ManagedPoints : !a.Threatened)
                    {
                        return p;
                    }
                }
            }
            return first;
        }

        private static TechTask Offer(TodoWorld w, TodoPlace p, Contract o, SessionWait pitch)
        {
            bool tender = o.Stage == (int)WorkStage.Tender;
            string id = TodoLines.Number(o.Id);
            TechTask t = TodoLines.Row(tender ? TodoKind.Tender : TodoKind.Offer, TodoUrgency.Decide, p, id, TodoRules.TabContracts, TodoRules.ContractPick + id);
            t.Day = o.End;
            t.Names.Add(o.Client);
            TodoLines.What(t, tender ? "what_tender" : "what_offer", "client", o.Client);
            t.How = TodoLines.Line(tender ? "how_tender" : "how_offer");
            string work = TodoLines.Work(w.Format, o.K), value = w.Format.Money(o.Value);
            t.About = o.Monthly ? TodoLines.Line("about_offer_monthly", "client", o.Client, "work", work, "value", value)
                : TodoLines.Line("about_offer", "client", o.Client, "work", work, "value", value, "points", TodoLines.Number(o.Points));
            t.Leave = TodoLines.Line(tender ? "leave_tender" : "leave_offer", "day", TodoLines.Number(o.End));
            int lacks = Could(w, p, o, t.WhoLines);
            t.Main = tender || lacks != 0 ? TodoLines.Open(t, p, tender ? "open_tender" : "open_contract") : TodoLines.Button("take", TodoAct.Take, p, t.Pick);
            t.Refuse = TodoLines.Button("decline", TodoAct.Decline, p, t.Pick);
            if (pitch != null && pitch.Delegated && pitch.Manager == null)
            {
                t.Who = TodoLines.Line("who_away");
            }
            if (TodoLines.Holds(pitch))
            {
                t.Other = TodoLines.Desk(pitch, p, "pitch");
                t.WhoLines.Add(TodoLines.Line("pitch_note"));
            }
            return t;
        }

        /// <summary>
        /// Whether the firm could do an offer, a tender or a bid: what the client asks for and the firm lacks, then how long its people would need at today's pace. Returns what it
        /// lacks, as TechClientRules.Short. COST: a forecast.
        /// </summary>
        internal static int Could(TodoWorld w, TodoPlace p, Contract o, List<ViewLine> into)
        {
            int lacks = TechClientRules.Short(o, p.Crew);
            if ((lacks & TechClientRules.ShortSecurity) != 0)
            {
                into.Add(TodoLines.Line("needs_security", ViewTone.Warn, "need", w.Format.Mille(o.NeedSecurity), "have", w.Format.Mille(p.Crew.Security)));
            }
            if ((lacks & TechClientRules.ShortReliability) != 0)
            {
                into.Add(TodoLines.Line("needs_reliability", ViewTone.Warn, "need", w.Format.Mille(o.NeedReliability), "have", w.Format.Mille(p.Crew.Reliability)));
            }
            Verdict(into, w, p, o, o.At != WorkStage.Offered);
            return lacks;
        }

        // Whether the firm could do it with the people it has, at today's pace.
        private static void Verdict(List<ViewLine> into, TodoWorld w, TodoPlace p, Contract o, bool tender)
        {
            if (p.Idle != Idle.None || !p.Forecast.Known)
            {
                into.Add(p.Idle != Idle.None ? TodoLines.Line("can_idle", ViewTone.Warn, "cause", Cause(w, p.Idle)) : TodoLines.Line("can_unknown"));
                return;
            }
            Forecast f = FirmForecast.With(p.Ask, o, out int due);
            WorkAhead a = f.Of(o.Id);
            if (o.Monthly)
            {
                into.Add(a.PerDay >= FirmsCatalogue.ManagedPoints ? TodoLines.Line("can_serve", ViewTone.Good) : TodoLines.Line("can_serve_not", ViewTone.Warn));
                return;
            }
            if (a.Finish < 0)
            {
                into.Add(TodoLines.Line("can_never", ViewTone.Warn));
            }
            else if (tender)
            {
                // it starts only once the bid has won, so days and not a day
                into.Add(TodoLines.Line("can_days", a.Finish <= due ? ViewTone.Good : ViewTone.Warn, "days", TodoLines.Number(a.Finish - w.Day), "given", TodoLines.Number(due - w.Day)));
            }
            else
            {
                bool done = a.Finish <= due;
                into.Add(TodoLines.Line(done ? "can_done" : "can_late", done ? ViewTone.Good : ViewTone.Warn, "day", TodoLines.Number(a.Finish), "due", TodoLines.Number(due)));
            }
            ShortRole role = RoleOf(o.K);
            int people = role == ShortRole.Designers ? f.Short.Designers : f.Short.Builders;
            if (a.Threatened && people > 0)   // a day or two over the weekend is late with any number of people
            {
                into.Add(TodoLines.Line("can_short", ViewTone.Warn, "who", TodoLines.People(w.Format, role, people)));
            }
        }

        // ---------------------------------------------------------------- contracts under way

        /// <summary>The people a contract asks for: branding designers, everything else the builders (web designers help with a website).</summary>
        private static ShortRole RoleOf(WorkKind kind) => kind == WorkKind.Branding ? ShortRole.Designers : ShortRole.Builders;

        // The rows of the firm's contracts. Returns the first day one of them is due, or a service's last before it is lost, and which one; -1 with none.
        private static int Contracts(TodoWorld w, TodoPlace p, TodoList into, out Contract which)
        {
            int first = -1;
            which = null;
            for (int i = 0; i < w.Firms.Contracts.Count; i++)
            {
                Contract c = w.Firms.Contracts[i];
                if (c.Stage != (int)WorkStage.Active || c.Place != p.Place)
                {
                    continue;
                }
                TechTask t = c.Monthly ? Service(w, p, c) : Project(w, p, c);
                int day = t != null ? t.Day : c.Monthly ? -1 : c.Due;
                if (day >= 0 && (first < 0 || day < first))
                {
                    first = day;
                    which = c;
                }
                if (t != null)
                {
                    into.Tasks.Add(t);
                }
            }
            return first;
        }

        private static TechTask Row(TodoKind kind, TodoUrgency urgency, TodoPlace p, Contract c, string what)
        {
            string id = TodoLines.Number(c.Id);
            TechTask t = TodoLines.Row(kind, urgency, p, id, TodoRules.TabContracts, TodoRules.ContractPick + id);
            t.Names.Add(c.Client);
            TodoLines.What(t, what, "client", c.Client);
            t.WhoLines.Add(Does(c.K));
            return t;
        }

        // A project past its day, or one that will be.
        private static TechTask Project(TodoWorld w, TodoPlace p, Contract c)
        {
            WorkAhead a = p.Forecast.Of(c.Id);
            bool late = w.Day > c.Due;
            if (!late && !(p.Forecast.Known && a.Threatened))
            {
                return null;
            }
            TechTask t = Row(late ? TodoKind.ContractLate : TodoKind.ContractSlipping, late ? TodoUrgency.Now : TodoUrgency.Later, p, c, late ? "what_late" : "what_slip");
            t.Day = c.Due;
            t.Late = late;
            string start = late ? "late" : "slip", done = TodoLines.Number(c.Done), points = TodoLines.Number(c.Points), due = TodoLines.Number(c.Due);
            t.About = p.Idle != Idle.None ? TodoLines.Line(start + "_cause", "done", done, "points", points, "due", due, "cause", Cause(w, p.Idle))
                : !p.Forecast.Known ? TodoLines.Line("late_unknown", "done", done, "points", points, "due", due)
                : a.Finish < 0 ? TodoLines.Line(start + "_never", "done", done, "points", points, "due", due)
                : TodoLines.Line(start + "_by", "done", done, "points", points, "due", due, "day", TodoLines.Number(a.Finish));
            string cost = w.Format.Mille(TechClientRules.LatePenaltyOf(c));
            t.Leave = late ? TodoLines.Line("leave_late", "penalty", cost, "day", TodoLines.Number(c.Due + (c.Due - c.Start))) : TodoLines.Line("leave_slip", "penalty", cost);
            Act(t, w, p, RoleOf(c.K), SoonDone(w, p, c) && p.Idle == Idle.None ? 0 : 1);
            return t;
        }

        /// <summary>A project past its day that is done within the week without more people.</summary>
        internal static bool SoonDone(TodoWorld w, TodoPlace p, Contract c)
        {
            int finish = p.Forecast.Of(c.Id).Finish;
            return w.Day > c.Due && p.Forecast.Known && finish >= 0 && finish <= w.Day + FirmForecast.CatchUp;
        }

        // A managed service under 450: about to fail if it falls under 300 within two weeks at what it gets now, unhappy otherwise.
        private static TechTask Service(TodoWorld w, TodoPlace p, Contract c)
        {
            if (c.Satisfaction >= Unhappy)
            {
                return null;
            }
            WorkAhead a = p.Forecast.Of(c.Id);
            int fail = p.Idle != Idle.None ? FailsIdle(p, c, w.Day) : p.Forecast.Known ? a.Fail : -1;
            bool failing = fail >= 0 && fail <= w.Day + FailSoon;
            TechTask t = Row(failing ? TodoKind.ContractFailing : TodoKind.ContractUnhappy, TodoUrgency.Now, p, c, failing ? "what_failing" : "what_unhappy");
            t.Day = failing ? Math.Max(w.Day, fail - 1) : -1;
            t.Ongoing = !failing;
            string now = w.Format.Mille(c.Satisfaction), need = TodoLines.Number(FirmsCatalogue.ManagedPoints), least = w.Format.Mille(Lost);
            bool gets = p.Idle == Idle.None && (!p.Forecast.Known || Gets(p, a, w.Day));
            bool weekend = gets && p.Forecast.Known && LosesWeekends(p, c);
            t.About = p.Idle != Idle.None ? TodoLines.Line("unhappy_cause", "now", now, "cause", Cause(w, p.Idle))
                : !p.Forecast.Known ? TodoLines.Line("unhappy_unknown", "now", now, "need", need)
                : gets ? TodoLines.Line(weekend ? "unhappy_weekend" : "unhappy_gets", "now", now) : TodoLines.Line("unhappy_short", "now", now, "points", TodoLines.Number(a.PerDay), "need", need);
            t.Leave = failing ? TodoLines.Line("leave_failing", "day", TodoLines.Number(fail), "least", least) : TodoLines.Line("leave_unhappy", "least", least);
            Act(t, w, p, ShortRole.Builders, gets ? -1 : 1);
            if (weekend)
            {
                t.How = TodoLines.Line("how_weekend");
                t.Other = t.Main;
                t.Main = TodoLines.Button("rota", TodoAct.Rota, p);
            }
            return t;
        }

        // Whether the service gets its work on a working day. One lost before anybody works again has no such day in the forecast, so the usual week says it.
        private static bool Gets(TodoPlace p, WorkAhead a, int today)
        {
            int best = 0;
            for (int d = today; d < today + 7; d++)
            {
                int brings = p.File.Week.On(FirmWeek.Index(d), p.Ask.Builders, p.Ask.Designers, 0, 0).Engineering;
                if (brings > 0 && (a.Fail < 0 || d < a.Fail))
                {
                    return a.PerDay >= FirmsCatalogue.ManagedPoints;
                }
                best = Math.Max(best, brings);
            }
            return best >= FirmsCatalogue.ManagedPoints;
        }

        // A service that gets its work whenever somebody is there and still ends each week lower, because a day of the weekend brings nothing: by the rules' own week.
        private static bool LosesWeekends(TodoPlace p, Contract c)
        {
            const int middle = 500;   // far from either end, so that nothing is cut off
            var copy = new Contract { Kind = c.Kind, Satisfaction = middle, Stage = c.Stage, End = int.MaxValue };
            var firm = new Firm { Kind = p.File.Kind };
            bool free = false;
            for (int d = 0; d < 7; d++)
            {
                bool works = p.File.Week.On(d, p.Ask.Builders, p.Ask.Designers, 0, 0).Engineering >= FirmsCatalogue.ManagedPoints;
                free |= !works && !FirmWeek.Working(d);
                FirmsRules.Work(copy, firm, works ? FirmsCatalogue.ManagedPoints : 0, d, null);
            }
            return free && copy.Satisfaction < middle;
        }

        // The day a service that gets nothing at all is lost, by the rules' own day.
        private static int FailsIdle(TodoPlace p, Contract c, int today)
        {
            var copy = new Contract { Kind = c.Kind, Satisfaction = c.Satisfaction, Stage = c.Stage, End = c.End, LastBilled = c.LastBilled };
            var firm = new Firm { Kind = p.File.Kind };
            for (int d = today + 1; d <= today + FailSoon; d++)
            {
                FirmsRules.Work(copy, firm, 0, d, null);
                if (copy.Stage != (int)WorkStage.Active)
                {
                    return copy.Stage == (int)WorkStage.Failed ? d : -1;
                }
            }
            return -1;
        }

        // The buttons of a contract: what stops the whole firm first, then the help already on its way, then an ad for the people short, else the contract itself.
        // least: the fewest people it asks for; 0 when it is soon done without more, -1 when people are not the matter at all.
        private static void Act(TechTask t, TodoWorld w, TodoPlace p, ShortRole role, int least)
        {
            TodoPress open = TodoLines.Open(t, p, "open_contract");
            t.How = TodoLines.Line("how_contract");
            t.Main = open;
            if (p.Idle > Idle.NoWorkers)
            {
                t.How = TodoLines.Line("how_" + Word(p.Idle));
                t.Main = Fix(w, p, 1);
                t.Other = open;
                return;
            }
            // of a late project the forecast says whether people help; a service that lacks work, and a firm without anybody, want them in any case
            bool wanted = least > 0 && (p.Idle != Idle.None || t.Kind == TodoKind.ContractFailing || t.Kind == TodoKind.ContractUnhappy);
            RoleShort r = wanted ? TodoLines.Wanted(w, p, role, least) : TodoLines.ShortOf(p, role);
            if (least >= 0 && TodoLines.UnderWay(t, w, p, role, r))
            {
                t.Other = t.Main.Act == TodoAct.Applicants ? open : null;
                return;
            }
            if (least > 0 && r != null)
            {
                t.How = TodoLines.Line("how_people");
                t.Main = TodoLines.Find(w.Format, p, role, r.Count);
                t.Other = open;
            }
        }

        // ---------------------------------------------------------------- nobody can work

        private static string Word(Idle idle) => idle.ToString().ToLowerInvariant();

        // The cause in a few words, for the middle of a sentence.
        private static string Cause(TodoWorld w, Idle idle) => w.Format.Text(TodoLines.Line("cause_" + Word(idle)).Key);

        private static TodoPress Fix(TodoWorld w, TodoPlace p, int people)
        {
            switch (p.Idle)
            {
                case Idle.NoStaff:
                case Idle.NoWorkers:
                    return TodoLines.Find(w.Format, p, TechShort.FirstRole(p.File.Kind), people);
                case Idle.NetNone:
                case Idle.NetInstalling:
                case Idle.NetOutage:
                case Idle.NoPower:
                    return p.Idle == Idle.NetNone ? TodoLines.Button("internet", TodoAct.Internet, p) : TodoLines.Press("utilities", TodoAct.Internet, p);
                case Idle.NoShifts:
                    return TodoLines.Button("rota", TodoAct.Rota, p);
                default:
                    return TodoLines.Button("schedule", TodoAct.Schedule, p);
            }
        }

        // One row for the cause, where somebody or something waits for it: people who cannot work, contracts or products.
        private static void NobodyCanWork(TodoWorld w, TodoPlace p, int first, Contract which, TodoList into)
        {
            if (p.Idle == Idle.None || !Matters(w, p))
            {
                return;
            }
            TechTask t = TodoLines.Row(TodoKind.NobodyCanWork, TodoUrgency.Now, p, null, TodoRules.TabFirms, TodoRules.FirmPick + p.Place);
            t.Day = first;
            t.Ongoing = first < 0;
            TodoLines.What(t, "what_idle");
            t.How = TodoLines.Line("how_" + Word(p.Idle));
            t.About = TodoLines.Line("about_idle", "why", p.IdleWords);
            t.Leave = first < 0 ? TodoLines.Line("leave_idle")
                : which.Monthly ? TodoLines.Line("leave_idle_service", "client", which.Client, "day", TodoLines.Number(first + 1))   // the day after the last one to act
                : TodoLines.Line(first < w.Day ? "leave_idle_late" : "leave_idle_day", "day", TodoLines.Number(first));
            ShortRole role = TechShort.FirstRole(p.File.Kind);
            RoleShort r = p.Idle <= Idle.NoWorkers ? TodoLines.Wanted(w, p, role, 1) : null;
            if (p.Idle > Idle.NoWorkers || !TodoLines.UnderWay(t, w, p, role, r))
            {
                t.Main = Fix(w, p, r != null ? r.Count : 1);
            }
            into.Tasks.Add(t);
        }

        /// <summary>True when the firm's one row says it lacks these people, so no row of the role is needed beside it.</summary>
        internal static bool Covers(TodoWorld w, TodoPlace p, ShortRole role) => (p.Idle == Idle.NoStaff || p.Idle == Idle.NoWorkers) && Matters(w, p)
            && role == TechShort.FirstRole(p.File.Kind);

        private static bool Matters(TodoWorld w, TodoPlace p)
        {
            if (p.Idle > Idle.NoWorkers && p.Firm.Team.People > 0)
            {
                return true;
            }
            for (int i = 0; i < w.Firms.Contracts.Count; i++)
            {
                if (w.Firms.Contracts[i].Place == p.Place && w.Firms.Contracts[i].Stage == (int)WorkStage.Active)
                {
                    return true;
                }
            }
            return FirmsRules.LiveCount(w.Firms, p.Place) > 0;
        }
    }
}
