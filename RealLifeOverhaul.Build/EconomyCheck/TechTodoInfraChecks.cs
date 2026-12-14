using System;
using RealLifeOverhaul.Tech;

// The to do list's rows of the data centres and the cloud (Tech/Todo/TodoInfra). Each state on the border day on and off. Run with --tech-todo.
internal static partial class Program
{
    // One firm, and a data centre with power, a connection, people enough and room to grow.
    private static TodoWorld TodoHalls(out DataCentre d)
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2);
        w.Infra = new InfraFile();
        d = new DataCentre { Place = "hall", Name = "East Hall", Sqm = 100 * InfraCatalogue.SqmPerRack, Racks = 5, Technicians = 50 };
        w.Infra.Centres.Add(d);
        w.Mbps["hall"] = 100000;
        return w;
    }

    private static void TodoCentreDown()
    {
        TodoWorld w = TodoHalls(out DataCentre d);
        Check(TodoBuild(w).Tasks.Count == 0, "todo centre down: none of a centre in order");
        string mbps = InfraCatalogue.NetNeeded.ToString();   // a slower line is no better than none
        foreach ((bool power, bool net, string what) in new[] { (false, true, "power"), (true, false, "net"), (false, false, "supply") })
        {
            d.Power = power;
            d.Net = net;
            TechTask t = TodoFind(TodoBuild(w), TodoKind.CentreDown, what, "hall");
            Check(TodoIs(t, TodoAct.Internet, TodoAct.Open) && t.Main.Place == "hall" && t.Firm == "East Hall" && t.Urgency == TodoUrgency.Now && t.Ongoing && t.Tab == TodoRules.TabInfra
                && t.Pick == "dc:hall" && TodoSays(t, "what_no" + what) && (net || TodoSays(t, "what_no" + what, mbps) && TodoSays(t, "about_no" + what, mbps)),
                "todo centre down: without " + what + " it stands still, and the button opens Utilities (" + TodoTold(t) + ")");
        }
        d.Racks = 0;
        Check(TodoCountOf(TodoBuild(w), TodoKind.CentreDown) == 0, "todo centre down: an empty hall has nothing to lose");
    }

    private static void TodoReview()
    {
        TodoWorld w = TodoHalls(out DataCentre d);
        d.Outages = 1;
        d.DownUntil = TodoDay - 2;
        SessionWait s = TodoWaits(w, SectorRules.DeskIds[SectorRules.DeskFailover]);
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.ReviewDue, null, "hall");
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Desk, TodoAct.Open) && t.Main.Place == "todo" && t.Main.Pick == s.Session && t.Urgency == TodoUrgency.Later && t.Day == TodoDay
            && TodoSays(t, "leave_session_until", TodoDay.ToString()), "todo review: at the office's desk, on its last day, and no second row of the meeting (" + TodoTold(t) + "; "
            + TodoIds(list) + ")");
        d.Net = false;
        list = TodoBuild(w);
        t = TodoFind(list, TodoKind.CentreDown, "net", "hall");
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Internet, TodoAct.Desk) && t.Other.Pick == s.Session && t.Other.Place == "todo",
            "todo review: down again, the review is the red row's second button ("
            + TodoTold(t) + "; " + TodoIds(list) + ")");
        d.Net = true;
        s.Delegated = true;
        s.Manager = "Anna Reyes";
        list = TodoBuild(w);
        Check(list.Tasks.Count == 0 && list.Handled == 1, "todo review: handed to a manager at work it is counted once (" + TodoIds(list) + ", " + list.Handled + ")");
        // it waits at two offices: one row, at the one that can hold it
        s.Delegated = false;
        s.Manager = null;
        s.DesksMissing = 1;
        TodoPlaceIn(w, FirmKind.Consultancy, "b", 16, 2);
        TodoWaits(w, s.Session, false, null, "b");
        list = TodoBuild(w);
        t = TodoFind(list, TodoKind.ReviewDue, null, "hall");
        Check(TodoCountOf(list, TodoKind.ReviewDue) == 1 && TodoCountOf(list, TodoKind.SessionDue) == 0 && TodoIs(t, TodoAct.Desk, TodoAct.Open) && t.Main.Place == "b",
            "todo review: one row, at the office with the desks for it (" + TodoIds(list) + ", " + TodoTold(t) + ")");
        w.Sessions.Clear();
        Check(TodoCountOf(TodoBuild(w), TodoKind.ReviewDue) == 0, "todo review: none once it was held");
        for (int tier = 0; tier < InfraCatalogue.Tiers - 1; tier++)
        {
            Check(InfraLimits.FeedShare[tier] <= InfraLimits.CoolShare[tier],
                "todo growth: below the highest tier the power feed is full before the cooling, so cooling needs no words of its own, tier " + tier);
        }
    }

    private static void TodoCloudRows()
    {
        TodoWorld w = TodoHalls(out DataCentre d);
        w.LicenceCents = 900000;
        w.Infra.Cloud.Open = true;
        w.Infra.Cloud.Name = "Reyes Cloud";
        w.Infra.Cloud.LicenceUntil = TodoDay + 7;
        TechTask t = TodoFind(TodoBuild(w), TodoKind.LicenceEnds, null, "cloud");
        Check(TodoIs(t, TodoAct.Licence, TodoAct.Open) && t.Firm == "Reyes Cloud" && t.Urgency == TodoUrgency.Decide && t.Day == TodoDay + 7 && t.Pick == "cloud" && t.Tab == TodoRules.TabInfra
            && Array.IndexOf(t.Main.Pairs, "$9000") > 0, "todo cloud: a week before the licence ends, with the price on the button (" + TodoTold(t) + ")");
        w.Infra.Cloud.LicenceUntil++;
        Check(TodoBuild(w).Tasks.Count == 0, "todo cloud: not earlier");
        w.Infra.Cloud.LicenceUntil = TodoDay;
        Check(TodoFind(TodoBuild(w), TodoKind.LicenceEnds, null, "cloud") != null, "todo cloud: the last day is still before the end");
        w.Infra.Cloud.LicenceUntil = TodoDay - 1;
        t = TodoFind(TodoBuild(w), TodoKind.LicenceEnded, null, "cloud");
        Check(TodoIs(t, TodoAct.Licence, TodoAct.Open) && t.Urgency == TodoUrgency.Now && t.Ongoing && t.Day == -1, "todo cloud: ended it is red (" + TodoTold(t) + ")");
        w.Infra.Cloud.Open = false;
        Check(TodoBuild(w).Tasks.Count == 0, "todo cloud: none without a cloud");
        w.Infra.Owed = 5000;
        w.OwedWords = "$55";
        t = TodoFind(TodoBuild(w), TodoKind.CostsUnpaid, null, "hall");
        Check(TodoIs(t, TodoAct.Open) && t.Urgency == TodoUrgency.Now && t.Ongoing && t.Main.Pick == "dc:hall" && TodoSays(t, "what_owed", "$55"), "todo cloud: costs the cash could not meet ("
            + TodoTold(t)
            + ")");
        w.Infra.Centres.Clear();
        Check(TodoBuild(w).Tasks.Count == 0, "todo cloud: nothing without a data centre");
    }

    private static void TodoTechnicians()
    {
        TodoWorld w = TodoHalls(out DataCentre d);
        d.Racks = 60;
        int need = InfraRules.TechniciansNeeded(d);
        d.Technicians = need;
        Check(need >= 3 && TodoBuild(w).Tasks.Count == 0, "todo technicians: none with as many as are needed");
        d.Technicians = need - 1;
        TechTask t = TodoFind(TodoBuild(w), TodoKind.TooFewTechnicians, null, "hall");
        Check(TodoIs(t, TodoAct.BriefCrew, TodoAct.Open) && t.Main.Place == "hall" && t.Main.Key == "reallife_crew_button_brief" && t.Urgency == TodoUrgency.Later
            && TodoSays(t, "what_technicians", "1"),
            "todo technicians: one too few, and a search firm can be briefed (" + TodoTold(t) + ")");
        w.Hiring.Ads.Add(new JobAd { Id = 1, Place = "hall", Role = TalentCatalogue.Technician, Search = true, Crew = 1, Due = TodoDay + 1, From = TodoDay - 2, To = TodoDay + 1 });
        t = TodoFind(TodoBuild(w), TodoKind.TooFewTechnicians, null, "hall");
        Check(t?.Urgency == TodoUrgency.UnderWay && TodoIs(t, TodoAct.Applicants, TodoAct.Open) && TodoSays(t, "under_search", (TodoDay + 1).ToString()),
            "todo technicians: under way while the firm searches ("
            + TodoTold(t) + ")");
        w.Hiring.Ads[0].Due = TodoDay;
        Check(TodoFind(TodoBuild(w), TodoKind.TooFewTechnicians, null, "hall")?.Urgency == TodoUrgency.Later, "todo technicians: delivered with nobody found it is open again");
        w.Hiring.Applicants.Add(new Applicant { Id = 1, Ad = 1, Seeker = 5, Day = TodoDay, Stage = (int)ApplyStage.New });
        w.Hiring.Seekers.Add(new Seeker { Id = 5, Until = 400, P = new Profile { Name = "Sam 1", Role = TalentCatalogue.Technician } });
        t = TodoFind(TodoBuild(w), TodoKind.TooFewTechnicians, null, "hall");
        Check(t?.Urgency == TodoUrgency.UnderWay && TodoIs(t, TodoAct.Applicants, TodoAct.Open) && t.Main.Arg == 0 && TodoSays(t, "under_found", "1"),
            "todo technicians: whom it found wait for an answer ("
            + TodoTold(t) + ")");
        w.Hiring.Applicants[0].Stage = (int)ApplyStage.Accepted;
        w.Hiring.Applicants[0].Start = TodoDay + 2;
        t = TodoFind(TodoBuild(w), TodoKind.TooFewTechnicians, null, "hall");
        Check(t?.Urgency == TodoUrgency.UnderWay && TodoIs(t, TodoAct.Open) && TodoSays(t, "under_starts", (TodoDay + 2).ToString()), "todo technicians: or start soon (" + TodoTold(t) + ")");
        d.Technicians = need - 3;
        Check(TodoFind(TodoBuild(w), TodoKind.TooFewTechnicians, null, "hall")?.Urgency == TodoUrgency.Later, "todo technicians: one who starts does not cover three missing");
    }

    private static void TodoGrowth()
    {
        TodoWorld w = TodoHalls(out DataCentre d);
        w.Mbps["hall"] = d.Racks * InfraLimits.MbpsPerRack;
        TechTask t = TodoFind(TodoBuild(w), TodoKind.GrowthBlocked, "net", "hall");
        Check(TodoIs(t, TodoAct.Internet, TodoAct.Open) && t.Urgency == TodoUrgency.Later && TodoSays(t, "what_growth_net"), "todo growth: a full connection holds the next rack up ("
            + TodoTold(t) + ")");
        w.Mbps["hall"] += InfraLimits.MbpsPerRack;
        Check(TodoBuild(w).Tasks.Count == 0, "todo growth: none with room for one more");
        w.Mbps["hall"] = 100000;
        d.Racks = d.RacksRoom * InfraLimits.FeedShare[0] / 1000;
        t = TodoFind(TodoBuild(w), TodoKind.GrowthBlocked, "power", "hall");
        Check(TodoIs(t, TodoAct.Open) && TodoSays(t, "what_growth_power"), "todo growth: a full power feed asks for a higher tier (" + TodoTold(t) + ")");
        d.Tier = InfraCatalogue.Tiers - 1;
        d.Racks = d.RacksRoom;
        Check(TodoCountOf(TodoBuild(w), TodoKind.GrowthBlocked) == 0, "todo growth: a full floor has no button that helps, so no row");
    }
}
