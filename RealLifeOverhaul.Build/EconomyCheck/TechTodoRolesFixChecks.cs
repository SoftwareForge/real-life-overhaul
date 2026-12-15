using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// Open Roles with nothing picked, the whole team and every gap: who waits is read from the people rules for every business (TeamWaits), the same for the box and the
// table's pins; Missing now has the gaps the Firms table shows, and each row's shortage with its own number and harm. Run with --tech-todo.
internal static partial class Program
{
    private static void TodoRolesWhole()
    {
        RolesWaitWhole();
        RolesWaitFirmsOff();
        RolesWaitSameAsList();
        RolesPromotionNotPinned();
        RolesMissingTesters();
        RolesMissingTickets();
        RolesMissingTwoRows();
        RolesWholeSources();
    }

    private static TeamWaits RolesTeamOf(TodoWorld w)
    {
        var team = new TeamWaits();
        team.Read(w, w.People);
        return team;
    }

    private static List<WaitLine> RolesWaitsOf(TodoList rows)
    {
        var lines = new List<WaitLine>();
        RolesOverview.Waiting(rows, lines);
        return lines;
    }

    private static string RolesWaitSaid(List<WaitLine> lines) => string.Join(", ", lines.ConvertAll(l => l.Key.Replace("reallife_roles_wait_", string.Empty) + " " + l.Count));

    // A raise at a shop, a rival's offer at a data centre, nobody's shift at the shop, an applicant to the shop's ad: none of them on the list, all of them waiting.
    private static void RolesWaitWhole()
    {
        TodoWorld w = TodoSought(TodoApplied(1, ApplyStage.New));
        w.Hiring.Ads[0].Place = "a shop";
        w.Infra = new InfraFile();
        w.Infra.Centres.Add(new DataCentre { Place = "hall", Name = "East Hall" });
        Profile shop = TodoStaff(w, "s1", place: "a shop").File;
        shop.RaiseAsk = 500;
        shop.AskEnd = TodoDay + 6;
        Profile hall = TodoStaff(w, "h1", place: "hall").File;
        hall.PoachBp = 1500;
        hall.PoachDay = TodoDay + 3;
        hall.PoachBy = "Rival Co";
        TodoStaff(w, "s2", place: "a shop").NoShift = true;
        TodoList list = TodoBuild(w);
        TeamWaits team = RolesTeamOf(w);
        List<WaitLine> lines = RolesWaitsOf(team.Rows);
        Check(list.Tasks.Count == 0 && RolesWaitSaid(lines) == "offers 1, raises 1, seats 1, applicants 1",
            "roles waiting whole team: a raise at a shop, an offer at a data centre, no shift and an applicant at the shop count, none on the list (" + RolesWaitSaid(lines) + ")");
        Check(team.DayOf("s1") == TodoDay + 5 && team.DayOf("h1") == TodoDay + 3 && team.DayOf("s2") == RolesOverview.NoDay,
            "roles waiting whole team: each of them is pinned in the table, by the day the list would give (" + team.DayOf("s1") + ", " + team.DayOf("h1") + ", " + team.DayOf("s2") + ")");
        Check(lines.Count == 4 && lines[1].Press.Pick == "pro:s1" && lines[0].Press.Pick == "pro:h1" && lines[3].Press.Act == TodoAct.Applicants,
            "roles waiting whole team: a press opens the first of them, or the applicants");
    }

    // The tech firms part off: no list at all, and still the team's answers wait.
    private static void RolesWaitFirmsOff()
    {
        var w = new TodoWorld { Day = TodoDay, Hiring = new HiringFile(), Format = new TodoWords() };
        Profile p = TodoStaff(w, "e1", place: "a shop").File;
        p.RaiseAsk = 400;
        p.AskEnd = TodoDay + 4;
        TeamWaits team = RolesTeamOf(w);
        List<WaitLine> lines = RolesWaitsOf(team.Rows);
        Check(RolesWaitSaid(lines) == "raises 1" && team.DayOf("e1") == TodoDay + 3, "roles waiting firms off: the raise waits and is pinned (" + RolesWaitSaid(lines) + ")");
    }

    // At the tech firms both read the same rules: the same counts as the To do list, also where the firm's manager answers alone (neither counts nor pins it).
    private static void RolesWaitSameAsList()
    {
        TodoWorld w = TodoSought(TodoApplied(1, ApplyStage.New), TodoApplied(2, ApplyStage.Shortlisted), TodoApplied(3, ApplyStage.Interviewed));
        for (int i = 0; i < 5; i++)
        {
            Profile r = TodoStaff(w, "r" + i).File;
            r.RaiseAsk = 500;
            r.AskEnd = TodoDay + 9 - i;
        }
        Profile o = TodoStaff(w, "o1").File;
        o.PoachBp = 1500;
        o.PoachDay = TodoDay + 2;
        TodoStaff(w, "s1").NoDesk = true;
        TodoStaff(w, "s2").NoShift = true;
        string fromList = RolesWaitSaid(RolesWaitsOf(TodoBuild(w))), fromTeam = RolesWaitSaid(RolesWaitsOf(RolesTeamOf(w).Rows));
        Check(fromList == fromTeam && fromList == "offers 1, raises 5, seats 2, applicants 3", "roles waiting same: at a tech firm the counts are the list's (" + fromList + " / " + fromTeam + ")");
        w = TodoPeopleWorld(out Profile p);
        TodoNamed(w, FirmManagerCatalogue.DutyRaises);
        w.AgreeBp = 900;
        p.RaiseAsk = 500;
        p.AskEnd = TodoDay + 7;
        p.RecognisedDay = -1000;
        TodoList list = TodoBuild(w);
        TeamWaits team = RolesTeamOf(w);
        Check(list.Handled == 1 && RolesWaitsOf(list).Count == 0 && RolesWaitsOf(team.Rows).Count == 0 && team.DayOf("e1") == -1,
            "roles waiting same: a raise the firm's manager answers is neither counted nor pinned (" + list.Handled + ", " + team.DayOf("e1") + ")");
    }

    // Ready for a promotion is no answer owed: not pinned, not counted.
    private static void RolesPromotionNotPinned()
    {
        TodoWorld w = TodoPeopleWorld(out Profile p);
        p.Rating = TalentCatalogue.PromoteRating;
        p.LevelDay = TodoDay - TalentCatalogue.Scaled(TalentCatalogue.PromoteDaysInLevel, w.Year);
        w.People[0].Main = TalentCatalogue.LevelSkillLeast[2];
        TeamWaits team = RolesTeamOf(w);
        Check(TodoCountOf(TodoBuild(w), TodoKind.Promotion) == 1 && team.DayOf("e1") == -1 && RolesWaitsOf(team.Rows).Count == 0,
            "roles waiting promotion: ready for a promotion is on the list but not pinned as waiting (" + team.DayOf("e1") + ")");
    }

    // Eight builders and one tester: the list has no row (it asks at none), the Firms table's Short of does, and so does Missing now, with its number and an ad for it.
    private static void RolesMissingTesters()
    {
        TodoWorld w = FirmTesterWorld(8);
        TodoPlace f = w.Places[0];
        f.Firm.Team.Testers = 1;
        f.Firm.Team.People++;
        f.Firm.Crew.Testing = FirmsCatalogue.PointsPerDay;
        TesterNeed n = ProdTesterNeed(w);
        TodoList list = TodoBuild(w);
        int count = (int)(n.People - n.Have);
        string who = TodoLines.People(w.Format, ShortRole.Testers, count);
        TableRow row = FirmCells(w);
        MissingLine m = RolesMissingOf(w, list).Find(x => x.Short.Role == ShortRole.Testers);
        Check(n.Have == 1 && count > 0 && TodoLines.ShortOf(f, ShortRole.Testers) == null && OverCell(row, 4, who, CellTone.Orange) && m != null && m.Short.Count == count && m.Who == who
              && m.Tone == CellTone.Orange && m.For.Key == "reallife_roles_missing_testers",
            "roles missing testers: one tester of more needed, as the Firms table says it (" + FirmRowTold(row) + " / " + RolesSaid(m) + ")");
        ViewLine reason = m != null ? RolesOverview.Reason(w.Format, w.Firms, m.Press.Short, "Todo Ltd") : null;
        OverNote(reason, true);
        Check(m != null && m.Press.Act == TodoAct.NewAd && m.Press.Short.Count == count && m.Press.Short.Place == "todo"
              && m.Press.Short.RoleFor(f.File.Kind) == TalentCatalogue.QaTester && RolesLine(reason, "reallife_roles_ad_reason", "Todo Ltd", who),
            "roles missing testers: its press opens an ad for that many testers, saying why (" + TodoPairsOf(reason) + ")");
    }

    // Unanswered tickets cost now: red in Missing now, as their row is Now; the row's button carries the harm.
    private static void RolesMissingTickets()
    {
        TodoWorld w = TodoStudio(16, 2, out GameDev g, GamePhase.Live);
        w.Places[0].Firm.Team.Support = 1;
        w.Places[0].StudioTickets = StudioRules.Answers(1) + 1;
        TodoList list = TodoBuild(w);
        TechTask t = TodoFind(list, TodoKind.TicketsUnanswered);
        MissingLine m = RolesMissingOf(w, list).Find(x => x.Short.Role == ShortRole.Support);
        Check(t != null && t.Urgency == TodoUrgency.Now && m != null && m.Short == t.Main.Short && m.Short.Harm && m.Tone == CellTone.Red,
            "roles missing tickets: support for unanswered tickets is red, as the row is Now (" + RolesSaid(m) + ")");
    }

    // Support short for the customers and for the tickets: two rows, each with its own number, and Missing now shows both as the list does.
    private static void RolesMissingTwoRows()
    {
        TodoWorld w = TodoStudio(16, 2, out GameDev g, GamePhase.Live);
        TodoPlace f = w.Places[0];
        f.Firm.Team.Support = 1;
        f.Firm.Customers = 400;
        f.Firm.SupportNeeded = 5;
        f.StudioTickets = StudioRules.Answers(1) + 1;
        TodoList list = TodoBuild(w);
        RoleShort tickets = TodoFind(list, TodoKind.TicketsUnanswered)?.Main.Short, customers = TodoFind(list, TodoKind.SupportShort)?.Main.Short;
        List<MissingLine> lines = RolesMissingOf(w, list).FindAll(x => x.Short.Role == ShortRole.Support);
        string said = string.Join(", ", lines.ConvertAll(x => x.Short.Count.ToString()));
        Check(tickets != null && customers != null && tickets.Count != customers.Count && lines.Count == 2 && lines.Exists(x => x.Short == tickets) && lines.Exists(x => x.Short == customers),
            "roles missing two rows: support for the tickets and for the customers keep their own numbers (" + tickets?.Count + ", " + customers?.Count + " / " + said + ")");
    }

    private static void RolesWholeSources()
    {
        string team = ModSource(@"Tech\People\RolesApp.Team.cs"), over = ModSource(@"Tech\People\RolesApp.Overview.cs"), roles = ModSource(@"Tech\Todo\RolesOverview.cs");
        string write = MethodText(team, "private TableSpec WriteTeam("), order = MethodText(over, "private void TeamOrder(");
        Check(write.Contains("bool waits = _teamWaits.DayOf(p.Id) >= 0;") && !write.Contains("TalentRules.CanPromote(") && order.Contains("_teamWaits.Read(_director.TeamWorld(), _teamPeople);")
              && order.Contains("_teamWaits.DayOf(") && MethodText(over, "private void WriteOverview(").Contains("RolesOverview.Waiting(_teamWaits.Rows, _waits);"),
            "roles sources whole team: the table's pins, its order and Waiting for you read one source");
        Check(MethodText(roles, "public static void Missing(").Contains("Gaps(w, list, w.Places[i], all);") && MethodText(roles, "private static void Gaps(").Contains("FirmOverview.Gaps(")
              && ModSource(@"Tech\Todo\FirmOverview.cs").Contains("internal static List<TeamGap> Gaps(")
              && MethodText(ModSource(@"Tech\Todo\TodoPeople.cs"), "public static void Waits(").Contains("TodoLines.Stand("),
            "roles sources whole team: Missing now reads the Firms table's gaps, and the people rules run at any business");
    }
}
