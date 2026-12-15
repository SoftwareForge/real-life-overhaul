using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using RealLifeOverhaul;
using RealLifeOverhaul.GameUi;
using RealLifeOverhaul.Tech;

// The products table beside the product page, how the app draws both, and their texts; the page is in TechTodoProductPageChecks. Run with --tech-todo.
internal static partial class Program
{
    private static void ProdPageColumns()
    {
        TableSpec s = TechColumns.Products;
        string[] titles =
        {
            "reallife_tech_col_product", "reallife_tech_col_firm", "reallife_tech_col_stage", "reallife_tech_col_next_step", "reallife_tech_col_expected", "reallife_tech_col_needs",
            "reallife_tech_col_customers", OverKey + "month"
        };
        float wide = 0f;
        for (int i = 0; i < s.Count; i++)
        {
            Check(i < titles.Length && s.Columns[i].TitleKey == titles[i], "product table: column " + i + " is " + s.Columns[i].TitleKey);
            wide += s.Columns[i].Width;
            ProdNote(new ViewLine { Key = s.Columns[i].TitleKey }, false);
            ProdKeysSeen.Add(s.Columns[i].TitleKey);
        }
        Check(s.Count == 8 && wide <= 1960f && s.Columns[7].Right && s.Columns[7].Sums && s.FilterCount == 1 && s.Filters[0].Kinds == 3,
            "product table: eight columns no wider than before, the money last and summed, the filter as it was (" + wide + ")");
    }

    private static TableRow ProdCells(TodoWorld w, int id = 900, string place = "todo")
    {
        TodoList list = TodoBuild(w);
        TableRow row = new TableRow().Reset("prod:" + id);
        ProductPage.Cells(row, w, list, w.At(place), w.Firms.ProductOf(id), "Todo Ltd");
        for (int c = 0; c < TechColumns.Products.Count - 1; c++)
        {
            string words = row.TextAt(c);
            Check(!string.IsNullOrEmpty(words), "product table: no empty cell (" + id + ", " + c + ")");
            if (words != null && words.StartsWith(ProdKey, StringComparison.Ordinal))
            {
                ProdKeysSeen.Add(words);
            }
        }
        return row;
    }

    private static void ProdPageCells()
    {
        ProdNote(new ViewLine { Key = ProdKey + "step_feature", Pairs = new[] { "feature", "6" } }, false);   // a cell's words with their names, as the page's are noted
        TodoWorld w = ProdWorld();
        w.Places[0].Firm.SupportNeeded = 7;
        w.Places[0].Firm.Team.Support = 4;
        TableRow row = ProdCells(w);
        ProductAhead a = ProdAhead(w);
        Check(row.TextAt(0) == "Ledgerly" && row.TextAt(1) == "Todo Ltd" && OverCell(row, 2, "reallife_tech_state_on_sale", CellTone.Plain)
            && OverCell(row, 3, ProdKey + "step_feature", CellTone.Plain)
            && OverCell(row, 4, "day " + a.Next, CellTone.Plain) && row.KeyAt(4) == a.Next && OverCell(row, 5, "reallife_todo_role_support_many", CellTone.Red)
            && OverCell(row, 6, "1240", CellTone.Plain) && row.KeyAt(6) == 1240, "product table: on sale, short of support (" + ProdRowTold(row) + ")");
        w.Places[0].Firm.Team.Support = 7;
        Check(OverCell(ProdCells(w), 5, OverKey + "covered", CellTone.Green), "product table: covered");
        w.Hiring.Ads.Add(TodoShortJob(1, TalentCatalogue.SoftwareEngineer, 205, 219));
        w.Places[0].Firm.Team = new SectorTeam { People = 7, Support = 7 };
        Check(OverCell(ProdCells(w), 5, "reallife_tech_todo_under", CellTone.Grey), "product table: help under way is grey");
        w.Hiring.Ads.Clear();
        row = ProdCells(w);
        Check(OverCell(row, 5, "reallife_todo_role_builders_one", CellTone.Orange) && OverCell(row, 4, OverKey + "never", CellTone.Orange) && row.KeyAt(4) > 10000,
            "product table: nobody builds it, and never sorts after every day (" + ProdRowTold(row) + ")");
        w = ProdWorld();
        Product m = w.Firms.Products[0];
        m.Stage = 0;
        m.Features = 1;
        row = ProdCells(w);
        Check(OverCell(row, 2, "reallife_tech_state_building", CellTone.Plain) && OverCell(row, 3, ProdKey + "feature_of", CellTone.Plain) && row.KeyAt(4) == ProdAhead(w).Launch
            && OverCell(row, 6, "-", CellTone.Plain), "product table: building, feature 2 of 3, no customers yet (" + ProdRowTold(row) + ")");
        m.Features = FirmsCatalogue.LaunchFeatures;
        row = ProdCells(w);
        Check(OverCell(row, 2, "reallife_tech_state_ready", CellTone.Green) && OverCell(row, 3, ProdKey + "step_ready", CellTone.Green) && OverCell(row, 4, ProdKey + "now", CellTone.Plain),
            "product table: ready, launch it now (" + ProdRowTold(row) + ")");
        m.Stage = 2;
        row = ProdCells(w);
        Check(OverCell(row, 2, "reallife_tech_state_withdrawn", CellTone.Plain) && row.TextAt(3) == "-" && row.TextAt(4) == "-" && row.TextAt(5) == "-", "product table: withdrawn");
        m.Stage = 1;
        m.Features = FirmsCatalogue.FeaturesMost;
        row = ProdCells(w);
        Check(OverCell(row, 3, ProdKey + "step_all", CellTone.Plain) && row.TextAt(4) == "-", "product table: every feature built (" + ProdRowTold(row) + ")");
        m.Features = 5;
        m.Moving = TodoDay + 5;
        Check(OverCell(ProdCells(w), 2, "reallife_tech_state_relaunch", CellTone.Green) && ProdCells(w).TextAt(3) == ProdKey + "step_moving", "product table: re-launching");
        m.Moving = 0;
        w.Places[0].Firm.Idle = (int)Idle.Shut;
        Check(OverCell(ProdCells(w), 5, OverKey + "idle", CellTone.Red), "product table: nobody can work");
        w.Places[0].Firm.Idle = 0;
        Array.Clear(w.Places[0].File.Week.Days, 0, 7);
        row = ProdCells(w);
        Check(OverCell(row, 4, "-", CellTone.Plain) && double.IsNaN(row.KeyAt(4)) && OverCell(row, 5, "-", CellTone.Plain), "product table: nothing known yet");
        Check(ProdCells(w, 900, "gone").TextAt(5) == "-", "product table: a product without its firm has a row too");
        w = TodoWorldOf(FirmKind.AiLab, 16, 2);
        w.Firms.Products[0].Progress = FirmsRules.FeatureCost(5);
        w.Firms.Products[0].Train = 2;
        Check(ProdCells(w).TextAt(3) == ProdKey + "step_training", "product table: a model waiting for its training");
        // a running studio's game goes by the studio's rules: its row says only what the list says of it
        w = TodoStudio(0, 0, out GameDev g);
        w.Places[0].StudioPoints = 0;
        w.Places[0].Firm.Team = new SectorTeam { People = 2, Support = 2 };
        row = ProdCells(w);
        TechTask t = TodoFind(TodoBuild(w), TodoKind.NobodyBuilds);
        Check(t != null && g.Building && row.TextAt(3) == "-" && row.TextAt(4) == "-" && OverCell(row, 5, "reallife_todo_role_builders_one", CellTone.Red),
            "product table: a studio's game nobody builds, as the list says (" + ProdRowTold(row) + ")");
    }

    private static string ProdRowTold(TableRow row)
    {
        string s = string.Empty;
        for (int c = 0; c < TechColumns.Products.Count - 1; c++)
        {
            s += row.TextAt(c) + "/" + row.ToneAt(c) + " ";
        }
        return s;
    }

    private static void ProdPageSources()
    {
        string pages = ModSource(@"Tech\Firms\TechApp.Pages.cs"), work = ModSource(@"Tech\Todo\TechApp.Work.cs");
        string table = MethodText(pages, "private TableSpec WriteProducts("), first = MethodText(work, "private void WriteItem(");
        Check(table.Contains("WriteItem(box, f, picked, day);") && !table.Contains("WriteProduct(") && table.Contains("ProductPage.Cells(") && !table.Contains("FirmForecast.")
            && table.Contains("TodoSeen()"), "product page sources: a picked product opens its first page, and the rows read the kept forecast");
        Check(table.Contains("Row(ProductRow + p.Id)") && table.Contains("row.Kind = p.Stage == 0 ? TechColumns.Building : p.Stage == 1 ? TechColumns.OnSale : TechColumns.Withdrawn;"),
            "product page sources: rows named and filtered as before");
        Check(InOrder(first, "p.K == ProductKind.Game && WriteGame(box, p)", "return;", "if (_page == OverPage.Second)", "WriteProduct(box, f, p, day);", "BackToFirst(box);", "ProductPage.Of(",
            "DrawOver(box, page);"), "product page sources: a studio's game keeps its page, and Settings is today's whole page with a way back");
        Check(InOrder(MethodText(pages, "private void WriteNewProduct("), "_picked = ProductRow + made.Id;", "_page = 0;"), "product page sources: a product just started opens on its first page");
    }

    private static void ProdPageTexts()
    {
        Dictionary<string, string>[] words = LanguageWords(out string[] codes);
        if (!LanguagesRead("product page texts", words, codes))
        {
            return;
        }
        foreach (Match m in Regex.Matches(ModSource(@"Tech\Todo\ProductPage.cs"), "P \\+ \"(\\w+)\""))
        {
            ProdKeysSeen.Add(ProdKey + m.Groups[1].Value);
        }
        for (int l = 0; l < ModLanguages.Required && l < codes.Length; l++)
        {
            foreach (string key in ProdKeysSeen)
            {
                bool there = words[l].TryGetValue(key, out string text) && !string.IsNullOrWhiteSpace(text) && words[0].ContainsKey(key);
                Check(there && string.Join(",", TodoNamesIn(text)) == string.Join(",", TodoNamesIn(words[0][key])),
                    "product page texts: " + key + " is written in " + codes[l] + " with the same names");
                if (there && (key.StartsWith(ProdKey, StringComparison.Ordinal) || key == "reallife_tech_col_next_step"))
                {
                    Check(text.IndexOf('\u2013') < 0 && text.IndexOf('\u2014') < 0 && text.Length <= (ProdLongKeys.Contains(key) ? 120 : 45),
                        "product page texts: " + key + " in " + codes[l] + " is short (" + text + ")");
                    Check(l == 0 || text != words[0][key], "product page texts: " + key + " in " + codes[l] + " is no English copy");
                }
            }
        }
        foreach (string key in words[0].Keys)
        {
            Check(!key.StartsWith(ProdKey, StringComparison.Ordinal) || ProdKeysSeen.Contains(key), "product page texts: " + key + " is used by the page or the table");
        }
    }
}
