using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>One of the professionals the player employs, as the to do list reads them. The director makes one for each of TechDirector.People.</summary>
    public sealed class TodoPerson
    {
        public Profile File;                    // with what was read from the game: GameOffer, Gripe
        public string Name;
        public int Main;                        // Person.MainPoints: the main skill, whole points
        public bool NoDesk, NoShift;            // RolesApp.SeatOf is Seat.NoDesk or Seat.NoShift; neither for Fine
    }

    /// <summary>
    /// The to do list's rows of the people who work at the firms: no desk or shift, going, wanted by a rival, asking for a raise, complaining, ready for a promotion,
    /// wearing thin. What the firm's manager answers by themselves is counted and no row. Game-free: EconomyCheck compiles this file.
    /// </summary>
    public static class TodoPeople
    {
        private const string Mod = "reallife", P = Mod + "_todo_", Talent = Mod + "_talent_";   // the keys' start, written so the source holds no key prefix as a literal

        /// <summary>What TodoPlace.ManagerAway holds: why the manager named in Tech does not act now, said of "name". Gone is anything else that keeps them from it.</summary>
        public const string AwaySick = P + "away_sick", AwayNotice = P + "away_notice", AwayGone = P + "away_gone";

        private const int Soon = 7;             // days before somebody goes that it is a task
        private const int Worn = FirmManagerCatalogue.SeesThroughAt;   // judged as a skilled manager would: the line the person's page turns yellow at
        private static readonly string[] Gripes = { "other", "mood", "skill", "idle", "demands", "other" };   // by TalentGame.Gripe

        public static void Add(TodoWorld w, TodoList into)
        {
            var going = new Dictionary<string, int>(StringComparer.Ordinal);   // who leaves, counted by place and role: a hire or an ad covers the first ones
            for (int i = 0; i < w.People.Count; i++)
            {
                TodoPerson m = w.People[i];
                TodoPlace p = w.At(m.File.Place);
                if (p != null)
                {
                    One(w, p, m, going, into);
                }
            }
            TodoHiring.Add(w, into);
        }

        /// <summary>
        /// The rows of one person that wait for the player's answer, wherever they work: the game's or a rival's offer, a raise, no desk or shift. At a firm as the list
        /// has them (what its manager answers is counted, no row); at any other business or a data centre as at a place without a manager (RolesOverview's TeamWaits).
        /// </summary>
        public static void Waits(TodoWorld w, TodoPerson m, TodoList into)
        {
            TodoPlace p = w.At(m.File.Place) ?? TodoLines.Stand(m.File.Place, m.File.Place);
            if ((m.File.NoticeEnd <= 0 || Called(m.File)) && Answers(w, p, m, into))
            {
                Seat(w, p, m, into);
            }
        }

        private static bool Called(Profile f) => f.GameOffer && f.Leaving == (int)LeaveKind.Poached;   // the game's own offer calls the notice off (TalentRules.GivesWay)

        private static void One(TodoWorld w, TodoPlace p, TodoPerson m, Dictionary<string, int> going, TodoList into)
        {
            Profile f = m.File;
            if (f.NoticeEnd > 0 && !Called(f))
            {
                Leaving(w, p, m, going, into);
                return;
            }
            if (!Answers(w, p, m, into))
            {
                return;
            }
            if (f.Gripe > 0)
            {
                into.Tasks.Add(InContacts(w, p, m, TodoKind.GameComplaint, "gripe", "gripe_" + Gripes[Math.Min(f.Gripe, Gripes.Length - 1)]));
            }
            if (TalentRules.CanPromote(f, w.Day, w.Year, m.Main) && TalentRules.CanRise(f, w.Day))
            {
                into.Tasks.Add(Promotion(w, p, m));
            }
            if (FirmManagerRules.WearingThin(f.Burnout, Worn))
            {
                into.Tasks.Add(Burnout(w, p, m));
            }
            Seat(w, p, m, into);
        }

        // The answers owed: the game's offer, a rival's offer or a raise. False for somebody on notice, of whom nothing else is asked.
        private static bool Answers(TodoWorld w, TodoPlace p, TodoPerson m, TodoList into)
        {
            Profile f = m.File;
            if (f.GameOffer)
            {
                into.Tasks.Add(InContacts(w, p, m, TodoKind.GameOffer, "gameoffer", "gameoffer"));
            }
            if (f.NoticeEnd > 0)
            {
                return false;
            }
            if (TalentRules.OfferOpen(f, w.Day))
            {
                if (!f.GameOffer)
                {
                    RivalOffer(w, p, m, into);
                }
            }
            else if (f.RaiseAsk > 0)
            {
                Raise(w, p, m, into);   // while an offer is open their page has the offer's buttons alone
            }
            return true;
        }

        private static TechTask Row(TodoPlace p, TodoPerson m, TodoKind kind, TodoUrgency urgency, string word, string subject = null)
        {
            TechTask t = TodoLines.Row(kind, urgency, p, subject ?? m.File.Id, TodoRules.TabRoles, TodoRules.PersonPick + m.File.Id);
            t.Names.Add(m.Name);
            TodoLines.What(t, "what_" + word, "name", m.Name);
            t.How = TodoLines.Line("how_" + word);
            t.Leave = TodoLines.Line("leave_" + word);
            t.Main = TodoLines.Open(t, p, "open_person");
            return t;
        }

        internal static string Role(TodoWorld w, int role) => w.Format.Text(Talent + "role_" + TalentCatalogue.Role(role).Key);

        internal static ViewLine Away(TodoPlace p) => new ViewLine { Key = p.ManagerAway, Pairs = new[] { "name", p.ManagerName ?? p.Post.Name } };

        // ---------------------------------------------------------------- raises and offers

        private static void Raise(TodoWorld w, TodoPlace p, TodoPerson m, TodoList into)
        {
            Profile f = m.File;
            int last = f.AskEnd > 0 ? f.AskEnd - 1 : -1;   // the morning of AskEnd counts it as refused
            bool his = FirmManagerRules.Agrees(p.Post, true, f, w.AgreeBp, w.Day), there = p.ManagerAway == null;
            if (his && there && (last < 0 || last > w.Day))
            {
                into.Handled++;   // the manager's morning comes after the one that refuses
                return;
            }
            TechTask t = Row(p, m, TodoKind.Raise, TodoUrgency.Decide, "raise");
            string percent = w.Format.Mille(f.RaiseAsk / 10);
            t.Day = last;
            TodoLines.What(t, "what_raise", "name", m.Name, "percent", percent);
            t.About = TodoLines.Line("about_raise", "name", m.Name, "role", Role(w, f.Role), "percent", percent);
            t.Leave = last < 0 ? TodoLines.Line("leave_raise_free") : TodoLines.Line("leave_raise", "day", TodoLines.Number(last));
            if (TalentRules.CanRise(f, w.Day))
            {
                t.Other = t.Main;
                t.Main = Same("give", TodoAct.GiveRise, p, t.Pick, f.RaiseAsk);
            }
            else
            {
                t.WhoLines.Add(TodoLines.Line("raise_soon", "name", m.Name, "days", TodoLines.Number(WageRules.PeriodDays)));
            }
            t.Refuse = Same("refuse", TodoAct.RefuseRise, p, t.Pick);
            Manager(w, t, p, his && !there, !his && there && Duty(p, f), f.RaiseAsk, FirmManagerRules.Ceiling(w.AgreeBp));
            into.Tasks.Add(t);
        }

        private static void RivalOffer(TodoWorld w, TodoPlace p, TodoPerson m, TodoList into)
        {
            Profile f = m.File;
            bool his = FirmManagerRules.Matches(p.Post, true, f, f.GameOffer, w.AgreeBp, w.Day), there = p.ManagerAway == null;
            if (his && there && f.PoachDay > w.Day)
            {
                into.Handled++;
                return;
            }
            TechTask t = Row(p, m, TodoKind.RivalOffer, TodoUrgency.Decide, "rivaloffer");
            t.Day = f.PoachDay;
            t.About = TodoLines.Line("about_rivaloffer", "name", m.Name, "role", Role(w, f.Role), "percent", w.Format.Mille(f.PoachBp / 10), "rival", Rival(w, f.PoachBy));
            t.Leave = TodoLines.Line("leave_rivaloffer", "day", TodoLines.Number(f.PoachDay));
            t.Other = t.Main;
            t.Main = Same("match", TodoAct.MatchRival, p, t.Pick);
            t.Refuse = Same("let_them", TodoAct.LetGo, p, t.Pick);
            Manager(w, t, p, his && !there, !his && there && Duty(p, f), f.PoachBp, FirmManagerRules.OfferCeiling(w.AgreeBp));
            into.Tasks.Add(t);
        }

        internal static string Rival(TodoWorld w, string name) => string.IsNullOrEmpty(name) ? w.Format.Text(P + "a_rival") : name;

        private static bool Duty(TodoPlace p, Profile f) => p.Post != null && p.Post.Has(FirmManagerCatalogue.DutyRaises) && p.Post.Id != f.Id;

        // Why the manager does not answer it: away, or it is more than they may agree alone.
        private static void Manager(TodoWorld w, TechTask t, TodoPlace p, bool away, bool duty, int bp, int most)
        {
            if (away)
            {
                t.Who = Away(p);
            }
            else if (duty && bp > most)
            {
                t.WhoLines.Add(TodoLines.Line("over_limit", "name", p.ManagerName ?? p.Post.Name, "percent", w.Format.Mille(most / 10)));
            }
        }

        // A button that does what the person's page does under the same words.
        private static TodoPress Same(string key, TodoAct act, TodoPlace p, string pick, int arg = 0) =>
            new TodoPress { Key = Mod + "_roles_button_" + key, Act = act, Place = p.Place, Pick = pick, Arg = arg };

        // The game's own offer or complaint: a message of theirs, answered there and nowhere else.
        private static TechTask InContacts(TodoWorld w, TodoPlace p, TodoPerson m, TodoKind kind, string word, string about)
        {
            TechTask t = Row(p, m, kind, TodoUrgency.Decide, word);
            t.How = TodoLines.Line("how_contacts");
            t.Who = TodoLines.Line("who_contacts");
            t.About = TodoLines.Line("about_" + about, "name", m.Name, "role", Role(w, m.File.Role));
            return t;
        }

        // ---------------------------------------------------------------- promotion, burnout, a seat

        private static TechTask Promotion(TodoWorld w, TodoPlace p, TodoPerson m)
        {
            TechTask t = Row(p, m, TodoKind.Promotion, TodoUrgency.Later, "promotion");
            t.About = TodoLines.Line("about_promotion", "name", m.Name, "role", Role(w, m.File.Role), "level", w.Format.Text(Talent + "level_" + TalentCatalogue.LevelKeys[m.File.Level + 1]),
                "percent", w.Format.Mille(TalentCatalogue.PromotePayBp / 10));
            return t;
        }

        private static TechTask Burnout(TodoWorld w, TodoPlace p, TodoPerson m)
        {
            TechTask t = Row(p, m, TodoKind.Burnout, TodoUrgency.Later, "burnout");
            t.About = TodoLines.Line("about_burnout", "name", m.Name, "role", Role(w, m.File.Role), "worn", w.Format.Mille(m.File.Burnout), "hours", TodoLines.Number(TalentCatalogue.BurnoutLong));
            t.Leave = TodoLines.Line("leave_burnout", "quit", w.Format.Mille(TalentCatalogue.BurnoutQuit));
            return t;
        }

        // Where nobody at all can work for want of desks or shifts, the firm's one row says so.
        private static void Seat(TodoWorld w, TodoPlace p, TodoPerson m, TodoList into)
        {
            if (!m.NoDesk && !m.NoShift || p.Firm.Team.People > 0 && p.Idle == (m.NoDesk ? Idle.NoStations : Idle.NoShifts))
            {
                return;
            }
            TechTask t = Row(p, m, TodoKind.NoSeat, TodoUrgency.Now, m.NoDesk ? "nodesk" : "noshift", (m.NoDesk ? "desk:" : "shift:") + m.File.Id);
            t.Ongoing = true;
            t.About = TodoLines.Line(m.NoDesk ? "about_nodesk" : "about_noshift", "name", m.Name, "role", Role(w, m.File.Role));
            t.Leave = TodoLines.Line("leave_noseat");
            t.Who = TodoLines.Line(m.NoDesk ? "who_office" : "who_you");
            t.Other = t.Main;
            t.Main = m.NoDesk ? TodoLines.Press("office", TodoAct.Desk, p) : TodoLines.Button("rota", TodoAct.Rota, p);
            into.Tasks.Add(t);
        }

        // ---------------------------------------------------------------- leaving

        // Nothing on their page keeps somebody on notice, so what is left is their place. Whom the player sent away themselves is no task.
        private static void Leaving(TodoWorld w, TodoPlace p, TodoPerson m, Dictionary<string, int> going, TodoList into)
        {
            Profile f = m.File;
            if (f.NoticeEnd - w.Day > Soon || f.Leaving == (int)LeaveKind.LaidOff || f.Leaving == (int)LeaveKind.Dismissed)
            {
                return;
            }
            string role = Role(w, f.Role), day = TodoLines.Number(f.NoticeEnd);
            TechTask t = Row(p, m, TodoKind.Leaving, TodoUrgency.Now, "leaving");
            t.Day = f.NoticeEnd;
            t.How = TodoLines.Line("how_people");
            t.About = TodoLines.Line("about_leaving", "name", m.Name, "role", role, "day", day);
            TodoPress open = t.Main;
            if (!Replaced(w, p, t, f, going))
            {
                t.Main = TodoLines.Press("replace", TodoAct.NewAd, p, null, f.Role, TodoRules.TabRoles, "role", role);
            }
            t.Other = t.Main.Act == TodoAct.Person ? null : open;
            into.Tasks.Add(t);
        }

        // A hire who starts, an ad that runs, or a manager who fills the place once it is free. The row is then under way.
        private static bool Replaced(TodoWorld w, TodoPlace p, TechTask t, Profile f, Dictionary<string, int> going)
        {
            bool kind = ShortOf(f.Def, out ShortRole role), there = p.ManagerAway == null;
            string key = p.Place + "|" + (kind ? role.ToString() : f.Def.Key);
            going.TryGetValue(key, out int before);
            going[key] = before + 1;
            if (kind && TodoLines.UnderWay(t, w, p, role, TechShort.For(p.Place, p.Name, role, before + 1, w.Hiring, p.Post, there, w.Day)))
            {
                return true;
            }
            JobAd ad = kind ? null : AdFor(w, p.Place, f.Role);
            if (ad != null)
            {
                t.Urgency = TodoUrgency.UnderWay;
                t.How = TodoLines.Line("under_ad", "day", TodoLines.Number(ad.To));
                t.Main = TodoLines.Press("ads", TodoAct.Applicants, p, null, TodoLines.AdsOnly, TodoRules.TabRoles);
                return true;
            }
            if (p.Post != null && there && p.Post.Id != f.Id && p.Post.Has(FirmManagerCatalogue.DutyHire))
            {
                t.Urgency = TodoUrgency.UnderWay;
                t.How = TodoLines.Line("under_replace");
                t.Who = TodoLines.Line("who_name", "name", p.ManagerName ?? p.Post.Name);
                return true;
            }
            return false;
        }

        // The narrowest kind first: a reliability engineer builds too.
        private static bool ShortOf(RoleDef r, out ShortRole role)
        {
            for (role = ShortRole.Sellers; role >= ShortRole.Builders; role--)
            {
                if (TechShort.Fits(role, r))
                {
                    return true;
                }
            }
            return false;
        }

        private static JobAd AdFor(TodoWorld w, string place, int role)
        {
            for (int i = 0; w.Hiring != null && i < w.Hiring.Ads.Count; i++)
            {
                JobAd ad = w.Hiring.Ads[i];
                if (ad.Place == place && ad.Role == role && ad.Open(w.Day) && !HireOffers.Full(w.Hiring, ad))
                {
                    return ad;
                }
            }
            return null;
        }
    }
}
