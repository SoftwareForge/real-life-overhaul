using System;

// The Rota summary's Demand row (CompanyApp.RotaDemand.cs) and the office price inputs it reads with the sheet (RotaGame.Price.cs), read
// as source with a variant that must fail for each rule, and the texts in the three required languages.
internal static partial class Program
{
    private static void RotaDemandSourceChecks()
    {
        DemandRowSources();
        DemandPriceSources();
        DemandLocales();
    }

    private static void DemandRowSources()
    {
        string brief = SurveySource("CompanyApp.RotaBrief.cs"), row = SurveySource("CompanyApp.RotaDemand.cs");
        string m(string c) => MemberText(c, "private void RotaDemandRow(");
        BriefRule("the summary writes the Demand row after the Replace rows and before the Plan row", brief,
            c => SurveyOrder(MemberText(c, "private void RotaSummary("), "RotaReplaceRows(box, card, sheet, index, onPlan);", "RotaDemandRow(box, sheet, index);",
                "\"reallife_rota_brief_plan\""),
            "RotaDemandRow(box, sheet, index);", string.Empty);
        const string guard = "if (index != l.Recommended || !shop.HasCustomers || sheet.DemandKind == 0";
        Func<string, bool> guarded = c => SurveyOrder(m(c), guard, "return;", "RotaServes(shop)", "box.Row(\"reallife_rota_brief_demand\"");
        BriefRule("the row stands on the recommended plan only", row, guarded, "index != l.Recommended", "index != 0");
        BriefRule("the row is for a business with customers only", row, guarded, "!shop.HasCustomers", "shop.Stations == 0");
        BriefRule("the row is for the office and retail calculators only", row, guarded, "sheet.DemandKind == 0", "sheet.DemandKind < 0");
        BriefRule("the over hours are the recommended plan's open hours over what the stations serve, shown by the quarter rule", row,
            c => SurveyOrder(m(c), "int cap = RotaServes(shop);", "RotaOverCapacity.Over(rung.Open, shop.Wanting, cap, out int open)",
                "if (!RotaOverCapacity.Shows(over, open))", "return;", "box.Row(\"reallife_rota_brief_demand\""),
            "RotaOverCapacity.Shows(over, open)", "true || RotaOverCapacity.Shows(over, open)");
        BriefRule("the busiest hour is the box line's own: customers or wanting, whichever is more, over every cell", row,
            c => SurveyOrder(m(c), "cell < RotaCatalogue.Cells", "System.Math.Max(peak, System.Math.Max(shop.Customers[cell], shop.Wanting[cell]))",
                "\"peak\", peak.ToString()"),
            "shop.Wanting[cell])", "0)");
        BriefRule("the row's words carry the over hours, the open hours, the busiest hour and what the stations serve", row,
            c => SurveyOrder(m(c), "CompanyText.Fill(\"reallife_rota_brief_demand_over\"", "\"over\", over.ToString()", "\"open\", open.ToString()",
                "\"peak\", peak.ToString()", "\"cap\", cap.ToString()"),
            "\"cap\", cap.ToString()", "\"cap\", peak.ToString()");
        BriefRule("the row is plain, never a warning colour: nothing is wrong", row,
            c => c.Contains("box.Row(\"reallife_rota_brief_demand\", CompanyText.Fill(") && !c.Contains("CellTone") && !c.Contains("TableRow."),
            "box.Row(\"reallife_rota_brief_demand\", CompanyText.Fill(", "box.Row(\"reallife_rota_brief_demand\", CellTone.Yellow, CompanyText.Fill(");
        Func<string, bool> price = c => SurveyOrder(m(c), "box.Row(\"reallife_rota_brief_demand\"", "if (sheet.DemandKind != 2)", "return;",
            "RotaOverCapacity.Advise(sheet.Price, shop.Content, rung.Open, rung.Served, shop.Wanting)", "if (!a.Known)", "return;", "box.Note(");
        BriefRule("the price line is for an office only", row, price, "sheet.DemandKind != 2", "sheet.DemandKind == 0");
        BriefRule("the price line needs the price inputs read", row, price, "if (!a.Known)", "if (false)");
        BriefRule("a better price is named with the price, the current one, the share and the gain; else the current price earns most", row,
            c => SurveyOrder(m(c), "box.Note(a.Better", "CompanyText.Fill(\"reallife_rota_brief_demand_price\"", "\"price\", CompanyText.Wage(a.Best)",
                "\"now\", CompanyText.Wage(a.Now)", "\"share\", a.SharePercent.ToString()", "\"gain\", RotaMoney(a.Gain)",
                "CompanyText.T(\"reallife_rota_brief_demand_kept\", \"now\", CompanyText.Wage(a.Now))"),
            "RotaMoney(a.Gain)", "a.Gain.ToString()");
        BriefRule("the price is named only when it pays enough", row,
            c => SurveyOrder(m(c), "box.Note(a.Better", "reallife_rota_brief_demand_price"), "box.Note(a.Better", "box.Note(a.Known");
        Check(SurveyLines(row) <= 120 && SurveyLines(brief) <= 400, "rota demand: the row's file stays small and the summary's in size");
    }

    private static void DemandPriceSources()
    {
        string read = SurveySource("RotaGame.Read.cs"), p = SurveySource("RotaGame.Price.cs"), sheet = SurveySource("RotaGame.cs");
        string m(string c) => MemberText(c, "private static void ReadPrice(");
        string low(string c) => MemberText(c, "private static float LowestOther(");
        BriefRule("the reader reads the price right after the worth, before the stock", read,
            c => SurveyOrder(MemberText(c, "public static void Read(RotaSheet sheet"), "ReadWorth(sheet, reg);", "ReadPrice(sheet, reg);", "ReadStock(sheet, reg);"),
            "ReadPrice(sheet, reg);", string.Empty);
        BriefRule("the sheet keeps the price inputs and the calculator's kind", sheet,
            c => c.Contains("public readonly RotaPriceRead Price = new RotaPriceRead();") && c.Contains("public int DemandKind;"),
            "public int DemandKind;", "public int Kind;");
        BriefRule("the price inputs are unknown before anything is read", p,
            c => SurveyOrder(m(c), "RotaPriceRead read = sheet.Price;", "read.Known = false;", "sheet.DemandKind = 0;", "try", "read.Known = true;"),
            "read.Known = false;\n", "\n");
        const string kind = "sheet.DemandKind = calculator is CustomerEntriesCalculatorOffice ? 2\n"
            + "                    : calculator is CustomerEntriesCalculatorRetail && !(calculator is CustomerEntriesCalculatorCinemaTheater) ? 1 : 0;";
        Func<string, bool> kinds = c => SurveyOrder(m(c), "CustomerEntriesCalculatorFactory.GetCustomerEntriesCalculator(reg)", kind);
        BriefRule("the calculator's kind: 2 office, 1 retail (its subclasses too, but cinemas and theatres), else 0", p, kinds,
            "calculator is CustomerEntriesCalculatorRetail && ", "calculator is CustomerEntriesCalculatorOffice && ");
        // CustomerEntriesCalculatorCinemaTheater derives from the retail calculator: cinemas and theatres get no row (spec).
        BriefRule("cinemas and theatres are no retail here: no row", p, kinds,
            " && !(calculator is CustomerEntriesCalculatorCinemaTheater)", string.Empty);
        BriefRule("prices are read for an office only, of its first product, in its district", p,
            c => SurveyOrder(m(c), "reg.cachedAvailableProducts", "products[0]", "GameRegistrations.District(reg)", "if (sheet.DemandKind != 2 || string.IsNullOrEmpty(item) || district == null)", "return;",
                "read.Known = true;"),
            "sheet.DemandKind != 2 ||", string.Empty);
        BriefRule("the price and R are the game's, in hundredths; R the default or a lower price of another seller", p,
            c => SurveyOrder(m(c), "ItemHelper.GetDefaultMarketPrice(item)", "LowestOther(item, district, reg)", "Mathf.Min(", "Mathf.RoundToInt(ItemHelper.GetPrice(item, reg) * 100f)",
                "Mathf.RoundToInt(reference * 100f)"),
            "Mathf.Min(", "Mathf.Max(");
        BriefRule("each class's limit: the class index or the district's average, 300 more for a monopoly", p,
            c => SurveyOrder(m(c), "CitizenHelper.averagePriceIndicesInNeighborhoods[district] * 1000f",
                "ProductMarketHelper.CanNeighborhoodHaveItemDemand(district, item) && ItemHelper.HasPlayerMonopoly(item, district)",
                "RotaOverCapacity.RelPerMille(1200, average, monopoly)", "RotaOverCapacity.RelPerMille(1400, average, monopoly)", "RotaOverCapacity.RelPerMille(1700, average, monopoly)"),
            "RotaOverCapacity.RelPerMille(1400, average", "RotaOverCapacity.RelPerMille(1200, average");
        BriefRule("the class odds are the district's own percentages", p,
            c => SurveyOrder(m(c), "DistrictData(district)", "RotaOverCapacity.ClassOdds(", "workingClassPercentage", "middleClassPercentage", "upperClassClassPercentage", "read.Odds)")
                 && SurveyOrder(MemberText(c, "private static NeighborhoodData DistrictData("), "NeighborhoodHelper.NeighborhoodsData", ".neighbourhood == district"),
            "upperClassClassPercentage", "middleClassPercentage");
        BriefRule("the class odds are of the business's own district", p,
            c => SurveyOrder(MemberText(c, "private static NeighborhoodData DistrictData("), "NeighborhoodHelper.NeighborhoodsData", ".neighbourhood == district"),
            ".neighbourhood == district", ".neighbourhood != null");
        BriefRule("a fault leaves the inputs unknown and warns once a session", p,
            c => c.Contains("private static bool _priceWarned;") && SurveyOrder(m(c), "read.Known = true;", "catch (Exception e)", "read.Known = false;", "if (!_priceWarned)",
                "_priceWarned = true;", "Logger?.Warn("),
            "_priceWarned = true;", string.Empty);
        BriefRule("the lowest price leaves this business out", p,
            c => SurveyOrder(low(c), "b == null || b == own ||", "continue;"), "b == own ||", string.Empty);
        Func<string, bool> rules = c => SurveyOrder(low(c), "b.temporarilyClosed", "b.retailPrices == null", "string.IsNullOrEmpty(b.BusinessName)", "price.itemName != item",
            "price.price <= 0f", "GameRegistrations.District(b) != district", "!b.RentedByPlayer && PlayerItemPurchaser.GetShelfFillState(item, b) <= 0f", "least < 0f || price.price < least");
        BriefRule("the lowest price keeps the game's rules: open, priced, named, in the district", p, rules, "b.temporarilyClosed", "b.Shut");
        BriefRule("the lowest price counts another seller only with goods on its shelf or the player's", p, rules, "!b.RentedByPlayer &&", string.Empty);
        Check(SurveyLines(p) <= 150, "rota demand: the price reader stays small");
    }

    private static readonly string[] DemandKeys =
    {
        "reallife_rota_brief_demand", "reallife_rota_brief_demand_over", "reallife_rota_brief_demand_price", "reallife_rota_brief_demand_kept"
    };

    private static void DemandLocales()
    {
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            var t = LocaleFile(code);
            int missing = 0, dashes = 0;
            foreach (string k in DemandKeys)
            {
                if (!t.TryGetValue(k, out string v) || v.Length == 0)
                {
                    missing++;
                    continue;
                }
                dashes += v.Contains(" - ") || v.Contains("–") || v.Contains("—") ? 1 : 0;
            }
            bool places = t.TryGetValue("reallife_rota_brief_demand_over", out string over) && over.Contains("{over}") && over.Contains("{open}") && over.Contains("{peak}") && over.Contains("{cap}")
                && t.TryGetValue("reallife_rota_brief_demand_price", out string price) && price.Contains("{price}") && price.Contains("{now}") && price.Contains("{share}") && price.Contains("{gain}")
                && t.TryGetValue("reallife_rota_brief_demand_kept", out string kept) && kept.Contains("{now}");
            string next = t.TryGetValue("reallife_changes_next", out string n) ? n : string.Empty;
            Check(missing == 0 && dashes == 0 && places && !next.Contains("–") && !next.Contains("—"),
                "rota demand (" + code + "): the texts are there with their places for words, none with a dash (" + missing + " missing, " + dashes + " dashes)");
        }
        var texts = LocaleFile("en");
        string en(string k) => texts.TryGetValue(k, out string v) ? v : string.Empty;
        Check(en("reallife_rota_brief_demand") == "Demand"
              && en("reallife_rota_brief_demand_over") == "Over capacity in {over} of {open} open hours (busiest {peak}, stations serve {cap}): ads add nothing then, more stations or a higher price would."
              && en("reallife_rota_brief_demand_price") == "At {price} (now {now}) {share}% of customers pay: about {gain}/wk more."
              && en("reallife_rota_brief_demand_kept") == "Your price {now} already earns most at this demand.",
            "rota demand: the English texts read as the brief gives them");
        Check(en("reallife_changes_next").EndsWith("The Rota summary says when a business has more customers than its stations serve, so ads add nothing then, and for an office the price that would earn most.", StringComparison.Ordinal),
            "rota demand: the What's new row for the next version tells of it");
    }
}
