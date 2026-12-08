using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy;

// The owner sets each stop's minimum amounts on the game's own Logistics Managers page and looked the stop's stock and sales up elsewhere. Now
// StopSalesPage puts "In shop" and "Sold/day" right of "Runs out in" on every stop's card (StopSales: the maths and the columns' places, game-free).
// The page is the game's own, so its checks read the sources, each with a variant that must fail.
internal static partial class Program
{
    private static void StopSalesChecks()
    {
        StopSalesWhich();
        StopSalesWeek();
        StopSalesWords();
        StopSalesColumns();
        StopSalesSources();
        StopSalesSort();
        StopSalesHeadGap();
    }

    private static void StopSalesWhich()
    {
        Check(StopSales.Sells(false, true, false) && !StopSales.Sells(true, true, false) && !StopSales.Sells(false, false, false) && !StopSales.Sells(false, true, true),
            "stop sales: sales are read for the player's business with takings only, never an exporter or a factory");
        Check(StopSales.Holds(true, true, false) && !StopSales.Holds(false, true, false) && !StopSales.Holds(true, false, false) && !StopSales.Holds(true, true, true),
            "stop sales: stock is read for a place of the player's found, never an exporter's");
    }

    private static void StopSalesWeek()
    {
        Check(StopSales.InWeek(99, 100) && StopSales.InWeek(93, 100) && !StopSales.InWeek(100, 100) && !StopSales.InWeek(92, 100) && !StopSales.InWeek(101, 100),
            "stop sales: the week is the seven days before today; today, still filling, is left out");
        int seen = StopSales.Seen(StopSales.Seen(StopSales.Seen(0, 99, 100), 93, 100), 99, 100);
        Check(seen == ((1 << 0) | (1 << 6)) && StopSales.DaysSeen(seen) == 2 && StopSales.Seen(seen, 100, 100) == seen && StopSales.Seen(seen, 50, 100) == seen,
            "stop sales: a day of the week is counted once, a day outside it not at all");
        Check(StopSales.DaysSeen(0) == 0 && StopSales.DaysSeen(-1) == StopSales.Days, "stop sales: no more days than the week has");
        Check(StopSales.PerDay(70, 127) == 10f && StopSales.PerDay(9, 7) == 3f && StopSales.PerDay(5, 0) == 0f && StopSales.PerDay(-4, 1) == 0f,
            "stop sales: sold a day over the days with a record (a shop of three days: those three), none without a record");
        // A shop's history as the game keeps it: a day each, today's filling and a day of the week before left out.
        var days = new[] { 91, 92, 93, 95, 99, 100 };
        var sold = new[] { 500, 500, 14, 21, 7, 300 };
        int s = 0, total = 0;
        for (int i = 0; i < days.Length; i++)
        {
            s = StopSales.Seen(s, days[i], 100);
            total += StopSales.InWeek(days[i], 100) ? sold[i] : 0;
        }
        Check(total == 42 && StopSales.DaysSeen(s) == 3 && StopSales.Tenths(StopSales.PerDay(total, s)) == 140, "stop sales: a shop's week read from its history: 14 a day");
    }

    private static void StopSalesWords()
    {
        Check(StopSales.Tenths(3.44f) == 34 && StopSales.Tenths(3.45f) == 35 && StopSales.Tenths(-2f) == 0 && StopSales.Tenths(41.04f) == 410, "stop sales: a day's sales in tenths, rounded");
        Check(StopSales.Figure(34) == "3.4" && StopSales.Figure(30) == "3" && StopSales.Figure(0) == "0" && StopSales.Figure(99) == "9.9" && StopSales.Figure(100) == "10"
              && StopSales.Figure(415) == "42" && StopSales.Figure(414) == "41" && StopSales.Figure(-1) == StopSales.Nothing,
            "stop sales: under ten a fraction to one place, else whole; none read is the dash");
        Check(StopSales.Stock(312) == "312" && StopSales.Stock(0) == "0" && StopSales.Stock(-1) == StopSales.Nothing && StopSales.Nothing == "–", "stop sales: the stock, or the dash");
    }

    private static void StopSalesColumns()
    {
        StopSales.Span(-1, 100f, 300f, 50f, out float a0, out float a1);
        StopSales.Span(0, 100f, 300f, 50f, out float b0, out float b1);
        StopSales.Span(1, 100f, 300f, 50f, out float c0, out float c1);
        StopSales.Span(1, 100f, 300f, 900f, out float d0, out float d1);
        StopSales.Span(0, 100f, 300f, -5f, out float e0, out float e1);
        StopSales.Span(-1, 100f, 300f, 260f, out float h0, out float h1);
        StopSales.Span(0, 100f, 300f, 260f, out float i0, out float i1);
        Check(a0 == 100f && a1 == 150f && b0 == 175f && b1 == 225f && c0 == 250f && c1 == 300f && e0 == 200f && e1 == 200f,
            "stop sales: where a text's words stand by its alignment");
        Check(d0 == -600f && d1 == 300f && h0 == 100f && h1 == 360f && i0 == 70f && i1 == 330f,
            "stop sales: words wider than their rect overflow it by their alignment, as the game's do (the rect's edge is not where they end)");
        Check(StopSales.Form(236f, 100f, 180f, 12f) == StopSales.Columns && StopSales.Form(235.9f, 100f, 180f, 12f) == StopSales.Combined
              && StopSales.Form(204f, 100f, 180f, 12f) == StopSales.Combined && StopSales.Form(203.9f, 100f, 180f, 12f) == StopSales.Hidden,
            "stop sales: two columns where both fit with their gaps, else the combined label, else none");
        StopSales.Place(1000f, 1600f, StopSales.Columns, 100f, 180f, 12f, out float f, out float g, out float w);
        Check(w == 136f && f == 1080f && g == 1228f, "stop sales: a wide card keeps the columns close right of Runs out in, each a little wider than its words");
        StopSales.Place(1000f, 1236f, StopSales.Columns, 100f, 180f, 12f, out f, out g, out w);
        Check(w == 100f && f == 1062f && g == 1174f, "stop sales: a narrow card splits its room");
        StopSales.Place(1000f, 1210f, StopSales.Combined, 100f, 180f, 12f, out f, out g, out w);
        Check(w == 186f && f == 1105f && g == f, "stop sales: the combined label in the room's start");
        StopSales.Place(1000f, 1010f, StopSales.Hidden, 100f, 180f, 12f, out f, out g, out w);
        Check(w == 0f, "stop sales: no label, no width");
        Check(ColumnsKeepClear(), "stop sales: over 20,000 rooms, every label is as wide as its words and clear of the words beside it by a gap");
    }

    private static bool ColumnsKeepClear()
    {
        var random = new Random(7);
        for (int i = 0; i < 20000; i++)
        {
            float left = (float)(random.NextDouble() * 2000.0), room = (float)(random.NextDouble() * 900.0), gap = 4f + (float)(random.NextDouble() * 20.0);
            float column = 20f + (float)(random.NextDouble() * 200.0), both = column + (float)(random.NextDouble() * 200.0);
            int form = StopSales.Form(room, column, both, gap);
            StopSales.Place(left, left + room, form, column, both, gap, out float first, out float second, out float width);
            float need = form == StopSales.Columns ? column : both, end = (form == StopSales.Columns ? second : first) + width / 2f;
            if (form != StopSales.Hidden && (width < need - 0.01f || first - width / 2f < left + gap - 0.01f || end > left + room - gap + 0.01f
                || (form == StopSales.Columns && second - width / 2f < first + width / 2f + gap - 0.01f)))
            {
                return false;
            }
        }
        return true;
    }

    private static void StopSalesSources()
    {
        string page = ModSource(@"Economy\Logistics\StopSalesPage.cs"), layout = ModSource(@"Economy\Logistics\StopSalesPage.Layout.cs");
        string labels = ModSource(@"Economy\Logistics\StopSalesPage.Labels.cs");
        string director = ModSource(@"Ui\UiDirector.cs"), contract = ModSource(@"Core\GameContract.Logistics.cs");
        Check(contract.Contains("StopUiCards = Optional(Field(TripsPart, Game, LogisticsUi, \"_destinationEntries\", \"List<LogisticsManagerDestinationUI>\"))")
              && contract.Contains("StopUiPlan = Optional(Field(TripsPart, Game, StopUi, \"_currentPlan\", \"LogisticsManagerPlan\"))")
              && contract.Contains("StopUiIndex = Optional(Field(TripsPart, Game, StopUi, \"_destinationIndex\", \"Int32\"))"),
            "stop sales: the page's cards, a card's route and its place are optional lines of the game contract");
        Check(Tended(page, director), "stop sales: looked at once a second from the interface director, only while the game's page is on screen and the kit does not draw BizMan; gone with the city");
        Check(!Tended(page, director.Replace("Economy.StopSalesPage.Keep(!BizManKit.Showing);", "Economy.StopSalesPage.Keep(true);")), "stop sales: labels kept while the kit draws BizMan are found");
        Check(!Tended(page.Replace("if (!wanted || !global::UI.Smartphone.FullMenu.IsOpen || !_ui.gameObject.activeInHierarchy)", "if (false)"), director),
            "stop sales: cards tended with the page off screen are found");
        Check(!Tended(page, director.Replace("Economy.StopSalesPage.Remove();", "")), "stop sales: labels left behind by a city going are found");
        Check(Guarded(page), "stop sales: a missing game member or a fault is one line in Player.log, the labels gone and the page off for the session");
        Check(!Guarded(page.Replace("|| GameContract.StopUiIndex.Field == null", "")), "stop sales: a page read without a card's place in its route is found");
        Check(!Guarded(page.Replace("_failed = true;\r\n            UiClone.Fallback", "UiClone.Fallback").Replace("_failed = true;\n            UiClone.Fallback", "UiClone.Fallback")),
            "stop sales: a page that tries again after a fault is found");
        Check(!Guarded(page.Replace("Off(\"the stock and sales on the game's Logistics Managers page failed (\" + FaultWords.Of(e) + \")\");", "")), "stop sales: a fault swallowed is found");
        Check(ReadAsGame(page), "stop sales: the stock is the game's own count of the stop, the sales the week before today, read once a card and written only on a change");
        Check(!ReadAsGame(page.Replace("if (count != r.Count || tenths != r.Tenths || card.Form != r.Form)", "if (true)")), "stop sales: figures written every second are found");
        Check(!ReadAsGame(page.Replace("!StopSales.InWeek(day.dayNumber, today)", "day.dayNumber < today - StopSales.Days")), "stop sales: today's unfinished sales counted are found");
        Check(!ReadAsGame(page.Replace("BuildingHelper.CountTotalResourcesInStock(reg.Address, r.Item)", "BuildingHelper.CountResourcesInPallets(reg.Address, r.Item)")),
            "stop sales: a stock read otherwise than the game's own stop is found");
        Check(LaidOut(layout, labels), "stop sales: the labels stand outside the rows' layout, placed again only when the room changed, measured on the feature's own copies");
        Check(!LaidOut(layout, labels.Replace("copy.AddComponent<LayoutElement>().ignoreLayout = true;", "")), "stop sales: labels a row's layout makes room for are found");
        Check(!LaidOut(layout.Replace("if (!card.Dirty && card.Settle <= 0 && card.Form >= 0 && card.Count == card.Lines.Count", "if (false && card.Form >= 0 && card.Count == card.Lines.Count"), labels),
            "stop sales: labels placed again every second are found");
        Check(!LaidOut(layout.Replace("TMP_Text head = card.HeadA != null ? card.HeadA : card.Lines[0].A, value = card.Lines[0].A;",
            "TMP_Text head = card.HeadRuns, value = card.Lines[0].Stock;"), labels), "stop sales: the game's own words measured (which takes their words for the moment) are found");
        Check(Told(layout), "stop sales: no room is one line, once; with Developer diagnostics, once a session, the row's width, the columns and the mode");
        Check(!Told(layout.Replace("if (!_said && card.Settle == 0 && Meta.Dev.Verbose)", "if (!_said && card.Settle == 0)")), "stop sales: the line written without Developer diagnostics is found");
        Check(!Told(layout.Replace("_said = true;", "")), "stop sales: the line written again and again is found");
        Check(!Told(layout.Replace("_toldNarrow = true;", "")), "stop sales: no room told every second is found");
        // Fix round 1: the review's findings.
        Check(ScanCheap(layout), "stop sales: a second with nothing changed is a look at the first row and returns; the full scan skips the feature's labels by reference, no name read");
        Check(!ScanCheap(layout.Replace("if (child == ownA || child == ownB || !child.gameObject.activeSelf", "if (child.name.StartsWith(Mark, StringComparison.Ordinal) || !child.gameObject.activeSelf")),
            "stop sales: a child's name read each second (an allocation) is found");
        Check(!ScanCheap(layout.Replace("            if (Room(card, far))", "            if (false)").Replace("            MakeHead(card);", "            MakeHead(card);\n            Room(card, 0f);")),
            "stop sales: the full scan before the look whether anything changed is found");
        Check(SameScaled(layout), "stop sales: a change in the room is compared in the canvas's own units");
        Check(!SameScaled(layout.Replace("< 0.5f * scale;", "< 0.5f;")), "stop sales: a tolerance in world units is found");
        Check(OneFault(page, labels), "stop sales: after a fault no more rows are taken on, so one line and no labels left behind");
        Check(!OneFault(page, labels.Replace("            if (_failed)\r\n            {\r\n                return false;", "            if (false)\r\n            {\r\n                return false;")
            .Replace("            if (_failed)\n            {\n                return false;", "            if (false)\n            {\n                return false;")), "stop sales: rows taken on after a fault are found");
        Check(MeasureReady(layout), "stop sales: a measure that read nothing shows nothing and tries again a second later");
        Check(!MeasureReady(layout.Replace("return card.Column > 0f && card.Both > 0f;", "return true;")), "stop sales: labels placed on a failed measure are found");
        Check(!MeasureReady(layout.Replace("        private static void Unready(Card card)\r\n        {\r\n            card.Dirty = true;", "        private static void Unready(Card card)\r\n        {")
            .Replace("        private static void Unready(Card card)\n        {\n            card.Dirty = true;", "        private static void Unready(Card card)\n        {")),
            "stop sales: a failed measure never tried again is found");
        Check(!Told(layout.Replace("if (card.Form == StopSales.Hidden && card.Settle == 0 && !_toldNarrow)", "if (card.Form == StopSales.Hidden && !_toldNarrow)")),
            "stop sales: no room told before the game laid the rows is found");
        Check(StripsInOrder(labels), "stop sales: the template's components go one another needs last");
        Check(!StripsInOrder(labels.Replace("if (NeededBy(c, all))", "if (false)")), "stop sales: components taken off while another needs them are found");
        Check(StopSalesTexts(), "stop sales: the column's head, the combined label and a day's figure in English, Portuguese and Chinese, with their places kept");
        Check(Lines(page) <= 400 && Lines(layout) <= 400 && Lines(labels) <= 400 && Lines(ModSource(@"Economy\Logistics\StopSalesPage.Sort.cs")) <= 400
              && Lines(ModSource(@"Economy\Logistics\StopSales.cs")) <= 400, "stop sales: each file stays short");
    }

    private static int Lines(string code) => code.Split('\n').Length;

    private static bool Tended(string page, string director)
    {
        string keep = MemberText(page, "public static void Keep(bool wanted)"), tend = MemberText(page, "private static void Tend(Card card)");
        int off = keep.IndexOf("if (!wanted || !global::UI.Smartphone.FullMenu.IsOpen || !_ui.gameObject.activeInHierarchy)", StringComparison.Ordinal);
        int sync = keep.IndexOf("Sync(", StringComparison.Ordinal);
        return off >= 0 && sync > off && keep.Contains("using var hotSpot = HotSpots.Time(Hot);")
            && tend.Contains("!card.Ui.gameObject.activeInHierarchy || !card.Rows.gameObject.activeInHierarchy")
            && director.Contains("Economy.StopSalesPage.Keep(!BizManKit.Showing);") && director.Contains("Economy.StopSalesPage.Remove();");
    }

    private static bool Guarded(string page)
    {
        string keep = MemberText(page, "public static void Keep(bool wanted)"), find = MemberText(page, "private static void Find()"), off = MemberText(page, "private static void Off(");
        bool offFirst = off.Contains("_failed = true;\r\n            UiClone.Fallback(") || off.Contains("_failed = true;\n            UiClone.Fallback(");
        return keep.Contains("if (_failed)") && keep.Contains("Off(\"the stock and sales on the game's Logistics Managers page failed (\" + FaultWords.Of(e) + \")\");")
            && find.Contains("GameContract.StopUiCards.Field == null || GameContract.StopUiPlan.Field == null || GameContract.StopUiIndex.Field == null")
            && offFirst && off.Contains("Remove();") && !MemberText(page, "public static void Remove()").Contains("_failed = false");
    }

    private static bool ReadAsGame(string page)
    {
        string values = MemberText(page, "private static void Values(Card card)"), week = MemberText(page, "private static int Week(");
        return values.Contains("BuildingHelper.CountTotalResourcesInStock(reg.Address, r.Item)") && values.Contains("if (count != r.Count || tenths != r.Tenths || card.Form != r.Form)")
            && values.Contains("StopSales.Holds(reg != null, GoingPublic.Mine(reg), exporter)") && values.Contains("StopSales.Sells(exporter, BusinessGame.IsBusiness(reg)")
            && values.Contains("int seen = sells ? Week(reg) : 0;") && week.Contains("!StopSales.InWeek(day.dayNumber, today)") && week.Contains("Sold.Clear();");
    }

    private static bool LaidOut(string layout, string labels)
    {
        string lay = MemberText(layout, "private static void Lay(Card card)"), measure = MemberText(layout, "private static bool Measure(Card card)");
        return MemberText(labels, "private static GameObject Template(").Contains("copy.AddComponent<LayoutElement>().ignoreLayout = true;")
            && lay.Contains("if (!card.Dirty && card.Settle <= 0 && card.Form >= 0 && card.Count == card.Lines.Count")
            && measure.Contains("TMP_Text head = card.HeadA != null ? card.HeadA : card.Lines[0].A, value = card.Lines[0].A;")
            && !measure.Contains("HeadRuns") && !measure.Contains(".Stock") && measure.Contains("head.text = string.Empty;");
    }

    private static bool ScanCheap(string layout)
    {
        string lay = MemberText(layout, "private static void Lay(Card card)"), scan = MemberText(layout, "private static void Scan(");
        int look = lay.IndexOf("if (!card.Dirty && card.Settle <= 0 && card.Form >= 0 && card.Count == card.Lines.Count", StringComparison.Ordinal);
        int room = lay.IndexOf("Room(card, far)", StringComparison.Ordinal);
        return look >= 0 && room > look && scan.Contains("if (child == ownA || child == ownB || !child.gameObject.activeSelf") && !scan.Contains(".name")
            && MemberText(layout, "private static bool Room(").Contains("Scan(r.Rect, r.A.transform, r.B.transform, pivot, ref left, ref right, ref pending);");
    }

    private static bool SameScaled(string layout)
    {
        return layout.Contains("private static bool Same(float a, float b, float scale) => !float.IsNaN(b) && Mathf.Abs(a - b) < 0.5f * scale;")
            && MemberText(layout, "private static void Lay(Card card)").Contains("Same(edge, card.Edge, scale) && Same(far, card.Far, scale)");
    }

    private static bool OneFault(string page, string labelsFile)
    {
        string make = MemberText(labelsFile, "private static bool MakeRow(Card card, Transform row)"), tend = MemberText(page, "private static void Tend(Card card)");
        int guard = make.IndexOf("if (_failed)", StringComparison.Ordinal), labels = make.IndexOf("Label(_value, row, NameA)", StringComparison.Ordinal);
        return guard >= 0 && labels > guard && tend.Contains("if (_failed)");
    }

    private static bool MeasureReady(string layout)
    {
        string lay = MemberText(layout, "private static void Lay(Card card)"), unready = MemberText(layout, "private static void Unready(Card card)");
        return MemberText(layout, "private static bool Measure(Card card)").Contains("return card.Column > 0f && card.Both > 0f;")
            && lay.Contains("if (!Measure(card))") && unready.Contains("card.Dirty = true;") && unready.Contains("Show(card.Lines[i].A, false);");
    }

    private static bool StripsInOrder(string labels)
    {
        string strip = MemberText(labels, "private static void StripAllBut(GameObject copy)");
        return MemberText(labels, "private static GameObject Template(").Contains("StripAllBut(copy);") && strip.Contains("if (NeededBy(c, all))")
            && strip.Contains("UnityEngine.Object.DestroyImmediate(c);") && MemberText(labels, "private static bool NeededBy(").Contains("typeof(RequireComponent)");
    }

    private static bool Told(string layout)
    {
        string lay = MemberText(layout, "private static void Lay(Card card)"), say = MemberText(layout, "private static void Say(");
        return lay.Contains("if (card.Form == StopSales.Hidden && card.Settle == 0 && !_toldNarrow)") && lay.Contains("_toldNarrow = true;") && lay.Contains("if (!_said && card.Settle == 0 && Meta.Dev.Verbose)")
            && say.Contains("_said = true;") && say.Contains("row width ") && say.Contains(", mode ");
    }

    private static bool StopSalesTexts()
    {
        var keys = new[] { "reallife_stopsales_sold_day", "reallife_stopsales_both", "reallife_stopsales_per_day", "reallife_ui_bizops_col_in_shop" };
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            Dictionary<string, string> texts = LocaleFile(code);
            foreach (string key in keys)
            {
                if (!texts.TryGetValue(key, out string t) || string.IsNullOrWhiteSpace(t) || t.Contains("–"))
                {
                    return false;
                }
            }
            if (!texts["reallife_stopsales_both"].Contains("{stock}") || !texts["reallife_stopsales_both"].Contains("{sold}") || !texts["reallife_stopsales_per_day"].Contains("{count}"))
            {
                return false;
            }
        }
        return true;
    }
}
