using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// The Firms table beside the firm page, the page against the product page and the list, how the app draws both, and their texts; the page is in
// TechTodoFirmPageChecks. Run with --tech-todo.
internal static partial class Program
{
    private static TableRow FirmCells(TodoWorld w, string place = "todo", int people = 3)
    {
        TodoList list = TodoBuild(w);
        TableRow row = new TableRow().Reset("firm:" + place);
        FirmOverview.Cells(row, w, list, place, w.At(place)?.Name ?? "Gone Ltd", "Software firm", people);
        for (int c = 0; c < TechColumns.Firms.Count - 1; c++)
        {
            string words = row.TextAt(c);
            Check(!string.IsNullOrEmpty(words) && words.Length <= 45, "firm table: no empty cell, none too long (" + place + ", " + c + ": " + words + ")");
        }
        return row;
    }

    // Support and testers say on the firm page what they say on the product page: the same bar, tone and line, with the list's count.
    private static void FirmPageAgree()
    {
        TodoWorld w = ProdWorld();
        w.Format = new CountWords();
        w.Places[0].Firm.SupportNeeded = 7;
        w.Places[0].Firm.Team.Support = 4;
        FirmSame(w, "reallife_tech_prod_support", "reallife_tech_prod_support_why", "support short");
        TechTask t = TodoFind(_overList, TodoKind.SupportShort);
        Check(t != null && OverCell(FirmCells(w), 4, ProdWho(t.What), CellTone.Red), "firm agree: the table names the support the list's row asks for (" + ProdWho(t?.What) + ")");
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.CustomerSuccess, 205, 219));
        FirmSame(w, "reallife_tech_prod_support", "reallife_todo_under_ad", "support under way");
        w = ProdTesterWorld(0);
        FirmSame(w, "reallife_tech_prod_testers", "reallife_tech_prod_testers_why", "no testers");
        w = ProdTesterWorld(1);
        FirmSame(w, "reallife_tech_prod_testers", "reallife_tech_prod_testers_why", "few testers");
        // points left today beside a shortage for a contract: the sentence that every contract gets all it asks for today
        TodoWorld later = null;
        for (int due = TodoDay + 3; due <= TodoDay + 40 && later == null; due++)
        {
            TodoWorld x = TodoWorldOf(FirmKind.Consultancy, 30, 2, TodoWork(7, WorkKind.Integration, 400, 0, TodoDay - 2, due));
            x.Firms.Products[0].Share = 0;
            TodoBuild(x);
            RoleShort r = TodoLines.ShortOf(x.Places[0], ShortRole.Builders);
            later = r != null && r.Contract == 7 && !r.UnderWay && FirmToday.Of(x.Places[0].Ask, true, true).LeftEngineering > 0 ? x : null;
        }
        OverPage p = later != null ? FirmOf(later) : null;
        Check(p != null && FirmPart(p, "team", FirmKey + "later_why") != null, "firm agree: short for a contract with points left today says why (" + (p != null ? OverTold(p) : "no case") + ")");
        p = FirmOf(TodoWorldOf(FirmKind.Consultancy, 9, 1, TodoWork(7, WorkKind.Website, 240, 149, 190, 220)));
        Check(FirmPart(p, "team", FirmKey + "later_why") == null, "firm agree: no such sentence where the contracts take every point");
    }

    private static void FirmSame(TodoWorld w, string bar, string line, string what)
    {
        OverPage firm = FirmOf(w), product = ProdOf(w);
        OverPart a = FirmPart(firm, "team", bar), b = OverPartOf(product, ProdNeeds, bar);
        OverPart c = FirmPart(firm, "team", line), d = OverPartOf(product, ProdNeeds, line);
        Check(a != null && b != null && a.Share == b.Share && a.Tone == b.Tone && TodoPairsOf(a.Says) == TodoPairsOf(b.Says),
            "firm agree, " + what + ": the bar is the product page's (" + OverTold(firm) + " / " + OverTold(product) + ")");
        Check(c != null && d != null && c.Tone == d.Tone && TodoPairsOf(c.Says) == TodoPairsOf(d.Says), "firm agree, " + what + ": so is what it says");
    }

    private static void FirmPageColumns()
    {
        TableSpec s = TechColumns.Firms;
        string[] titles = { "firm", "kind", "state", "todo", "short", "people", "contracts", "products", "month" };
        float wide = 0f;
        for (int i = 0; i < s.Count; i++)
        {
            Check(i < titles.Length && s.Columns[i].TitleKey == "reallife_tech_col_" + titles[i], "firm table: column " + i + " is " + s.Columns[i].TitleKey);
            wide += s.Columns[i].Width;
            FirmNote(new ViewLine { Key = s.Columns[i].TitleKey }, false);
            FirmKeysSeen.Add(s.Columns[i].TitleKey);
        }
        Check(s.Count == 9 && wide <= 1920f && s.Columns[8].Right && s.Columns[8].Sums && s.FilterCount == 0,
            "firm table: nine columns no wider than before, the takings last and summed, no filter as before (" + wide + ")");
    }

    private static void FirmPageCells()
    {
        TodoWorld w = FirmWorld(FirmKind.Software, 16, 2);
        w.Firms.Contracts.Add(TodoService(600));
        w.Firms.Contracts.Add(TodoOffered(3, WorkKind.Website, 100, TodoDay + 5));
        w.Firms.Products.Add(new Product { Id = 902, Place = "todo", Name = "Gone", Stage = 2, Kind = (int)ProductKind.App });
        TableRow row = FirmCells(w);
        Check(row.TextAt(0) == "Todo Ltd" && row.TextAt(1) == "Software firm" && OverCell(row, 2, "reallife_tech_todo_needs", CellTone.Orange) && row.KeyAt(2) == 1
            && row.TextAt(3) == "1" && OverCell(row, 4, "-", CellTone.Plain) && row.TextAt(5) == "3" && row.KeyAt(5) == 3 && row.TextAt(6) == "1" && row.TextAt(7) == "1",
            "firm table: an offer to decide, no shortage, the service under way and the live product counted (" + FirmRowTold(row) + ")");
        w.Firms.Contracts.RemoveAt(1);
        row = FirmCells(w);
        Check(OverCell(row, 2, "reallife_tech_todo_fine", CellTone.Green) && row.KeyAt(2) == 4 && row.TextAt(3) == "0", "firm table: fine in green, nothing to do");
        w.Firms.Contracts.Add(TodoWork(7, WorkKind.Integration, 240, 149, 190, 211));
        row = FirmCells(w);
        Check(OverCell(row, 2, "reallife_tech_todo_needs", CellTone.Red) && row.KeyAt(2) == 0, "firm table: a late contract needs you now, in red (" + FirmRowTold(row) + ")");
        w = TodoWorldOf(FirmKind.Software, 0, 0);
        Array.Clear(w.Places[0].File.Week.Days, 0, 7);
        w.Places[0].Firm.Team = new SectorTeam();
        w.Firms.Products.Clear();
        row = FirmCells(w, "todo", 0);
        Check(OverCell(row, 2, "reallife_tech_tab_todo", CellTone.Plain) && row.KeyAt(2) == 2 && OverCell(row, 4, "reallife_todo_role_builders_one", CellTone.Orange) && row.TextAt(5) == "0",
            "firm table: a new firm has its first hire to do, not fine (" + FirmRowTold(row) + ")");
        Check(FirmCells(w, "gone").TextAt(4) == "-" && FirmCells(w, "gone").TextAt(2) == "reallife_tech_todo_fine", "firm table: a firm the list could not read has a row too");
        Check(TodoBuild(w).Tasks.Count == 1 && FirmOverview.TaskCount(TodoBuild(w), "todo") == 1 && FirmOverview.TaskCount(TodoBuild(w), "gone") == 0, "firm table: tasks counted by firm");
    }

    private static string FirmRowTold(TableRow row)
    {
        string s = string.Empty;
        for (int c = 0; c < TechColumns.Firms.Count - 1; c++)
        {
            s += row.TextAt(c) + "/" + row.ToneAt(c) + " ";
        }
        return s;
    }

    private static void FirmPageSources()
    {
        string pages = ModSource(@"Tech\Firms\TechApp.Pages.cs"), first = MethodText(ModSource(@"Tech\Todo\TechApp.Firm.cs"), "private void WriteFirmPage(");
        string table = MethodText(pages, "private TableSpec WriteFirms(");
        Check(table.Contains("FirmOverview.Cells(row, world, list, m.Place, m.Name, TechText.FirmName(m.K), firm.People);") && table.Contains("Cents(row, 8, m.Revenue30);")
            && table.Contains("Row(FirmRow + m.Place)") && !table.Contains("FirmForecast.") && Count(table, "TodoSeen()") == 1 && table.IndexOf("TodoSeen()") < table.IndexOf("for (int i = 0;"),
            "firm page sources: rows named as before, read once from the kept forecast and the list, never a forecast per row");
        Check(InOrder(table, "WriteNewProduct(box, f, picked);", "WriteFirmPage(box, f, picked, day);", "_picked = null;", "Path(box, f);") && !table.Contains("WriteFirm(box"),
            "firm page sources: a picked firm opens its first page, nothing picked the way to the first firm as before");
        Check(InOrder(first, "if (_page == OverPage.Second)", "WriteFirm(box, f, firm, day);", "BackToFirst(box);", "return;", "FirmOverview.Of(", "OverCards(box, page);",
            "OverButtons(box, page);", "WorkButtons(box, firm, Idle.None, true);"), "firm page sources: Details is today's whole page with a way back; the schedule stays on the first page");
        Check(MethodText(pages, "private void WriteFirm(").Contains("InfoBox.Button(buttons, InfoBox.Additional, \"common_close\", ClosePick);"),
            "firm page sources: today's page keeps every control, Close among them");
    }

    private static void FirmPageTexts()
    {
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("firm page texts", words, codes))
        {
            return;
        }
        foreach (string k in new[] { "short_one", "short_many", "short_contract_one", "short_contract_many", "contracts_one", "contracts_many", "products_one", "products_many" })
        {
            FirmKeysSeen.Add(FirmKey + k);   // built from two parts in the source
            if (k.StartsWith("short", StringComparison.Ordinal))
            {
                FirmLongKeys.Add(FirmKey + k);   // a line
            }
        }
        foreach (Match m in Regex.Matches(ModSource(@"Tech\Todo\FirmOverview.cs"), "Line\\(\"(\\w+)\""))
        {
            string key = FirmKey + m.Groups[1].Value;
            if (words[0].ContainsKey(key))
            {
                FirmKeysSeen.Add(key);
            }
        }
        for (int l = 0; l < ModLanguages.Required && l < codes.Length; l++)
        {
            foreach (string key in FirmKeysSeen)
            {
                bool there = words[l].TryGetValue(key, out string text) && !string.IsNullOrWhiteSpace(text) && words[0].ContainsKey(key);
                Check(there && string.Join(",", TodoNamesIn(text)) == string.Join(",", TodoNamesIn(words[0][key])), "firm page texts: " + key + " is written in " + codes[l] + " with the same names");
                if (!there)
                {
                    continue;
                }
                string bare = Regex.Replace(text, @"\{\w+\}", "00");
                bool sentence = FirmLongKeys.Contains(key);
                Check(text.IndexOf('–') < 0 && text.IndexOf('—') < 0 && (sentence ? text.Split(' ').Length <= 25 : bare.Length <= 30),
                    "firm page texts: " + key + " in " + codes[l] + " is short (" + text + ")");
                bool same = codes[l] == "pt" && key == FirmKey + "designers";   // a designer is called so in Portuguese too
                Check(l == 0 || same || text != words[0][key], "firm page texts: " + key + " in " + codes[l] + " is no English copy");
            }
        }
        foreach (string key in words[0].Keys)
        {
            Check(!key.StartsWith(FirmKey, StringComparison.Ordinal) || FirmKeysSeen.Contains(key), "firm page texts: " + key + " is used by the page");
        }
    }
}
