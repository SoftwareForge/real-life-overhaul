using System;
using RealLifeOverhaul.Economy;

// The staff overview's Replace column: the survey keeps the ladder's best swaps (who, for which role, how much a week), the
// cell words and the sort key come from them, and the column and its cell are read as source, each rule with a variant that must fail.
internal static partial class Program
{
    private static void SurveyReplaceChecks()
    {
        SurveySwapsKept();
        SurveyReplaceWords();
        SurveyReplaceRules();
    }

    private static RotaLadderResult SurveySwapLadder(params (int worker, int group, long gain, int stand, int baseHours)[] swaps)
    {
        RotaLadderResult l = SurveyLadder(0, RotaEnd.Covered);
        for (int i = 0; i < swaps.Length; i++)
        {
            l.Swaps[i] = new RotaSwap { Worker = swaps[i].worker, Group = swaps[i].group, Gain = swaps[i].gain, StandInHours = swaps[i].stand, BaseHours = swaps[i].baseHours };
        }
        l.SwapCount = swaps.Length;
        return l;
    }

    private static readonly string[] SwapNames = { "Anna", "Ben", "Cleo", "Dan" };
    private static readonly string[] SwapIds = { "id-a", "id-b", "id-c", "id-d" };

    private static void SurveySwapsKept()
    {
        RotaLadderResult l = SurveySwapLadder((2, 1, 42000, 40, 12), (0, 0, 30050, 0, 8), (3, 2, 9000, 25, 20));
        StaffSurvey s = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, SwapNames, null, SwapIds);
        Check(s.Swaps.Length == 3 && s.Swaps[0].Name == "Cleo" && s.Swaps[0].Id == "id-c" && s.Swaps[0].Role == "Stocker" && s.Swaps[0].Gain == 42000
              && s.Swaps[0].StandInHours == 40 && s.Swaps[0].BaseHours == 12,
            "staff survey replace: the best swap keeps who, the id, the role of the stand-in, the gain and both hours");
        Check(s.Swaps[1].Name == "Anna" && s.Swaps[1].Id == "id-a" && s.Swaps[1].Role == "Cashier" && s.Swaps[1].Gain == 30050 && s.Swaps[1].StandInHours == 0
              && s.Swaps[2].Name == "Dan" && s.Swaps[2].Role == "Cleaner" && s.Swaps[2].BaseHours == 20,
            "staff survey replace: the others follow in the ladder's order (gain, highest first), a stand-in of 0 hours kept as it is");
        Check(s.ReplaceSort == 42000, "staff survey replace: the sort key is the best swap's gain");
        l.Swaps[0].Gain = 1;
        l.SwapCount = 0;
        Check(s.Swaps[0].Gain == 42000 && s.Swaps.Length == 3, "staff survey replace: the survey owns its copy, the ladder's arrays are reused");
        StaffSurvey noIds = StaffSurvey.Summarize("p", 5, 0, SurveySwapLadder((1, 0, 5000, 40, 0)), null, SurveyRoles, SwapNames, null);
        Check(noIds.Swaps.Length == 1 && noIds.Swaps[0].Name == "Ben" && noIds.Swaps[0].Id == string.Empty, "staff survey replace: without ids the id is empty, never a fault");
        StaffSurvey odd = StaffSurvey.Summarize("p", 5, 0, SurveySwapLadder((9, 7, 5000, 40, 0), (-1, -1, 4000, 40, 0)), null, SurveyRoles, SwapNames, null, SwapIds);
        Check(odd.Swaps.Length == 2 && odd.Swaps[0].Name == "?" && odd.Swaps[0].Id == string.Empty && odd.Swaps[0].Role == "?" && odd.Swaps[1].Name == "?",
            "staff survey replace: a person or group not in the lists is a question mark, never a fault");
        StaffSurvey blank = StaffSurvey.Summarize("p", 5, 0, SurveySwapLadder((0, 0, 5000, 40, 0)), null, SurveyRoles, new string[] { null }, null, new string[] { null });
        Check(blank.Swaps[0].Name == "?" && blank.Swaps[0].Id == string.Empty, "staff survey replace: a missing name is a question mark, a missing id empty");
        RotaLadderResult over = SurveySwapLadder((0, 0, 5000, 40, 0));
        over.SwapCount = 99;
        Check(StaffSurvey.Summarize("p", 5, 0, over, null, SurveyRoles, SwapNames, null, SwapIds).Swaps.Length == over.Swaps.Length, "staff survey replace: a count past the array is held to it");
        StaffSurvey nothing = StaffSurvey.Summarize("p", 5, 0, SurveyLadder(1, RotaEnd.Covered, 0), null, SurveyRoles, SwapNames, null, SwapIds);
        Check(nothing.Swaps.Length == 0 && nothing.ReplaceSort == 0 && StaffSurvey.Summarize("p", 5, 0, null, null, null, null, null).Swaps.Length == 0
              && StaffSurvey.None("p", 5, 0).Swaps.Length == 0 && StaffSurvey.GaveUp("p", 5, 0).ReplaceSort == 0,
            "staff survey replace: no swaps, no ladder or a row not made keep none and sort as 0");
        Check(StaffSurvey.Summarize("p", 5, 0, SurveySwapLadder((0, 0, -50, 40, 0)), null, SurveyRoles, SwapNames, null, SwapIds).ReplaceSort == 0,
            "staff survey replace: a gain below nothing never sorts below a dash");
    }

    private static void SurveyReplaceWords()
    {
        const string format = "{name} +{amount}/wk";
        Func<long, string> money = h => "$" + (h / 100).ToString();
        string dash = StaffSurveyCells.Dash;
        Check(StaffSurveyCells.Replace(null, format, money) == dash && StaffSurveyCells.Replace(new StaffSurvey(), format, money) == dash,
            "staff survey replace cells: no swap (or no row) is a dash");
        StaffSurvey one = StaffSurvey.Summarize("p", 5, 0, SurveySwapLadder((2, 1, 42000, 40, 12)), null, SurveyRoles, SwapNames, null, SwapIds);
        Check(StaffSurveyCells.Replace(one, format, money) == "Cleo +$420/wk" && StaffSurveyCells.Replace(one, "{amount} {name}", money) == "$420 Cleo",
            "staff survey replace cells: one swap is the name and the gain a week, in the language's own order");
        StaffSurvey three = StaffSurvey.Summarize("p", 5, 0, SurveySwapLadder((2, 1, 42000, 40, 12), (0, 0, 30050, 0, 8), (3, 2, 9000, 25, 20)), null, SurveyRoles, SwapNames, null, SwapIds);
        Check(StaffSurveyCells.Replace(three, format, money) == "Cleo +$420/wk, +2",
            "staff survey replace cells: more than one shows the best and a count of the rest");
        StaffSurvey two = StaffSurvey.Summarize("p", 5, 0, SurveySwapLadder((2, 1, 42000, 40, 12), (0, 0, 30050, 0, 8)), null, SurveyRoles, SwapNames, null, SwapIds);
        Check(StaffSurveyCells.Replace(two, format, money) == "Cleo +$420/wk, +1",
            "staff survey replace cells: two swaps are the best and +1");
        StaffSurvey unneeded = StaffSurvey.Summarize("p", 5, 0, SurveySwapLadder((0, 0, 30050, 0, 8)), null, SurveyRoles, SwapNames, null, SwapIds);
        Check(StaffSurveyCells.Replace(unneeded, format, money) == "Anna +$300/wk", "staff survey replace cells: a swap whose stand-in works no hours reads as any other");
        Check(StaffSurveyCells.Wait == "…" && one.ReplaceSort == 42000 && unneeded.ReplaceSort < one.ReplaceSort && unneeded.ReplaceSort > 0 && new StaffSurvey().ReplaceSort == 0,
            "staff survey replace cells: the sort key is the best gain, a dash is 0");
    }

    private static void SurveyReplaceRules()
    {
        string tables = SurveySource("CompanyTables.cs"), cells = SurveySource("CompanyApp.RotaSurvey.cs"), survey = SurveySource("CompanyDirector.Survey.cs");
        SurveyRule("the Rota table puts the Replace column (by its gain) after surplus and keeps the day last", tables,
            c => SurveyOrder(MemberText(c, "public static readonly TableSpec Rota = "), "\"reallife_rota_col_surplus\", 280f, TableSort.Number", "\"reallife_rota_col_replace\", 340f, TableSort.Number",
                "\"reallife_rota_col_asof\", 140f, TableSort.Date, right: true") && Occurs(MemberText(c, "public static readonly TableSpec Rota = "), ".Column(") == 9,
            "\"reallife_rota_col_replace\", 340f, TableSort.Number", "\"reallife_rota_col_replace\", 280f, TableSort.None");
        SurveyRule("the cells' columns are numbered after the table's: replace 7, the day 8", cells,
            c => c.Contains("RotaColSurplus = 6, RotaColReplace = 7, RotaColAsOf = 8;"),
            "RotaColReplace = 7, RotaColAsOf = 8;", "RotaColReplace = 7, RotaColAsOf = 7;");
        SurveyRule("with the survey off the Replace cell is a dash too", cells,
            c => SurveyOrder(MemberText(c, "private void RotaSurveyCells("), "if (!_director.SurveyOn)", "RotaColReplace, StaffSurveyCells.Dash", "RotaColAsOf, string.Empty", "return;"),
            "RotaColReplace, StaffSurveyCells.Dash", "RotaColSurplus, StaffSurveyCells.Dash");
        SurveyRule("a business with no row yet has dots in the Replace cell, kept last when sorted", cells,
            c => SurveyOrder(MemberText(c, "private void RotaSurveyCells("), "if (s == null)", "RotaColReplace, StaffSurveyCells.Wait, double.NaN", "RotaColAsOf, StaffSurveyCells.Wait, double.NaN", "return;"),
            "RotaColReplace, StaffSurveyCells.Wait, double.NaN", "RotaColReplace, StaffSurveyCells.Wait, 0");
        SurveyRule("the Replace cell is its words in the table's money, sorted by the best gain", cells,
            c => SurveyOrder(MemberText(c, "private void RotaSurveyCells("), "StaffSurveyCells.Surplus(s,", "RotaColReplace, StaffSurveyCells.Replace(s, _surveyReplace, RotaStatusMoney), s.ReplaceSort);", "s.Stale || _director.SurveyWorking(place.Place)"),
            "s.ReplaceSort);", "s.SurplusSort);");
        SurveyRule("the Replace words are a locale text, looked up once a list", cells,
            c => MemberText(c, "private void RotaSurveyFormats()").Contains("_surveyReplace = CompanyText.T(\"reallife_rota_sv_replace\");") && !MemberText(c, "private void RotaSurveyCells(").Contains("CompanyText.T("),
            "_surveyReplace = CompanyText.T(\"reallife_rota_sv_replace\");", "_surveyReplace = string.Empty;");
        SurveyRule("the row keeps the people's ids from the sheet's workers, beside their names", survey,
            c => SurveyOrder(MemberText(c, "private void SurveyKeep("), "names[w] = RotaGame.WorkerName(sheet.Workers[w]);", "ids[w] = sheet.Workers[w] != null ? sheet.Workers[w].id : null;", "StaffSurvey.Summarize(", "names, sheet.Fixed, ids, RotaPastOf(sheet));"),
            "names, sheet.Fixed, ids, RotaPastOf(sheet));", "names, sheet.Fixed);");
        Check(SurveyLines(SurveySource("StaffSurvey.cs")) <= 400 && SurveyLines(SurveySource("StaffSurvey.Replace.cs")) <= 400 && SurveyLines(survey) <= 400
              && SurveyLines(cells) <= 400, "staff survey replace: the files stay under 400 lines");
    }
}
