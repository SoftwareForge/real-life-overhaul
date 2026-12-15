using System;
using System.Collections.Generic;
using RealLifeOverhaul.Tech;

// The to do list's rows of desk meetings and missing roles (Tech/Todo/TodoMeetings). Run with --tech-todo.
internal static partial class Program
{
    private static void TodoMeetingRows()
    {
        TodoSessionKinds();
        TodoSessionDays();
        TodoSessionWho();
        TodoDesksMissing();
        TodoSessionsShared();
        TodoRolesLacking();
        TodoSupportShort();
        TodoManyRoles();
    }

    private static TodoWorld TodoSectorWorld(FirmKind kind)
    {
        TodoWorld w = TodoWorldOf(kind, 16, 2);
        w.Sector = new SectorFile();
        w.Places[0].Firm.Team.Sellers = 1;
        return w;
    }

    private static void TodoSessionKinds()
    {
        var kinds = new (string Session, TodoKind Kind, TodoUrgency Urgency)[]
        {
            ("firm_outage", TodoKind.SessionOutage, TodoUrgency.Now), ("firm_incident", TodoKind.SessionIncident, TodoUrgency.Now), ("firm_power", TodoKind.SessionSpike, TodoUrgency.Now),
            ("firm_scope", TodoKind.SessionScope, TodoUrgency.Decide), ("firm_revision", TodoKind.SessionRevision, TodoUrgency.Decide), ("firm_sprint", TodoKind.SessionDue, TodoUrgency.Later),
            ("firm_bigcustomer", TodoKind.SessionDue, TodoUrgency.Later), ("firm_training", TodoKind.SessionDue, TodoUrgency.Later), ("firm_portfolio", TodoKind.SessionDue, TodoUrgency.Later),
            ("firm_capacity", TodoKind.SessionDue, TodoUrgency.Later), ("firm_failover", TodoKind.SessionDue, TodoUrgency.Later), ("studio_postlaunch", TodoKind.SessionDue, TodoUrgency.Later),
            ("rota_planning", TodoKind.SessionDue, TodoUrgency.Later), ("tech_gtm_discovery", TodoKind.SessionFounding, TodoUrgency.Later)
        };
        foreach ((string session, TodoKind kind, TodoUrgency urgency) in kinds)
        {
            TodoWorld w = TodoSectorWorld(FirmKind.Software);
            TodoWaits(w, session);
            TodoList list = TodoBuild(w);
            TechTask t = TodoFind(list, kind, session);
            Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Desk) && t.Urgency == urgency && t.Main.Place == "todo" && t.Main.Pick == session && t.Tab == TodoRules.TabFirms && t.Pick == "firm:todo"
                && TodoSays(t, "what_session", "Title of " + session) && TodoSays(t, "how_session", "25") && TodoSays(t, "who_desk"),
                "todo meeting: " + session + " is " + kind + ", " + urgency + " (" + TodoTold(t) + ")");
        }
        TodoWorld elsewhere = TodoSectorWorld(FirmKind.Software);
        TodoWaits(elsewhere, "firm_sprint", false, null, "a shop");
        Check(TodoBuild(elsewhere).Tasks.Count == 0, "todo meeting: none at a business that is no tech firm");
    }

    private static void TodoSessionDays()
    {
        TodoWorld w = TodoSectorWorld(FirmKind.Software);
        w.Sector.Firms.Add(new SectorFirm { Place = "todo", LastOutage = TodoDay - SectorCatalogue.OutageWindow });
        w.Sector.SpikeUntil = TodoDay + 5;
        TodoWaits(w, "firm_outage");
        TodoWaits(w, "firm_power");
        TodoList list = TodoBuild(w);
        TechTask outage = TodoFind(list, TodoKind.SessionOutage, "firm_outage"), spike = TodoFind(list, TodoKind.SessionSpike, "firm_power");
        Check(outage.Day == TodoDay && TodoSays(outage, "leave_session_until", TodoDay.ToString()), "todo meeting: an outage is answered within three days (" + TodoTold(outage) + ")");
        Check(spike.Day == TodoDay + 4, "todo meeting: a power spike's last day is the one before it is over (" + TodoTold(spike) + ")");
        w.Sector = null;
        Check(TodoFind(TodoBuild(w), TodoKind.SessionOutage, "firm_outage").Day == -1, "todo meeting: no day where none is known");
    }

    private static void TodoSessionWho()
    {
        TodoWorld w = TodoSectorWorld(FirmKind.Software);
        SessionWait s = TodoWaits(w, "firm_sprint", false, "Anna Reyes");
        TechTask t = TodoBuild(w).Tasks[0];
        Check(TodoIs(t, TodoAct.Desk, TodoAct.HandSession) && t.Other.Pick == "firm_sprint" && t.Other.Place == "todo" && Array.IndexOf(t.Other.Pairs, "Anna Reyes") > 0
            && TodoSays(t, "who_either", "Anna Reyes")
            && TodoSays(t, "hand_note", "Anna Reyes"), "todo meeting: can be handed to the manager at work, and the row says what that means (" + TodoTold(t) + ")");
        s.Delegated = true;
        TodoList list = TodoBuild(w);
        Check(list.Tasks.Count == 0 && list.Handled == 1, "todo meeting: handed over and the manager is at work: counted, no row");
        s.Manager = null;
        t = TodoBuild(w).Tasks[0];
        Check(TodoIs(t, TodoAct.Desk) && TodoSays(t, "who_away"), "todo meeting: handed over but nobody is at work: a row that says so (" + TodoTold(t) + ")");
        s.Delegated = false;
        Check(TodoIs(TodoBuild(w).Tasks[0], TodoAct.Desk), "todo meeting: nobody to hand it to");
        w.Sessions.Clear();
        TodoWaits(w, "tech_gtm_discovery", false, "Anna Reyes");
        Check(TodoIs(TodoBuild(w).Tasks[0], TodoAct.Desk), "todo meeting: a founding step is the player's own");
    }

    private static void TodoDesksMissing()
    {
        TodoWorld w = TodoSectorWorld(FirmKind.Software);
        SessionWait s = TodoWaits(w, "firm_sprint", false, "Anna Reyes");
        s.DesksMissing = 2;
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.SessionNoDesks, "firm_sprint");
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.Desk, TodoAct.HandSession) && t.Main.Key == "reallife_todo_office" && t.Urgency == TodoUrgency.Later && TodoSays(t, "what_nodesks", "2")
            && TodoSays(t, "about_nodesks", "Title of firm_sprint", "2"), "todo desks missing: the row says how many for which meeting, once (" + TodoTold(t) + ")");
        s.DesksMissing = 1;
        t = TodoBuild(w).Tasks[0];
        Check(TodoSays(t, "what_nodesks_one") && TodoSays(t, "about_nodesks_one"), "todo desks missing: one workstation in the singular (" + TodoTold(t) + ")");
        s.Manager = null;
        t = TodoBuild(w).Tasks[0];
        Check(TodoSays(t, "who_office") && !TodoSays(t, "who_desk"), "todo desks missing: without a manager it is the player's, at the office (" + TodoTold(t) + ")");
        s.Delegated = true;
        Check(TodoSays(TodoBuild(w).Tasks[0], "who_away"), "todo desks missing: handed over and nobody at work is said all the same");
        s.Delegated = false;
        s.Manager = "Anna Reyes";
        s.DesksMissing = 0;
        s.OwnDeskMissing = true;
        t = TodoFind(TodoBuild(w), TodoKind.SessionNoDesks, "firm_sprint");
        Check(TodoIs(t, TodoAct.Rota, TodoAct.HandSession) && TodoSays(t, "what_owndesk") && TodoSays(t, "about_owndesk"),
            "todo desks missing: no free desk for the player is the rota's (" + TodoTold(t) + ")");
        w.Sessions.Clear();
        w.Sector.SpikeUntil = TodoDay + 5;
        s = TodoWaits(w, "firm_power");
        s.DesksMissing = 1;
        t = TodoFind(TodoBuild(w), TodoKind.SessionNoDesks, "firm_power");
        Check(t.Urgency == TodoUrgency.Now && t.Day == TodoDay + 4, "todo desks missing: as urgent as the meeting itself, with its day (" + TodoTold(t) + ")");
        s.Delegated = true;
        s.Manager = "Anna Reyes";
        list = TodoBuild(w);
        Check(list.Tasks.Count == 0 && list.Handled == 1, "todo desks missing: the manager needs none, so it is handled");
    }

    // A data centre's meeting waits at every tech office; holding it once settles it.
    private static void TodoSessionsShared()
    {
        TodoWorld w = TodoSectorWorld(FirmKind.Software);
        TodoPlaceIn(w, FirmKind.Design, "b", 16, 2).Firm.Team.Sellers = 1;
        TodoWaits(w, "firm_capacity");
        TodoWaits(w, "firm_capacity", false, null, "b");
        TodoList list = TodoBuild(w);
        Check(list.Tasks.Count == 1, "todo meeting shared: a data centre's meeting is one row, not one at every office (" + TodoIds(list) + ")");
        w.Sector.LastCapacity = TodoDay - 13;
        Check(TodoBuild(w).Tasks.Count == 0, "todo meeting shared: none while the plan of another office still holds");
        w.Sector.LastCapacity = TodoDay - 14;
        Check(TodoBuild(w).Tasks.Count == 1, "todo meeting shared: due again after its two weeks");
        w.Sessions[0].Delegated = true;
        w.Sessions[0].Manager = "Anna Reyes";
        list = TodoBuild(w);
        Check(list.Tasks.Count == 0 && list.Handled == 1, "todo meeting shared: a manager who holds it at one office holds it for all");
        w.Sessions.Clear();
        TodoWaits(w, "rota_planning");
        TodoWaits(w, "rota_planning", false, null, "b");
        Check(TodoBuild(w).Tasks.Count == 2, "todo meeting shared: a firm's own meeting is a row at each");
        w.Sessions.Clear();
        TodoWaits(w, "firm_failover");
        SessionWait taken = TodoWaits(w, "firm_failover", false, null, "b");
        TodoRead(w);
        w.Take(taken);
        list = new TodoList();
        TodoMeetings.Add(w, list);
        Check(list.Tasks.Count == 0, "todo meeting shared: taken in by another row at one office, it is none at the other");
    }

    private static void TodoRolesLacking()
    {
        TodoWorld w = TodoSectorWorld(FirmKind.Software);
        w.Places[0].Firm.Customers = 1001;
        w.Places[0].Firm.Team.Builders = 4;
        w.Places[0].Firm.Team.Sellers = 0;
        TodoRead(w);
        Check(w.Places[0].Short.Count == 4, "todo roles: reliability, security, testers and sellers are missing (" + w.Places[0].Short.Count + ")");
        w.Places[0].Firm.Team.Testers = 1;
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.RoleLacking, "Reliability");
        Check(list.Tasks.Count == 3 && TodoIs(t, TodoAct.NewAd) && t.Urgency == TodoUrgency.Later && t.Main.Arg == TalentCatalogue.Sre && t.Tab == TodoRules.TabRoles && t.Count == 1
            && t.Names.Count == 1
            && TodoSays(t, "what_short", "reallife_todo_role_reliability_one"), "todo roles: each a row with the ad for it (" + TodoTold(t) + ")");
        Check(TodoFind(list, TodoKind.RoleLacking, "Security") != null && TodoFind(list, TodoKind.RoleLacking, "Sellers") != null, "todo roles: the others too (" + TodoIds(list) + ")");
        w.Places[0].Firm.Team.Testers = 0;
        w.Places[0].Firm.Team.Sellers = 1;
        t = TodoFind(TodoBuild(w), TodoKind.RoleLacking, "Testers");
        Check(TodoSays(t, "about_testers", "4"), "todo roles: testers with the engineers they would work for (" + TodoTold(t) + ")");
        // engineers and designers come from the forecast
        Contract slips = TodoWork(7, WorkKind.Branding, 400, 0, 200, 225);
        w = TodoWorldOf(FirmKind.Design, 16, 2, slips);
        w.Places[0].Firm.Team.Sellers = 1;
        t = TodoFind(TodoBuild(w), TodoKind.RoleLacking, "Designers");
        Check(TodoIs(t, TodoAct.NewAd) && t.Count == 1 && w.Places[0].Short[0].Count > 1 && TodoSays(t, "what_short", "reallife_todo_role_designers_many")
            && TodoSays(t, "about_short_contract", "Client 7"),
            "todo roles: designers for the contract that will be late (" + TodoTold(t) + ")");
        slips.Points = 60000;
        slips.Due = 600;
        t = TodoFind(TodoBuild(w), TodoKind.RoleLacking, "Designers");
        Check(t != null && TodoSays(t, "what_short", "reallife_todo_role_designers_most"), "todo roles: 20 or more (" + TodoTold(t) + ")");
        w = TodoWorldOf(FirmKind.Software, 0, 0);
        w.Firms.Products[0].Stage = 0;
        w.Firms.Products[0].Features = 1;
        w.Places[0].Firm.Team.People = 1;
        t = TodoFind(TodoBuild(w), TodoKind.RoleLacking, "Builders");
        Check(TodoSays(t, "about_short_product", "Ledgerly"), "todo roles: an engineer for a product nobody builds (" + TodoTold(t) + ")");
    }

    private static void TodoSupportShort()
    {
        TodoWorld w = TodoSectorWorld(FirmKind.Design);
        SectorPlace s = w.Places[0].Firm;
        s.Customers = 900;
        s.SupportNeeded = 3;
        s.Team.Support = 1;
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.SupportShort);
        Check(list.Tasks.Count == 1 && TodoIs(t, TodoAct.NewAd) && t.Urgency == TodoUrgency.Now && t.Ongoing && t.Tab == TodoRules.TabRoles && TodoSays(t, "about_support", "900", "3", "1"),
            "todo support: one row and no second one for the missing role (" + TodoTold(t) + "; " + TodoIds(list) + ")");
        s.Team.Support = 3;
        Check(TodoBuild(w).Tasks.Count == 0, "todo support: none with as many as are needed");
        s.Team.Support = 1;
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.CustomerSuccess, 205, 219));
        list = TodoBuild(w);
        Check(list.Tasks[0].Urgency == TodoUrgency.UnderWay && list.Badge == 0, "todo support: under way with an ad out");
    }

    private static void TodoManyRoles()
    {
        TodoWorld w = TodoSectorWorld(FirmKind.Software);
        w.Places[0].Firm.Customers = 1001;
        w.Places[0].Firm.Team.Builders = 4;
        w.Places[0].Firm.Team.Sellers = 0;
        TodoList list = TodoBuild(w);
        TechTask g = list.Tasks[0];
        Check(list.Tasks.Count == 1 && g.Group && g.Kind == TodoKind.RoleLacking && g.Count == 4 && g.Names.Count == 4 && TodoIs(g, TodoAct.Person) && g.Main.Tab == TodoRules.TabRoles,
            "todo roles: four at one firm become one row that opens Open Roles (" + TodoTold(g) + ")");
    }
}
