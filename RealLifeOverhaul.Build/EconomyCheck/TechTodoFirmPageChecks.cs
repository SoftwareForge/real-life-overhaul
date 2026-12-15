using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// A firm's first page (Tech/Todo/FirmOverview, FirmToday): its tasks as the to do list has them, its team on a usual working day, where a day's work goes, and the
// sentence on the one team. The table, the agreement with the other pages, the sources and the texts are in TechTodoFirmTableChecks. Run with --tech-todo.
internal static partial class Program
{
    private const string FirmKey = "reallife_tech_fpage_", FirmContracts = "reallife_tech_col_contracts", FirmProducts = "reallife_tech_col_products";

    private static readonly HashSet<string> FirmKeysSeen = new HashSet<string>(StringComparer.Ordinal), FirmLongKeys = new HashSet<string>(StringComparer.Ordinal);

    private static void TodoFirmPages()
    {
        FirmPageTasks();
        FirmPageRoles();
        FirmPageGoes();
        FirmPageNew();
        FirmPageFine();
        FirmPageOwner();
        FirmPageUnknown();
        FirmPageShort();
        FirmPageWeekend();
        FirmPageAgree();     // TechTodoFirmTableChecks.cs
        FirmPageState();     // TechTodoFirmStateChecks.cs
        FirmPageGaps();
        FirmPageOthers();
        FirmPageColumns();
        FirmPageCells();
        FirmPageSources();
        FirmPageTexts();
    }

    private static OverPage FirmOf(TodoWorld w, string place = "todo")
    {
        _overList = TodoBuild(w);
        OverPage page = FirmOverview.Of(w, _overList, place, w.At(place)?.Name ?? "Gone Ltd", "Software firm");
        FirmNote(page.Chip != null ? new ViewLine { Key = page.Chip } : null, false);
        foreach (OverCard card in page.Cards)
        {
            FirmNote(new ViewLine { Key = card.TitleKey }, false);
            Check(card.Parts.Count > 0, "firm page: " + card.TitleKey + " is not empty");
            foreach (OverPart part in card.Parts)
            {
                FirmNote(part.LabelKey != null ? new ViewLine { Key = part.LabelKey } : null, false);
                FirmNote(part.Says, part.Kind == OverKind.Line || part.Kind == OverKind.Note);
                Check(part.Value != null || part.Says != null, "firm page: " + card.TitleKey + " has no part that says nothing");
                TechTask t = part.Task != null ? _overList.Find(part.Task) : null;
                if (t != null)
                {
                    TodoNote(TodoRules.When(t, w.Day), false);   // the words the entry asked for
                }
            }
        }
        int more = FirmOverview.TaskCount(_overList, place) - FirmOverview.MostTasks;
        FirmNote(more > 1 ? new ViewLine { Key = FirmKey + "more_many", Pairs = new[] { "count", more.ToString() } } : more == 1 ? new ViewLine { Key = FirmKey + "more_one" } : null, false);
        Check(page.Other != null && page.Other.Act == TodoAct.Open && page.Other.Arg == OverPage.Second && page.Other.Tab == TodoRules.TabFirms && page.Other.Pick == "firm:" + place
              && page.Other.Key == OverKey + "details", "firm page: the grey button is always Details");
        Check(page.Refuse == null && (page.Main == null || !(page.Main.Act == TodoAct.Open && page.Main.Tab == TodoRules.TabFirms)),
            "firm page: no red button, and the green one never leads to the page it stands on");
        return page;
    }

    private static void FirmNote(ViewLine l, bool sentence)
    {
        OverNote(l, sentence);
        if (l != null && l.Key.StartsWith(FirmKey, StringComparison.Ordinal))
        {
            FirmKeysSeen.Add(l.Key);
            if (sentence)
            {
                FirmLongKeys.Add(l.Key);
            }
        }
    }

    private static OverCard FirmCard(OverPage page, string card) => page.Cards.Find(c => c.TitleKey == FirmKey + card);

    // A card's row or bar by its label, its line or note by what it says.
    private static OverPart FirmPart(OverPage page, string card, string key) =>
        FirmCard(page, card)?.Parts.Find(p => p.Kind == OverKind.Row || p.Kind == OverKind.Bar ? p.LabelKey == key : p.Says?.Key == key);

    private static int FirmLines(OverPage page, string card) => FirmCard(page, card)?.Parts.FindAll(p => p.Kind == OverKind.Line).Count ?? 0;

    // A world of one firm with so many builders and designers on a usual week of these points, the owner's beside.
    private static TodoWorld FirmWorld(FirmKind kind, int engineering, int builders, int design = 0, int designers = 0, int own = 0)
    {
        TodoWorld w = TodoWorldOf(kind, engineering, builders);
        TodoPlace p = w.Places[0];
        for (int d = 1; d <= 5; d++)
        {
            p.File.Week.Saw(d, new Crew { Engineering = engineering, Design = design }, builders, designers, new Crew { Engineering = own });
        }
        p.Firm.Team = new SectorTeam { People = builders + designers, Builders = builders, Designers = designers };
        return w;
    }

    private static void FirmPageTasks()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1);
        w.Format = new CountWords();
        for (int i = 0; i < 6; i++)
        {
            w.Firms.Contracts.Add(TodoWork(30 + i, WorkKind.Integration, 240, 100, 190, 205 + i));   // six late, and the engineers they lack
        }
        TodoPlaceIn(w, FirmKind.Consultancy, "other", 9, 1);
        Contract away = TodoWork(50, WorkKind.Integration, 240, 100, 190, 204);
        away.Place = "other";
        w.Firms.Contracts.Add(away);
        OverPage p = FirmOf(w);
        List<TechTask> own = _overList.Tasks.FindAll(t => t.Place == "todo");
        OverCard card = FirmCard(p, "todo");
        Check(own.Count == 7 && card != null && card.Parts.Count == 6, "firm page tasks: seven rows of the firm, five shown and one more entry (" + TodoIds(_overList) + ")");
        bool same = card != null && card.Parts.Count == 6;
        for (int i = 0; same && i < 5; i++)
        {
            OverPart e = card.Parts[i];
            TableRow row = new TableRow().Reset(own[i].Id);
            TodoColumns.Write(row, own[i], w.Day, l => StudioViews.Cell(w.Format, l.Key, l.Pairs ?? new string[0]));
            same = e.Kind == OverKind.Entry && e.Task == own[i].Id && e.Press == null && e.Label == row.TextAt(0) && e.Value == row.TextAt(2) && e.Says == own[i].How
                && (byte)e.Tone == row.ToneAt(2) && _overList.Find(e.Task) != null;
        }
        Check(same, "firm page tasks: the first five in the list's order, in the To do tab's words, each pressed opening its row there");
        OverPart more = card?.Parts[card.Parts.Count - 1];
        Check(more != null && more.Task == null && more.Press?.Act == TodoAct.Open && more.Press.Tab == TodoRules.TabTodo && more.Press.Pick == null
            && more.Label == FirmKey + "more_many:2" && more.Says?.Key == FirmKey + "more_how", "firm page tasks: two more, the entry leads to the To do tab (" + more?.Label + ")");
        Check(card != null && !card.Parts.Exists(x => x.Task != null && _overList.Find(x.Task).Place != "todo") && _overList.Tasks.Exists(t => t.Place == "other"),
            "firm page tasks: another firm's row is not among them");
        Check(p.Main != null && p.Main == own[0].Main, "firm page tasks: the green button is the first row's, the most urgent step");
        Check(FirmCells(w).TextAt(3) == "7" && FirmCells(w).KeyAt(3) == 7, "firm page tasks: the table counts the same seven rows");
        w.Firms.Contracts.RemoveAt(0);
        card = FirmCard(FirmOf(w), "todo");
        Check(card?.Parts.Count == 6 && card.Parts[5].Label == FirmKey + "more_one", "firm page tasks: one more, in the singular");
        w.Firms.Contracts.RemoveAt(0);
        card = FirmCard(FirmOf(w), "todo");
        Check(card?.Parts.Count == 5 && card.Parts.TrueForAll(x => x.Task != null), "firm page tasks: five, and no entry for more");
    }

    // Only the roles the firm's work uses: engineers build and do all but branding, designers do branding and help with websites.
    private static void FirmPageRoles()
    {
        OverPage p = FirmOf(FirmWorld(FirmKind.Software, 16, 2));
        Check(OverSays(FirmPart(p, "team", FirmKey + "engineers"), CellTone.Plain, FirmKey + "crew_many", "2", "16")
            && OverSays(FirmPart(p, "team", FirmKey + "designers"), CellTone.Plain, FirmKey + "nobody"),
            "firm page roles: a software firm builds and makes websites, so engineers and designers (" + OverTold(p) + ")");
        Check(FirmPart(p, "team", "reallife_tech_prod_support") == null && FirmPart(p, "team", "reallife_tech_prod_testers") == null && FirmPart(p, "team", "reallife_tech_work_you") == null,
            "firm page roles: no support without customers, no testers with the sector off, no owner who does not work");
        p = FirmOf(FirmWorld(FirmKind.Games, 8, 1));
        Check(OverSays(FirmPart(p, "team", FirmKey + "engineers"), CellTone.Plain, FirmKey + "crew_one", "8") && FirmPart(p, "team", FirmKey + "designers") == null,
            "firm page roles: a games studio has engineers and no designers' row, one in the singular (" + OverTold(p) + ")");
        p = FirmOf(FirmWorld(FirmKind.Design, 0, 0, 24, 3));
        Check(OverSays(FirmPart(p, "team", FirmKey + "designers"), CellTone.Plain, FirmKey + "crew_many", "3", "24") && FirmPart(p, "team", FirmKey + "engineers") == null,
            "firm page roles: a design firm has designers alone (" + OverTold(p) + ")");
        p = FirmOf(FirmWorld(FirmKind.Security, 16, 2));
        Check(FirmPart(p, "team", FirmKey + "engineers") != null && FirmPart(p, "team", FirmKey + "designers") == null, "firm page roles: a security firm has engineers alone");
        TodoWorld w = ProdTesterWorld(0);
        p = FirmOf(w);
        Check(FirmPart(p, "team", "reallife_tech_prod_testers") != null, "firm page roles: with the sector on a firm that makes products has its testers (" + OverTold(p) + ")");
        w = FirmWorld(FirmKind.Design, 0, 0, 24, 3);
        w.Sector = new SectorFile();
        Check(FirmPart(FirmOf(w), "team", "reallife_tech_prod_testers") == null, "firm page roles: a design firm makes nothing that needs testers");
    }

    // A managed service, two products and designers: the day's parts add up to the day, and agree with the forecast on a steady week.
    private static void FirmPageGoes()
    {
        TodoWorld w = FirmWorld(FirmKind.Consultancy, 60, 3, 20, 2);
        w.Firms.Contracts.Add(TodoService(600));
        Contract second = TodoService(600);
        second.Id = 9;
        w.Firms.Contracts.Add(second);
        w.Firms.Products.Add(new Product { Id = 901, Place = "todo", Name = "Tally", Stage = 1, Features = 5, Kind = (int)ProductKind.Saas, Share = 50 });
        OverPage p = FirmOf(w);
        TodoPlace f = w.Places[0];
        DayGoes g = FirmToday.Of(f.Ask, true, true);
        Check(g.Found && g.Worked == TodoDay && g.Total == 80 && g.Contracts + g.Products + g.Left == g.Total,
            "firm page goes: contracts, products and what is left add up to the usual day (" + g.Contracts + "+" + g.Products + "+" + g.Left + " of " + g.Total + ")");
        int perDay = 0;
        foreach (ProductAhead a in f.Forecast.Products)
        {
            perDay += a.PerDay;
        }
        int services = f.Forecast.Of(8).PerDay + f.Forecast.Of(9).PerDay;
        Check(g.Contracts == 2 * FirmsCatalogue.ManagedPoints && g.Contracts == services && g.Products == perDay && g.Products > 0 && g.LeftDesign == 20 && g.Contracted == 2,
            "firm page goes: on a steady week the forecast's points a day are the same (" + g.Contracts + "/" + services + ", " + g.Products + "/" + perDay + ")");
        Check(OverSays(FirmPart(p, "goes", FirmContracts), CellTone.Plain, FirmKey + "contracts_many", g.Contracts.ToString(), "2")
            && OverSays(FirmPart(p, "goes", FirmProducts), CellTone.Plain, FirmKey + "products_many", g.Products.ToString(), "2")
            && OverSays(FirmPart(p, "goes", FirmKey + "left"), CellTone.Plain, OverKey + "points", g.Left.ToString()), "firm page goes: the three rows (" + OverTold(p) + ")");
        Check(FirmPart(p, "goes", FirmKey + "design_appeal") != null && FirmPart(p, "goes", FirmKey + "one_team")?.Kind == OverKind.Note && FirmPart(p, "goes", FirmKey + "next_day") == null,
            "firm page goes: designers' points left say what they still do; the sentence on the one team, small");
        Check(OverSays(FirmPart(p, "team", FirmKey + "engineers"), CellTone.Plain, FirmKey + "crew_many", "3", "60")
            && OverSays(FirmPart(p, "team", FirmKey + "designers"), CellTone.Plain, FirmKey + "crew_many", "2", "20"), "firm page goes: the team's points are the day's");
        Check(OverSays(FirmPart(p, "firm", "reallife_tech_col_recurring"), CellTone.Plain, w.Format.Money(FirmsRules.Arr(w.Firms, "todo") / 12))
            && OverSays(FirmPart(p, "firm", "reallife_tech_col_reputation"), CellTone.Plain, "50%"), "firm page goes: recurring revenue and reputation moved here from the table");
        w.Firms.Products.Clear();
        g = FirmToday.Of(w.Places[0].Ask, true, true);
        Check(g.Products == 0 && g.LeftEngineering == 56 && g.Contracts + g.Left == 80, "firm page goes: with no product the builders' rest is left over");
        w.Firms.Contracts.RemoveAt(1);
        Check(OverSays(FirmPart(FirmOf(w), "goes", FirmContracts), CellTone.Plain, FirmKey + "contracts_one", "2"), "firm page goes: one contract in the singular");
        w.Places[0].Firm.Idle = (int)Idle.Shut;
        p = FirmOf(w);
        Check(OverSays(FirmPart(p, "goes", "reallife_todo_about_idle"), CellTone.Red, "reallife_todo_about_idle", "Closed.") && FirmPart(p, "goes", FirmKey + "left") == null
            && FirmPart(p, "goes", FirmKey + "one_team") != null, "firm page goes: nobody can work, so the reason and no figures");
    }

    // A new firm with nobody: the list's first step, no word of fine, nobody in the team, no zeros for a day not known.
    private static void FirmPageNew()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Software, 0, 0);
        Array.Clear(w.Places[0].File.Week.Days, 0, 7);
        w.Places[0].Firm.Team = new SectorTeam();
        w.Firms.Products.Clear();
        OverPage p = FirmOf(w);
        TechTask first = _overList.Tasks.Find(t => t.Place == "todo");
        Check(first != null && first.Kind == TodoKind.RoleLacking && p.Main == first.Main && p.Main.Act == TodoAct.NewAd && p.Main.Arg == TalentCatalogue.SoftwareEngineer,
            "firm page new: the first step is the list's, find the first engineer (" + OverTold(p) + ")");
        Check(p.Chip == "reallife_tech_tab_todo" && p.ChipTone == CellTone.Plain, "firm page new: not called fine");
        Check(OverSays(FirmPart(p, "team", FirmKey + "engineers"), CellTone.Plain, FirmKey + "nobody") && OverSays(FirmPart(p, "team", FirmKey + "designers"), CellTone.Plain, FirmKey + "nobody")
            && OverSays(FirmPart(p, "team", FirmKey + "short_one"), CellTone.Orange, FirmKey + "short_one", "reallife_todo_role_builders_one") && FirmLines(p, "team") == 1,
            "firm page new: nobody, and short only of what the list says (" + OverTold(p) + ")");
        Check(FirmPart(p, "goes", OverKey + "unknown") != null && FirmPart(p, "goes", FirmContracts) == null && FirmPart(p, "goes", FirmKey + "left") == null,
            "firm page new: the day is not known yet, and no zeros pretend it is");
        w.Places[0].Firm.Idle = (int)Idle.NoStaff;   // as the game reads a firm nobody works at
        p = FirmOf(w);
        Check(FirmPart(p, "goes", "reallife_todo_about_idle")?.Tone == CellTone.Red && FirmPart(p, "goes", FirmContracts) == null && p.Main?.Act == TodoAct.NewAd && FirmLines(p, "team") == 1,
            "firm page new: nobody can work yet, said in red beside the same first step (" + OverTold(p) + ")");
    }

    private static void FirmPageFine()
    {
        TodoWorld w = FirmWorld(FirmKind.Software, 16, 2);
        OverPage p = FirmOf(w);
        Check(_overList.Tasks.Count == 0 && p.Chip == "reallife_tech_todo_fine" && p.ChipTone == CellTone.Green && p.Main == null,
            "firm page fine: nothing to do, fine in green, no green button (" + OverTold(p) + ")");
        Check(OverSays(FirmPart(p, "todo", "reallife_tech_todo_none"), CellTone.Green, "reallife_tech_todo_none") && FirmCard(p, "todo")?.Parts.Count == 1 && FirmLines(p, "team") == 0,
            "firm page fine: one green line for the tasks, no line of a shortage");
        Check(OverSays(FirmPart(p, "goes", FirmContracts), CellTone.Plain, FirmKey + "none") && OverSays(FirmPart(p, "goes", FirmProducts), CellTone.Plain, FirmKey + "products_one", "16")
            && OverSays(FirmPart(p, "goes", FirmKey + "left"), CellTone.Plain, OverKey + "points", "0"), "firm page fine: no contract, the product takes the day (" + OverTold(p) + ")");
    }

    // Only the owner works: no idle firm, the owner's points apart and in the day.
    private static void FirmPageOwner()
    {
        TodoWorld w = FirmWorld(FirmKind.Software, 7, 0, 0, 0, 7);
        w.Places[0].Firm.Idle = (int)Idle.NoStaff;
        OverPage p = FirmOf(w);
        DayGoes g = FirmToday.Of(w.Places[0].Ask, true, true);
        Check(w.Places[0].Idle == Idle.None && g.OwnEngineering == 7 && g.Engineering == 0 && g.Total == 7 && g.Products == 7,
            "firm page owner: the owner's points are the day's, the firm not idle (" + g.OwnEngineering + "/" + g.Engineering + ")");
        Check(OverSays(FirmPart(p, "team", "reallife_tech_work_you"), CellTone.Plain, OverKey + "points_day", "7")
            && OverSays(FirmPart(p, "team", FirmKey + "engineers"), CellTone.Plain, FirmKey + "nobody")
            && OverSays(FirmPart(p, "goes", FirmProducts), CellTone.Plain, FirmKey + "products_one", "7"), "firm page owner: shown apart (" + OverTold(p) + ")");
        w = FirmWorld(FirmKind.Software, 16, 1, 0, 0, 7);
        p = FirmOf(w);
        Check(OverSays(FirmPart(p, "team", FirmKey + "engineers"), CellTone.Plain, FirmKey + "crew_one", "9")
            && OverSays(FirmPart(p, "team", "reallife_tech_work_you"), CellTone.Plain, OverKey + "points_day", "7"),
            "firm page owner: beside a builder, each with their own points (" + OverTold(p) + ")");
    }

    private static void FirmPageUnknown()
    {
        TodoWorld w = FirmWorld(FirmKind.Consultancy, 16, 2);
        Array.Clear(w.Places[0].File.Week.Days, 0, 7);
        OverPage p = FirmOf(w);
        Check(OverSays(FirmPart(p, "team", FirmKey + "engineers"), CellTone.Plain, OverKey + "unknown") && FirmPart(p, "goes", OverKey + "unknown") != null
            && FirmPart(p, "goes", FirmProducts) == null && FirmPart(p, "goes", FirmKey + "one_team") != null && !FirmToday.Of(w.Places[0].Ask, true, true).Found,
            "firm page unknown: known after the first working day, and nothing else (" + OverTold(p) + ")");
        w = FirmWorld(FirmKind.Consultancy, 0, 0);
        p = FirmOf(w);
        Check(w.Places[0].Forecast.Known && FirmPart(p, "goes", FirmKey + "no_points") != null && FirmPart(p, "goes", FirmKey + "left") == null,
            "firm page unknown: a week known that brings nothing says so, without figures (" + OverTold(p) + ")");
    }

    // Short of engineers for a contract: the list's count, its client, the tone of harm; help under way in grey.
    private static void FirmPageShort()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 220));
        w.Format = new CountWords();
        OverPage p = FirmOf(w);
        RoleShort r = TodoLines.ShortOf(w.Places[0], ShortRole.Builders);
        string who = r != null ? ProdPeople(ShortRole.Builders, r.Count) : null;
        string key = FirmKey + "short_contract" + (r?.Count == 1 ? "_one" : "_many");
        Check(r != null && r.Contract == 7 && OverSays(FirmPart(p, "team", key), CellTone.Orange, key, who, "Client 7"),
            "firm page short: as many as the list asks, for its client (" + OverTold(p) + ")");
        TechTask t = TodoFind(_overList, TodoKind.ContractSlipping, "7");
        Check(t != null && FirmWho(t.Main) == who && OverCell(FirmCells(w), 4, who, CellTone.Orange), "firm page short: the row's button and the table name the same number");
        w.Firms.Contracts[0].Due = 211;
        p = FirmOf(w);
        Check((FirmCard(p, "team")?.Parts.Exists(x => x.Kind == OverKind.Line && x.Tone == CellTone.Red && x.Says.Key.StartsWith(FirmKey + "short_contract", StringComparison.Ordinal)) ?? false)
            && FirmCells(w).ToneAt(4) == (byte)CellTone.Red, "firm page short: late already, red on the page and in the table");
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 205, 219));
        p = FirmOf(w);
        Check(OverSays(FirmPart(p, "team", "reallife_todo_under_ad"), CellTone.Grey, "reallife_todo_under_ad", "219") && OverCell(FirmCells(w), 4, "reallife_tech_todo_under", CellTone.Grey),
            "firm page short: an ad runs, under way in grey (" + OverTold(p) + ")");
    }

    private static string FirmWho(TodoPress p) => ProdWho(p?.Pairs);

    // A Saturday: nobody works today, so the day shown is Monday's.
    private static void FirmPageWeekend()
    {
        TodoWorld w = FirmWorld(FirmKind.Software, 16, 2);
        w.Day = TodoDay + 4;
        OverPage p = FirmOf(w);
        DayGoes g = FirmToday.Of(w.Places[0].Ask, true, true);
        Check(g.Found && g.Worked == TodoDay + 6 && g.Total == 16 && OverSays(FirmPart(p, "goes", FirmKey + "next_day"), CellTone.Plain, FirmKey + "next_day", "day " + (TodoDay + 6)),
            "firm page weekend: the next working day, Monday, said so (" + g.Worked + ", " + OverTold(p) + ")");
    }
}
