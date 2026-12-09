using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.GameUi;

// The Company app's Sales tab: the sheet's recipe lookups it writes its product page from (game-free), then the tab's table,
// page and sliders read as source, each rule shown to fail for a variant that breaks it.
internal static partial class Program
{
    private static void SalesTab()
    {
        SalesTabRecipes();
        SalesTabTable();
        SalesTabPage();
        SalesTabWords();
    }

    private static void SalesTabRecipes()
    {
        SalesRecipe[] recipes =
        {
            SRecipe("r1", 1, "Phone", 2f, "Copper", 3f, "Chip", 1f),
            SRecipe("r2", 1, "Chip", 1f, "Plastic", 3f),
            SRecipe("r3", 1, "Radio", 1f, "Chip", 4f, "Chip", 2f),
        };
        SalesSheet s = SBuild(new[] { SLine("shop", "T", "Phone", 10), SLine("shop", "T", "Radio", 10) }, recipes, null, null, new[] { "Haircut" });
        var into = new List<KeyValuePair<string, float>>();
        s.InputsOf("Phone", into);
        Check(into.Count == 2 && into[0].Key == "Copper" && Math.Abs(into[0].Value - 1.5f) < 1e-4f && into[1].Key == "Chip" && Math.Abs(into[1].Value - 0.5f) < 1e-4f,
            "sales tab: a made good's inputs are listed per unit of output, in the recipe's order");
        s.InputsOf("Copper", into);
        Check(into.Count == 0, "sales tab: a bought good has no inputs, and the list is cleared first");
        s.InputsOf(null, into);
        Check(into.Count == 0, "sales tab: no item, no inputs");
        s.UsedBy("Chip", into);
        Check(into.Count == 2 && into[0].Key == "Phone" && Math.Abs(into[0].Value - 0.5f) < 1e-4f && into[1].Key == "Radio" && Math.Abs(into[1].Value - 6f) < 1e-4f,
            "sales tab: the made goods that need an item, by name, with the amount per unit (two lines of one recipe added)");
        s.UsedBy("Phone", into);
        Check(into.Count == 0, "sales tab: nothing needs a finished good");
        SalesSheet partial = SBuild(new[] { SLine("shop", "T", "Phone", 10) }, new[] { SRecipe("r", 1, "Phone", 1f, "Haircut", 1f, "Copper", 1f) }, null, null, new[] { "Haircut" });
        partial.InputsOf("Phone", into);
        Check(into.Count == 1 && into[0].Key == "Copper", "sales tab: a service is never an input");
        SalesSheet.Build(null, null, null, null, null).InputsOf("X", into);
        Check(into.Count == 0, "sales tab: an empty sheet has no inputs");
    }

    private static void SalesTabTable()
    {
        string tables = SurveySource("CompanyTables.cs"), app = SurveySource("CompanyApp.cs");
        Check(tables.Length > 0 && app.Length > 0, "sales tab: the sources are found");
        SalesRule("the Sales table has its eight columns in order: product, type, source, sold, revenue, businesses, need, on hand", tables,
            c => SurveyOrder(MemberText(c, "public static readonly TableSpec Sales = "),
                "\"reallife_sales_col_product\", 560f, TableSort.Text, flexible: true", "\"reallife_sales_col_type\", 440f, TableSort.Text", "\"reallife_sales_col_source\", 220f, TableSort.Text",
                "\"reallife_sales_col_sold\", 200f, TableSort.Number, sums: true", "\"reallife_sales_col_revenue\", 260f, TableSort.Money, sums: true",
                "\"reallife_sales_col_businesses\", 240f, TableSort.Number", "\"reallife_sales_col_need\", 240f, TableSort.Number",
                "\"reallife_sales_col_on_hand\", 240f, TableSort.Number, right: true"),
            "\"reallife_sales_col_need\", 240f, TableSort.Number", "\"reallife_sales_col_need\", 90f, TableSort.Number");
        SalesRule("the need column has no total: made goods and their raw materials would be added together", tables,
            c => !MemberText(c, "public static readonly TableSpec Sales = ").Contains("\"reallife_sales_col_need\", 240f, TableSort.Number, sums"),
            "\"reallife_sales_col_need\", 240f, TableSort.Number)", "\"reallife_sales_col_need\", 240f, TableSort.Number, sums: true)");
        Check(Occurs(MemberText(tables, "public static readonly TableSpec Sales = "), ".Column(") == 8 && 8 <= TableSpec.MaxColumns, "sales tab: eight columns, within the game's nine");
        SalesRule("the Sales table filters by source (all, bought, made) and opens ordered by need, most first", tables,
            c => SurveyOrder(MemberText(c, "public static readonly TableSpec Sales = "), ".Filter(\"reallife_sales_all_sources\", SaleSources)", ".Order(6, false)", ".Empty(\"reallife_sales_empty\")"),
            ".Order(6, false)", ".Order(6, true)");
        SalesRule("the source filter's kinds are bought then made, as SalesSource numbers them", tables,
            c => c.Contains("SaleSources = { \"reallife_sales_bought\", \"reallife_sales_made\" }"),
            "{ \"reallife_sales_bought\", \"reallife_sales_made\" }", "{ \"reallife_sales_made\", \"reallife_sales_bought\" }");
        Check((int)SalesSource.Bought == 0 && (int)SalesSource.Made == 1, "sales tab: Bought is 0 and Made is 1, the filter's kinds");
        SalesRule("the table of a tab: Sales", tables,
            c => MemberText(c, "public static TableSpec For(int tab)").Contains("case CompanyDirector.TabSales: return Sales;"),
            "case CompanyDirector.TabSales: return Sales;", string.Empty);
        SalesRule("the app has an eighth tab, Sales, last", app,
            c => SurveyOrder(MemberText(c, "private static readonly string[] TabKeys"), "\"reallife_mgr_tab\"", "\"reallife_sales_tab\""),
            ", \"reallife_sales_tab\"", string.Empty);
        SalesRule("the app writes the Sales page for its tab", app,
            c => SurveyOrder(c, "case CompanyDirector.TabManagers:", "case CompanyDirector.TabSales:", "WriteSales(box, ref selected);", "break;", "case CompanyDirector.TabTax:")
                 && c.Contains("partial void WriteSales(InfoBox box, ref string selected);"),
            "WriteSales(box, ref selected);", "WriteRota(box, ref selected);");
    }

    private static void SalesTabPage()
    {
        string page = SurveySource("CompanyApp.Sales.cs"), dir = SurveySource("CompanyDirector.Sales.cs");
        Check(page.Length > 0, "sales tab: CompanyApp.Sales.cs is found");
        SalesRule("a row is a pick of the product, the product shown by the game's own item name", page,
            c => MemberText(c, "private void SalesWriteRow(").Contains("Pick(\"sale:\" + r.Item, SalesGame.ItemName(r.Item)"),
            "SalesGame.ItemName(r.Item)", "r.Item");
        SalesRule("a service's source cell says Service, not Bought, and the filter still goes by the source", page,
            c => SurveyOrder(MemberText(c, "private void SalesWriteRow("), "string source = r.Service ? \"reallife_sales_service\" : r.Source == SalesSource.Made", "CompanyText.T(source)", "row.Kind = (int)r.Source;"),
            "string source = r.Service ? \"reallife_sales_service\" : ", "string source = ");
        SalesRule("every row is plain: no tone is picked", page,
            c => Occurs(c, "Pick(") == 1 && MemberText(c, "private void SalesWriteRow(").Contains(", 0, ref selected);"),
            ", 0, ref selected);", ", 2, ref selected);");
        SalesRule("nothing on the page is yellow, red, green or orange", page,
            c => !c.Contains("CellTone.Yellow") && !c.Contains("CellTone.Red") && !c.Contains("CellTone.Green") && !c.Contains("CellTone.Orange") && !c.Contains("CellTone.Grey"),
            "box.Line(off);", "box.Line(off, CellTone.Yellow);");
        SalesRule("a row is filtered by its source and its cells carry the figures they sort and sum by", page,
            c => SurveyOrder(MemberText(c, "private void SalesWriteRow("), "row.Kind = (int)r.Source;", "row.Set(3, r.Sold.ToString(Inv), r.Sold);", "row.Set(4, CompanyText.Money(r.Revenue), r.Revenue);",
                "row.Set(5, r.Businesses.ToString(Inv), r.Businesses);"),
            "row.Kind = (int)r.Source;", string.Empty);
        SalesRule("a service shows dashes for its need and stock, sorted last", page,
            c => SurveyOrder(MemberText(c, "private void SalesWriteRow("), "if (r.Service)", "row.Set(6, SalesNone, double.NaN);", "row.Set(7, SalesNone, double.NaN);", "else"),
            "row.Set(7, SalesNone, double.NaN);", "row.Set(7, \"0\", 0);");
        SalesRule("the sheet's absence says so in plain words and writes no rows of goods", page,
            c => SurveyOrder(MemberText(c, "partial void WriteSales("), "SalesSheet sheet = _director.Sales;", "if (sheet == null)", "box.Line(off);", "Say(\"off\", off);", "return;", "SalesRows("),
            "if (sheet == null)", "if (sheet == null && false)");
        SalesRule("no sales yet is one line in the table, not an empty page", page,
            c => SurveyOrder(MemberText(c, "partial void WriteSales("), "SalesRows(", "Say(\"none\", CompanyText.T(\"reallife_sales_row_none\"))"),
            "Say(\"none\", CompanyText.T(\"reallife_sales_row_none\"))", "Say(\"none\", string.Empty)");
        SalesRule("a picked product is on its page, else the buffers' page", page,
            c => SurveyOrder(MemberText(c, "partial void WriteSales("), "if (picked != null)", "SalesItemPage(box, sheet, picked);", "else", "SalesBufferPage(box, sheet);"),
            "SalesItemPage(box, sheet, picked);", "SalesBufferPage(box, sheet);");
        SalesRule("the buffer page says what the window is and has a slider for everything, 0 to 200 % in 5 % steps", page,
            c => SurveyOrder(MemberText(c, "private void SalesBufferPage("), "box.Note(CompanyText.T(\"reallife_sales_window\"));", "box.Slider(\"reallife_sales_buffer_all\", SalesSteps, b.All / SalesBuffers.Step,",
                "SalesPercent", "SalesSlid(null, i * SalesBuffers.Step)")
                 && c.Contains("private const int SalesSteps = SalesBuffers.Most / SalesBuffers.Step;"),
            "SalesSteps = SalesBuffers.Most / SalesBuffers.Step;", "SalesSteps = 20;");
        SalesRule("each business type has a slider whose first step is as everything, which removes its override", page,
            c => SurveyOrder(MemberText(c, "private void SalesBufferPage("), "for (int k = 0; k < types.Count; k++)", "box.Slider(type, SalesSteps + 1, own < 0 ? 0 : own / SalesBuffers.Step + 1,",
                "i == 0 ? CompanyText.T(\"reallife_sales_as_all\") : SalesPercent((i - 1) * SalesBuffers.Step)", "SalesSlid(type, i == 0 ? -1 : (i - 1) * SalesBuffers.Step)"),
            "SalesSlid(type, i == 0 ? -1 : (i - 1) * SalesBuffers.Step)", "SalesSlid(type, (i - 1) * SalesBuffers.Step)");
        SalesRule("a slider that cannot be had leaves the value as a row", page,
            c => MemberText(c, "private void SalesBufferPage(").Contains("box.Row(\"reallife_sales_buffer_all\""),
            "box.Row(\"reallife_sales_buffer_all\"", "box.Row(\"reallife_sales_x\"");
        SalesRule("a slid step sets the buffer, then writes the rows again from the new sheet, not the page under the finger", page,
            c => SurveyOrder(MemberText(c, "private void SalesSlid("), "_director.SetSalesBuffer(type, percent);", "SalesRowsAgain();") && !MemberText(c, "private void SalesSlid(").Contains("Refresh();"),
            "_director.SetSalesBuffer(type, percent);", string.Empty);
        SalesRule("the rows are written again in place, once, without the box, and keep the choice and the pick", page,
            c => SurveyOrder(MemberText(c, "private void SalesRowsAgain("), "if (_shell == null || _table == null || _writing || _tab != CompanyDirector.TabSales)", "_writing = true;", "SalesRows(", "_table.Show(_spec, _rows, selected);",
                "finally", "_writing = false;"),
            "|| _tab != CompanyDirector.TabSales)", ")");
        SalesRule("a product's page has its week, its need and stock, what it is made of and what uses it", page,
            c => SurveyOrder(MemberText(c, "private void SalesItemPage("), "box.Title(SalesGame.ItemName(r.Item));", "box.Section(\"reallife_sales_sec_week\");", "box.Section(\"reallife_sales_sec_need\");",
                "sheet.InputsOf(r.Item, _salesPairs);", "box.Section(\"reallife_sales_sec_made\");", "sheet.UsedBy(r.Item, _salesPairs);", "box.Section(\"reallife_sales_sec_used\");", "BackButton(box);"),
            "sheet.InputsOf(r.Item, _salesPairs);", string.Empty);
        SalesRule("a service's page shows its need and stock as dashes", page,
            c => SurveyOrder(MemberText(c, "private void SalesItemPage("), "r.Service ? SalesNone : r.Need.ToString(Inv)", "r.Service ? SalesNone : r.OnHand.ToString(Inv)"),
            "r.Service ? SalesNone : r.OnHand.ToString(Inv)", "r.OnHand.ToString(Inv)");
        Check(page.Split('\n').Length <= 500, "sales tab: CompanyApp.Sales.cs stays within about 500 lines");
        SalesRule("the director's SetSalesBuffer takes -1 as no override", dir,
            c => MemberText(c, "public void SetSalesBuffer(").Contains("else if (percent < 0)"),
            "else if (percent < 0)", "else if (false)");
    }

    // Every key the tab names is in en.json, and no text has a dash.
    private static void SalesTabWords()
    {
        string en = System.IO.File.ReadAllText(System.IO.Path.Combine(LocalesFolder(), "en.json"));
        string page = SurveySource("CompanyApp.Sales.cs"), tables = SurveySource("CompanyTables.cs");
        string spec = MemberText(tables, "public static readonly TableSpec Sales = ") + MemberText(tables, "private static readonly string[] SaleSources");
        int missing = 0;
        string first = null;
        foreach (string code in new[] { page, spec })
        {
            for (int at = code.IndexOf("\"reallife_sales_", StringComparison.Ordinal); at >= 0; at = code.IndexOf("\"reallife_sales_", at + 1, StringComparison.Ordinal))
            {
                string key = code.Substring(at + 1, code.IndexOf('"', at + 1) - at - 1);
                if (!en.Contains("\"" + key + "\":"))
                {
                    missing++;
                    first = first ?? key;
                }
            }
        }
        Check(missing == 0 && page.Contains("reallife_sales_") && spec.Contains("reallife_sales_"), "sales tab: every locale key the tab names is in en.json" + (first != null ? " (missing " + first + ")" : string.Empty));
        Check(en.Contains("\"reallife_sales_tab\": \"Sales\""), "sales tab: the tab's label is the one short word");
    }
}
