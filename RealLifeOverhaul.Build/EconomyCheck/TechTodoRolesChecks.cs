using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// Open Roles with nothing picked (Tech/Todo/RolesOverview): who is missing, read off the very rows of the to do list, what waits for an answer with as many people
// as the rows stand for, the order of the team table, and the ad a shortage opens. Run with --tech-todo.
internal static partial class Program
{
    private static void TodoRolesPages()
    {
        RolesMissingSame();
        RolesMissingGrouped();
        RolesMissingUnderWay();
        RolesMissingNone();
        RolesWaitingCounts();
        RolesTeamOrder();
        RolesAdFilled();
        RolesSources();   // TechTodoRolesPageChecks.cs
        RolesColumnsKept();
        RolesTexts();
        TodoRolesWhole();   // TechTodoRolesFixChecks.cs
    }

    private static List<MissingLine> RolesMissingOf(TodoWorld w, TodoList list)
    {
        var lines = new List<MissingLine>();
        RolesOverview.Missing(w, list, lines);
        foreach (MissingLine m in lines)
        {
            OverNote(m.For, false);
            OverNote(m.State, false);
        }
        return lines;
    }

    // A software firm, the sector on: a late contract short of engineers, support short, no tester for its four engineers; three rows that ask for people, none grouped.
    private static TodoWorld RolesShortWorld()
    {
        TodoWorld w = TodoSectorWorld(FirmKind.Software);
        w.Firms.Contracts.Add(TodoWork(7, WorkKind.Website, 400, 0, 200, TodoDay - 2));
        SectorPlace s = w.Places[0].Firm;
        s.Customers = 900;
        s.SupportNeeded = 3;
        s.Team.Support = 1;
        s.Team.Reliability = 1;
        s.Team.Builders = 4;
        s.Team.People = 6;
        s.Crew = new Crew { Engineering = 400, Faults = 300 };
        return w;
    }

    // Every role the rows ask a new ad for, by firm and kind, with the count their buttons say.
    private static SortedSet<string> RolesAsked(TodoList list, out bool sameWords, IStudioFormat fmt)
    {
        var asked = new SortedSet<string>(StringComparer.Ordinal);
        sameWords = true;
        foreach (TechTask t in list.Tasks)
        {
            foreach (TodoPress p in new[] { t.Main, t.Other })
            {
                if (p == null || p.Act != TodoAct.NewAd || p.Short == null)
                {
                    continue;
                }
                asked.Add(p.Short.Place + "|" + p.Short.Role + "|" + p.Short.Count);
                sameWords &= p.Pairs != null && p.Pairs[1] == TodoLines.People(fmt, p.Short.Role, p.Short.Count);
            }
        }
        return asked;
    }

    private static void RolesMissingSame()
    {
        TodoWorld w = RolesShortWorld();
        TodoList list = TodoBuild(w);
        List<MissingLine> lines = RolesMissingOf(w, list);
        SortedSet<string> asked = RolesAsked(list, out bool sameWords, w.Format);
        var shown = new SortedSet<string>(StringComparer.Ordinal);
        foreach (MissingLine m in lines)
        {
            shown.Add(m.Short.Place + "|" + m.Short.Role + "|" + m.Short.Count);
        }
        Check(asked.Count == 3 && asked.SetEquals(shown) && sameWords && lines.Count == 3,
            "roles missing: exactly the roles the rows ask for, with their numbers (" + string.Join(", ", asked) + " / " + string.Join(", ", shown) + ")");
        RoleShort testers = TodoLines.ShortOf(w.Places[0], ShortRole.Testers);
        MissingLine tester = lines.Find(m => m.Short.Role == ShortRole.Testers);
        Check(testers != null && tester != null && tester.Short.Count == testers.Count && testers.Count >= 1 && TodoFind(list, TodoKind.RoleLacking, "Testers")?.Main.Short == testers,
            "roles missing: the testers' count is the list's (" + testers?.Count + ")");
        MissingLine builders = lines.Find(m => m.Short.Role == ShortRole.Builders), support = lines.Find(m => m.Short.Role == ShortRole.Support);
        Check(builders != null && lines[0] == builders && builders.Tone == CellTone.Red && builders.For.Key == "reallife_roles_missing_client" && Array.IndexOf(builders.For.Pairs, "Client 7") > 0
              && Array.IndexOf(builders.For.Pairs, "Todo Ltd") > 0 && builders.Who == TodoLines.People(w.Format, ShortRole.Builders, builders.Short.Count),
            "roles missing: the engineers for the late contract first, in red, with the firm and the client (" + RolesSaid(builders) + ")");
        Check(support != null && tester != null && support.For.Key == "reallife_roles_missing_support" && tester.For.Key == "reallife_roles_missing_testers" && tester.Tone == CellTone.Orange,
            "roles missing: support and testers say what for (" + RolesSaid(support) + " / " + RolesSaid(tester) + ")");
        Check(lines.TrueForAll(m => m.Press.Act == TodoAct.NewAd && m.Press.Short == m.Short && m.Press.Place == "todo" && m.State.Key == "reallife_roles_missing_find"),
            "roles missing: a press opens a new ad for that very shortage");
        w.Places.Add(TodoPlaceIn(w, FirmKind.Software, "b", 16, 2));
        w.Places[1].Firm.Customers = 50;
        w.Places[1].Firm.SupportNeeded = 2;
        lines = RolesMissingOf(w, TodoBuild(w));
        Check(lines.Exists(m => m.Short.Place == "b" && m.Short.Role == ShortRole.Support && Array.IndexOf(m.For.Pairs, "Firm b") > 0),
            "roles missing: every firm's, each named (" + lines.Count + ")");
    }

    private static string RolesSaid(MissingLine m) => m == null ? "none" : m.Who + ", " + TodoPairsOf(m.For) + ", " + TodoPairsOf(m.State) + ", " + m.Tone;

    // Four roles at one firm make one row in the list; Open Roles still names each with its number.
    private static void RolesMissingGrouped()
    {
        TodoWorld w = TodoSectorWorld(FirmKind.Software);
        w.Places[0].Firm.Customers = 1001;
        w.Places[0].Firm.Team.Builders = 4;
        w.Places[0].Firm.Team.Sellers = 0;
        TodoList list = TodoBuild(w);
        List<MissingLine> lines = RolesMissingOf(w, list);
        bool each = lines.Count == w.Places[0].Short.Count;
        foreach (RoleShort r in w.Places[0].Short)
        {
            each &= lines.Exists(m => m.Short == r);
        }
        Check(list.Tasks.Count == 1 && list.Tasks[0].Group && each && lines.Count == 4, "roles missing: a group row hides none of its roles (" + lines.Count + ")");
        TodoFinishAgain(list);
        Check(list.Missing.Count == 4, "roles missing: finishing the list again keeps them");
    }

    private static void TodoFinishAgain(TodoList list) => TodoRules.Finish(list, TodoDay);

    // An ad out or the manager looking: the line stays, says so in the row's words and opens the applicants or the ad, never a second ad.
    private static void RolesMissingUnderWay()
    {
        TodoWorld w = RolesShortWorld();
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.CustomerSuccess, 205, 219));
        TodoList list = TodoBuild(w);
        List<MissingLine> lines = RolesMissingOf(w, list);
        MissingLine support = lines.Find(m => m.Short.Role == ShortRole.Support);
        TechTask row = TodoFind(list, TodoKind.SupportShort);
        Check(lines.Count == 3 && support != null && row != null && lines[2] == support && support.Tone == CellTone.Grey
              && support.Press.Act == TodoAct.Applicants && support.Press.Arg == TodoLines.AdsOnly
              && TodoLine(support.State, "under_ad", "219") && row.Urgency == TodoUrgency.UnderWay && row.Main.Short == support.Short,
            "roles missing: an ad out, last, in the row's words, opening the ad (" + RolesSaid(support) + ")");
        w.Hiring.Applicants.Add(TodoShortApplicant(5, 1, ApplyStage.New));
        support = RolesMissingOf(w, TodoBuild(w)).Find(m => m.Short.Role == ShortRole.Support);
        Check(support != null && support.Press.Act == TodoAct.Applicants && support.Press.Arg == 0 && TodoLine(support.State, "under_ad_one", "219"),
            "roles missing: with an applicant, the applicants");
        w.Places[0].Post = new ManagerPost { Place = "todo", Name = "Anna Reyes", Duties = FirmManagerCatalogue.DutyHire };
        w.Places[0].Post.Ads.Add(1);
        support = RolesMissingOf(w, TodoBuild(w)).Find(m => m.Short.Role == ShortRole.Support);
        Check(support != null && TodoLine(support.State, "under_looks", "Anna Reyes") && support.Press.Act != TodoAct.NewAd,
            "roles missing: the manager looking is said by name (" + RolesSaid(support) + ")");
    }

    private static void RolesMissingNone()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 16, 2);
        Check(TodoBuild(w).Missing.Count == 0, "roles missing: nothing short, nothing listed");
        Profile p = TodoStaff(w, "e1").File;
        p.NoticeEnd = TodoDay + 3;
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 205, 219));
        TodoList list = TodoBuild(w);
        Check(TodoFind(list, TodoKind.Leaving, "e1")?.Urgency == TodoUrgency.UnderWay && list.Missing.Count == 0, "roles missing: replacing somebody who leaves is no role short");
    }

    // Five raises at one firm (one row), a rival's offer, two without a desk and three applicants: each line counts the people.
    private static void RolesWaitingCounts()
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
        o.PoachBy = "Rival Co";
        TodoStaff(w, "s1").NoDesk = true;
        TodoStaff(w, "s2").NoDesk = true;
        TodoList list = TodoBuild(w);
        var lines = new List<WaitLine>();
        RolesOverview.Waiting(list, lines);
        string said = string.Join(", ", lines.ConvertAll(l => l.Key + " " + l.Count));
        Check(lines.Count == 4 && lines[0].Key == "reallife_roles_wait_offers" && lines[0].Count == 1 && lines[1].Key == "reallife_roles_wait_raises" && lines[1].Count == 5
              && lines[2].Key == "reallife_roles_wait_seats" && lines[2].Count == 2 && lines[3].Key == "reallife_roles_wait_applicants" && lines[3].Count == 3,
            "roles waiting: offers 1, raises 5, without a desk 2, applicants 3 (" + said + ")");
        Check(TodoFind(list, TodoKind.Raise, "*")?.Group == true && TodoFind(list, TodoKind.Applicants, "*")?.Group == true,
            "roles waiting: the raises and the applicants are one row each in the list, and count their people here");
        Check(lines.Count == 4 && lines[1].Press.Act == TodoAct.Person && lines[1].Press.Pick == "pro:r4" && lines[0].Press.Pick == "pro:o1" && lines[2].Press.Pick != null
              && lines[3].Press.Act == TodoAct.Applicants && lines[3].Press.Pick == null && lines[3].Press.Arg == 0,
            "roles waiting: a press opens the first of them, the earliest raise, or the applicants (" + said + ")");
        var none = new List<WaitLine>();
        RolesOverview.Waiting(TodoBuild(TodoWorldOf(FirmKind.Consultancy, 16, 2)), none);
        Check(none.Count == 0, "roles waiting: nobody waiting, no line");
    }

    private static void RolesTeamOrder()
    {
        var offer = new Profile { PoachBp = 1000, PoachDay = TodoDay + 4, RaiseAsk = 300, AskEnd = TodoDay + 2 };
        var raise = new Profile { RaiseAsk = 300, AskEnd = TodoDay + 3 };
        Check(RolesOverview.WaitDay(offer, TodoDay, false) == TodoDay + 4 && RolesOverview.WaitDay(raise, TodoDay, false) == TodoDay + 2
              && RolesOverview.WaitDay(new Profile { RaiseAsk = 300 }, TodoDay, false) == RolesOverview.NoDay && RolesOverview.WaitDay(new Profile(), TodoDay, true) == RolesOverview.NoDay
              && RolesOverview.WaitDay(new Profile(), TodoDay, false) == -1,
            "roles order: an offer's last day, a raise's the day before it counts as refused (as the list), a promotion none, nothing -1");
        var days = new List<int> { -1, TodoDay + 5, -1, RolesOverview.NoDay, TodoDay + 1, TodoDay + 5, -1 };
        var order = new List<int>();
        RolesOverview.Order(days, order);
        Check(string.Join(",", order) == "4,1,5,3,0,2,6", "roles order: who waits first, the earliest on top, ties as they came, then the rest (" + string.Join(",", order) + ")");
        RolesOverview.Order(new List<int>(), order);
        Check(order.Count == 0, "roles order: an empty team");
    }

    private static void RolesAdFilled()
    {
        bool clamped = true, someHigher = false;
        foreach (RoleDef r in TalentCatalogue.Roles)
        {
            int level = RolesOverview.AdLevel(r.Id);
            clamped &= level >= r.LeastLevel && level <= r.MostLevel && (r.LeastLevel > TalentCatalogue.Mid ? level == r.LeastLevel : level == TalentCatalogue.Mid);
            someHigher |= r.LeastLevel > TalentCatalogue.Mid;
        }
        Check(clamped && someHigher, "roles ad: the middle level, or the role's lowest where that is higher");
        TodoWorld w = RolesShortWorld();
        TodoList list = TodoBuild(w);
        TechTask late = TodoFind(list, TodoKind.ContractLate, "7");
        RoleShort r7 = late?.Main.Short;
        ViewLine reason = r7 != null ? RolesOverview.Reason(w.Format, w.Firms, r7, "Todo Ltd") : null;
        OverNote(reason, true);
        Check(late != null && r7 != null && late.Main.Act == TodoAct.NewAd && r7.Role == ShortRole.Builders && late.Main.Arg == r7.RoleFor(w.Places[0].File.Kind)
              && RolesLine(reason, "reallife_roles_ad_reason_client", "Todo Ltd", TodoLines.People(w.Format, ShortRole.Builders, r7.Count), "Client 7"),
            "roles ad: the late contract's button carries its shortage, and the ad says it is for the client (" + TodoPairsOf(reason) + ")");
        RoleShort support = TodoFind(list, TodoKind.SupportShort).Main.Short;
        ViewLine plain = RolesOverview.Reason(w.Format, w.Firms, support, "Todo Ltd"), firm = RolesOverview.Reason(w.Format, w.Firms, null, "Todo Ltd");
        var product = new RoleShort { Role = ShortRole.Builders, Count = 1, Place = "todo", Firm = "Todo Ltd", Product = 900 };
        ViewLine made = RolesOverview.Reason(w.Format, w.Firms, product, "Todo Ltd");
        OverNote(plain, true);
        OverNote(firm, true);
        OverNote(made, true);
        Check(support != null && RolesLine(plain, "reallife_roles_ad_reason", "Todo Ltd", TodoLines.People(w.Format, ShortRole.Support, support.Count))
              && RolesLine(firm, "reallife_roles_ad_reason_firm", "Todo Ltd")
              && RolesLine(made, "reallife_roles_ad_reason_product", "Todo Ltd", "reallife_todo_role_builders_one", "Ledgerly"),
            "roles ad: no client, a plain reason; no shortage, the firm alone; a product nobody builds by name");
        TechTask lacking = TodoFind(list, TodoKind.RoleLacking, "Testers");
        Check(lacking.Main.Short != null && lacking.Main.Arg == lacking.Main.Short.RoleFor(w.Places[0].File.Kind)
              && lacking.Main.Short.Count == TodoLines.ShortOf(w.Places[0], ShortRole.Testers).Count,
            "roles ad: the role's row carries the same shortage as the firm's list");
    }
}
