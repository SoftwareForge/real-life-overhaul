using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The to do list's rows of a firm's products, of a studio's games with the meetings that belong to them, and of the data protection register.
    /// Called by <see cref="TodoWork"/> for each firm. Game-free.
    /// </summary>
    internal static class TodoProducts
    {
        private const int RegisterAhead = 7;   // days before the entry ends that it can be renewed, as on the firm's page
        private const string Ending = "ending", Ended = "ended";

        public static void Add(TodoWorld w, TodoPlace p, TodoList into)
        {
            Ready(w, p, into);
            bool concept = w.Studio != null && Concept(w, p, into);
            if (!concept)
            {
                NoProduct(w, p, into);
            }
            Register(w, p, into);
            if (w.Studio != null)
            {
                Games(w, p, into);
                Tickets(w, p, into);
            }
        }

        private static TechTask Row(TodoKind kind, TodoUrgency urgency, TodoPlace p, int product, string name, string what)
        {
            string id = TodoLines.Number(product);
            TechTask t = TodoLines.Row(kind, urgency, p, id, TodoRules.TabProducts, TodoRules.ProductPick + id);
            t.Names.Add(name);
            TodoLines.What(t, what, "product", name);
            return t;
        }

        // ---------------------------------------------------------------- products

        private static void Ready(TodoWorld w, TodoPlace p, TodoList into)
        {
            SessionWait s = w.Waits(p.Place, SectorRules.DeskIds[SectorRules.DeskLaunch]);
            bool first = true;   // the meeting launches the firm's first model that can be (TechDirector.LaunchModel)
            for (int i = 0; i < w.Firms.Products.Count; i++)
            {
                Product m = w.Firms.Products[i];
                if (m.Place != p.Place)
                {
                    continue;
                }
                bool shown = first && SectorRules.HasLaunch(m, w.Sector?.ProductAt(m.Id));
                first &= !shown;
                if (!CanLaunch(w, m))
                {
                    continue;
                }
                SessionWait desk = shown ? s : null;
                w.Take(desk);
                if (TodoLines.Held(desk))
                {
                    into.Handled++;
                    continue;
                }
                TechTask t = Row(TodoKind.ReadyToLaunch, TodoUrgency.Later, p, m.Id, m.Name, "what_ready");
                t.How = TodoLines.Line("how_ready");
                t.About = TodoLines.Line("about_ready", "product", m.Name);
                t.Leave = TodoLines.Line("leave_ready");
                t.Main = TodoLines.Button("launch", TodoAct.Launch, p, t.Pick);
                t.Other = TodoLines.Holds(desk) ? TodoLines.Desk(desk, p, "launch_desk") : TodoLines.Open(t, p, "open_product");
                into.Tasks.Add(t);
            }
        }

        // A running studio's games go by its own rules, as TechDirector.Launch does.
        private static bool CanLaunch(TodoWorld w, Product p)
        {
            GameDev g = p.K == ProductKind.Game && w.Studio != null ? w.Studio.GameOf(p.Id) : null;
            return g != null ? StudioRules.CanLaunch(g, w.Day) && g.ReleaseDay <= w.Day : FirmsRules.CanLaunch(p);
        }

        private static void NoProduct(TodoWorld w, TodoPlace p, TodoList into)
        {
            int kind = p.File.Kind;
            if (CompetitorRules.Makes(kind) == 0 || p.Firm.Team.People == 0 || FirmsRules.LiveCount(w.Firms, p.Place) > 0 || FirmsRules.Room(w.Firms, p.Place, w.Sector != null) != FirmsRules.RoomYes)
            {
                return;
            }
            TechTask t = TodoLines.Row(TodoKind.NoProduct, TodoUrgency.Later, p, null, TodoRules.TabProducts, TodoRules.NewProductPick + p.Place);
            TodoLines.What(t, "what_noproduct");
            t.How = TodoLines.Line("how_noproduct");
            t.About = TodoLines.Line("about_noproduct", "firm", p.Name, "people", TodoLines.Number(p.Firm.Team.People));
            t.Leave = TodoLines.Line(CompetitorRules.Takes(kind) != 0 ? "leave_noproduct_work" : "leave_noproduct");
            t.Main = TodoLines.Open(t, p, "open_newproduct");
            into.Tasks.Add(t);
        }

        // Ended and ending are two rows by id, so a notice of the one never finds the other. Ended costs nothing by itself: a leak of customers' data then goes to court.
        private static void Register(TodoWorld w, TodoPlace p, TodoList into)
        {
            int until = p.File.RegisteredUntil;
            if (w.Day < until - RegisterAhead)
            {
                return;
            }
            bool ended = w.Day >= until;
            TechTask t = TodoLines.Row(TodoKind.Register, TodoUrgency.Later, p, ended ? Ended : Ending, TodoRules.TabFirms, TodoRules.FirmPick + p.Place);
            t.Day = until > 0 ? until : -1;
            TodoLines.What(t, until <= 0 ? "what_register_never" : ended ? "what_register_ended" : "what_register_ending");
            t.How = TodoLines.Line("how_register");
            t.About = TodoLines.Line("about_register", "fee", w.Format.Money(FirmsCatalogue.RegisterFee));
            t.Leave = TodoLines.Line("leave_register");
            t.Main = TodoLines.Button("register", TodoAct.Register, p);
            into.Tasks.Add(t);
        }

        // ---------------------------------------------------------------- a studio's games

        // A concept drawn up and not approved: pitched at the desk, or approved on its page when no desk sessions run. True when there is one.
        private static bool Concept(TodoWorld w, TodoPlace p, TodoList into)
        {
            if (w.Studio.DraftAt(p.Place) == null)
            {
                return false;
            }
            SessionWait s = w.Waits(p.Place, StudioRules.SessionIds[StudioRules.SessionPitch]);
            w.Take(s);
            if (TodoLines.Held(s))
            {
                into.Handled++;
            }
            else if (s != null || !w.Desks && FirmsRules.Room(w.Firms, p.Place) == FirmsRules.RoomYes)
            {
                TechTask t = TodoLines.Row(TodoKind.ConceptWaits, TodoUrgency.Later, p, null, TodoRules.TabProducts, TodoRules.NewProductPick + p.Place);
                TodoLines.What(t, "what_concept");
                t.About = TodoLines.Line("about_concept", "firm", p.Name);
                t.Leave = TodoLines.Line("leave_concept");
                if (s != null)
                {
                    TodoLines.Meeting(t, s, p);
                }
                else
                {
                    t.How = TodoLines.Line("how_concept");
                    t.Main = TodoLines.Open(t, p, "open_concept");
                }
                into.Tasks.Add(t);
            }
            return true;
        }

        private static void Games(TodoWorld w, TodoPlace p, TodoList into)
        {
            SessionWait review = w.Waits(p.Place, StudioRules.SessionIds[StudioRules.SessionMilestone]), test = w.Waits(p.Place, StudioRules.SessionIds[StudioRules.SessionPlaytest]);
            w.Take(review);
            w.Take(test);
            GameDev unbuilt = null;
            for (int i = 0; i < w.Studio.Games.Count; i++)
            {
                GameDev g = w.Studio.Games[i];
                Product m = g.Place == p.Place ? w.Firms.ProductOf(g.Id) : null;
                if (m == null || m.Stage >= 2)
                {
                    continue;
                }
                if (review != null && g.Milestone >= 0)
                {
                    Milestone(p, g, m.Name, review, into);
                }
                if (test != null && StudioRules.PlaytestWorth(g))
                {
                    Playtest(p, g, m.Name, test, into);
                    test = null;   // the session plays the studio's first such game (TechDirector.TestGame)
                }
                if (Bonus(g, w.Day))
                {
                    HitBonus(w, p, g, m.Name, into);
                }
                unbuilt = unbuilt ?? (g.Building ? g : null);
            }
            if (unbuilt != null && Unbuilt(p))
            {
                NobodyBuilds(w, p, unbuilt, w.Firms.ProductOf(unbuilt.Id).Name, into);
            }
        }

        private static void Milestone(TodoPlace p, GameDev g, string name, SessionWait s, TodoList into)
        {
            if (TodoLines.Held(s))
            {
                into.Handled++;
                return;
            }
            int alone = g.MilestoneDay + StudioCatalogue.MilestoneGraceDays;   // the day the team goes on by itself (StudioRules.Lapsed)
            TechTask t = Row(TodoKind.Milestone, TodoUrgency.Decide, p, g.Id, name, "what_milestone");
            t.Day = alone - 1;
            t.About = TodoLines.Line("about_milestone", "product", name);
            t.Leave = TodoLines.Line("leave_milestone", "day", TodoLines.Number(alone));
            TodoLines.Meeting(t, s, p);
            into.Tasks.Add(t);
        }

        private static void Playtest(TodoPlace p, GameDev g, string name, SessionWait s, TodoList into)
        {
            if (TodoLines.Held(s))
            {
                into.Handled++;
                return;
            }
            TechTask t = Row(TodoKind.Playtest, TodoUrgency.Later, p, g.Id, name, "what_playtest");
            t.About = TodoLines.Line("about_playtest", "product", name);
            t.Leave = TodoLines.Line("leave_playtest");
            TodoLines.Meeting(t, s, p);
            into.Tasks.Add(t);
        }

        // A hit whose team waits to hear what it gets. With a level set on the game's page, or the answer "none", it is settled.
        private static bool Bonus(GameDev g, int day) => g.Live && g.Launched >= 0 && !g.BonusDone && g.Bonus == 0 && !g.BonusAsked
            && day - g.Launched < StudioCatalogue.BonusDay && StudioRules.Hit(g);

        private static void HitBonus(TodoWorld w, TodoPlace p, GameDev g, string name, TodoList into)
        {
            TechTask t = Row(TodoKind.HitBonus, TodoUrgency.Decide, p, g.Id, name, "what_bonus");
            t.Day = g.Launched + StudioCatalogue.BonusDay - 1;
            t.How = TodoLines.Line("how_bonus");
            t.About = TodoLines.Line("about_bonus", "product", name, "score", TodoLines.Number(Math.Max(0, g.Score)), "net", w.Format.Money(g.Net));
            t.Leave = TodoLines.Line("leave_bonus", "day", TodoLines.Number(t.Day + 1));
            t.Main = Pay(w, p, t.Pick, 1);
            t.Other = Pay(w, p, t.Pick, 2);
            t.Refuse = TodoLines.Press("bonus_none", TodoAct.Bonus, p, t.Pick);
            into.Tasks.Add(t);
        }

        private static TodoPress Pay(TodoWorld w, TodoPlace p, string pick, int step) =>
            TodoLines.Press("bonus_pay", TodoAct.Bonus, p, pick, step, TodoRules.TabProducts, "share", w.Format.Mille(StudioCatalogue.BonusPool[step]));

        // Nothing was built on the last day, and no day of the usual week brings anything with the people there now: not merely a day off.
        private static bool Unbuilt(TodoPlace p)
        {
            if (p.StudioPoints != 0 || p.Idle != Idle.None || !p.File.Week.Known)
            {
                return false;
            }
            for (int d = 0; d < 7; d++)
            {
                Crew c = p.File.Week.On(d, p.Ask.Builders, p.Ask.Designers, 0, 0);
                if (c.Engineering + c.Design > 0)
                {
                    return false;
                }
            }
            return true;
        }

        private static void NobodyBuilds(TodoWorld w, TodoPlace p, GameDev g, string name, TodoList into)
        {
            string pick = TodoRules.ProductPick + TodoLines.Number(g.Id);
            TechTask t = TodoLines.Row(TodoKind.NobodyBuilds, TodoUrgency.Now, p, null, TodoRules.TabProducts, pick);
            t.Ongoing = true;
            t.Names.Add(name);
            TodoLines.What(t, "what_nobodybuilds", "product", name);
            t.How = TodoLines.Line("how_people");
            t.About = TodoLines.Line("about_nobodybuilds", "product", name);
            t.Leave = TodoLines.Line("leave_nobodybuilds");
            RoleShort r = TodoLines.ShortOf(p, ShortRole.Builders);
            if (!TodoLines.UnderWay(t, w, p, ShortRole.Builders, r))
            {
                t.Main = TodoLines.Find(w.Format, p, ShortRole.Builders, r != null ? r.Count : 1);
            }
            if (t.Main.Act != TodoAct.Open)
            {
                t.Other = TodoLines.Open(t, p, "open_product");
            }
            into.Tasks.Add(t);
        }

        /// <summary>True when the row of the unbuilt game says the studio lacks an engineer, so no row of the role is needed beside it.</summary>
        internal static bool Covers(TodoWorld w, TodoPlace p, RoleShort r)
        {
            if (w.Studio == null || r.Role != ShortRole.Builders || r.Contract != 0 || !Unbuilt(p))
            {
                return false;
            }
            for (int i = 0; i < w.Studio.Games.Count; i++)
            {
                GameDev g = w.Studio.Games[i];
                if (g.Place == p.Place && g.Building && w.Firms.ProductOf(g.Id) is Product m && m.Stage < 2)
                {
                    return true;
                }
            }
            return false;
        }

        // The studio's players write in and too few people answer: its name suffers each day (TechDirector.StudioTicketsAt is all they wrote yesterday).
        private static void Tickets(TodoWorld w, TodoPlace p, TodoList into)
        {
            int support = p.Firm.Team.Support;
            long answers = StudioRules.Answers(support);
            if (p.StudioTickets <= answers)
            {
                return;
            }
            TechTask t = TodoLines.Row(TodoKind.TicketsUnanswered, TodoUrgency.Now, p, null, TodoRules.TabRoles, null);
            t.Ongoing = true;
            TodoLines.What(t, "what_tickets");
            t.How = TodoLines.Line("how_people");
            t.About = TodoLines.Line("about_tickets", "tickets", w.Format.Whole(p.StudioTickets), "answers", w.Format.Whole(answers));
            t.Leave = TodoLines.Line("leave_tickets");
            int more = Math.Max(1, StudioRules.SupportFor(p.StudioTickets) - support);
            RoleShort r = SupportShort(w, p, support, more);
            if (!TodoLines.UnderWay(t, w, p, ShortRole.Support, r))
            {
                t.Main = TodoLines.Find(w.Format, p, ShortRole.Support, r != null ? r.Count : more);
            }
            into.Tasks.Add(t);
        }

        // The studio's own count of support people, with the same test of ads, hires and the manager as every other role. Null when all of them are hired.
        private static RoleShort SupportShort(TodoWorld w, TodoPlace p, int have, int more)
        {
            var s = new SectorPlace { Place = p.Place, Name = p.Name, Kind = p.Firm.Kind, Customers = 1, SupportNeeded = have + more, Team = new SectorTeam { Support = have } };
            var found = new List<RoleShort>(1);
            TechShort.Of(s, false, new Forecast(), w.Hiring, p.Post, p.ManagerAway == null, w.Day, found);
            return found.Count > 0 ? found[0] : null;
        }
    }
}
