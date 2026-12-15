using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The to do list's rows of missing roles and of the desk meetings no other row has taken in: this collector goes last.
    /// Game-free: EconomyCheck compiles this file.
    /// </summary>
    public static class TodoMeetings
    {
        private const string Founding = "tech_gtm_";   // the founding steps' ids begin so (Wiring.FoundLinks)

        public static void Add(TodoWorld w, TodoList into)
        {
            for (int i = 0; i < w.Places.Count; i++)
            {
                Roles(w, w.Places[i], into);
            }
            Sessions(w, into);
        }

        // ---------------------------------------------------------------- roles

        // Support that customers leave for is one row of its own kind; every other missing role is a row of the role.
        private static void Roles(TodoWorld w, TodoPlace p, TodoList into)
        {
            for (int i = 0; i < p.Short.Count; i++)
            {
                TechTask t = Role(w, p, p.Short[i]);
                if (t != null)
                {
                    into.Tasks.Add(t);
                }
            }
        }

        /// <summary>The row of one missing role as the list makes it, also for a page that needs it alone; null where another row covers the role.</summary>
        internal static TechTask Role(TodoWorld w, TodoPlace p, RoleShort r)
        {
            if (TodoWork.Covers(w, p, r.Role) || TodoProducts.Covers(w, p, r))
            {
                return null;
            }
            bool support = r.Role == ShortRole.Support;
            string who = TodoLines.People(w.Format, r.Role, r.Count);
            TechTask t = support ? TodoLines.Row(TodoKind.SupportShort, TodoUrgency.Now, p, null, TodoRules.TabRoles, null)
                : TodoLines.Row(TodoKind.RoleLacking, TodoUrgency.Later, p, r.Role.ToString(), TodoRules.TabRoles, null);
            t.Ongoing = support;
            t.Names.Add(who);
            TodoLines.What(t, "what_short", "who", who);
            t.How = TodoLines.Line("how_people");
            t.About = About(w, p, r);
            t.Leave = TodoLines.Line("leave_" + Word(r));
            if (!TodoLines.UnderWay(t, w, p, r.Role, r))
            {
                t.Main = TodoLines.Find(w.Format, p, r.Role, r.Count);
            }
            return t;
        }

        private static string Word(RoleShort r) => r.Contract != 0 ? "short_contract" : r.Product != 0 ? "short_product"
            : r.Role <= ShortRole.Designers ? "firsthire" : r.Role.ToString().ToLowerInvariant();

        private static ViewLine About(TodoWorld w, TodoPlace p, RoleShort r)
        {
            string key = "about_" + Word(r), customers = w.Format.Whole(p.Firm.Customers);
            if (r.Contract != 0)
            {
                return TodoLines.Line(key, "client", w.Firms.ContractOf(r.Contract)?.Client);
            }
            if (r.Product != 0)
            {
                return TodoLines.Line(key, "product", w.Firms.ProductOf(r.Product)?.Name);
            }
            switch (r.Role)
            {
                case ShortRole.Support:
                    return TodoLines.Line(key, "customers", customers, "need", TodoLines.Number(p.Firm.SupportNeeded), "have", TodoLines.Number(p.Firm.Team.Support));
                case ShortRole.Reliability:
                case ShortRole.Security:
                    return TodoLines.Line(key, "customers", customers);
                case ShortRole.Builders:
                case ShortRole.Designers:
                    return TodoLines.Line(key, "firm", p.Name, "who", TodoLines.People(w.Format, r.Role, r.Count));   // for no work: TechShort's first person
                case ShortRole.Testers:
                    return TodoLines.Line(key, "builders", TodoLines.Number(p.Firm.Team.Builders));
                default:
                    return TodoLines.Line(key, "firm", p.Name);
            }
        }

        // ---------------------------------------------------------------- meetings

        private static void Sessions(TodoWorld w, TodoList into)
        {
            var shared = new HashSet<string>(StringComparer.Ordinal);   // settled for every office: taken in by another row, held by a manager, or a row already
            for (int i = 0; i < w.Sessions.Count; i++)
            {
                SessionWait s = w.Sessions[i];
                if (!Shared(s) || w.At(s.Place) == null || !w.Taken(s) && (!TodoLines.Held(s) || Planned(w, s)))
                {
                    continue;
                }
                if (shared.Add(s.Session) && !w.Taken(s))
                {
                    into.Handled++;
                }
            }
            for (int i = 0; i < w.Sessions.Count; i++)
            {
                SessionWait s = w.Sessions[i];
                TodoPlace p = w.At(s.Place);
                if (p == null || w.Taken(s) || Shared(s) && (Planned(w, s) || !shared.Add(s.Session)))
                {
                    continue;
                }
                if (TodoLines.Held(s))
                {
                    into.Handled++;
                    continue;
                }
                into.Tasks.Add(Session(w, p, s));
            }
        }

        // A data centre's meeting waits at every tech office of the player's and is settled by holding it at one, so it is one row over all of them.
        private static bool Shared(SessionWait s)
        {
            int kind = Array.IndexOf(SectorRules.DeskIds, s.Session);
            return kind >= 0 && SectorRules.DeskFirm[kind] < 0;
        }

        // Each office counts its own days since the capacity was planned there; the plan itself is one.
        private static bool Planned(TodoWorld w, SessionWait s) => w.Sector != null && s.Session == SectorRules.DeskIds[SectorRules.DeskCapacity]
            && w.Day - w.Sector.LastCapacity < SectorRules.DeskEvery[SectorRules.DeskCapacity];

        private static TechTask Session(TodoWorld w, TodoPlace p, SessionWait s)
        {
            TodoKind kind = KindOf(s.Session, out TodoUrgency urgency);
            bool desks = TodoLines.Holds(s);
            TechTask t = TodoLines.Row(desks ? kind : TodoKind.SessionNoDesks, urgency, p, s.Session, TodoRules.TabFirms, TodoRules.FirmPick + p.Place);
            t.Day = LastDay(w, s, kind);
            t.Names.Add(s.Title);
            if (desks)
            {
                TodoLines.What(t, "what_session", "title", s.Title);
            }
            else if (s.DesksMissing == 0)
            {
                TodoLines.What(t, "what_owndesk");
            }
            else if (s.DesksMissing == 1)
            {
                TodoLines.What(t, "what_nodesks_one");
            }
            else
            {
                TodoLines.What(t, "what_nodesks", "count", TodoLines.Number(s.DesksMissing));
            }
            string about = kind == TodoKind.SessionDue ? "session" : kind.ToString().ToLowerInvariant();
            t.About = desks ? TodoLines.Line("about_" + about, "firm", p.Name) : TodoLines.Lacks(s);
            t.Leave = t.Day >= 0 ? TodoLines.Line("leave_session_until", "day", TodoLines.Number(t.Day)) : TodoLines.Line("leave_session");
            TodoLines.Meeting(t, s, p);
            return t;
        }

        private static TodoKind KindOf(string session, out TodoUrgency urgency)
        {
            urgency = TodoUrgency.Later;
            if (session.StartsWith(Founding, StringComparison.Ordinal))
            {
                return TodoKind.SessionFounding;
            }
            switch (Array.IndexOf(SectorRules.DeskIds, session))
            {
                case SectorRules.DeskOutage:
                    urgency = TodoUrgency.Now;
                    return TodoKind.SessionOutage;
                case SectorRules.DeskIncident:
                    urgency = TodoUrgency.Now;
                    return TodoKind.SessionIncident;
                case SectorRules.DeskPower:
                    urgency = TodoUrgency.Now;
                    return TodoKind.SessionSpike;
                case SectorRules.DeskScope:
                    urgency = TodoUrgency.Decide;
                    return TodoKind.SessionScope;
                case SectorRules.DeskRevision:
                    urgency = TodoUrgency.Decide;
                    return TodoKind.SessionRevision;
                default:
                    return TodoKind.SessionDue;
            }
        }

        // The last day it can be held, where the rules have one; -1 otherwise.
        private static int LastDay(TodoWorld w, SessionWait s, TodoKind kind)
        {
            if (w.Sector == null)
            {
                return -1;
            }
            if (kind == TodoKind.SessionOutage)
            {
                SectorFirm f = w.Sector.FirmAt(s.Place);
                return f != null && f.LastOutage >= 0 ? f.LastOutage + SectorCatalogue.OutageWindow : -1;
            }
            return kind == TodoKind.SessionSpike && w.Sector.SpikeUntil > w.Day ? w.Sector.SpikeUntil - 1 : -1;
        }
    }
}
