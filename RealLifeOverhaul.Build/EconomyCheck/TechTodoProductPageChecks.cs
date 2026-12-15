using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// A product's first page and its row in the table (Tech/Todo/ProductPage): where it stands, when its next step comes, what it lacks with the button of its task on the
// to do list, and its market. Run with --tech-todo.
internal static partial class Program
{
    private const string ProdKey = "reallife_tech_prod_", ProdStands = "stands", ProdNeeds = "needs";

    private static readonly HashSet<string> ProdKeysSeen = new HashSet<string>(StringComparer.Ordinal), ProdLongKeys = new HashSet<string>(StringComparer.Ordinal);

    private static void TodoProductPages()
    {
        ProdPageOnSale();
        ProdPageBuilding();
        ProdPageMoving();
        ProdPageWithdrawn();
        ProdPageTraining();
        ProdPageNobody();
        ProdPageIdle();
        ProdPageTesters();
        ProdPageMarket();
        ProdPageAgree();     // TechTodoProductAgreeChecks.cs
        ProdPageColumns();   // TechTodoProductTableChecks.cs
        ProdPageCells();
        ProdPageSources();
        ProdPageTexts();
    }

    // A software firm of 16 points a working day from two builders, its product Ledgerly on sale with customers.
    private static TodoWorld ProdWorld(int engineering = 16, int builders = 2)
    {
        TodoWorld w = TodoWorldOf(FirmKind.Software, engineering, builders);
        Product p = w.Firms.Products[0];
        p.Users = 1240;
        w.Places[0].Firm.Customers = 1240;
        return w;
    }

    private static OverPage ProdOf(TodoWorld w, int id = 900, string place = "todo")
    {
        _overList = TodoBuild(w);
        OverPage page = ProductPage.Of(w, _overList, w.At(place), w.Firms.ProductOf(id), "Web app", 120000);
        ProdNote(page.Chip != null ? new ViewLine { Key = page.Chip } : null, false);
        foreach (OverCard card in page.Cards)
        {
            ProdNote(new ViewLine { Key = card.TitleKey }, false);
            Check(card.Parts.Count > 0, "product page: " + card.TitleKey + " is not empty");
            foreach (OverPart part in card.Parts)
            {
                ProdNote(part.LabelKey != null ? new ViewLine { Key = part.LabelKey } : null, false);
                ProdNote(part.Says, part.Kind == OverKind.Line || part.Kind == OverKind.Note);
                Check(part.Value != null || part.Says != null, "product page: " + card.TitleKey + " has no part that says nothing");
            }
        }
        foreach (TodoPress b in new[] { page.Main, page.Other, page.Refuse })
        {
            ProdNote(b != null ? new ViewLine { Key = b.Key, Pairs = b.Pairs } : null, false);
        }
        Check(page.Other != null && page.Other.Act == TodoAct.Open && page.Other.Arg == OverPage.Second && page.Other.Pick == "prod:" + id && page.Other.Key == ProdKey + "settings",
            "product page: the grey button is always Settings");
        Check(page.Refuse == null && (page.Main == null || page.Main.Act != TodoAct.Open), "product page: no red button, and the green one never leads to the page it stands on");
        return page;
    }

    private static void ProdNote(ViewLine l, bool sentence)
    {
        OverNote(l, sentence);
        if (l != null && l.Key.StartsWith(ProdKey, StringComparison.Ordinal))
        {
            ProdKeysSeen.Add(l.Key);
            if (sentence)
            {
                ProdLongKeys.Add(l.Key);
            }
        }
    }

    // The market card's row of features.
    private static OverPart ProdMarket(OverPage page, string key) => page.Cards.Find(c => c.TitleKey == ProdKey + "market")?.Parts.Find(x => x.LabelKey == key);

    private static ProductAhead ProdAhead(TodoWorld w) => w.Places[0].Forecast.Products.Find(a => a.Id == 900);

    private static void ProdPageOnSale()
    {
        TodoWorld w = ProdWorld();
        TodoPlace f = w.Places[0];
        f.Firm.SupportNeeded = 7;
        f.Firm.Team.Support = 4;
        f.Firm.Team.People += 4;
        OverPage p = ProdOf(w);
        ProductAhead a = ProdAhead(w);
        Product m = w.Firms.Products[0];
        Check(p.Title == "Ledgerly" && p.Subtitle == "Web app, Todo Ltd" && p.Chip == "reallife_tech_state_on_sale" && p.ChipTone == CellTone.Green,
            "product page on sale: name, kind with the firm, on sale in green (" + OverTold(p) + ")");
        OverPart next = OverPartOf(p, ProdStands, ProdKey + "next");
        Check(next?.Kind == OverKind.Bar && next?.Share == FirmsRules.Wait(m).Done && OverSays(next, CellTone.Plain, ProdKey + "next_of", "6") && a.Next > TodoDay
            && OverSays(OverPartOf(p, ProdStands, OverExpected), CellTone.Plain, "day " + a.Next), "product page on sale: the bar to feature 6, and its day at today's pace (" + OverTold(p) + ")");
        Check(OverSays(OverPartOf(p, ProdStands, "reallife_tech_col_customers"), CellTone.Plain, "1240") && OverSays(OverPartOf(p, ProdStands, OverKey + "month"), CellTone.Plain, "$1200")
            && OverSays(OverPartOf(p, ProdStands, "reallife_tech_col_quality"), CellTone.Plain, ProdKey + "quality_of", "100%", "0"), "product page on sale: customers, a month, quality and bugs");
        Check(a.PerDay > 0 && OverSays(OverPartOf(p, ProdNeeds, ProdKey + "builders"), CellTone.Plain, ProdKey + "per_day", a.PerDay.ToString()),
            "product page on sale: the builders' points a working day, with no need of their own");
        OverPart support = OverPartOf(p, ProdNeeds, ProdKey + "support");
        TechTask t = TodoFind(_overList, TodoKind.SupportShort);
        Check(support?.Kind == OverKind.Bar && support?.Share == 4000 / 7 && OverSays(support, CellTone.Red, ProdKey + "people_of", "4", "7")
            && OverSays(OverPartOf(p, ProdNeeds, ProdKey + "support_why"), CellTone.Red, ProdKey + "support_why", "reallife_todo_role_support_many")
            && OverPartOf(p, ProdNeeds, ProdKey + "shared") != null && OverPartOf(p, ProdNeeds, OverKey + "covered") == null,
            "product page on sale: support as have of need in red, what the shortage does, for the whole firm (" + OverTold(p) + ")");
        Check(t != null && ProdSameButton(p.Main, t.Main) && p.Main?.Act == TodoAct.NewAd && p.Main?.Arg == TalentCatalogue.CustomerSuccess,
            "product page on sale: the green button finds the support the task asks for");
        Check(p.Cards.Find(c => c.TitleKey == ProdKey + "market") == null && OverPartOf(p, ProdNeeds, ProdKey + "testers") == null,
            "product page on sale: with the sector off no market card and no testers");
        // an ad for support makes it under way: the task's words in grey, and its button
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.CustomerSuccess, 205, 219));
        p = ProdOf(w);
        Check(OverSays(OverPartOf(p, ProdNeeds, "reallife_todo_under_ad"), CellTone.Grey, "reallife_todo_under_ad", "219") && OverPartOf(p, ProdNeeds, ProdKey + "support")?.Tone == CellTone.Grey
            && p.Main?.Act == TodoAct.Applicants, "product page on sale: support under way (" + OverTold(p) + ")");
        w.Hiring.Ads.Clear();
        f.Firm.Team.Support = 7;
        p = ProdOf(w);
        Check(OverPartOf(p, ProdNeeds, ProdKey + "support")?.Tone == CellTone.Green && OverSays(OverPartOf(p, ProdNeeds, OverKey + "covered"), CellTone.Green, OverKey + "covered") && p.Main == null,
            "product page on sale: covered in green, and Settings the only button (" + OverTold(p) + ")");
        m.Features = FirmsCatalogue.FeaturesMost;
        p = ProdOf(w);
        Check(OverSays(OverPartOf(p, ProdStands, ProdKey + "next"), CellTone.Plain, ProdKey + "all_built") && OverPartOf(p, ProdStands, OverExpected) == null
            && OverPartOf(p, ProdNeeds, ProdKey + "builders") == null, "product page on sale: every feature built, nothing to wait for (" + OverTold(p) + ")");
        m.Features = 5;
        m.Bugs = 1000;
        Check(OverPartOf(ProdOf(w), ProdStands, "reallife_tech_col_quality")?.Tone == CellTone.Red, "product page on sale: poor quality in red");
        // the forecast does not know the week yet
        Array.Clear(f.File.Week.Days, 0, 7);
        p = ProdOf(w);
        Check(OverSays(OverPartOf(p, ProdStands, OverExpected), CellTone.Plain, OverKey + "unknown") && OverSays(OverPartOf(p, ProdNeeds, ProdKey + "builders"), CellTone.Plain, OverKey + "unknown")
            && OverPartOf(p, ProdNeeds, OverKey + "covered") == null, "product page unknown: known after the first working day, and not called covered (" + OverTold(p) + ")");
    }

    private static void ProdPageBuilding()
    {
        TodoWorld w = ProdWorld();
        Product m = w.Firms.Products[0];
        m.Stage = 0;
        m.Features = 1;
        m.Users = 0;
        OverPage p = ProdOf(w);
        ProductAhead a = ProdAhead(w);
        OverPart launch = OverPartOf(p, ProdStands, ProdKey + "launch");
        Check(p.Chip == "reallife_tech_state_building" && p.ChipTone == CellTone.Plain && launch?.Kind == OverKind.Bar && launch?.Share == 333
            && OverSays(launch, CellTone.Plain, ProdKey + "feature_of", "2", "3") && OverSays(OverPartOf(p, ProdStands, OverExpected), CellTone.Plain, "day " + a.Launch) && a.Launch > TodoDay,
            "product page building: the bar to the launch, feature 2 of 3, and the day it can launch (" + OverTold(p) + ")");
        Check(OverPartOf(p, ProdStands, "reallife_tech_col_customers") == null && OverPartOf(p, ProdNeeds, ProdKey + "support") == null && p.Main == null,
            "product page building: no customers yet, no support asked of it");
        m.Features = FirmsCatalogue.LaunchFeatures;
        p = ProdOf(w);
        TechTask t = TodoFind(_overList, TodoKind.ReadyToLaunch, "900");
        Check(p.Chip == "reallife_tech_state_ready" && p.ChipTone == CellTone.Green && OverSays(OverPartOf(p, ProdStands, ProdKey + "launch"), CellTone.Green, ProdKey + "now")
            && OverPartOf(p, ProdStands, OverExpected) == null && t != null && p.Main == t.Main && p.Main?.Act == TodoAct.Launch && p.Main?.Pick == "prod:900",
            "product page ready: launch now, with the task's button (" + OverTold(p) + ")");
        // a model the manager launches at the desk has no row, and the page launches it all the same, as its page always did
        w = TodoWorldOf(FirmKind.AiLab, 16, 2);
        w.Firms.Products[0].Stage = 0;
        w.Firms.Products[0].Features = FirmsCatalogue.LaunchFeatures;
        TodoWaits(w, "firm_launch", true, "Anna Reyes");
        p = ProdOf(w);
        Check(TodoFind(_overList, TodoKind.ReadyToLaunch, "900") == null && p.Main != null && p.Main?.Act == TodoAct.Launch && p.Main?.Key == "reallife_tech_button_launch",
            "product page ready: without a row it launches as its page does (" + OverTold(p) + ")");
    }

    private static void ProdPageMoving()
    {
        TodoWorld w = TodoWorldOf(FirmKind.AiLab, 16, 2);
        Product m = w.Firms.Products[0];
        m.Train = 2;
        m.Moving = TodoDay + 5;
        OverPage p = ProdOf(w);
        Check(p.Chip == "reallife_tech_state_relaunch" && OverSays(OverPartOf(p, ProdStands, ProdKey + "moving"), CellTone.Orange, ProdKey + "moving", "day 217"),
            "product page moving: off sale until its day, in orange (" + OverTold(p) + ")");
        m.Moving = TodoDay;
        Check(ProdOf(w).Chip == "reallife_tech_state_on_sale", "product page moving: on sale again on its day");
    }

    private static void ProdPageWithdrawn()
    {
        TodoWorld w = ProdWorld();
        w.Firms.Products[0].Stage = 2;
        OverPage p = ProdOf(w);
        Check(p.Chip == "reallife_tech_state_withdrawn" && p.ChipTone == CellTone.Plain && p.Cards.Count == 1 && OverPartOf(p, ProdStands, ProdKey + "withdrawn") != null && p.Main == null,
            "product page withdrawn: one line, and Settings where it can be forgotten (" + OverTold(p) + ")");
        Check(ProdOf(w, 900, "gone").Cards.Count == 1, "product page: a product whose firm is not among the firms says what its record says");
    }

    // A model whose work for its next generation is in: it waits for training, or with training off never moves.
    private static void ProdPageTraining()
    {
        TodoWorld w = TodoWorldOf(FirmKind.AiLab, 16, 2);
        Product m = w.Firms.Products[0];
        m.Progress = FirmsRules.FeatureCost(m.Features);
        m.Train = 2;
        FeatureWait wait = FirmsRules.Wait(m);
        OverPage p = ProdOf(w);
        Check(wait.Trains && wait.Days > 0 && OverSays(OverPartOf(p, ProdStands, ProdKey + "trains"), CellTone.Plain, ProdKey + "trains", wait.Days.ToString())
            && OverPartOf(p, ProdStands, OverExpected)?.Tone == CellTone.Plain, "product page training: the model says it waits for its training (" + OverTold(p) + ")");
        m.Train = 0;
        p = ProdOf(w);
        Check(OverSays(OverPartOf(p, ProdStands, ProdKey + "train_off"), CellTone.Orange, ProdKey + "train_off") && OverPartOf(p, ProdStands, ProdKey + "trains") == null
            && OverSays(OverPartOf(p, ProdStands, OverExpected), CellTone.Orange, OverKey + "never"), "product page training off: it will not move (" + OverTold(p) + ")");
        m.Progress = 0;
        p = ProdOf(w);
        Check(OverPartOf(p, ProdStands, ProdKey + "train_off") != null, "product page training off: said before the work is in too");
    }

    private static void ProdPageNobody()
    {
        TodoWorld w = ProdWorld();
        TodoPlace f = w.Places[0];
        f.Firm.Team = new SectorTeam { People = 3, Support = 3 };
        OverPage p = ProdOf(w);
        TechTask t = TodoFind(_overList, TodoKind.RoleLacking, "Builders");
        Check(t != null && OverSays(OverPartOf(p, ProdNeeds, ProdKey + "builders"), CellTone.Orange, ProdKey + "per_day", "0")
            && OverSays(OverPartOf(p, ProdNeeds, ProdKey + "nobody"), CellTone.Orange, ProdKey + "nobody") && ProdSameButton(p.Main, t.Main) && p.Main?.Act == TodoAct.NewAd
            && OverSays(OverPartOf(p, ProdStands, OverExpected), CellTone.Orange, OverKey + "never"), "product page nobody: nobody builds it, and the task's ad (" + OverTold(p) + ")");
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 205, 219));
        p = ProdOf(w);
        Check(OverSays(OverPartOf(p, ProdNeeds, "reallife_todo_under_ad"), CellTone.Grey, "reallife_todo_under_ad", "219") && OverPartOf(p, ProdNeeds, ProdKey + "nobody") == null
            && p.Main?.Act == TodoAct.Applicants, "product page nobody: under way in the task's words (" + OverTold(p) + ")");
        // builders there, but a contract takes every point: no builder is invented, the page says why it gets none
        w = ProdWorld();
        w.Firms.Contracts.Add(TodoWork(7, WorkKind.Integration, 100000, 0, 200, 500));
        p = ProdOf(w);
        Check(OverPartOf(p, ProdNeeds, ProdKey + "nobody") == null && OverSays(OverPartOf(p, ProdNeeds, ProdKey + "builders"), CellTone.Plain, ProdKey + "per_day", "0")
            && OverPartOf(p, ProdNeeds, ProdKey + "first") != null && OverPartOf(p, ProdNeeds, OverKey + "covered") != null && p.Main == null,
            "product page busy: contracts first, which is no shortage of the product's, whatever the contract lacks (" + OverTold(p) + ")");
        w = ProdWorld();
        w.Firms.Products.Add(new Product { Id = 901, Place = "todo", Name = "Other", Stage = 1, Features = 5 });
        w.Firms.Products[0].Share = 0;
        Check(OverPartOf(ProdOf(w), ProdNeeds, ProdKey + "share_none") != null, "product page: a share of nothing gets nothing");
        // built, but too slowly for the days the forecast looks at: the page says why there is no day
        w = ProdWorld(1, 1);
        w.Firms.Products[0].Features = 20;
        p = ProdOf(w);
        Check(ProdAhead(w).Next == -1 && ProdAhead(w).PerDay > 0 && OverSays(OverPartOf(p, ProdStands, OverExpected), CellTone.Orange, OverKey + "never")
            && OverSays(OverPartOf(p, ProdStands, ProdKey + "slow"), CellTone.Plain, ProdKey + "slow", "180"), "product page slow: more than the days looked at (" + OverTold(p) + ")");
    }

    private static void ProdPageIdle()
    {
        const string why = "Closed: no internet plan.";
        TodoWorld w = ProdWorld();
        w.Places[0].Firm.Idle = (int)Idle.NetNone;
        w.Places[0].Firm.IdleWords = why;
        OverPage p = ProdOf(w);
        Check(OverSays(OverPartOf(p, ProdNeeds, "reallife_todo_about_idle"), CellTone.Red, "reallife_todo_about_idle", why) && OverPartOf(p, ProdNeeds, ProdKey + "builders") == null
            && OverSays(OverPartOf(p, ProdStands, OverExpected), CellTone.Orange, OverKey + "never") && p.Main == TodoFind(_overList, TodoKind.NobodyCanWork).Main
            && p.Main?.Act == TodoAct.Internet, "product page idle: the reason, no day, and the firm's button (" + OverTold(p) + ")");
    }

    // With the sector on: testers against what the builders' bugs need, short with the list's row or by the numbers alone.
    private static void ProdPageTesters()
    {
        TodoWorld w = ProdWorld();
        w.Sector = new SectorFile();
        TodoPlace f = w.Places[0];
        f.Firm.Team = new SectorTeam { People = 6, Builders = 4, Support = 2, Reliability = 1, Sellers = 1 };
        f.Firm.Crew = new Crew { Engineering = 400, Testing = 0, Faults = 300 };
        TesterNeed n = TeamNeedRules.Testers(f.Firm.Crew, f.Firm.Team, f.Firm.Focus);
        OverPage p = ProdOf(w);
        TechTask t = TodoFind(_overList, TodoKind.RoleLacking, "Testers");
        OverPart bar = OverPartOf(p, ProdNeeds, ProdKey + "testers");
        Check(n.Points > 0 && n.People > 1 && t != null && bar?.Kind == OverKind.Bar && bar?.Share == 0 && OverSays(bar, CellTone.Orange, ProdKey + "people_of", "0", n.People.ToString())
            && OverSays(OverPartOf(p, ProdNeeds, ProdKey + "testers_why"), CellTone.Orange, ProdKey + "testers_why") && ProdSameButton(p.Main, t.Main) && p.Main?.Arg == TalentCatalogue.QaTester,
            "product page testers: none of so many, with the list's ad (" + OverTold(p) + ")");
        f.Firm.Team.Testers = 1;
        p = ProdOf(w);
        Check(TodoFind(_overList, TodoKind.RoleLacking, "Testers") == null && OverPartOf(p, ProdNeeds, ProdKey + "testers")?.Tone == CellTone.Orange
            && OverPartOf(p, ProdNeeds, ProdKey + "testers_why") != null && p.Main?.Act == TodoAct.NewAd && p.Main?.Arg == TalentCatalogue.QaTester,
            "product page testers: short by the numbers without a row of the list, and the page's own ad (" + OverTold(p) + ")");
        f.Firm.Team.Testers = 50;
        f.Firm.Crew.Testing = 50 * FirmsCatalogue.PointsPerDay;
        p = ProdOf(w);
        Check(OverPartOf(p, ProdNeeds, ProdKey + "testers")?.Tone == CellTone.Green && OverPartOf(p, ProdNeeds, OverKey + "covered") != null,
            "product page testers: covered in green (" + OverTold(p) + ")");
    }

    private static void ProdPageMarket()
    {
        TodoWorld w = ProdWorld();
        w.Sector = new SectorFile();
        int market = SectorRules.MarketOf(w.Firms.Products[0]);
        OverPage p = ProdOf(w);
        Check(OverSays(ProdMarket(p, "reallife_tech_col_features"), CellTone.Plain, ProdKey + "no_rivals", "5"), "product page market: no rival yet (" + OverTold(p) + ")");
        w.Sector.Rivals.Add(new RivalProduct { Market = market, Features = 8 });
        w.Sector.Rivals.Add(new RivalProduct { Market = market, Features = 5 });
        w.Sector.Rivals.Add(new RivalProduct { Market = market + 1, Features = 30 });
        p = ProdOf(w);
        Check(OverSays(ProdMarket(p, "reallife_tech_col_features"), CellTone.Orange, ProdKey + "rivals", "5", "7") && p.Cards.Find(c => c.TitleKey == ProdKey + "market")?.Parts.Count == 1,
            "product page market: features against the rivals' average of its market, one line (" + OverTold(p) + ")");
        w.Firms.Products[0].Features = 7;
        Check(ProdMarket(ProdOf(w), "reallife_tech_col_features")?.Tone == CellTone.Plain, "product page market: level with them is plain");
    }
}
