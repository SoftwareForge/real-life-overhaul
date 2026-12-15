using System;
using System.Collections.Generic;
using RealLifeOverhaul.Tech;

// The to do list's rows that hang together: one cause at a firm where nobody can work, help under way, the forecast with an offer taken, groups of Open Roles'
// rows, and the tabs' numbers. Run with --tech-todo.
internal static partial class Program
{
    private static void TodoCauses()
    {
        TodoOneCause();
        TodoOneCauseOnly();
        TodoUnderWay();
        TodoUnderWayHired();
        TodoForecastWith();
        TodoGroupOfRoles();
        TodoTabsAgree();
        TodoWorkTime();
    }

    private static void TodoOneCause()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 210), TodoWork(8, WorkKind.Website, 240, 149, 190, 220));
        w.Places[0].Firm.Idle = (int)Idle.NetNone;
        w.Places[0].Firm.IdleWords = "Closed: no internet plan.";
        TodoList list = TodoBuild(w);
        TechTask cause = TodoFind(list, TodoKind.NobodyCanWork), late = TodoFind(list, TodoKind.ContractLate, "7");
        Check(TodoCountOf(list, TodoKind.NobodyCanWork) == 1 && cause.Urgency == TodoUrgency.Now && cause.Day == 210 && cause.Late && TodoIs(cause, TodoAct.Internet)
            && TodoSays(cause, "about_idle", "Closed: no internet plan.") && list.Tasks[0] == cause,
            "todo one cause: one row for the firm, above its contracts, with the button for the cause (" + TodoTold(cause) + ")");
        Check(TodoSays(cause, "leave_idle_late", "210"), "todo one cause: a day that has gone is told as gone (" + TodoTold(cause) + ")");
        Check(TodoIs(late, TodoAct.Internet, TodoAct.Open) && TodoSays(late, "late_cause", "reallife_todo_cause_netnone"), "todo one cause: the late contract names it (" + TodoTold(late) + ")");
        Check(TodoSays(TodoFind(list, TodoKind.ContractSlipping, "8"), "slip_cause", "reallife_todo_cause_netnone"), "todo one cause: and so does the one that will be late");
        foreach (Idle idle in new[] { Idle.NoStaff, Idle.NoWorkers, Idle.NetNone, Idle.NetInstalling, Idle.NetOutage, Idle.NoPower, Idle.Shut, Idle.NoHours, Idle.NoStations, Idle.NoShifts })
        {
            w.Places[0].Firm.Idle = (int)idle;
            list = TodoBuild(w);
            TodoAct act = idle <= Idle.NoWorkers ? TodoAct.NewAd : idle <= Idle.NoPower ? TodoAct.Internet : idle == Idle.NoShifts ? TodoAct.Rota : TodoAct.Schedule;
            Check(TodoIs(TodoFind(list, TodoKind.NobodyCanWork), act) && TodoSays(TodoFind(list, TodoKind.ContractLate, "7"), "late_cause"), "todo one cause: " + idle + " has the button " + act);
        }
        w.Firms.Contracts.RemoveAt(0);
        w.Places[0].Firm.Idle = (int)Idle.NetNone;
        cause = TodoFind(TodoBuild(w), TodoKind.NobodyCanWork);
        Check(cause.Day == 220 && !cause.Late && TodoSays(cause, "leave_idle_day", "220"), "todo one cause: with nothing late yet its day is the first due day (" + TodoTold(cause) + ")");
        w.Firms.Contracts[0].Due = TodoDay;
        Check(TodoSays(TodoFind(TodoBuild(w), TodoKind.NobodyCanWork), "leave_idle_day", TodoDay.ToString()), "todo one cause: today has not gone yet");
        w.Firms.Contracts[0] = TodoService(449);
        cause = TodoFind(TodoBuild(w), TodoKind.NobodyCanWork);
        Check(cause.Day == TodoDay + 3 && TodoSays(cause, "leave_idle_service", "Client 8", (TodoDay + 4).ToString()),
            "todo one cause: a service is not due, its client leaves, and on which day (" + TodoTold(cause) + ")");
    }

    private static void TodoOneCauseOnly()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 210));
        w.Places[0].Firm.Idle = (int)Idle.NoWorkers;
        Check(TodoFind(TodoBuild(w), TodoKind.RoleLacking, "Builders") == null, "todo one cause: nobody who builds is the cause, so no second row for the missing engineers");
        w.Places[0].Firm.Idle = (int)Idle.NoShifts;
        Check(TodoFind(TodoBuild(w), TodoKind.RoleLacking, "Builders") != null, "todo one cause: with another cause the missing engineers are still missing");
        w.Firms.Contracts.Add(TodoOffered(1, WorkKind.Website, 100, TodoDay + 3));
        TechTask offer = TodoFind(TodoBuild(w), TodoKind.Offer, "1");
        Check(TodoSays(offer, "can_idle", "reallife_todo_cause_noshifts") && !TodoSays(offer, "can_late"), "todo one cause: an offer promises no day while nobody can work (" + TodoTold(offer) + ")");
        w.Places[0].Firm.Idle = 0;
        Check(TodoFind(TodoBuild(w), TodoKind.NobodyCanWork) == null, "todo one cause: gone when somebody can work");
        // only where it matters
        w = TodoWorldOf(FirmKind.Consultancy, 0, 0);
        w.Firms.Products.Clear();
        w.Places[0].Firm.Idle = (int)Idle.NoStaff;
        Check(TodoFind(TodoBuild(w), TodoKind.NobodyCanWork) == null, "todo one cause: an empty office without work has only its first hire to make");
        w.Places[0].Firm.Team.People = 2;
        w.Places[0].Firm.Idle = (int)Idle.Shut;
        TechTask shut = TodoFind(TodoBuild(w), TodoKind.NobodyCanWork);
        Check(shut != null && shut.Ongoing && shut.Day == -1, "todo one cause: people who cannot work are, with no day (" + TodoTold(shut) + ")");
    }

    private static void TodoUnderWay()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 210));
        TodoList list = TodoBuild(w);
        Check(TodoFind(list, TodoKind.RoleLacking, "Builders") != null && list.Badge == 1,
            "todo under way: a late contract and the missing engineers; only the late one counts (" + TodoIds(list) + ", " + list.Badge + ")");
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 205, 219));
        list = TodoBuild(w);
        TechTask role = TodoFind(list, TodoKind.RoleLacking, "Builders"), late = TodoFind(list, TodoKind.ContractLate, "7");
        Check(role.Urgency == TodoUrgency.UnderWay && late.Urgency == TodoUrgency.UnderWay && list.Badge == 0,
            "todo under way: with an open ad both are under way and out of the badge (" + TodoTold(role) + ")");
        Check(TodoSays(role, "under_ad", "219") && TodoIs(role, TodoAct.Applicants) && role.Main.Arg == 1 && role.Main.Tab == TodoRules.TabRoles && TodoSays(late, "under_ad")
            && TodoIs(late, TodoAct.Applicants, TodoAct.Open),
            "todo under way: the ad's last day, and the button to it (" + TodoTold(late) + ")");
        w.Hiring.Applicants.Add(TodoShortApplicant(1, 1, ApplyStage.New));
        role = TodoFind(TodoBuild(w), TodoKind.RoleLacking, "Builders");
        Check(TodoSays(role, "under_ad_one", "219") && TodoIs(role, TodoAct.Applicants) && role.Main.Arg == 0,
            "todo under way: one applicant, and the button goes to the applicants (" + TodoTold(role) + ")");
        w.Hiring.Applicants.Add(TodoShortApplicant(2, 1, ApplyStage.New));
        Check(TodoSays(TodoFind(TodoBuild(w), TodoKind.RoleLacking, "Builders"), "under_ad_many", "219", "2"), "todo under way: two applicants");
        w.Day = 218;
        late = TodoFind(TodoBuild(w), TodoKind.ContractLate, "7");
        Check(late.Urgency == TodoUrgency.UnderWay, "todo under way: still on the day before the ad ends (" + TodoTold(late) + ")");
        w.Day = 219;
        list = TodoBuild(w);
        Check(TodoFind(list, TodoKind.ContractLate, "7").Urgency == TodoUrgency.Now && TodoFind(list, TodoKind.RoleLacking, "Builders").Urgency == TodoUrgency.Later,
            "todo under way: back as before when the ad has ended");
    }

    private static void TodoUnderWayHired()
    {
        // an unhappy client that gets its work is no matter of people
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2, TodoService(440));
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 180, 190));
        w.Hiring.Applicants.Add(TodoShortApplicant(1, 1, ApplyStage.Accepted, 216));
        Check(TodoFind(TodoBuild(w), TodoKind.ContractUnhappy, "8").Urgency == TodoUrgency.Now, "todo under way: a client that gets its work and is unhappy is not helped by more people");
        // everybody needed is taken on and has still to start
        w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 210));
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 180, 190));
        w.Hiring.Applicants.Add(TodoShortApplicant(1, 1, ApplyStage.Accepted, 216));
        w.Hiring.Applicants.Add(TodoShortApplicant(2, 1, ApplyStage.Accepted, 218));
        TodoList list = TodoBuild(w);
        TechTask late = TodoFind(list, TodoKind.ContractLate, "7");
        Check(late.Urgency == TodoUrgency.UnderWay && TodoSays(late, "under_starts", "216") && TodoIs(late, TodoAct.Open) && TodoCountOf(list, TodoKind.RoleLacking) == 0,
            "todo under way: the help has been hired, the contract says when it starts (" + TodoTold(late) + ")");
        w.Hiring.Applicants.RemoveAt(1);
        late = TodoFind(TodoBuild(w), TodoKind.ContractLate, "7");
        Check(late.Urgency == TodoUrgency.Now && TodoIs(late, TodoAct.NewAd, TodoAct.Open), "todo under way: one of two hired is not enough (" + TodoTold(late) + ")");
        // the manager looks
        w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 210));
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 205, 219));
        w.Places[0].Post = new ManagerPost { Place = "todo", Name = "Anna Reyes", Duties = FirmManagerCatalogue.DutyHire };
        w.Places[0].Post.Ads.Add(1);
        TechTask role = TodoFind(TodoBuild(w), TodoKind.RoleLacking, "Builders");
        Check(role.Urgency == TodoUrgency.UnderWay && TodoSays(role, "under_looks", "Anna Reyes") && TodoSays(role, "who_name", "Anna Reyes") && TodoIs(role, TodoAct.Applicants) && role.Main.Arg == 1,
            "todo under way: the manager is looking (" + TodoTold(role) + ")");
        w.Places[0].Firm.Idle = (int)Idle.NoWorkers;
        TechTask cause = TodoFind(TodoBuild(w), TodoKind.NobodyCanWork);
        Check(cause.Urgency == TodoUrgency.UnderWay && TodoIs(cause, TodoAct.Applicants), "todo under way: nobody who can work and an ad out for them (" + TodoTold(cause) + ")");
    }

    // With an offer taken, the forecast is the one of the firm that has taken it, and the offer is left alone.
    private static void TodoForecastWith()
    {
        Contract offer = TodoOffered(3, WorkKind.Incident, 20, TodoDay + 3);
        TodoWorld w = TodoWorldOf(FirmKind.Security, 16, 2, TodoWork(1, WorkKind.Audit, 90, 10, TodoDay - 3, TodoDay + 12), offer, TodoWork(2, WorkKind.Audit, 120, 0, TodoDay - 3, TodoDay + 20));
        TodoRead(w);
        Forecast with = FirmForecast.With(w.Places[0].Ask, offer, out int due);
        Check(offer.Stage == (int)WorkStage.Offered && offer.Due == 0 && offer.Start == 0 && offer.Paid == 0 && w.Firms.Contracts.Count == 3, "todo forecast with: the offer is not touched");
        FirmsRules.Take(offer, "todo", TodoDay);
        SectorRules.Urgent(offer, TodoDay);
        Forecast real = FirmForecast.Run(w.Places[0].Ask);
        Check(due == offer.Due && real.Of(3).Finish > 0 && with.Of(3).Finish == real.Of(3).Finish && with.Of(1).Finish == real.Of(1).Finish && with.Of(2).Finish == real.Of(2).Finish
            && with.Short.Builders == real.Short.Builders, "todo forecast with: the same days as once it is taken (" + with.Of(3).Finish + ", " + real.Of(3).Finish + ")");
        Check(real.Of(3).Fail == -1 && real.Of(99).Fail == -1, "todo forecast with: no day the client gives up where it is finished");
        Contract hopeless = TodoWork(5, WorkKind.Website, 4000, 0, 200, 210);
        Check(FirmForecast.Run(TodoAsk(TodoFirm(9, 0, 0, 1, 0), TodoDay, 1, 0, hopeless)).Of(5).Fail == 221,
            "todo forecast with: a project nobody can finish is given up after as many days late as it was given");
    }

    // Parts whose page is in Open Roles: the group's button goes to its Team tab, not to the Tech tab of the same number.
    private static void TodoGroupOfRoles()
    {
        var parts = new TechTask[4];
        for (int i = 0; i < parts.Length; i++)
        {
            parts[i] = TodoRow(TodoKind.RoleLacking, TodoUrgency.Later, "a", "r" + i);
            parts[i].Tab = TodoRules.TabRoles;
            parts[i].Pick = null;
        }
        TodoList list = TodoListOf(parts);
        TodoRules.Finish(list, TodoToday);
        TechTask g = list.Tasks[0];
        Check(list.Tasks.Count == 1 && TodoIs(g, TodoAct.Person) && g.Main.Pick == null && g.Main.Tab == TodoRules.TabRoles && g.Main.Place == "a" && g.Main.Key == "reallife_todo_open",
            "todo roles group: the button opens Open Roles");
        foreach (TechTask t in parts)
        {
            t.Tab = TodoRules.TabFirms;
        }
        list = TodoListOf(parts);
        TodoRules.Finish(list, TodoToday);
        Check(TodoIs(list.Tasks[0], TodoAct.Open) && list.Tasks[0].Main.Tab == TodoRules.TabFirms, "todo roles group: parts on a Tech tab still open that tab");
        foreach (TechTask t in parts)
        {
            t.Kind = TodoKind.Applicants;
            t.Tab = TodoRules.TabRoles;
        }
        list = TodoListOf(parts);
        TodoRules.Finish(list, TodoToday);
        Check(TodoIs(list.Tasks[0], TodoAct.Applicants), "todo roles group: applicants keep their own button");
    }

    // Three firms, fifteen contracts and as many offers and tenders as there can be: the collectors take their forecasts and stay well inside the list's 10 ms.
    private static void TodoWorkTime()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 60, 6);
        TodoPlaceIn(w, FirmKind.Consultancy, "b", 60, 6);
        TodoPlaceIn(w, FirmKind.Consultancy, "c", 60, 6);
        string[] places = { "todo", "b", "c" };
        for (int i = 0; i < 15; i++)
        {
            Contract c = TodoWork(i + 1, i % 5 == 4 ? WorkKind.Managed : WorkKind.Integration, 300 + i * 20, 20, 190, 205 + i * 3);
            c.Place = places[i % 3];
            c.End = 500;
            w.Firms.Contracts.Add(c);
        }
        for (int i = 0; i < FirmsCatalogue.OffersMost; i++)
        {
            Contract o = TodoOffered(50 + i, WorkKind.Website, 400, TodoDay + 3, i % 2 == 0 ? places[i % 3] : string.Empty);
            o.Stage = (int)(i % 2 == 0 ? WorkStage.Offered : WorkStage.Tender);
            w.Firms.Contracts.Add(o);
        }
        TodoRead(w);
        double best = double.MaxValue;
        int rows = 0;
        for (int run = 0; run < 8; run++)
        {
            var list = new TodoList();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            RealLifeOverhaul.Tech.TodoWork.Add(w, list);
            TodoMeetings.Add(w, list);
            watch.Stop();
            best = Math.Min(best, watch.Elapsed.TotalMilliseconds);
            rows = list.Tasks.Count;
        }
        Console.WriteLine("  Tech to do list: " + rows + " rows of 3 firms, 15 contracts, " + FirmsCatalogue.OffersMost + " offers and tenders, in " + best.ToString("0.00") + " ms.");
        Check(rows > 15 && best < 8, "todo work time: " + rows + " rows in " + best + " ms");
    }

    // The game-free numbers and words of the pages are the app's.
    private static void TodoTabsAgree()
    {
        string firms = ModSource(@"Tech\TechDirector.Firms.cs"), venture = ModSource(@"Tech\TechDirector.Venture.cs"), infra = ModSource(@"Tech\TechDirector.Infra.cs");
        string app = ModSource(@"Tech\Firms\TechApp.cs");
        bool Holds(string source, string name, int value) => System.Text.RegularExpressions.Regex.IsMatch(source, @"\b" + name + " = " + value + "[,;]");
        Check(Holds(firms, "TabFirms", TodoRules.TabFirms) && Holds(firms, "TabProducts", TodoRules.TabProducts) && Holds(firms, "TabContracts", TodoRules.TabContracts)
            && Holds(venture, "TabStartups", TodoRules.TabStartups) && Holds(venture, "TabFunding", TodoRules.TabFunding) && Holds(infra, "TabInfra", TodoRules.TabInfra),
            "todo tabs: the numbers are those of the Tech app");
        bool Begins(string name, string pick) => app.Contains(name + " = \"" + pick + "\"", StringComparison.Ordinal);
        Check(Begins("FirmRow", TodoRules.FirmPick) && Begins("ProductRow", TodoRules.ProductPick) && Begins("ContractRow", TodoRules.ContractPick)
            && Begins("NewProductRow", TodoRules.NewProductPick),
            "todo tabs: a pick begins as the app's rows do");
        Check(TodoRules.TabRoles < 0, "todo tabs: Open Roles is no Tech tab");
    }
}
