using System;
using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// One rule for a firm's state on the To do overview, its page and the Firms table; one reading of support and testers on the firm page, its row and the product
// page; a Team line for every other role the list says the firm lacks. Run with --tech-todo.
internal static partial class Program
{
    private static void FirmPageState()
    {
        TodoWorld w = TodoWorldOf(FirmKind.Software, 16, 2);   // the table's words only
        var cases = new (string Place, TodoUrgency[] Rows, string Word, CellTone Tone, int Rank)[]
        {
            ("now", new[] { TodoUrgency.Now, TodoUrgency.Later }, "reallife_tech_todo_needs", CellTone.Red, 0),
            ("decide", new[] { TodoUrgency.Decide, TodoUrgency.UnderWay }, "reallife_tech_todo_needs", CellTone.Orange, 1),
            ("later", new[] { TodoUrgency.Later, TodoUrgency.UnderWay }, "reallife_tech_tab_todo", CellTone.Plain, 2),
            ("under", new[] { TodoUrgency.UnderWay }, "reallife_tech_todo_under", CellTone.Grey, 3),
            ("none", new TodoUrgency[0], "reallife_tech_todo_fine", CellTone.Green, 4)
        };
        var list = new TodoList();
        foreach (var c in cases)
        {
            list.Firms.Add(new TodoFirm { Place = c.Place, Name = c.Place + " Ltd" });
            for (int i = 0; i < c.Rows.Length; i++)
            {
                TechTask t = TodoRowOf(c.Rows[i], c.Rows[i] == TodoUrgency.Now ? -1 : TodoToday + 2, c.Rows[i] == TodoUrgency.Now, c.Rows[i] == TodoUrgency.Now);
                t.Id += c.Place + i;
                t.Place = c.Place;
                list.Tasks.Add(t);
            }
        }
        TodoRules.Finish(list, TodoToday);
        TodoBrief brief = TodoBrief.Of(list, place => true);
        foreach (var c in cases)
        {
            TodoFirm f = brief.Firms.Find(x => x.Place == c.Place);
            string overview = TodoBrief.State(f, out CellTone one), page = FirmOverview.State(list, c.Place, out CellTone two);
            TableRow row = new TableRow().Reset("firm:" + c.Place);
            FirmOverview.Cells(row, w, list, c.Place, f.Name, "Software firm", 0);
            Check(overview == c.Word && page == c.Word && one == c.Tone && two == c.Tone && OverCell(row, 2, c.Word, c.Tone) && row.KeyAt(2) == c.Rank,
                "firm state, " + c.Place + ": the To do overview, the page's chip and the Firms table say the same (" + overview + "/" + one + ", " + page + "/" + two + ", "
                + row.TextAt(2) + "/" + row.ToneAt(2) + ")");
        }
    }

    // The sector on, so many builders and no tester; the other roles there, so testers are all it lacks.
    private static TodoWorld FirmTesterWorld(int builders)
    {
        TodoWorld w = ProdTesterWorld(0);
        TodoPlace f = w.Places[0];
        f.Firm.Team = new SectorTeam { People = builders + 5, Builders = builders, Support = 2, Reliability = 1, Security = 1, Sellers = 1 };
        f.Firm.Crew = new Crew { Engineering = builders * 100, Faults = 300 };
        return w;
    }

    // Two builders and no tester: the list has no row (it asks at none with four builders), the numbers do; the firm page, its row, the product page and its row agree.
    private static void FirmPageGaps()
    {
        TodoWorld w = FirmTesterWorld(2);
        TodoBuild(w);
        TesterNeed n = ProdTesterNeed(w);
        string who = TodoLines.People(w.Format, ShortRole.Testers, (int)(n.People - n.Have));
        TableRow firmRow = FirmCells(w), productRow = new TableRow().Reset("product:900");
        OverPage firm = FirmOf(w), product = ProdOf(w);
        ProductPage.Cells(productRow, w, _overList, w.Places[0], w.Firms.ProductOf(900), "Todo Ltd");
        OverPart line = FirmPart(firm, "team", "reallife_tech_prod_testers_why");
        Check(TodoLines.ShortOf(w.Places[0], ShortRole.Testers) == null && n.People > n.Have && OverCell(firmRow, 4, who, CellTone.Orange) && OverCell(productRow, 5, who, CellTone.Orange)
              && line != null && ProdWho(line.Says) == who && line.Tone == CellTone.Orange,
            "firm gaps: two builders and no tester, Short of in the Firms table is the page's and the product's (" + FirmRowTold(firmRow) + " / " + productRow.TextAt(5) + " / " + who + ")");
        FirmSame(w, "reallife_tech_prod_testers", "reallife_tech_prod_testers_why", "two builders, no tester");
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.QaTester, 200, 209));
        for (int i = 0; i < n.People - n.Have; i++)
        {
            w.Hiring.Applicants.Add(TodoShortApplicant(1 + i, 1, ApplyStage.Accepted, 214));   // all the testers it needs, still to start
        }
        FirmSame(w, "reallife_tech_prod_testers", "reallife_todo_under_starts", "testers still to start");
        Check(OverCell(FirmCells(w), 4, "reallife_tech_todo_under", CellTone.Grey), "firm gaps: testers still to start are under way in the table too");
        w = FirmTesterWorld(2);
        w.Places[0].Firm.SupportNeeded = 7;
        w.Places[0].Firm.Team.Support = 4;
        firmRow = FirmCells(w);
        TechTask t = TodoFind(TodoBuild(w), TodoKind.SupportShort);
        Check(t != null && OverCell(firmRow, 4, ProdWho(t.What), CellTone.Red), "firm gaps: support that costs customers comes before a tester in Short of (" + FirmRowTold(firmRow) + ")");
    }

    // Reliability, security or sellers the list says the firm lacks: a line under Team with the number the table shows.
    private static void FirmPageOthers()
    {
        TodoWorld w = ProdWorld();
        w.Sector = new SectorFile();
        w.Format = new CountWords();
        w.Places[0].Firm.Team = new SectorTeam { People = 52, Builders = 2, Support = 50 };
        OverPage page = FirmOf(w);
        TableRow row = FirmCells(w);
        List<RoleShort> others = w.Places[0].Short.FindAll(r => r.Role == ShortRole.Reliability || r.Role == ShortRole.Security || r.Role == ShortRole.Sellers);
        Check(others.Count >= 2, "firm others: the list lacks reliability and security (" + others.Count + ")");
        foreach (RoleShort r in others)
        {
            string who = TodoLines.People(w.Format, r.Role, r.Count);
            OverPart part = FirmCard(page, "team")?.Parts.Find(p => p.Kind == OverKind.Line && p.Says != null && p.Says.Key.StartsWith(FirmKey + "short_", StringComparison.Ordinal)
                && ProdWho(p.Says) == who);
            Check(part != null && part.Tone == (r.Harm ? CellTone.Red : CellTone.Orange), "firm others: the Team card says the firm lacks " + who + " (" + OverTold(page) + ")");
        }
        RoleShort first = others.Count > 0 ? others[0] : null;
        Check(first != null && OverCell(row, 4, TodoLines.People(w.Format, first.Role, first.Count), CellTone.Orange),
            "firm others: the table names the first of them with the same number (" + FirmRowTold(row) + ")");
    }
}
