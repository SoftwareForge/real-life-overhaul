using System;
using RealLifeOverhaul.Tech;

// The to do list's rows of hiring (Tech/Todo/TodoHiring): applicants waiting, what they come back with, a rival's bid, a start that fails, an ad nobody answered;
// and what a manager with the hiring duty takes over. Each state on the border day on and off. Run with --tech-todo.
internal static partial class Program
{
    // A world with one ad of the player's that runs, and so many applicants to it.
    private static TodoWorld TodoSought(params Applicant[] who)
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2);
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 205, 219));
        foreach (Applicant a in who)
        {
            a.Seeker = 100 + a.Id;
            a.Ad = 1;
            w.Hiring.Applicants.Add(a);
            w.Hiring.Seekers.Add(new Seeker { Id = a.Seeker, Until = 400, P = new Profile { Name = "Sam " + a.Id, Role = TalentCatalogue.SoftwareEngineer, Level = 1 } });
        }
        return w;
    }

    private static Applicant TodoApplied(int id, ApplyStage stage, int day = TodoDay - 2) => new Applicant { Id = id, Stage = (int)stage, Day = day };

    private static void TodoApplicantRows()
    {
        TodoWorld w = TodoSought(TodoApplied(1, ApplyStage.New), TodoApplied(2, ApplyStage.Interviewed, TodoDay - 20));
        TodoList list = TodoBuild(w);
        TechTask g = TodoFind(list, TodoKind.Applicants, "*");
        Check(list.Tasks.Count == 1 && g != null && g.Count == 2 && g.Urgency == TodoUrgency.Later && g.Day == -1 && TodoIs(g, TodoAct.Applicants) && g.Main.Arg == 0 && g.Main.Pick == null
            && g.Names[0] == "Sam 1" && g.Parts.Count == 2 && TodoLine(g.Parts[1], "what_applicant", "Sam 2") && g.Picks.Contains("app:1") && g.Tab == TodoRules.TabRoles,
            "todo applicants: one row a firm, with a line for each (" + TodoTold(g) + ")");
        foreach (ApplyStage stage in new[] { ApplyStage.Offered, ApplyStage.Started, ApplyStage.Declined, ApplyStage.Rejected, ApplyStage.Withdrawn, ApplyStage.Lapsed })
        {
            w = TodoSought(TodoApplied(1, stage));
            Check(TodoBuild(w).Tasks.Count == 0, "todo applicants: none once " + stage + ", the next word is theirs or nobody's");
        }
        w = TodoSought(TodoApplied(1, ApplyStage.Shortlisted));
        Check(TodoBuild(w).Tasks.Count == 1 && TodoBuild(w).Tasks[0].Group, "todo applicants: one row even for one");
        // when somebody stops looking is on no page, so no row may give it away, not even by falling silent
        foreach (int until in new[] { 400, TodoDay + 3, TodoDay + 1 })
        {
            w.Hiring.Seekers[0].Until = until;
            g = TodoBuild(w).Tasks[0];
            Check(g.Day == -1 && TodoSays(g, "about_applicant_open", "Sam 1"), "todo applicants: no day is given for one who looks until " + until + " (" + TodoTold(g) + ")");
        }
        w.Hiring.Seekers[0].Taken = true;
        Check(TodoBuild(w).Tasks.Count == 0, "todo applicants: none who has been hired elsewhere");
        w = TodoSought(TodoApplied(1, ApplyStage.New));
        w.Hiring.Ads[0].Place = "a shop";
        Check(TodoBuild(w).Tasks.Count == 0, "todo applicants: none for a business that is no tech firm");
        // found by a search firm: they wait no longer than they look for work
        w = TodoSought(TodoApplied(1, ApplyStage.New));
        w.Hiring.Seekers[0].Passive = true;
        w.Hiring.Seekers[0].Until = TodoDay + 4;
        g = TodoBuild(w).Tasks[0];
        Check(g.Day == TodoDay + 3 && TodoSays(g, "about_applicant", "Sam 1", (TodoDay + 3).ToString()),
            "todo applicants: one a search firm found waits to the day before they go back, the rule's own day ("
            + TodoTold(g) + ")");
        // every post of the ad is filled
        Applicant hired = TodoApplied(2, ApplyStage.Accepted);
        hired.Start = TodoDay + 5;
        w = TodoSought(TodoApplied(1, ApplyStage.New), hired);
        Check(TodoBuild(w).Tasks.Count == 0, "todo applicants: none once the ad has nothing left to fill (" + TodoIds(TodoBuild(w)) + ")");
        w.Hiring.Applicants[0].RivalBid = 2300;
        w.Hiring.Applicants[0].RivalLapse = TodoDay + 2;
        Check(TodoBuild(w).Tasks.Count == 0, "todo applicants: nor one a rival wants then");
        w.Hiring.Ads[0].Posts = 2;
        Check(TodoBuild(w).Tasks.Count == 1, "todo applicants: with a post left they are");
    }

    private static void TodoCannotStart()
    {
        Applicant a = TodoApplied(1, ApplyStage.Accepted);
        a.Start = TodoDay;
        TodoWorld w = TodoSought(a);
        TechTask t = TodoFind(TodoBuild(w), TodoKind.HireCannotStart, "1");
        Check(TodoIs(t, TodoAct.Person) && t.Main.Pick == "app:1" && t.Urgency == TodoUrgency.Now && t.Day == TodoDay + HiringCatalogue.StartTries - 1 && TodoSays(t, "about_cannotstart", "Sam 1"),
            "todo cannot start: they were to start this morning and did not (" + TodoTold(t) + ")");
        w.PayrollFull = true;
        Check(TodoSays(TodoFind(TodoBuild(w), TodoKind.HireCannotStart, "1"), "about_cannotstart"), "todo cannot start: a full payroll does not hold up somebody the game employs");
        w.Hiring.Ads[0].Work = (int)Arrangement.Remote;
        t = TodoFind(TodoBuild(w), TodoKind.HireCannotStart, "1");
        Check(TodoIs(t, TodoAct.Person) && t.Main.Pick == null && TodoSays(t, "how_payrollfull"), "todo cannot start: one on the payroll waits for a place on it, and the button opens the team ("
            + TodoTold(t)
            + ")");
        a.Start = TodoDay + 1;
        Check(TodoBuild(w).Tasks.Count == 0, "todo cannot start: none before their first day");
    }

    private static void TodoCounterOffer()
    {
        Applicant a = TodoApplied(1, ApplyStage.Countered);
        a.Offer = 2000;
        a.Counter = 2200;
        a.OfferDay = TodoDay - HiringCatalogue.OfferDays;
        TodoWorld w = TodoSought(a);
        TechTask t = TodoFind(TodoBuild(w), TodoKind.CounterOffer, "1");
        Check(TodoIs(t, TodoAct.TakeCounter, TodoAct.Person) && t.Main.Pick == "app:1" && t.Main.Key == "reallife_hire_button_take_counter" && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay
            && TodoSays(t, "about_counter", "Sam 1", "10%") && TodoSays(t, "leave_counter", TodoDay.ToString()), "todo counter offer: agreed to from the list, on its last day (" + TodoTold(t) + ")");
        a.OfferDay--;
        Check(TodoCountOf(TodoBuild(w), TodoKind.CounterOffer) == 0, "todo counter offer: none the day after");
        a.OfferDay = TodoDay;
        w.Hiring.Seekers[0].Until = TodoDay + 2;
        t = TodoFind(TodoBuild(w), TodoKind.CounterOffer, "1");
        Check(t?.Day == TodoDay + HiringCatalogue.OfferDays, "todo counter offer: the day is the one their page gives; that they may be gone sooner is said of everybody (" + TodoTold(t) + ")");
        w.Hiring.Seekers[0].Passive = true;
        t = TodoFind(TodoBuild(w), TodoKind.CounterOffer, "1");
        Check(t?.Day == TodoDay + 1 && TodoSays(t, "leave_counter", (TodoDay + 1).ToString()), "todo counter offer: one a search firm found goes back on the day the rule says (" + TodoTold(t) + ")");
        w.Hiring.Seekers[0].Passive = false;
        a.RivalBid = 2300;
        a.RivalBy = "Vector";
        a.RivalLapse = TodoDay + 1;
        TodoList list = TodoBuild(w);
        t = TodoFind(list, TodoKind.CounterOffer, "1");
        Check(list.Tasks.Count == 1 && t != null && t.Day == TodoDay + 1 && TodoSays(t, "leave_rivalbid", "Vector", (TodoDay + 1).ToString()),
            "todo counter offer: a rival's bid that runs out sooner sets the day ("
            + TodoTold(t) + ")");
    }

    private static void TodoRivalBid()
    {
        Applicant a = TodoApplied(1, ApplyStage.Shortlisted);
        a.RivalBid = 2300;
        a.RivalBy = "Vector";
        a.RivalLapse = TodoDay + 1;
        TodoWorld w = TodoSought(a);
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.RivalBid, "1");
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Person) && t.Main.Pick == "app:1" && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay
            && TodoSays(t, "about_rivalbid", "Sam 1", "Vector", "$23.00")
            && TodoSays(t, "leave_rivalbid", "Vector", TodoDay.ToString()),
            "todo rival bid: a row of its own on the last day to match it; the offer needs a pay, so the page opens (" + TodoTold(t) + ")");
        a.RivalLapse = TodoDay;
        Check(TodoBuild(w).Tasks.Count == 0, "todo rival bid: none on the bid's own last day, since an offer is answered the morning after (" + TodoIds(TodoBuild(w)) + ")");
        a.Stage = (int)ApplyStage.Offered;   // why: the rules themselves take them that morning, whatever the player offered
        a.Offer = a.RivalBid * 2;
        a.OfferDay = TodoDay;
        HiringRules.Day(w.Hiring, TodoDay + 1, 0, false, new string[0], (family, level) => 2000, new string[0], null);
        HiringRules.Answers(w.Hiring, TodoDay + 1, 1000, null, null);
        Check(a.At == ApplyStage.Withdrawn, "todo rival bid: an offer made that day is lost (" + a.At + ")");
    }

    private static void TodoEmptyAd()
    {
        TodoWorld w = TodoSought();
        JobAd ad = w.Hiring.Ads[0];
        ad.To = TodoDay;
        ad.From = TodoDay - HiringCatalogue.AdDays[1];
        TechTask t = TodoFind(TodoBuild(w), TodoKind.AdEndedEmpty, "1");
        Check(TodoIs(t, TodoAct.NewAd, TodoAct.Applicants) && t.Main.Arg == TalentCatalogue.SoftwareEngineer && t.Other.Arg == 1 && t.Urgency == TodoUrgency.Later && t.Day == -1
            && TodoSays(t, "about_adempty", TodoDay.ToString()), "todo empty ad: it ended today and nobody came (" + TodoTold(t) + ")");
        ad.To = TodoDay + 1;
        ad.From++;
        Check(TodoBuild(w).Tasks.Count == 0, "todo empty ad: none while it runs");
        ad.To = TodoDay - 6;
        ad.From = ad.To - HiringCatalogue.AdDays[0];
        Check(TodoBuild(w).Tasks.Count == 1, "todo empty ad: for a week after it ended");
        ad.To--;
        ad.From--;
        Check(TodoBuild(w).Tasks.Count == 0, "todo empty ad: and no longer, as the file keeps ended ads for months");
        ad.To = TodoDay;
        ad.From = TodoDay - 5;
        Check(TodoBuild(w).Tasks.Count == 0, "todo empty ad: none for one the player took down");
        ad.From = TodoDay - HiringCatalogue.AdDays[0];
        ad.Came = 1;
        Check(TodoBuild(w).Tasks.Count == 0, "todo empty ad: none if somebody came");
        ad.Came = 0;
        w.Hiring.Ads.Add(TodoShortJob(2, TalentCatalogue.SoftwareEngineer, TodoDay, TodoDay + 7));
        Check(TodoBuild(w).Tasks.Count == 0, "todo empty ad: none with a newer one out for the same role");
        w.Hiring.Ads[1].Role = TalentCatalogue.UxDesigner;
        Check(TodoBuild(w).Tasks.Count == 1, "todo empty ad: another role's ad does not answer it");
        w.Hiring.Ads.RemoveAt(1);
        ad.Search = true;
        Check(TodoBuild(w).Tasks.Count == 0, "todo empty ad: a search firm's brief is no ad");
    }

    private static void TodoHiringManager()
    {
        Applicant counter = TodoApplied(3, ApplyStage.Countered);
        counter.Offer = 2000;
        counter.Counter = 2100;
        counter.OfferDay = TodoDay;
        TodoWorld w = TodoSought(TodoApplied(1, ApplyStage.New), TodoApplied(2, ApplyStage.New), counter);
        TodoNamed(w, FirmManagerCatalogue.DutyHire);
        Check(TodoBuild(w).Handled == 0 && TodoBuild(w).Tasks.Count == 2, "todo hiring manager: applicants to the player's own ad are the player's");
        w.Places[0].Post.Ads.Add(1);
        TodoList list = TodoBuild(w);
        Check(list.Tasks.Count == 0 && list.Handled == 2, "todo hiring manager: those to the manager's ad are one thing taken over, the one who asks for more another (" + TodoIds(list) + ", "
            + list.Handled
            + ")");
        // what the manager leaves after a pick lapses by itself, on whatever day
        w.Hiring.Applicants[0].Day = TodoDay - HiringCatalogue.ApplicantDays;
        w.Hiring.Seekers[0].Passive = true;
        w.Hiring.Seekers[0].Until = TodoDay + 1;
        w.Hiring.Applicants[1].RivalBid = 2300;
        w.Hiring.Applicants[1].RivalLapse = TodoDay + 1;
        list = TodoBuild(w);
        Check(list.Tasks.Count == 0 && list.Handled == 2, "todo hiring manager: those left over are no row on their last day either (" + TodoIds(list) + ", " + list.Handled + ")");
        w.Hiring.Applicants[1].RivalBid = 0;
        w.Hiring.Applicants[0].Day = TodoDay;
        w.Hiring.Seekers[0].Passive = false;
        w.Places[0].ManagerAway = TodoPeople.AwaySick;
        list = TodoBuild(w);
        Check(list.Handled == 0 && TodoSays(TodoFind(list, TodoKind.CounterOffer, "3"), "away_sick", "Anna Reyes") && TodoSays(TodoFind(list, TodoKind.Applicants, "*"), "away_sick", "Anna Reyes"),
            "todo hiring manager: away, both are rows that say why (" + TodoIds(list) + ")");
        w.Places[0].ManagerAway = null;
        w.Hiring.Applicants.RemoveRange(0, 2);
        counter.OfferDay = TodoDay - HiringCatalogue.OfferDays;
        list = TodoBuild(w);
        Check(list.Handled == 0 && list.Tasks.Count == 1, "todo hiring manager: on the last day the manager's morning would come too late: a row (" + TodoIds(list) + ")");
        // an ad of the manager's that ended empty: they post the next one
        w = TodoSought();
        w.Hiring.Ads[0].To = TodoDay;
        w.Hiring.Ads[0].From = TodoDay - HiringCatalogue.AdDays[1];
        TodoNamed(w, FirmManagerCatalogue.DutyHire);
        w.Places[0].Post.Ads.Add(1);
        Check(TodoBuild(w).Handled == 1 && TodoBuild(w).Tasks.Count == 0, "todo hiring manager: the manager's own empty ad is theirs");
        w.Places[0].Post.Ads.Clear();
        w.Places[0].Post.Vacancies.Add(new Vacancy { Role = TalentCatalogue.SoftwareEngineer, Level = w.Hiring.Ads[0].Level, Day = w.Hiring.Ads[0].From });
        Check(TodoBuild(w).Handled == 1 && TodoBuild(w).Tasks.Count == 0, "todo hiring manager: so is one they mean to post again");
        w.Places[0].Post.Vacancies.Clear();
        Check(TodoBuild(w).Handled == 0 && TodoBuild(w).Tasks.Count == 1, "todo hiring manager: the player's is the player's");
    }

    private static void TodoCentreHiring()
    {
        TodoWorld w = TodoSought(TodoApplied(1, ApplyStage.New));
        w.Hiring.Ads[0].Place = "hall";
        w.Infra = new InfraFile();
        w.Infra.Centres.Add(new DataCentre { Place = "hall", Name = "East Hall" });
        TodoList list = TodoBuild(w);
        TechTask g = TodoFind(list, TodoKind.Applicants, "*", "hall");
        Check(list.Tasks.Count == 1 && g != null && g.Firm == "East Hall" && g.Main.Place == "hall", "todo centre's hiring: those who applied at a data centre are its own row (" + TodoIds(list)
            + ")");
    }
}
