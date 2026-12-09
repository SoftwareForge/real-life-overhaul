using System;
using RealLifeOverhaul.Economy;

// Where the player orders: the purchasing agents' "Sold / Need" cell and the deliveries note carry the sheet's need. The cell's words
// (game-free), then the two places read as source, each rule shown to fail for a variant that breaks it.
internal static partial class Program
{
    private static void SalesOrderChecks()
    {
        SalesOrderWords();
        SalesOrderSource();
        SalesOrderLocales();
    }

    private static void SalesOrderWords()
    {
        Check(SalesText.SoldNeed(412, 495) == "412 \u2192 495", "sales order: sold and need read '412 \u2192 495'");
        Check(SalesText.SoldNeed(412, -1) == "412", "sales order: no need (a made good, no sheet) is the sold figure alone");
        Check(SalesText.SoldNeed(0, 0) == "0 \u2192 0", "sales order: a good sold none with no need is '0 \u2192 0', not hidden");
        Check(SalesText.SoldNeed(0, 7) == "0 \u2192 7", "sales order: a need with no sales is shown");
        Check(SalesText.SoldNeed(1234, 2000, n => "<" + n + ">") == "<1234> \u2192 <2000>", "sales order: both figures go through the caller's number format");
        Check(SalesText.SoldNeed(5, -1, n => "<" + n + ">") == "<5>", "sales order: the sold figure alone is formatted too");
        Check(SalesText.NeedNote(-1) == "-", "sales order: the deliveries note has a dash for no need");
        Check(SalesText.NeedNote(495) == "495", "sales order: the deliveries note has the whole number");
        Check(SalesText.NeedNote(0) == "0", "sales order: a need of none is 0, not a dash");
        Check(SalesText.NeedNote(1234, n => "<" + n + ">") == "<1234>", "sales order: the note's number goes through the caller's format");
    }

    private static void SalesOrderSource()
    {
        string market = ScriptText(@"Ui\BizMan\BizManScreen.Market.cs").Replace("\r\n", "\n"), managers = ScriptText(@"Ui\BizMan\Ops\BizManScreen.Managers.cs").Replace("\r\n", "\n");
        Check(market.Length > 0 && managers.Length > 0, "sales order: the sources are found");
        string table = MemberText(managers, "private void BuyTable(");
        SalesRule("the buy table's fourth figure column is titled Sold / Need", table,
            c => c.Contains("UiText.T(\"reallife_ui_bizops_col_soldneed\"), Kind = UiCellKind.Figure, Width = 120f"),
            "reallife_ui_bizops_col_soldneed", "reallife_ui_bizops_col_sold");
        SalesRule("the buy table still has its nine columns", table,
            c => Occurs(c, "new UiDataColumn") == 9,
            "new UiDataColumn { Title = UiText.T(\"reallife_ui_bizops_col_index\")", "new UiDataColumn {}, new UiDataColumn { Title = UiText.T(\"reallife_ui_bizops_col_index\")");
        SalesRule("the market's four figures end with the sold and need cell, not the game's sold figure alone", market,
            c => SurveyOrder(MemberText(c, "private static string[] ImportFigures("), "importPriceIndex", "amountOrderedLastWeek", "SoldNeed(item)")
                 && !MemberText(c, "private static string[] ImportFigures(").Contains("FinancialSummaryHelper.ProductsSoldLastWeek"),
            "SoldNeed(item)", "FinancialSummaryHelper.ProductsSoldLastWeek(item).ToFormattedNumber()");
        SalesRule("the cell reads the sheet, and a made good or no sheet gives the sold figure alone", market,
            c => SurveyOrder(MemberText(c, "private static string SoldNeed("), "FinancialSummaryHelper.ProductsSoldLastWeek(item)", "CompanyDirector.Instance?.Sales",
                "SalesText.SoldNeed(", "sheet.Makes(item)", "sheet.NeedOf(item)", "Formatted"),
            "sheet.Makes(item)", "false");
        SalesRule("a cell is read once per draw of the table, never per frame: the sheet is the director's cached one", market,
            c => !MemberText(c, "private static string SoldNeed(").Contains("SalesGame.ReadLines") && !MemberText(c, "private static string SoldNeed(").Contains("SalesSheet.Build"),
            "sheet.NeedOf(item)", "SalesGame.ReadLines(null, 0)");
        SalesRule("the deliveries note adds the business's own need as one more part", market,
            c => SurveyOrder(MemberText(c, "private static string WholesaleNote("), "BuildingHelper.GetBuildingRegistration(g.businessAddress)", "return Joined(", "NeedFor(item, business)")
                 && MemberText(c, "private static string Joined(").Contains("reallife_sales_note_need"),
            "NeedFor(item, business)", "\"-\"");
        SalesRule("the need is that business's: NeedIn with the business's sheet key, a dash when it is not known", market,
            c => SurveyOrder(MemberText(c, "private static string NeedFor("), "CompanyDirector.Instance?.Sales", "SalesText.NeedNote(", "sheet.NeedIn(item, SalesGame.KeyOf(business))", "Formatted"),
            "SalesGame.KeyOf(business)", "business.Address");
        SalesRule("the note's need is added after the game's four labels", market,
            c => SurveyOrder(MemberText(c, "private static string Joined("), "bizman_purchasingagents_products_sold_last_week", "Noted.Add(UiText.Fill(\"reallife_sales_note_need\"", "string.Join(\", \", Noted)"),
            "Noted.Add(UiText.Fill(\"reallife_sales_note_need\"", "Noted.Insert(0, UiText.Fill(\"reallife_sales_note_need\"");
        Check(market.Split('\n').Length <= 500, "sales order: BizManScreen.Market.cs stays within about 500 lines");
        string guide = ScriptText(@"Economy\Company\CompanyGuide.cs").Replace("\r\n", "\n");
        SalesRule("the guide's figures for the sales buffer come from the buffers' own constants", guide,
            c => c.Contains("Fact(\"co_sales_default\", () => Whole(SalesBuffers.Default))") && c.Contains("Fact(\"co_sales_most\", () => Whole(SalesBuffers.Most))")
                 && c.Contains("Fact(\"co_sales_step\", () => Whole(SalesBuffers.Step))"),
            "Whole(SalesBuffers.Most)", "Whole(200)");
    }

    // The new keys are in en.json, and the Guide names the Sales tab and carries the figures it is given.
    private static void SalesOrderLocales()
    {
        string en = System.IO.File.ReadAllText(System.IO.Path.Combine(LocalesFolder(), "en.json"));
        foreach (string key in new[] { "reallife_ui_bizops_col_soldneed", "reallife_sales_note_need" })
        {
            Check(en.Contains("\"" + key + "\":"), "sales order: " + key + " is in en.json");
        }
        Check(en.Contains("\"reallife_ui_bizops_col_soldneed\": \"Sold / Need\""), "sales order: the column's title is Sold / Need");
        Check(en.Contains("\"reallife_sales_note_need\": \"Need/wk: {need}\""), "sales order: the note's label is Need/wk with the figure");
        string guide = System.Text.RegularExpressions.Regex.Match(en, "\"reallife_guide_economy_company_sales\": \"(.*?)\",?\r?\n").Groups[1].Value;
        Check(guide.Length > 0 && guide.StartsWith("# Sales\\n- ", StringComparison.Ordinal) && guide.Contains("<b>Sales</b>") && guide.Contains("{co_sales_default}") && guide.Contains("{co_sales_most}") && guide.Contains("{co_sales_step}"),
            "sales order: the Sales part of the company guide is a part of its own that names the tab and takes its figures from the facts");
        Check(!guide.Contains("agent"), "sales order: the guide says the purchasing plan, not the word agent");
        string features = ScriptText(@"Meta\FeatureList.Economy.cs").Replace("\r\n", "\n");
        SalesRule("the company's guide page gets the Sales part after its last licence line, its own text untouched in every language", features,
            c => c.Contains(".Help(\"reallife_guide_economy_company\")\n                .HelpLine(\"co_lic_hours\", \"reallife_guide_economy_company_sales\")"),
            "HelpLine(\"co_lic_hours\", \"reallife_guide_economy_company_sales\")", "HelpLine(\"co_lic_hours\", \"reallife_guide_economy_company_x\")");
        Check(RealLifeOverhaul.Meta.GuideLines.Insert("a\n- x {f}\n\n# Next\n", "f", "# Sales\n- y") == "a\n- x {f}\n# Sales\n- y\n\n# Next\n", "sales order: the Sales part lands before the next heading");
    }
}
