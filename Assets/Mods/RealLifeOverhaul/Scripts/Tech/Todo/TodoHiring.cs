using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Tech
{
    /// <summary>
    /// The to do list's rows of hiring at the firms and the data centres: applicants who wait for an answer, who ask for more, whom a rival wants too, who cannot start,
    /// and an ad nobody came for. Those to an ad the firm's manager posted are theirs while they are at work: counted and no row. Game-free: EconomyCheck compiles this file.
    /// </summary>
    public static class TodoHiring
    {
        private const int Ended = 7;            // days an ad that brought nobody is a task: the file keeps it as long as there is room

        public static void Add(TodoWorld w, TodoList into)
        {
            if (w.Hiring == null)
            {
                return;
            }
            Applicants(w, false, into);
            for (int i = 0; i < w.Hiring.Ads.Count; i++)
            {
                JobAd ad = w.Hiring.Ads[i];
                TodoPlace p = Unanswered(w, ad) ? PlaceOf(w, ad.Place) : null;
                if (p == null)
                {
                    continue;
                }
                if (Again(p, ad) && p.ManagerAway == null)
                {
                    into.Handled++;
                    continue;
                }
                into.Tasks.Add(EmptyAd(w, p, ad));
            }
        }

        /// <summary>The applicants' rows of every business's ads, a business that is no firm or data centre standing in for itself (RolesOverview's TeamWaits).</summary>
        public static void Waits(TodoWorld w, TodoList into)
        {
            if (w.Hiring != null)
            {
                Applicants(w, true, into);
            }
        }

        private static void Applicants(TodoWorld w, bool everywhere, TodoList into)
        {
            var read = new HashSet<string>(StringComparer.Ordinal);   // places whose manager reads applicants: one thing taken over, however many they are
            for (int i = 0; i < w.Hiring.Applicants.Count; i++)
            {
                Applicant a = w.Hiring.Applicants[i];
                JobAd ad = w.Hiring.AdOf(a.Ad);
                Seeker s = w.Hiring.SeekerOf(a.Seeker);
                TodoPlace p = !a.Live || ad == null || s == null || s.Taken && a.At != ApplyStage.Accepted ? null
                    : PlaceOf(w, ad.Place) ?? (everywhere ? TodoLines.Stand(ad.Place, ad.Place) : null);
                if (p != null)
                {
                    One(w, p, a, ad, s, read, into);
                }
            }
        }

        /// <summary>A firm, or a data centre as a stand-in; null for any other business.</summary>
        private static TodoPlace PlaceOf(TodoWorld w, string place)
        {
            DataCentre d = w.Infra?.CentreAt(place);
            return w.At(place) ?? (d != null ? TodoLines.Stand(d.Place, d.Name) : null);
        }

        private static void One(TodoWorld w, TodoPlace p, Applicant a, JobAd ad, Seeker s, HashSet<string> read, TodoList into)
        {
            switch (a.At)
            {
                case ApplyStage.Accepted:
                    if (w.Day >= a.Start)
                    {
                        into.Tasks.Add(CannotStart(w, p, a, ad, s));
                    }
                    return;
                case ApplyStage.Countered:
                    Counter(w, p, a, ad, s, into);
                    return;
                case ApplyStage.Offered:
                    return;   // they answer tomorrow
            }
            if (HireOffers.Full(w.Hiring, ad))
            {
                return;
            }
            if (Posted(p, ad) && p.ManagerAway == null)
            {
                into.Handled += read.Add(p.Place) ? 1 : 0;   // whom they do not pick is left to lapse, so no last day makes one a task
                return;
            }
            if (HireOffers.Competing(a, w.Day))
            {
                if (w.Day < a.RivalLapse)
                {
                    into.Tasks.Add(Bid(w, p, a, ad, s));
                }
                return;
            }
            // When a seeker stops looking is on no page, so it is not said. A search firm's candidates go back by a rule: so long after they were found.
            int last = s.Passive ? Math.Max(w.Day, Math.Min(a.Day + HiringCatalogue.ApplicantDays, s.Until - 1)) : -1;
            TechTask t = Row(w, p, a, ad, s, TodoKind.Applicants, TodoUrgency.Later, "applicant", last);
            string role = TodoPeople.Role(w, ad.Role);
            t.About = last < 0 ? TodoLines.Line("about_applicant_open", "name", s.P.Name, "role", role)
                : TodoLines.Line("about_applicant", "name", s.P.Name, "role", role, "day", TodoLines.Number(last));
            t.Main = TodoLines.Press("applicants", TodoAct.Applicants, p, null, 0, TodoRules.TabRoles);
            into.Tasks.Add(t);
        }

        private static bool Posted(TodoPlace p, JobAd ad) => p.Post != null && p.Post.Has(FirmManagerCatalogue.DutyHire) && p.Post.Ads.Contains(ad.Id);

        // The manager at work answers a counter-offer to their own ad, but on the next morning: on the last day that is too late.
        private static bool Held(TodoWorld w, TodoPlace p, JobAd ad, int last, TodoList into)
        {
            if (!Posted(p, ad) || p.ManagerAway != null || last <= w.Day)
            {
                return false;
            }
            into.Handled++;
            return true;
        }

        private static TechTask Row(TodoWorld w, TodoPlace p, Applicant a, JobAd ad, Seeker s, TodoKind kind, TodoUrgency urgency, string word, int day)
        {
            TechTask t = TodoLines.Row(kind, urgency, p, TodoLines.Number(a.Id), TodoRules.TabRoles, TodoRules.ApplicantPick + TodoLines.Number(a.Id));
            t.Day = day;
            t.Names.Add(s.P.Name);
            TodoLines.What(t, "what_" + word, "name", s.P.Name);
            t.How = TodoLines.Line("how_" + word);
            t.Leave = TodoLines.Line("leave_" + word);
            t.Main = TodoLines.Open(t, p, "open_person");
            if (Posted(p, ad) && p.ManagerAway != null)
            {
                t.Who = TodoPeople.Away(p);
            }
            return t;
        }

        // ---------------------------------------------------------------- one applicant

        // Their first morning has gone and the game did not take them on. It is tried each morning, to the day before they withdraw.
        private static TechTask CannotStart(TodoWorld w, TodoPlace p, Applicant a, JobAd ad, Seeker s)
        {
            TechTask t = Row(w, p, a, ad, s, TodoKind.HireCannotStart, TodoUrgency.Now, "cannotstart", a.Start + HiringCatalogue.StartTries - 1);
            bool full = w.PayrollFull && HiringRules.OnPayroll(s.P.Def, ad.Work, ad.CrewSearch, w.At(p.Place) != null);
            t.About = TodoLines.Line(full ? "about_payrollfull" : "about_cannotstart", "name", s.P.Name, "role", TodoPeople.Role(w, ad.Role));
            t.Leave = TodoLines.Line("leave_cannotstart", "name", s.P.Name, "day", TodoLines.Number(t.Day));
            if (full)
            {
                t.How = TodoLines.Line("how_payrollfull");
                t.Main = TodoLines.Press("open_team", TodoAct.Person, p, null, 0, TodoRules.TabRoles);
            }
            return t;
        }

        private static void Counter(TodoWorld w, TodoPlace p, Applicant a, JobAd ad, Seeker s, TodoList into)
        {
            int last = a.OfferDay + HiringCatalogue.OfferDays;
            bool rival = HireOffers.Competing(a, w.Day) && a.RivalLapse < last;
            last = rival ? a.RivalLapse : last;   // agreeing takes them at once, so the bid's own last day still counts
            last = s.Passive ? Math.Min(last, s.Until - 1) : last;   // any other may go sooner than their page says: the words say at the latest
            if (last < w.Day || Held(w, p, ad, last, into))
            {
                return;
            }
            TechTask t = Row(w, p, a, ad, s, TodoKind.CounterOffer, TodoUrgency.Decide, "counter", last);
            t.About = TodoLines.Line("about_counter", "name", s.P.Name, "role", TodoPeople.Role(w, ad.Role), "percent",
                w.Format.Mille((int)(Math.Max(0, a.Counter - a.Offer) * 1000L / Math.Max(1, a.Offer))));
            t.Leave = rival ? ToRival(w, a, s, last) : TodoLines.Line("leave_counter", "name", s.P.Name, "day", TodoLines.Number(last));
            t.Other = t.Main;
            t.Main = new TodoPress { Key = "reallife" + "_hire_button_take_counter", Act = TodoAct.TakeCounter, Place = p.Place, Pick = t.Pick };
            into.Tasks.Add(t);
        }

        // To match it a pay has to be chosen, so the button opens their page. An offer is answered the morning after, and after the bid's last day the rival has them
        // first (HiringRules.Day comes before Answers): the day before it is the last one that helps.
        private static TechTask Bid(TodoWorld w, TodoPlace p, Applicant a, JobAd ad, Seeker s)
        {
            TechTask t = Row(w, p, a, ad, s, TodoKind.RivalBid, TodoUrgency.Decide, "rivalbid", a.RivalLapse - 1);
            t.About = TodoLines.Line("about_rivalbid", "name", s.P.Name, "role", TodoPeople.Role(w, ad.Role), "rival", TodoPeople.Rival(w, a.RivalBy), "pay",
                w.Rate(a.RivalBid));
            t.Leave = ToRival(w, a, s, t.Day);
            return t;
        }

        private static ViewLine ToRival(TodoWorld w, Applicant a, Seeker s, int last) =>
            TodoLines.Line("leave_rivalbid", "name", s.P.Name, "rival", TodoPeople.Rival(w, a.RivalBy), "day", TodoLines.Number(last));

        // ---------------------------------------------------------------- an ad nobody came for

        // It ran its whole time: one the player took down ends on another day. A newer ad for the role at the place is the answer already.
        private static bool Unanswered(TodoWorld w, JobAd ad)
        {
            if (ad.Search || ad.Came > 0 || w.Day < ad.To || w.Day - ad.To >= Ended || Array.IndexOf(HiringCatalogue.AdDays, ad.To - ad.From) < 0 || HireOffers.ToFill(w.Hiring, ad) == 0)
            {
                return false;
            }
            for (int i = 0; i < w.Hiring.Ads.Count; i++)
            {
                JobAd other = w.Hiring.Ads[i];
                if (other.Id > ad.Id && other.Place == ad.Place && other.Role == ad.Role)
                {
                    return false;
                }
            }
            return true;
        }

        // The manager's own: kept as their ad, or already as the place they mean to advertise again (TechDirector.ManagerHire dates it by the ad's first day).
        private static bool Again(TodoPlace p, JobAd ad)
        {
            if (Posted(p, ad))
            {
                return true;
            }
            for (int i = 0; p.Post != null && p.Post.Has(FirmManagerCatalogue.DutyHire) && i < p.Post.Vacancies.Count; i++)
            {
                Vacancy v = p.Post.Vacancies[i];
                if (v.Role == ad.Role && v.Level == ad.Level && v.Day == ad.From)
                {
                    return true;
                }
            }
            return false;
        }

        private static TechTask EmptyAd(TodoWorld w, TodoPlace p, JobAd ad)
        {
            string role = TodoPeople.Role(w, ad.Role);
            TechTask t = TodoLines.Row(TodoKind.AdEndedEmpty, TodoUrgency.Later, p, TodoLines.Number(ad.Id), TodoRules.TabRoles, null);
            t.Names.Add(role);
            TodoLines.What(t, "what_adempty", "role", role);
            t.How = TodoLines.Line("how_adempty");
            t.About = TodoLines.Line("about_adempty", "role", role, "day", TodoLines.Number(ad.To));
            t.Leave = TodoLines.Line("leave_adempty");
            if (Again(p, ad))
            {
                t.Who = TodoPeople.Away(p);
            }
            t.Main = TodoLines.Press("new_ad", TodoAct.NewAd, p, null, ad.Role, TodoRules.TabRoles);
            t.Other = TodoLines.Press("ads", TodoAct.Applicants, p, null, TodoLines.AdsOnly, TodoRules.TabRoles);
            return t;
        }
    }
}
