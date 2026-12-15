using RealLifeOverhaul;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// Where a contract's first page could say other than its own numbers or the to do list: the bar of its work a day, the firm a tender is bid by, a firm only its owner
// works at. Run with --tech-todo.
internal static partial class Program
{
    // The first contract takes every point there is; the second gets nothing for now.
    private static void WorkPageBar()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 4, 1, TodoWork(1, WorkKind.Website, 300, 0, 205, 230), TodoWork(7, WorkKind.Website, 20, 0, 205, 265));
        OverPage p = OverOf(w, 7);
        OverPart gets = OverPartOf(p, "needs", OverGets);
        Check(gets != null && gets.Share < 1000 && gets.Tone == CellTone.Grey && OverPartOf(p, "needs", OverKey + "covered")?.Tone == CellTone.Green
            && OverSays(OverPartOf(p, "needs", OverKey + "more_why"), CellTone.Plain, OverKey + "more_why"),
            "work page bar: short of points for now and in time all the same, the bar is not green and says it gets more later (" + OverTold(p) + ")");
        // a few days late with as many points a day as it needs in time: the day is not reached by the average
        w = TodoWorldOf(FirmKind.Consultancy, 24, 1, TodoWork(1, WorkKind.Website, 300, 0, 205, 230), TodoWork(7, WorkKind.Website, 20, 0, 205, 226));
        p = OverOf(w, 7);
        gets = OverPartOf(p, "needs", OverGets);
        Check(p.Chip == OverKey + "slips" && gets != null && gets.Share == 1000 && gets.Tone == CellTone.Green
            && OverSays(OverPartOf(p, "needs", OverKey + "even_why"), CellTone.Plain, OverKey + "even_why"),
            "work page bar: enough on average and late all the same, the bar is green and the page says why (" + OverTold(p) + ")");
        w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 220));
        p = OverOf(w, 7);
        Check(OverPartOf(p, "needs", OverGets)?.Tone == CellTone.Orange && OverPartOf(p, "needs", OverKey + "even_why") == null && OverPartOf(p, "needs", OverKey + "more_why") == null,
            "work page bar: short of points and threatened, neither sentence");
    }

    // The first firm that takes such work is too small: the list and the page both speak of the one that is done in time.
    private static void WorkPageBidder()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 1, 1, TodoOffered(1, WorkKind.Website, 100, TodoDay + 3, string.Empty));
        Contract t = w.Firms.Contracts[0];
        t.Stage = (int)WorkStage.Tender;
        TodoPlaceIn(w, FirmKind.Consultancy, "b", 16, 2);
        TechTask row = TodoFind(TodoBuild(w), TodoKind.Tender, "1", "b");
        TodoPlace bidder = RealLifeOverhaul.Tech.TodoWork.Bidder(w, t);
        Check(row != null && row.Place == "b" && bidder != null && bidder.Place == "b",
            "work page bidder: the list and the helper the app asks name the same firm (" + row?.Place + ", " + bidder?.Place + ")");
        string pages = ModSource(@"Tech\Firms\TechApp.Pages.cs"), takers = MethodText(pages, "private FirmPlace Takers(");
        Check(takers.Contains("TodoWork.Bidder(") && takers.Contains("_bidFor != w.Id") && pages.Contains("_bidFor = w.Id"),
            "work page bidder: until the player chooses a firm, the app takes the list's");
        Check(OverPage.Second > RealLifeOverhaul.Ui.TechView.PageExits, "work page: the second page is numbered apart from the venture pages");
    }

    // Only the owner works there, at their own desk: nobody on the staff (FirmsRules.Why says NoStaff), and the owner's hours do the work.
    private static void WorkPageOwner()
    {
        TodoWorld w = TodoOwnerAlone(true, 9);
        TodoList list = TodoBuild(w);
        OverPage p = OverOf(w, 7);
        int finish = w.Places[0].Forecast.Of(7).Finish;
        Check(w.Places[0].Idle == Idle.None && TodoFind(list, TodoKind.NobodyCanWork) == null && !TodoSays(TodoFind(list, TodoKind.ContractSlipping, "7"), "slip_cause"),
            "work page owner: the owner worked yesterday, so the list has no cause row and names none (" + TodoIds(list) + ")");
        Check(p.Chip != OverKey + "idle" && OverPartOf(p, "needs", OverGets) != null && OverPartOf(p, "needs", "reallife_todo_about_idle") == null && finish > 0
            && OverSays(OverPartOf(p, "stands", OverExpected), finish > 240 ? CellTone.Orange : CellTone.Plain, "day " + finish),
            "work page owner: the page as for any firm, its day the forecast's (" + OverTold(p) + ")");
        Check(OverCells(w, 7).TextAt(5) == "day " + finish && OverCells(w, 7).TextAt(6) != OverKey + "idle", "work page owner: the table says the same");
        w = TodoOwnerAlone(false, 9);
        Check(TodoFind(TodoBuild(w), TodoKind.NobodyCanWork) == null && OverOf(w, 7).Chip != OverKey + "idle",
            "work page owner: not yesterday, but the usual week has the owner's points");
        w.Places[0].OwnIdle = Idle.NetNone;
        w.Places[0].OwnIdleWords = "Closed: no internet plan.";
        TechTask cause = TodoFind(TodoBuild(w), TodoKind.NobodyCanWork);
        Check(TodoIs(cause, TodoAct.Internet) && TodoSays(cause, "about_idle", "Closed: no internet plan.")
            && OverSays(OverPartOf(OverOf(w, 7), "stands", OverExpected), CellTone.Orange, OverKey + "never"),
            "work page owner: without internet the owner cannot work either (" + TodoTold(cause) + ")");
        w = TodoOwnerAlone(false, 0);
        TechTask none = TodoFind(TodoBuild(w), TodoKind.NobodyCanWork);
        Check(TodoIs(none, TodoAct.NewAd) && OverOf(w, 7).Chip == OverKey + "idle" && w.Places[0].IdleWords == "Nobody works here.",
            "work page owner: no hours yesterday and none in the usual week, the row as before (" + TodoTold(none) + ")");
        w = TodoOwnerAlone(true, 9);
        w.Places[0].Firm.Idle = (int)Idle.NoShifts;
        Check(w.Places[0].Idle == Idle.NoShifts, "work page owner: with people on the staff their causes are theirs, the owner changes nothing");
        Check(TodoPlace.OwnerIdle(new FirmFacts { Closed = true, Net = 3 }) == Idle.NetOutage && TodoPlace.OwnerIdle(new FirmFacts { Closed = true, Dark = true }) == Idle.NoPower
            && TodoPlace.OwnerIdle(new FirmFacts { Closed = true }) == Idle.Shut && TodoPlace.OwnerIdle(new FirmFacts()) == Idle.None,
            "work page owner: what stops the owner is the firm closed, its internet or its power; hours, seats and shifts are the staff's");
    }

    // A firm only its owner works at, with a late-ish project: the owner at a desk yesterday or not, and so many points of theirs each working day of the usual week.
    private static TodoWorld TodoOwnerAlone(bool yesterday, int own)
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 240));
        TodoPlace p = w.Places[0];
        for (int d = 1; d <= 5; d++)
        {
            p.File.Week.Saw(d, new Crew { Engineering = own }, 0, 0, new Crew { Engineering = own });
        }
        p.Firm.Team.Builders = p.Firm.Team.People = 0;
        p.Firm.Idle = (int)Idle.NoStaff;
        p.Firm.IdleWords = "Nobody works here.";
        p.OwnWorked = yesterday;
        return w;
    }
}
