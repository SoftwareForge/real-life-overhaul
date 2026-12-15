using System;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The to do list's rows of the data centres and the cloud: one down, the review after it, bills the cash could not meet, the licence, too few technicians, and a
    /// supply that stops it growing. Game-free: EconomyCheck compiles this file.
    /// </summary>
    public static class TodoInfra
    {
        private const int Soon = 7;             // days before the licence ends that it is a task

        public static void Add(TodoWorld w, TodoList into)
        {
            if (w.Infra == null || w.Infra.Centres.Count == 0)
            {
                return;
            }
            DataCentre down = null;             // the one the review is about: the meeting asks of the first (SectorRules.DownLately)
            for (int i = w.Infra.Centres.Count - 1; i >= 0; i--)
            {
                down = SectorRules.DownLately(w.Infra.Centres[i], w.Day) ? w.Infra.Centres[i] : down;
            }
            SessionWait review = down != null ? Review(w) : null;
            for (int i = 0; i < w.Infra.Centres.Count; i++)
            {
                Centre(w, w.Infra.Centres[i], w.Infra.Centres[i] == down ? review : null, into);
            }
            if (w.Infra.Owed > 0)
            {
                DataCentre first = w.Infra.Centres[0];
                TechTask t = Row(TodoLines.Stand(first.Place, first.Name), TodoKind.CostsUnpaid, TodoUrgency.Now, "owed", null, TodoRules.CentrePick + first.Place);
                t.Ongoing = true;
                TodoLines.What(t, "what_owed", "amount", w.OwedWords);
                into.Tasks.Add(t);
            }
            if (w.Infra.Cloud.Open)
            {
                Licence(w, w.Infra.Cloud, into);
            }
        }

        private static TechTask Row(TodoPlace p, TodoKind kind, TodoUrgency urgency, string word, string subject, string pick)
        {
            TechTask t = TodoLines.Row(kind, urgency, p, subject, TodoRules.TabInfra, pick);
            t.Names.Add(p.Name);
            TodoLines.What(t, "what_" + word);
            t.How = TodoLines.Line("how_" + word);
            t.About = TodoLines.Line("about_" + word);
            t.Leave = TodoLines.Line("leave_" + word);
            t.Main = TodoLines.Open(t, p);
            return t;
        }

        // ---------------------------------------------------------------- a data centre

        private static void Centre(TodoWorld w, DataCentre d, SessionWait review, TodoList into)
        {
            TodoPlace p = TodoLines.Stand(d.Place, d.Name);
            string pick = TodoRules.CentrePick + d.Place;
            if ((!d.Power || !d.Net) && d.Racks + d.GpuRacks > 0)
            {
                string what = !d.Power && !d.Net ? "supply" : d.Power ? "net" : "power";
                TechTask t = Row(p, TodoKind.CentreDown, TodoUrgency.Now, "no" + what, what, pick);
                t.Ongoing = true;
                if (!d.Net)
                {
                    string mbps = TodoLines.Number(InfraCatalogue.NetNeeded);   // a line that is too slow counts as none
                    TodoLines.What(t, "what_no" + what, "mbps", mbps);
                    t.About = TodoLines.Line("about_no" + what, "mbps", mbps);
                }
                t.How = TodoLines.Line("how_utilities");
                t.Leave = TodoLines.Line("leave_down");
                Utilities(t, p);
                if (review != null)
                {
                    w.Take(review);
                    t.Other = TodoLines.Desk(review, w.At(review.Place));
                }
                into.Tasks.Add(t);
            }
            else if (review != null)
            {
                into.Tasks.Add(After(w, p, d, review, pick));
            }
            int missing = InfraRules.TechniciansNeeded(d) - d.Technicians;
            if (missing > 0)
            {
                into.Tasks.Add(Technicians(w, p, d, missing, pick));
            }
            Growth(w, p, d, pick, into);
        }

        // Internet and power are both bought in Utilities.
        private static void Utilities(TechTask t, TodoPlace p)
        {
            t.Other = t.Main;
            t.Main = TodoLines.Press("utilities", TodoAct.Internet, p);
        }

        // The review waits at every tech office of the player's and is held once: at one with the desks for it. A manager who holds it is counted with the meetings.
        private static SessionWait Review(TodoWorld w)
        {
            SessionWait best = null;
            for (int i = 0; i < w.Sessions.Count; i++)
            {
                SessionWait s = w.Sessions[i];
                if (s.Session != SectorRules.DeskIds[SectorRules.DeskFailover] || w.At(s.Place) == null)
                {
                    continue;
                }
                if (TodoLines.Held(s))
                {
                    return null;
                }
                best = best == null || !TodoLines.Holds(best) && TodoLines.Holds(s) ? s : best;
            }
            return best;
        }

        private static TechTask After(TodoWorld w, TodoPlace p, DataCentre d, SessionWait s, string pick)
        {
            TechTask t = Row(p, TodoKind.ReviewDue, TodoUrgency.Later, "review", null, pick);
            TodoPress page = t.Main;
            t.Day = d.DownUntil - 1 + SectorCatalogue.OutageWindow;
            t.About = TodoLines.Line("about_review", "centre", d.Name);
            t.Leave = TodoLines.Line("leave_session_until", "day", TodoLines.Number(t.Day));
            TodoLines.Meeting(t, s, w.At(s.Place));
            t.Other = t.Other ?? page;
            w.Take(s);
            return t;
        }

        // ---------------------------------------------------------------- technicians

        private static TechTask Technicians(TodoWorld w, TodoPlace p, DataCentre d, int missing, string pick)
        {
            TechTask t = Row(p, TodoKind.TooFewTechnicians, TodoUrgency.Later, "technicians", null, pick);
            TodoLines.What(t, "what_technicians", "count", TodoLines.Number(missing));
            t.About = TodoLines.Line("about_technicians", "racks", TodoLines.Number(d.Racks + d.GpuRacks), "need", TodoLines.Number(d.Technicians + missing), "have", TodoLines.Number(d.Technicians));
            TodoPress page = t.Main;
            t.Main = new TodoPress { Key = "reallife" + "_crew_button_brief", Act = TodoAct.BriefCrew, Place = p.Place };
            if (w.Hiring != null)
            {
                Sought(w, t, p, missing, page);
            }
            t.Other = t.Main == page ? null : page;
            return t;
        }

        // What is already being done: enough who start, people found who wait for an answer, a search or an ad that runs.
        private static void Sought(TodoWorld w, TechTask t, TodoPlace p, int missing, TodoPress page)
        {
            int starting = 0, start = int.MaxValue, found = 0, search = 0, ad = 0;
            for (int i = 0; i < w.Hiring.Applicants.Count; i++)
            {
                Applicant a = w.Hiring.Applicants[i];
                if (!a.Live || !ForCrew(w.Hiring.AdOf(a.Ad), p.Place))
                {
                    continue;
                }
                if (a.At == ApplyStage.Accepted)
                {
                    starting++;
                    start = Math.Min(start, Math.Max(w.Day, a.Start));
                }
                else
                {
                    found++;
                }
            }
            for (int i = 0; i < w.Hiring.Ads.Count; i++)
            {
                JobAd j = w.Hiring.Ads[i];
                if (ForCrew(j, p.Place))
                {
                    search = j.Search && j.Came == 0 ? Math.Max(search, j.Due) : search;
                    ad = !j.Search && j.Open(w.Day) && !HireOffers.Full(w.Hiring, j) ? Math.Max(ad, j.To) : ad;
                }
            }
            if (starting >= missing)
            {
                t.How = TodoLines.Line("under_starts", "day", TodoLines.Number(start));
                t.Main = page;
            }
            else if (found > 0)
            {
                t.How = TodoLines.Line("under_found", "count", TodoLines.Number(found));
                t.Main = TodoLines.Press("applicants", TodoAct.Applicants, p, null, 0, TodoRules.TabRoles);
            }
            else if (search > w.Day || ad > 0)
            {
                t.How = search > w.Day ? TodoLines.Line("under_search", "day", TodoLines.Number(search)) : TodoLines.Line("under_ad", "day", TodoLines.Number(ad));
                t.Main = TodoLines.Press("ads", TodoAct.Applicants, p, null, TodoLines.AdsOnly, TodoRules.TabRoles);
            }
            else
            {
                return;
            }
            t.Urgency = TodoUrgency.UnderWay;
            TodoLines.What(t, "what_technicians", "count", TodoLines.Number(missing));   // in the new urgency's tone
        }

        private static bool ForCrew(JobAd ad, string place) => ad != null && ad.Place == place && Array.IndexOf(HiringCatalogue.CrewRoles, ad.Role) >= 0;

        // ---------------------------------------------------------------- room to grow

        // A bigger power feed comes with the tier, the connection from Utilities. A full floor, or the highest tier, leaves nothing to do here, so no row. The cooling never
        // runs out first below the highest tier (InfraLimits.FeedShare and CoolShare).
        private static void Growth(TodoWorld w, TodoPlace p, DataCentre d, string pick, TodoList into)
        {
            w.Mbps.TryGetValue(d.Place, out int mbps);
            if (InfraLimits.Fit(d, false, mbps, out int binding) > 0)
            {
                return;
            }
            bool net = binding == InfraLimits.Bandwidth, tier = binding == InfraLimits.Power && d.Tier < InfraCatalogue.Tiers - 1;
            if (!net && !tier)
            {
                return;
            }
            string what = net ? "net" : "power";
            TechTask t = Row(p, TodoKind.GrowthBlocked, TodoUrgency.Later, "growth_" + what, what, pick);
            t.How = TodoLines.Line(net ? "how_growth_net" : "how_growth_tier");
            t.Leave = TodoLines.Line("leave_growth");
            if (net)
            {
                Utilities(t, p);
            }
            into.Tasks.Add(t);
        }

        // ---------------------------------------------------------------- the cloud

        private static void Licence(TodoWorld w, Cloud c, TodoList into)
        {
            bool ended = w.Day > c.LicenceUntil;
            if (c.LicenceUntil - w.Day > Soon)
            {
                return;
            }
            TodoPlace p = TodoLines.Stand(TodoRules.CloudPick, c.Name);
            TechTask t = Row(p, ended ? TodoKind.LicenceEnded : TodoKind.LicenceEnds, ended ? TodoUrgency.Now : TodoUrgency.Decide, ended ? "licenceended" : "licenceends", null, TodoRules.CloudPick);
            t.How = TodoLines.Line("how_licence");
            t.Ongoing = ended;
            if (!ended)
            {
                t.Day = c.LicenceUntil;
                t.About = TodoLines.Line("about_licenceends", "day", TodoLines.Number(c.LicenceUntil));
            }
            t.Other = t.Main;
            t.Main = TodoLines.Press("renew", TodoAct.Licence, p, null, 0, 0, "cost", w.Format.Money(w.LicenceCents));
            into.Tasks.Add(t);
        }
    }
}
