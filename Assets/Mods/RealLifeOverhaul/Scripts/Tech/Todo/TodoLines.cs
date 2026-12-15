using System;
using System.Collections.Generic;
using System.Globalization;

namespace RealLifeOverhaul.Tech
{
    /// <summary>What the collectors of the to do list write their rows with: lines, buttons, the words for people, and a meeting as a row's button. Game-free.</summary>
    internal static class TodoLines
    {
        private const string Mod = "reallife", P = Mod + "_todo_", Tech = Mod + "_tech_";   // the keys' start, written so the source holds no key prefix as a literal
        public const int AdsOnly = 1;   // TodoPress.Arg of TodoAct.Applicants: the ads

        public static string Number(long n) => n.ToString(CultureInfo.InvariantCulture);

        public static ViewLine Line(string key, params string[] pairs) => Line(key, ViewTone.Plain, pairs);

        public static ViewLine Line(string key, ViewTone tone, params string[] pairs) => new ViewLine { Key = P + key, Tone = tone, Pairs = pairs.Length == 0 ? null : pairs };

        /// <summary>A row with its id, its page and no words yet. Its What's tone is the urgency's.</summary>
        public static TechTask Row(TodoKind kind, TodoUrgency urgency, TodoPlace p, string subject, int tab, string pick) => new TechTask
        {
            Id = TodoRules.Id(kind, p.Place, subject), Kind = kind, Urgency = urgency, Place = p.Place, Firm = p.Name, Tab = tab, Pick = pick, Who = Line("who_you")
        };

        public static void What(TechTask t, string key, params string[] pairs) =>
            t.What = Line(key, t.Urgency == TodoUrgency.Now ? ViewTone.Bad : t.Urgency == TodoUrgency.Decide ? ViewTone.Warn : ViewTone.Plain, pairs);

        /// <summary>What is no firm but has rows of its own: a data centre, the cloud, a startup.</summary>
        public static TodoPlace Stand(string place, string name) => new TodoPlace { Firm = new SectorPlace { Place = place, Name = name } };

        /// <summary>A button of the list's own words.</summary>
        public static TodoPress Press(string key, TodoAct act, TodoPlace p, string pick = null, int arg = 0, int tab = 0, params string[] pairs) =>
            new TodoPress { Key = P + key, Act = act, Place = p.Place, Pick = pick, Arg = arg, Tab = tab, Pairs = pairs.Length == 0 ? null : pairs };

        /// <summary>A button that does what the Tech pages' button of the same words does.</summary>
        public static TodoPress Button(string key, TodoAct act, TodoPlace p, string pick = null) =>
            new TodoPress { Key = Tech + "button_" + key, Act = act, Place = p.Place, Pick = pick };

        /// <summary>The button to the row's own page, in Tech or in Open Roles.</summary>
        public static TodoPress Open(TechTask t, TodoPlace p, string key = "open") => Press(key, t.Tab == TodoRules.TabRoles ? TodoAct.Person : TodoAct.Open, p, t.Pick, 0, t.Tab);

        public static string Work(IStudioFormat fmt, WorkKind kind) => fmt.Text(Tech + "work_" + kind.ToString().ToLowerInvariant());

        /// <summary>So many of a role in words: "1 engineer", "3 engineers", "20 or more engineers".</summary>
        public static string People(IStudioFormat fmt, ShortRole role, int count)
        {
            string key = P + "role_" + role.ToString().ToLowerInvariant();
            return count == 1 ? fmt.Text(key + "_one")
                : count > FirmForecast.MostPeople && role <= ShortRole.Designers ? fmt.Text(key + "_most")
                : StudioViews.Cell(fmt, key + "_many", "count", Number(count));
        }

        /// <summary>
        /// A new job ad with the role filled in, carrying the shortage it is for: the firm's own entry where it asks for as many, else one of that many
        /// (TechDirector.OpenAdFor says why at the top of the ad).
        /// </summary>
        public static TodoPress Find(IStudioFormat fmt, TodoPlace p, ShortRole role, int count)
        {
            TodoPress press = Press("find", TodoAct.NewAd, p, null, new RoleShort { Role = role }.RoleFor(p.Firm.Kind), TodoRules.TabRoles, "who", People(fmt, role, count));
            RoleShort r = ShortOf(p, role);
            press.Short = r != null && r.Count == count ? r : new RoleShort { Role = role, Place = p.Place, Firm = p.Name, Count = count };
            return press;
        }

        /// <summary>The first role of a firm nobody can work at: its own entry where it asks for as many, else that many, which cost now.</summary>
        public static RoleShort Nobody(TodoPlace p, int people)
        {
            ShortRole role = TechShort.FirstRole(p.File.Kind);
            RoleShort r = ShortOf(p, role);
            return r != null && r.Count == people ? r : new RoleShort { Role = role, Place = p.Place, Firm = p.Name, Count = people, Harm = true };
        }

        /// <summary>The same for the caller's own shortage, which the button carries as it is: its number, harm, client and product.</summary>
        public static TodoPress Find(IStudioFormat fmt, TodoPlace p, RoleShort r)
        {
            TodoPress press = Find(fmt, p, r.Role, r.Count);
            press.Short = r;
            return press;
        }

        /// <summary>
        /// What is already being done about a role: the ad with its applicants, the manager looking, or hires who still have to start.
        /// Makes the row under way with the words and the button for it. False when nothing is.
        /// </summary>
        public static bool UnderWay(TechTask t, TodoWorld w, TodoPlace p, ShortRole role, RoleShort r)
        {
            int start = 0;
            if (r == null && TechShort.Starters(w.Hiring, p.Place, role, w.Day, out start) == 0 || r != null && !r.UnderWay)
            {
                return false;
            }
            t.Urgency = TodoUrgency.UnderWay;
            if (r == null)
            {
                t.How = Line("under_starts", "day", Number(start));
                t.Main = Open(t, p);
                return true;
            }
            t.How = r.AdUntil > 0 ? AdWords(r) : Line("under_looks", "name", r.LooksName);
            if (r.LooksName != null)
            {
                t.Who = Line("who_name", "name", r.LooksName);
            }
            if (r.Starting > 0)
            {
                t.WhoLines.Add(Line("under_starts", "day", Number(r.StartDay)));
            }
            t.Main = r.Applicants > 0 ? Press("applicants", TodoAct.Applicants, p, null, 0, TodoRules.TabRoles) : Press("ads", TodoAct.Applicants, p, null, AdsOnly, TodoRules.TabRoles);
            t.Main.Short = r;   // Open Roles' Missing now shows it under way
            return true;
        }

        internal static ViewLine AdWords(RoleShort r) => r.Applicants == 0 ? Line("under_ad", "day", Number(r.AdUntil))
            : r.Applicants == 1 ? Line("under_ad_one", "day", Number(r.AdUntil)) : Line("under_ad_many", "day", Number(r.AdUntil), "count", Number(r.Applicants));

        public static RoleShort ShortOf(TodoPlace p, ShortRole role)
        {
            for (int i = 0; i < p.Short.Count; i++)
            {
                if (p.Short[i].Role == role)
                {
                    return p.Short[i];
                }
            }
            return null;
        }

        /// <summary>
        /// The firm's entry for a role, or one for so many people wanted where the forecast has none: a firm without a usual week, a managed service.
        /// So every row that asks for people sees the ad that runs. Null when the hires who have still to start cover them all.
        /// </summary>
        public static RoleShort Wanted(TodoWorld w, TodoPlace p, ShortRole role, int count) =>
            ShortOf(p, role) ?? TechShort.For(p.Place, p.Name, role, count, w.Hiring, p.Post, p.ManagerAway == null, w.Day);

        /// <summary>Whether a manager at work there holds the meeting by itself.</summary>
        public static bool Held(SessionWait s) => s != null && s.Delegated && s.Manager != null;

        /// <summary>Whether the office can hold the meeting now.</summary>
        public static bool Holds(SessionWait s) => s != null && s.DesksMissing == 0 && !s.OwnDeskMissing;

        /// <summary>The button that leads to a meeting: the desk, or what the office lacks for it.</summary>
        public static TodoPress Desk(SessionWait s, TodoPlace p, string key = null)
        {
            if (Holds(s))
            {
                return key != null ? Press(key, TodoAct.Desk, p, s.Session) : new TodoPress { Key = Tech + "mkt_button_desk", Act = TodoAct.Desk, Place = p.Place, Pick = s.Session };
            }
            return s.DesksMissing > 0 ? Press("office", TodoAct.Desk, p, s.Session) : Button("rota", TodoAct.Rota, p);
        }

        /// <summary>Who can hold the meeting, the button to hand it over if somebody there can take it, and what the office lacks for it.</summary>
        public static void Meeting(TechTask t, SessionWait s, TodoPlace p)
        {
            bool hand = s.Delegable && !s.Delegated && s.Manager != null;
            t.Who = s.Delegated && s.Manager == null ? Line("who_away") : hand ? Line("who_either", "manager", s.Manager)
                : Line(s.DesksMissing > 0 ? "who_office" : "who_desk");
            t.How = Holds(s) ? Line("how_session", "minutes", Number(s.Minutes)) : s.DesksMissing > 0 ? Line("how_desks") : Line("how_owndesk");
            t.Main = Desk(s, p);
            if (hand)
            {
                t.Other = Press("hand", TodoAct.HandSession, p, s.Session, 0, 0, "name", s.Manager);
                t.WhoLines.Add(Line("hand_note", "name", s.Manager));
            }
            if (!Holds(s) && t.Kind != TodoKind.SessionNoDesks)
            {
                t.WhoLines.Add(Lacks(s));
            }
        }

        /// <summary>What the office lacks for a meeting, in a sentence.</summary>
        public static ViewLine Lacks(SessionWait s) => s.DesksMissing == 0 ? Line("about_owndesk", "title", s.Title)
            : s.DesksMissing == 1 ? Line("about_nodesks_one", "title", s.Title) : Line("about_nodesks", "title", s.Title, "count", Number(s.DesksMissing));
    }
}
