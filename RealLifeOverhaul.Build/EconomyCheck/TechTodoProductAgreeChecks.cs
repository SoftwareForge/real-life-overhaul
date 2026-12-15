using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// The product page, its green button, its row in the table and the list's row say the same of what a firm lacks: how many testers, which shortage the button
// answers first, and support on every live product. Run with --tech-todo.
internal static partial class Program
{
    // The check words with the count kept: "reallife_todo_role_testers_many:3", where the plain words drop it.
    private sealed class CountWords : IStudioFormat
    {
        private readonly TodoWords _words = new TodoWords();

        public string Money(long cents) => _words.Money(cents);

        public string Whole(long n) => _words.Whole(n);

        public string Mille(int thousandths) => _words.Mille(thousandths);

        public string Day(int day) => _words.Day(day);

        public string Text(string key) => _words.Text(key) + (key.EndsWith("_many", StringComparison.Ordinal) ? ":{count}" : string.Empty);
    }

    private static void ProdPageAgree()
    {
        ProdAgreeNoTesters();
        ProdAgreeFullCrew();
        ProdAgreeFewTesters();
        ProdAgreeShortFirst();
        ProdAgreeBuildingSupport();
    }

    // Two buttons that do the same: same words, same act on the same thing.
    private static bool ProdSameButton(TodoPress a, TodoPress b) => a != null && b != null && a.Key == b.Key && a.Act == b.Act && a.Arg == b.Arg && a.Tab == b.Tab
        && a.Place == b.Place && a.Pick == b.Pick && string.Join("|", a.Pairs ?? new string[0]) == string.Join("|", b.Pairs ?? new string[0]);

    // Who a line or a button names.
    private static string ProdWho(string[] pairs)
    {
        int at = pairs != null ? Array.IndexOf(pairs, "who") : -1;
        return at >= 0 && at + 1 < pairs.Length ? pairs[at + 1] : null;
    }

    private static string ProdWho(ViewLine l) => ProdWho(l?.Pairs);

    private static string ProdPeople(ShortRole role, long count) => "reallife_todo_role_" + role.ToString().ToLowerInvariant() + (count == 1 ? "_one" : "_many:" + count);

    // The sector on, four builders whose bugs need testers, so many testers there.
    private static TodoWorld ProdTesterWorld(int testers)
    {
        TodoWorld w = ProdWorld();
        w.Sector = new SectorFile();
        w.Format = new CountWords();
        TodoPlace f = w.Places[0];
        f.Firm.Team = new SectorTeam { People = 6 + testers, Builders = 4, Support = 2, Reliability = 1, Sellers = 1, Testers = testers };
        f.Firm.Crew = new Crew { Engineering = 400, Testing = testers * FirmsCatalogue.PointsPerDay, Faults = 300 };
        return w;
    }

    private static TesterNeed ProdTesterNeed(TodoWorld w) => TeamNeedRules.Testers(w.Places[0].Firm.Crew, w.Places[0].Firm.Team, w.Places[0].Firm.Focus);

    // No tester at all: the list has its row, and the page's line, its button, the table and the row all ask for the same number.
    private static void ProdAgreeNoTesters()
    {
        TodoWorld w = ProdTesterWorld(0);
        TesterNeed n = ProdTesterNeed(w);
        OverPage p = ProdOf(w);
        TechTask t = TodoFind(_overList, TodoKind.RoleLacking, "Testers");
        string want = ProdPeople(ShortRole.Testers, n.More), line = ProdWho(OverPartOf(p, ProdNeeds, ProdKey + "testers_why")?.Says), button = ProdWho(p.Main?.Pairs);
        string task = ProdWho(t?.What), cell = ProdCells(w).TextAt(5);
        Check(n.More > 1 && line == want && button == want && task == want && cell == want && ProdSameButton(p.Main, t?.Main) && p.Main?.Arg == TalentCatalogue.QaTester,
            "product agree no testers: page, button, table and list ask for " + n.More + " (" + line + ", " + button + ", " + cell + ", " + task + ")");
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.QaTester, 205, 219));
        p = ProdOf(w);
        t = TodoFind(_overList, TodoKind.RoleLacking, "Testers");
        Check(t?.Urgency == TodoUrgency.UnderWay && ProdSameButton(p.Main, t?.Main) && OverPartOf(p, ProdNeeds, ProdKey + "testers")?.Tone == CellTone.Grey,
            "product agree no testers: an ad for them makes it under way, with the task's button (" + OverTold(p) + ")");
    }

    // The list counts testers from the crew of a whole working day, as the page does, not from yesterday's hours; the director hands it that crew.
    private static void ProdAgreeFullCrew()
    {
        TodoWorld w = ProdTesterWorld(0);
        TesterNeed n = ProdTesterNeed(w);
        TodoBuild(w);
        TodoPlace f = w.Places[0];
        Crew full = f.Firm.Crew;
        f.Firm.Crew = new Crew();   // nobody worked yesterday
        var day = new List<RoleShort>();
        var yesterday = new List<RoleShort>();
        TechShort.Of(f.Firm, true, f.Forecast, w.Hiring, null, false, w.Day, day, full);
        TechShort.Of(f.Firm, true, f.Forecast, w.Hiring, null, false, w.Day, yesterday);
        RoleShort a = day.Find(r => r.Role == ShortRole.Testers), b = yesterday.Find(r => r.Role == ShortRole.Testers);
        Check(n.More > 1 && a?.Count == n.More && b?.Count == 1, "product agree: the list's testers come from a whole day's crew, at least one (" + a?.Count + ", " + b?.Count + ")");
        Check(ModSource(@"Tech\TechDirector.TodoRead.cs").Contains("day, p.Short, p.Ask.Crew);"), "product agree: the director hands the list the forecast's crew");
    }

    // One tester of too few: no row of the list (it keeps to none at all), but the page says so and finds the rest with its own button.
    private static void ProdAgreeFewTesters()
    {
        TodoWorld w = ProdTesterWorld(1);
        TesterNeed n = ProdTesterNeed(w);
        OverPage p = ProdOf(w);
        string want = ProdPeople(ShortRole.Testers, n.More);
        Check(n.More >= 1 && TodoFind(_overList, TodoKind.RoleLacking, "Testers") == null && OverPartOf(p, ProdNeeds, ProdKey + "testers")?.Tone == CellTone.Orange
            && ProdWho(OverPartOf(p, ProdNeeds, ProdKey + "testers_why")?.Says) == want && p.Main?.Act == TodoAct.NewAd && p.Main?.Arg == TalentCatalogue.QaTester
            && p.Main?.Tab == TodoRules.TabRoles && ProdWho(p.Main?.Pairs) == want && ProdCells(w).TextAt(5) == want,
            "product agree few testers: the page's own ad for the " + n.More + " it lacks (" + OverTold(p) + ")");
    }

    // Support has an ad running and nobody builds: the button answers the shortage nobody is doing anything about, the builders.
    private static void ProdAgreeShortFirst()
    {
        TodoWorld w = ProdWorld();
        w.Format = new CountWords();
        TodoPlace f = w.Places[0];
        f.Firm.Team = new SectorTeam { People = 3, Support = 3 };
        f.Firm.SupportNeeded = 7;
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.CustomerSuccess, 205, 219));
        OverPage p = ProdOf(w);
        TechTask builders = TodoFind(_overList, TodoKind.RoleLacking, "Builders"), support = TodoFind(_overList, TodoKind.SupportShort);
        Check(support?.Urgency == TodoUrgency.UnderWay && builders != null && OverPartOf(p, ProdNeeds, ProdKey + "nobody") != null && OverPartOf(p, ProdNeeds, "reallife_todo_under_ad") != null
            && p.Main?.Act == TodoAct.NewAd && p.Main?.Arg == TechShort.BuilderRole((int)FirmKind.Software) && ProdSameButton(p.Main, builders?.Main)
            && ProdCells(w).TextAt(5) == ProdWho(p.Main?.Pairs), "product agree: support under way, the button finds the builders nobody looks for (" + OverTold(p) + ")");
    }

    // A product still being built at a firm short of support: the firm's support shows on it as on one on sale, and it is not covered.
    private static void ProdAgreeBuildingSupport()
    {
        TodoWorld w = ProdWorld();
        w.Format = new CountWords();
        Product m = w.Firms.Products[0];
        m.Stage = 0;
        m.Features = 1;
        m.Users = 0;
        TodoPlace f = w.Places[0];
        f.Firm.SupportNeeded = 7;
        f.Firm.Team.Support = 4;
        f.Firm.Team.People += 4;
        OverPage p = ProdOf(w);
        TechTask t = TodoFind(_overList, TodoKind.SupportShort);
        string want = ProdPeople(ShortRole.Support, TeamNeedRules.Support(7, 4).More);
        TableRow row = ProdCells(w);
        Check(t != null && OverSays(OverPartOf(p, ProdNeeds, ProdKey + "support"), CellTone.Red, ProdKey + "people_of", "4", "7")
            && ProdWho(OverPartOf(p, ProdNeeds, ProdKey + "support_why")?.Says) == want && OverPartOf(p, ProdNeeds, OverKey + "covered") == null
            && ProdSameButton(p.Main, t.Main) && ProdWho(p.Main?.Pairs) == want && OverCell(row, 5, want, CellTone.Red),
            "product agree building: short of support, not covered, and the table says so (" + OverTold(p) + " / " + row.TextAt(5) + ")");
    }
}
