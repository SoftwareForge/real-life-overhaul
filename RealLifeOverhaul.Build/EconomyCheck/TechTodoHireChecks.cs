using System;
using System.Collections.Generic;
using RealLifeOverhaul.Tech;

// The to do list and the hiring already going on: an ad that runs, or the manager looking, is seen by every row that asks for people, whatever the forecast can
// say (Tech/Todo/TechShort.For), and a firm with nobody at all is told of its first hire. Run with --tech-todo.
internal static partial class Program
{
    private static void TodoHiring()
    {
        TodoAdNewFirm();
        TodoAdServices();
        TodoAdUnbuilt();
        TodoFirstHire();
        TodoFirstHireOff();
        TodoFirstHireKinds();
    }

    // A firm that has just opened: nobody employed, no working day seen.
    private static TodoWorld TodoNewFirm(FirmKind kind, params Contract[] work)
    {
        TodoWorld w = TodoWorldOf(kind, 0, 0, work);
        w.Firms.Products.Clear();
        Array.Clear(w.Places[0].File.Week.Days, 0, 7);
        w.Places[0].Firm.Idle = (int)Idle.NoStaff;
        return w;
    }

    // The manager runs the firm's open ad, or the player does.
    private static void TodoManagerLooks(TodoWorld w, bool looks)
    {
        w.Places[0].Post = looks ? new ManagerPost { Place = "todo", Name = "Anna Reyes", Duties = FirmManagerCatalogue.DutyHire } : null;
        w.Places[0].Post?.Ads.Add(1);
    }

    // Now with the ad for people; under way with one open, the player's or the manager's; Now again when it has ended.
    private static void TodoSeesAds(TodoWorld w, TodoKind kind, string subject, string what)
    {
        TodoAct? open = kind == TodoKind.NobodyCanWork ? (TodoAct?)null : TodoAct.Open;
        w.Hiring.Ads.Clear();
        TodoManagerLooks(w, false);
        TechTask t = TodoFind(TodoBuild(w), kind, subject);
        Check(TodoIs(t, TodoAct.NewAd, open) && t.Urgency == TodoUrgency.Now, "todo ads: " + what + ", nobody looking: red with a new ad (" + TodoTold(t) + ")");
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 205, TodoDay + 1));
        t = TodoFind(TodoBuild(w), kind, subject);
        Check(TodoIs(t, TodoAct.Applicants, open) && t.Urgency == TodoUrgency.UnderWay && t.Main.Arg == 1 && TodoSays(t, "under_ad", (TodoDay + 1).ToString()),
            "todo ads: " + what + ", an ad running: under way, no second ad (" + TodoTold(t) + ")");
        TodoManagerLooks(w, true);
        t = TodoFind(TodoBuild(w), kind, subject);
        Check(TodoIs(t, TodoAct.Applicants, open) && t.Urgency == TodoUrgency.UnderWay && TodoSays(t, "under_looks", "Anna Reyes"),
            "todo ads: " + what + ", the manager looking: under way (" + TodoTold(t) + ")");
        TodoManagerLooks(w, false);
        w.Hiring.Ads[0].To = TodoDay;
        t = TodoFind(TodoBuild(w), kind, subject);
        Check(TodoIs(t, TodoAct.NewAd, open) && t.Urgency == TodoUrgency.Now, "todo ads: " + what + ", the ad ended today: red again (" + TodoTold(t) + ")");
    }

    private static void TodoAdNewFirm()
    {
        TodoWorld w = TodoNewFirm(FirmKind.Consultancy, TodoWork(7, WorkKind.Website, 240, 0, 205, TodoDay + 10));
        TodoSeesAds(w, TodoKind.NobodyCanWork, null, "a new firm with its first project");
        w.Firms.Contracts[0].Due = TodoDay - 1;
        TodoSeesAds(w, TodoKind.NobodyCanWork, null, "a new firm with a late project");
        TodoSeesAds(w, TodoKind.ContractLate, "7", "the late project of a new firm");
        // an ad for somebody else is no help
        w.Hiring.Ads.Clear();
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.CustomerSuccess, 205, 219));
        Check(TodoIs(TodoFind(TodoBuild(w), TodoKind.NobodyCanWork), TodoAct.NewAd), "todo ads: an ad for support brings no engineer");
    }

    private static void TodoAdServices()
    {
        // a project that is done on its day takes every point until then
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoWork(2, WorkKind.Integration, 45, 0, 205, TodoDay + 3), TodoService(330));
        TodoList list = TodoBuild(w);
        Check(TodoCountOf(list, TodoKind.RoleLacking) == 0 && TodoCountOf(list, TodoKind.ContractSlipping) == 0, "todo ads: that project is in time, so no role is missing (" + TodoIds(list) + ")");
        TodoSeesAds(w, TodoKind.ContractFailing, "8", "a service behind a project in time");
        // the service ends before it could be lost, so it is only unhappy
        w.Firms.Contracts[1].Satisfaction = 440;
        w.Firms.Contracts[1].End = TodoDay + 2;
        TodoSeesAds(w, TodoKind.ContractUnhappy, "8", "an unhappy service that gets no work");
        TodoSeesAds(TodoNewFirm(FirmKind.Consultancy, TodoService(440)), TodoKind.ContractFailing, "8", "a service of a firm without people");
    }

    // People who are there and build nothing: the forecast calls no role missing, and the ad is seen all the same.
    private static void TodoAdUnbuilt()
    {
        TodoWorld w = TodoStudio(0, 1, out GameDev _);
        w.Places[0].StudioPoints = 0;
        TodoSeesAds(w, TodoKind.NobodyBuilds, null, "a game its engineer does not build");
    }

    private static void TodoFirstHire()
    {
        TodoWorld w = TodoNewFirm(FirmKind.Consultancy);
        w.Sector = new SectorFile();
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.RoleLacking, "Builders");
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.NewAd) && t.Urgency == TodoUrgency.Later && t.Tab == TodoRules.TabRoles && TodoSays(t, "about_firsthire", "Todo Ltd")
            && TodoSays(t, "what_short", "reallife_todo_role_builders_one"),
            "todo first hire: an empty firm has one row, for the first engineer, and none for a seller (" + TodoTold(t) + "; " + TodoIds(list) + ")");
        Check(w.Places[0].Short.Count == 1 && w.Places[0].Short[0].Count == 1 && w.Places[0].Short[0].Contract == 0, "todo first hire: one person, for no contract");
        w.Places[0].File.Week.Saw(1, default(Crew), 0, 0);
        Check(TodoFind(TodoBuild(w), TodoKind.RoleLacking, "Builders") != null, "todo first hire: the same once a working day has brought nothing");
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 205, 219));
        t = TodoFind(TodoBuild(w), TodoKind.RoleLacking, "Builders");
        Check(t.Urgency == TodoUrgency.UnderWay && TodoIs(t, TodoAct.Applicants), "todo first hire: under way with an ad out (" + TodoTold(t) + ")");
        w.Hiring.Applicants.Add(TodoShortApplicant(1, 1, ApplyStage.Accepted, 216));
        Check(TodoBuild(w).Tasks.Count == 0, "todo first hire: none once somebody is taken on, and no seller's row either");
        w = TodoNewFirm(FirmKind.Consultancy, TodoWork(7, WorkKind.Website, 240, 0, 205, TodoDay + 10));
        list = TodoBuild(w);
        Check(list.Tasks.Count == 1 && list.Tasks[0].Kind == TodoKind.NobodyCanWork, "todo first hire: with a contract the row for nobody being able to work is enough (" + TodoIds(list) + ")");
    }

    private static void TodoFirstHireOff()
    {
        TodoWorld w = TodoNewFirm(FirmKind.Consultancy);
        w.Places[0].Firm.Idle = 0;
        w.Places[0].Firm.Team.People = 1;
        Check(TodoFind(TodoBuild(w), TodoKind.RoleLacking) == null, "todo first hire: none with one person there");
        w.Places[0].Firm.Team.People = 0;
        w.Places[0].Firm.Crew = new Crew { Engineering = 1 };
        Check(TodoBuild(w).Tasks.Count == 0, "todo first hire: the owner who worked yesterday is somebody");
        w.Places[0].Firm.Crew = default(Crew);
        Check(TodoBuild(w).Tasks.Count == 1, "todo first hire: and is nobody without it");
        w.Places[0].File.Week.Saw(5, new Crew { Design = 2 }, 0, 0, new Crew { Design = 2 });
        Check(TodoBuild(w).Tasks.Count == 0, "todo first hire: the owner who works on Fridays is somebody on any day");
    }

    private static void TodoFirstHireKinds()
    {
        for (int kind = 0; kind < (int)FirmKind.Count; kind++)
        {
            TodoWorld w = TodoNewFirm((FirmKind)kind);
            w.Sector = new SectorFile();
            ShortRole role = kind == (int)FirmKind.Design ? ShortRole.Designers : ShortRole.Builders;
            TodoList list = TodoBuild(w);
            Check(list.Tasks.Count == 1 && list.Tasks[0].Id == TodoRules.Id(TodoKind.RoleLacking, "todo", role.ToString()),
                "todo first hire: " + (FirmKind)kind + " starts with " + role + " (" + TodoIds(list) + ")");
        }
    }
}
