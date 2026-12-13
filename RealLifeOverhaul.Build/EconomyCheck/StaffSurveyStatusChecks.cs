using System;
using RealLifeOverhaul.Economy;
using RealLifeOverhaul.GameUi;

// The Rota list's Rota column is a status (StaffSurveyStatus): the worst open issue in its tone, the others after " · ". Red
// uncovered hours, orange a hire worth it, orange surplus, yellow a better plan, green optimal, a grey dash without staff or
// figures. The app's side is read as source; the plan line's full stop is checked against the locale files.
internal static partial class Program
{
    private static readonly StaffSurveyWords StatusWords = new StaffSurveyWords
    {
        Gaps = "Uncovered hours: {hours}", Hire = "Hire {who}", HireItem = "{count} {role}", Surplus = "Surplus: {count}", Idle = "Not on the rota: {count}", Clean = "Cleaning short: {hours} h", Floor = "Too dirty: {hours} h a week",
        Fill = "Fill gaps: {amount} a week", Better = "Better plan: +{amount} a week", Optimal = "Optimal", Money = m => "$" + (m / 100).ToString(System.Globalization.CultureInfo.InvariantCulture)
    };

    private static void StaffSurveyStatusChecks()
    {
        SurveyStatusFigures();
        SurveyStatusOrder();
        SurveyStatusThreshold();
        SurveyStatusGrey();
        SurveyStatusAdvised();
        SurveyStatusIdle();
        SurveyStatusClean();
        SurveyStatusSources();
        SurveyNeedsStop();
    }

    // A ready row with the week as it is and the best week with the people there are, in hundredths.
    private static StaffSurvey StatusRow(long asItIs, long best, int hires = 0, params int[] groups)
    {
        RotaLadderResult l = SurveyLadder(hires, RotaEnd.TooLittle, groups);
        l.Rungs[0].Sum.Net = asItIs;
        l.Rungs[1].Sum.Net = best;
        return StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, new string[0], null);
    }

    private static string SvStatus(StaffSurvey s, int staff, int gaps, out CellTone tone) => StaffSurveyStatus.Text(s, staff, gaps, StatusWords, out tone);

    private static void SurveyStatusFigures()
    {
        StaffSurvey s = StatusRow(200000, 260000);
        Check(s.AsItIs == 200000 && s.BestGain == 60000, "staff survey status: the row keeps the week as it is and what the best week with the people adds");
        StaffSurvey hires = StatusRow(0, 0, 3, 0, 1, 0);
        Check(hires.HireBy.Length == 2 && hires.HireBy[0].role == "Cashier" && hires.HireBy[0].count == 2 && hires.HireBy[1].role == "Stocker" && hires.HireBy[1].count == 1
              && hires.HireGroups.Length == 2 && hires.HireGroups[0] == "Cashier", "staff survey status: the hires are counted by role, in the ladder's order");
        RotaLadderResult noNow = SurveyLadder(0, RotaEnd.Covered);
        noNow.Rungs[0].Kind = RotaRungKind.Best;
        noNow.Rungs[1].Sum.Net = 500000;
        StaffSurvey odd = StaffSurvey.Summarize("p", 5, 0, noNow, null, SurveyRoles, new string[0], null);
        Check(odd.BestGain == 0 && StaffSurvey.Summarize("p", 5, 0, null, null, null, null, null).BestGain == 0,
            "staff survey status: without the week as it is (or any ladder) no better plan is claimed");
    }

    private static void SurveyStatusOrder()
    {
        StaffSurvey all = StatusRow(100000, 200000, 2, 0, 1);
        all.Surplus = new[] { "Neil" };
        Check(SvStatus(all, 4, 6, out CellTone t1) == "Uncovered hours: 6 · Hire 1 Cashier, 1 Stocker · Surplus: 1 · Better plan: +$1000 a week" && t1 == CellTone.Red,
            "staff survey status: every issue in order, worst first, in the worst one's tone (red)");
        StaffSurvey both = StatusRow(100000, 200000);
        both.Surplus = new[] { "Neil", "Ann" };
        Check(SvStatus(both, 4, 0, out CellTone t2) == "Surplus: 2 · Better plan: +$1000 a week" && t2 == CellTone.Orange,
            "staff survey status: surplus and a better plan: orange first, yellow after the dot");
        StaffSurvey hire = StatusRow(0, 0, 1, 2);
        Check(SvStatus(hire, 4, 0, out CellTone t3) == "Hire 1 Cleaner" && t3 == CellTone.Orange, "staff survey status: a hire worth it alone is orange");
        hire.HireMore = true;
        Check(SvStatus(hire, 4, 0, out _) == "Hire 1 Cleaner+", "staff survey status: a ladder at its limit marks the hire with a plus");
        StaffSurvey two = StatusRow(0, 0, 2, 0, 1);
        two.HireMore = true;
        Check(SvStatus(two, 4, 0, out _) == "Hire 1 Cashier, 1 Stocker+", "staff survey status: one plus for the whole hire, not one per role");
        Check(SvStatus(StatusRow(100000, 200000), 4, 0, out CellTone t4) == "Better plan: +$1000 a week" && t4 == CellTone.Yellow,
            "staff survey status: a better plan alone is yellow");
        StaffSurvey shortOnly = StatusRow(100000, 100000);
        shortOnly.Short = new[] { ("Cashier", 2) };
        Check(SvStatus(shortOnly, 4, 0, out CellTone t5) == "Optimal" && t5 == CellTone.Green, "staff survey status: heads short where no hire pays colour nothing: optimal, green");
        Check(SvStatus(StatusRow(100000, 100000), 4, 0, out CellTone t6) == "Optimal" && t6 == CellTone.Green, "staff survey status: nothing open is optimal, green");
        Check(StaffSurveyStatus.Rank(CellTone.Red) > StaffSurveyStatus.Rank(CellTone.Orange) && StaffSurveyStatus.Rank(CellTone.Orange) > StaffSurveyStatus.Rank(CellTone.Yellow)
              && StaffSurveyStatus.Rank(CellTone.Yellow) > StaffSurveyStatus.Rank(CellTone.Green) && double.IsNaN(StaffSurveyStatus.Rank(CellTone.Grey)),
            "staff survey status: the column sorts by the tone, worst first, the grey dash last");
        Check(StaffSurveyStatus.Join == " · ", "staff survey status: further issues follow after \" · \"");
        SurveyStatusSeverity();
    }

    // Within a tone the worse first: more uncovered hours, more hires (then surplus), a larger gain.
    private static void SurveyStatusSeverity()
    {
        StaffSurvey two = StatusRow(0, 0, 2, 0, 1), one = StatusRow(0, 0, 1, 0), most = StatusRow(0, 0, 1, 0), surplus = StatusRow(100000, 100000);
        most.HireMore = true;
        surplus.Surplus = new[] { "Neil", "Ann", "Bo" };
        double R(StaffSurvey s, int gaps) { StaffSurveyStatus.Text(s, 4, gaps, StatusWords, out CellTone t); return StaffSurveyStatus.Rank(t, s, gaps); }
        Check(R(one, 10) > R(one, 4) && R(one, 4) > R(two, 0), "staff survey status: more uncovered hours sort first, and any red before orange");
        Check(R(two, 0) > R(most, 0) && R(most, 0) > R(one, 0) && R(one, 0) > R(surplus, 0), "staff survey status: within orange more hires first (\"1+\" above 1), then surplus");
        Check(R(StatusRow(100000, 300000), 0) > R(StatusRow(100000, 200000), 0) && R(StatusRow(100000, 200000), 0) > R(StatusRow(100000, 100000), 0)
              && double.IsNaN(R(null, 0)), "staff survey status: within yellow the larger gain first, above green; the grey dash last");
        Check(StaffSurveyStatus.Rank(CellTone.Red, null, int.MaxValue) < StaffSurveyStatus.Rank(CellTone.Red, null, 0) + StaffSurveyStatus.Band
              && StaffSurveyStatus.Rank(CellTone.Yellow, StatusRow(0, long.MaxValue / 4), 0) < StaffSurveyStatus.Rank(CellTone.Orange, null, 0),
            "staff survey status: the severity never reaches the next tone");
    }

    // Better plan: the best week with the people there are adds at least max(2 % of the week as it is, $100).
    private static void SurveyStatusThreshold()
    {
        Check(StaffSurveyStatus.BetterLeast(1000000) == 20000 && StaffSurveyStatus.BetterLeast(400000) == 10000 && StaffSurveyStatus.BetterLeast(0) == 10000
              && StaffSurveyStatus.BetterLeast(-500000) == 10000, "staff survey status: the threshold is 2 % of the week as it is, $100 at least (also for a loss)");
        Check(StaffSurveyStatus.Better(StatusRow(1000000, 1020000)) && !StaffSurveyStatus.Better(StatusRow(1000000, 1019999)),
            "staff survey status: exactly 2 % more is a better plan, a cent less is not");
        Check(StaffSurveyStatus.Better(StatusRow(100000, 110000)) && !StaffSurveyStatus.Better(StatusRow(100000, 109999)),
            "staff survey status: exactly $100 more is a better plan where 2 % is less, a cent less is not");
        Check(StaffSurveyStatus.Better(StatusRow(-300000, -290000)) && !StaffSurveyStatus.Better(StatusRow(-300000, -290001)),
            "staff survey status: a business at a loss needs $100 more");
        Check(!StaffSurveyStatus.Better(null) && !StaffSurveyStatus.Better(StaffSurvey.None("p", 1, 0)), "staff survey status: no row, or one not worked out, has no better plan");
    }

    // Somebody hired and not on the rota yet: no hours in the week as it is, hours in the best week. Yellow before a better plan,
    // never "Optimal", whatever the gain (a guard hired for security adds too little to be a better plan).
    private static void SurveyStatusIdle()
    {
        RotaLadderResult l = SurveyLadder(0, RotaEnd.Covered);
        RotaRung now = l.Rungs[0], best = l.Rungs[1];
        now.Size(3);
        best.Size(3);
        now.Workers = best.Workers = 3;
        now.HoursOf[0] = best.HoursOf[0] = 20;
        now.HoursOf[1] = 0;
        best.HoursOf[1] = 30;
        now.HoursOf[2] = 0;
        best.HoursOf[2] = 12;
        now.Sum.Net = best.Sum.Net = 100000;
        string[] names = { "Ann", "Neil", "Bo" };
        StaffSurvey s = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, names, new[] { false, false, true });
        Check(s.Idle.Length == 1 && s.Idle[0] == "Neil", "staff survey status: somebody with no hours in the rota as it is and hours in the best week is not on the rota; nobody left as they are");
        Check(SvStatus(s, 3, 0, out CellTone t1) == "Not on the rota: 1" && t1 == CellTone.Yellow,
            "staff survey status: a hire not on the rota yet is yellow, not optimal, even where the best week adds nothing");
        best.Sum.Net = 200000;
        StaffSurvey more = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, names, new bool[3]);
        Check(SvStatus(more, 3, 0, out CellTone t2) == "Not on the rota: 2 · Better plan: +$1000 a week" && t2 == CellTone.Yellow,
            "staff survey status: not on the rota comes before a better plan");
        double R(StaffSurvey x) { StaffSurveyStatus.Text(x, 3, 0, StatusWords, out CellTone t); return StaffSurveyStatus.Rank(t, x, 0); }
        Check(R(s) > R(StatusRow(100000, 900000)) && R(more) > R(s) && R(s) < StaffSurveyStatus.Rank(CellTone.Orange, null, 0),
            "staff survey status: within yellow people not on the rota sort above any gain, more of them first, below orange");
        string app = CompanySource("CompanyApp.RotaSurvey.cs"), brief = CompanySource("CompanyApp.RotaBrief.cs");
        Check(app.Contains("_statusWords.Idle = CompanyText.T(\"reallife_rota_st_idle\");") && brief.Contains("box.Row(\"reallife_rota_brief_idle\", idle, CellTone.Yellow);"),
            "staff survey status: the list names it, and the business's summary lists who is not on the rota yet");
    }

    // Cleaning the rota as it is leaves short of what the dirt needs is yellow, after people not on the rota, before a better plan.
    private static void SurveyStatusClean()
    {
        RotaLadderResult l = SurveyLadder(0, RotaEnd.Covered);
        l.Rungs[0].Sum.Net = l.Rungs[1].Sum.Net = 100000;
        l.Rungs[0].CleanShort = 7;
        l.Rungs[1].CleanShort = 0;
        StaffSurvey s = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, new string[0], null);
        Check(s.CleanShort == 7 && SvStatus(s, 3, 0, out CellTone t1) == "Cleaning short: 7 h" && t1 == CellTone.Yellow,
            "staff survey status: cleaning the rota as it is leaves short of the dirt is yellow, not optimal, even where the best week cleans enough");
        l.Rungs[1].Sum.Net = 200000;
        StaffSurvey more = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, new string[0], null);
        Check(SvStatus(more, 3, 0, out CellTone t2) == "Cleaning short: 7 h · Better plan: +$1000 a week" && t2 == CellTone.Yellow,
            "staff survey status: cleaning short comes before a better plan");
        l.Rungs[0].CleanShort = 0;
        l.Rungs[1].Sum.Net = 100000;
        StaffSurvey clean = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, new string[0], null);
        Check(SvStatus(clean, 3, 0, out CellTone t3) == "Optimal" && t3 == CellTone.Green, "staff survey status: cleaning enough is no issue");
        Check(CompanySource("CompanyApp.RotaSurvey.cs").Contains("_statusWords.Clean = CompanyText.T(\"reallife_rota_st_clean\");"),
            "staff survey status: the list names cleaning short");
    }

    // Where the ladder advises the week as it is, its uncovered hours are no issue: nothing could be changed for the better.
    private static void SurveyStatusAdvised()
    {
        StaffSurvey advised = StatusRow(100000, 100000);
        Check(!advised.AsItIsAdvised && StaffSurveyStatus.GapsMatter(advised), "staff survey status: a ladder that advises a better plan keeps its row's flag off");
        RotaLadderResult l = SurveyLadder(0, RotaEnd.Covered);
        l.Recommended = 0;
        StaffSurvey now = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, new string[0], null);
        Check(now.Ready && now.AsItIsAdvised && !StaffSurveyStatus.GapsMatter(now), "staff survey status: the row of a ladder advising the week as it is says so");
        Check(SvStatus(now, 4, 2, out CellTone t1) == "Optimal" && t1 == CellTone.Green,
            "staff survey status: advised as it is with 2 uncovered hours is optimal, green, not red (GM Foods II)");
        Check(SvStatus(StatusRow(100000, 100000), 4, 2, out CellTone t2) == "Uncovered hours: 2" && t2 == CellTone.Red,
            "staff survey status: a better plan advised: the uncovered hours stay red");
        StaffSurvey surplus = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, new string[0], null);
        surplus.Surplus = new[] { "Neil" };
        Check(SvStatus(surplus, 4, 2, out CellTone t3) == "Surplus: 1" && t3 == CellTone.Orange,
            "staff survey status: advised as it is, the other issues still show without the hours");
        StaffSurvey notReady = StaffSurvey.None("p", 5, 0);
        notReady.AsItIsAdvised = true;   // never set for a row the planner could not make; even so a row not ready keeps the red
        Check(SvStatus(notReady, 4, 2, out CellTone t4) == "Uncovered hours: 2" && t4 == CellTone.Red && SvStatus(null, 4, 2, out CellTone t5) == "Uncovered hours: 2" && t5 == CellTone.Red
              && StaffSurveyStatus.GapsMatter(null) && StaffSurveyStatus.GapsMatter(StaffSurvey.GaveUp("p", 1, 0)),
            "staff survey status: a row not worked out (or not there) keeps the red uncovered hours as before");
        double R(StaffSurvey s, int gaps) { StaffSurveyStatus.Text(s, 4, gaps, StatusWords, out CellTone t); return StaffSurveyStatus.Rank(t, s, gaps); }
        Check(R(now, 30) == StaffSurveyStatus.Rank(CellTone.Green) * StaffSurveyStatus.Band && R(now, 30) < R(StatusRow(100000, 200000), 0) && R(now, 30) < R(StatusRow(100000, 100000), 1),
            "staff survey status: the sort key follows the shown tone: advised as it is sorts as green whatever the hours, below every yellow and red");
    }

    private static void SurveyStatusGrey()
    {
        StaffSurvey ready = StatusRow(100000, 200000);
        Check(SvStatus(ready, 0, 0, out CellTone t1) == StaffSurveyCells.Dash && t1 == CellTone.Grey, "staff survey status: a business without staff is a grey dash");
        Check(SvStatus(null, 3, 0, out CellTone t2) == StaffSurveyCells.Dash && t2 == CellTone.Grey
              && SvStatus(StaffSurvey.None("p", 1, 0), 3, 0, out CellTone t3) == StaffSurveyCells.Dash && t3 == CellTone.Grey
              && SvStatus(StaffSurvey.GaveUp("p", 1, 0), 3, 0, out _) == StaffSurveyCells.Dash,
            "staff survey status: no row yet, or one the planner could not make, is a grey dash, never a fault");
        Check(SvStatus(null, 3, 4, out CellTone t4) == "Uncovered hours: 4" && t4 == CellTone.Red,
            "staff survey status: uncovered hours are known from the places' reading, red before the row is made");
        Check(StaffSurveyStatus.Text(ready, 3, 0, null, out CellTone t5) == StaffSurveyCells.Dash && t5 == CellTone.Grey,
            "staff survey status: without words a dash");
    }

    private static void SurveyStatusSources()
    {
        string cells = SurveySource("CompanyApp.RotaSurvey.cs"), list = SurveySource("CompanyApp.Rota.cs"), tables = SurveySource("CompanyTables.cs");
        SurveyRule("the Rota column sorts by the status's rank", tables,
            c => MemberText(c, "public static readonly TableSpec Rota = ").Contains("\"reallife_rota_col_rota\", 380f, TableSort.Number"),
            "\"reallife_rota_col_rota\", 380f, TableSort.Number", "\"reallife_rota_col_rota\", 380f, TableSort.Text");
        SurveyRule("the status is written with the survey's cells, off or on, with its rank and tone", cells,
            c => SurveyOrder(MemberText(c, "private void RotaSurveyCells("), "if (!_director.SurveyOn)", "RotaStatus(row, place, null);", "return;",
                     "StaffSurvey s = _director.SurveyOf(place.Place);", "RotaStatus(row, place, s);", "if (s == null)")
                 && MemberText(c, "private void RotaStatus(").Contains("row.Set(RotaColRota, words, StaffSurveyStatus.Rank(tone, s, gaps), tone);"),
            "RotaStatus(row, place, s);", "RotaStatus(row, place, null);");
        SurveyRule("a hire's item has its own words, not the Short column's", cells,
            c => MemberText(c, "private void RotaSurveyFormats()").Contains("_statusWords.HireItem = CompanyText.T(\"reallife_rota_st_hire_item\");"),
            "\"reallife_rota_st_hire_item\");", "\"reallife_rota_sv_short\");");
        SurveyRule("uncovered hours count only for a staffed, open business with a rota", cells,
            c => MemberText(c, "private void RotaStatus(").Contains("place.Type != RotaType.Warehouse && !place.Shut && place.Staff > 0 ? place.GapHours : 0"),
            "!place.Shut && ", string.Empty);
        SurveyRule("the status's words are locale texts looked up once a list", cells,
            c => SurveyOrder(MemberText(c, "private void RotaSurveyFormats()"), "_statusWords.Gaps = CompanyText.T(\"reallife_rota_row_gaps\");", "\"reallife_rota_st_hire\"",
                     "\"reallife_rota_st_hire_item\"", "\"reallife_rota_st_surplus\"", "\"reallife_rota_st_better\"", "\"reallife_rota_st_optimal\"")
                 && !MemberText(c, "private void RotaStatus(").Contains("CompanyText.T("),
            "\"reallife_rota_st_better\"", "\"reallife_rota_plan_gain\"");
        SurveyRule("the list no longer writes \"Covered\": the status is the survey cells'", list,
            c => !MemberText(c, "private string RotaList(InfoBox box)").Contains("reallife_rota_row_covered") && MemberText(c, "private string RotaList(InfoBox box)").Contains("RotaSurveyCells(Last, p);"),
            "RotaSurveyFormats();", "RotaSurveyFormats(); CompanyText.T(\"reallife_rota_row_covered\");");
        string cell = ModSource(@"Core\GameUi\DataCellView.cs");
        Check(cell.Contains("case CellTone.Orange: _cells[i].color = references.colors.orange;") && cell.Contains("case CellTone.Grey: _cells[i].color = selected ? references.colors.darkGrey : references.colors.lightGrey;")
              && (byte)CellTone.Orange == 4 && (byte)CellTone.Grey == 5, "staff survey status: the game-look table paints orange and grey (new tones after the old three)");
        Check(SurveyLines(SurveySource("StaffSurvey.cs")) <= 400 && SurveyLines(SurveySource("StaffSurveyStatus.cs")) <= 400 && SurveyLines(cells) <= 400,
            "staff survey status: the files stay in size");
    }

    // A plan's needs and who it leaves without hours are two sentences: "…you have. Left without hours: 1." (both surfaces).
    private static void SurveyNeedsStop()
    {
        var en = LocaleFile("en");
        string line = en["reallife_rota_needs_more"].Replace("{needs}", en["reallife_rota_needs_nothing"]).Replace("{more}", en["reallife_rota_plan_leaves"].Replace("{count}", "1"));
        Check(line == "Nothing: it is the week you have. Left without hours: 1.", "rota plan line: needs and who is left out are two sentences (" + line + ")");
        string[] needs = { "reallife_rota_needs_nothing", "reallife_rota_needs_same", "reallife_rota_needs_rota", "reallife_rota_needs_hours", "reallife_rota_needs_hire" };
        string[] more = { "reallife_rota_plan_leaves", "reallife_rota_plan_outside" };
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            var t = LocaleFile(code);
            bool fine = t.TryGetValue("reallife_rota_needs_more", out string join) && join.IndexOf("{needs}", StringComparison.Ordinal) == 0
                        && join.EndsWith("{more}", StringComparison.Ordinal) && join.Length > "{needs}{more}".Length;
            foreach (string k in needs)
            {
                fine &= t.TryGetValue(k, out string v) && v.Length > 0 && ".。!?:".IndexOf(v[v.Length - 1]) < 0;
            }
            foreach (string k in more)
            {
                fine &= t.TryGetValue(k, out string v) && v.Length > 0 && ".。".IndexOf(v[v.Length - 1]) >= 0;
            }
            Check(fine, "rota plan line (" + code + "): needs texts end bare, the join puts the stop between, the leave-outs end with their own");
        }
        string shared = SurveySource("CompanyApp.Shared.cs"), plans = SurveySource("CompanyApp.RotaPlans.cs");
        string kit = ModSource(@"Ui\Company\CompanyLive.Rota.cs").Replace("\r\n", "\n");
        SurveyRule("the plan line is joined in one place by the locale's join", shared,
            c => MemberText(c, "internal static string RotaNeedsLine(").Contains("CompanyText.T(\"reallife_rota_needs_more\", \"needs\", needs, \"more\", more)"),
            "\"reallife_rota_needs_more\"", "\"reallife_rota_needs_nothing\"");
        Check(kit.Length > 0 && plans.Contains("row.Set(5, RotaNeedsShort(sheet, r),") && SurveySource("CompanyApp.RotaBrief.cs").Contains("box.Note(RotaNeedsLine(sheet, r));")
              && kit.Contains("Line = CompanyApp.RotaNeedsLine(sheet, r),")
              && !plans.Contains("\" \" + CompanyText.T(\"reallife_rota_plan_leaves\"") && !kit.Contains("\" \" + CompanyText.T(\"reallife_rota_plan_leaves\""),
            "rota plan line: the game-look page's summary and the kit both use the joined line (the plans' column its short form), neither joins with a bare space");
    }
}
