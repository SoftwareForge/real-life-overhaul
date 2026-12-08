using System;

// The Rota list's overview columns (CompanyTables.Rota, CompanyApp.RotaSurvey) run only in the game, so they are read as source:
// each rule is run on the source and on a variant that breaks it, which must fail.
internal static partial class Program
{
    private static void SurveyCellRules()
    {
        string tables = SurveySource("CompanyTables.cs"), list = SurveySource("CompanyApp.Rota.cs"), cells = SurveySource("CompanyApp.RotaSurvey.cs");
        Check(tables.Length > 0 && list.Length > 0 && cells.Length > 0, "staff survey cells: the sources are found");
        SurveyRule("the Rota table keeps its four columns and adds hire, short and surplus (by their counts) and the day (by date), last", tables,
            c => SurveyOrder(MemberText(c, "public static readonly TableSpec Rota = "),
                "\"reallife_co_col_business\"", "\"reallife_rota_col_hours\"", "\"reallife_rota_col_staff\", 160f, TableSort.Number", "\"reallife_rota_col_rota\"",
                "\"reallife_rota_col_hire\", 280f, TableSort.Number", "\"reallife_rota_col_short\", 280f, TableSort.Number", "\"reallife_rota_col_surplus\", 280f, TableSort.Number",
                "\"reallife_rota_col_asof\", 140f, TableSort.Date, right: true"),
            "\"reallife_rota_col_short\", 280f, TableSort.Number", "\"reallife_rota_col_short\", 280f, TableSort.None");
        SurveyRule("the list wakes the survey once, before its rows, and writes the cells after the row's own", list,
            c => SurveyOrder(MemberText(c, "private string RotaList(InfoBox box)"), "_director.SurveyAll();", "Pick(\"rota:\" + p.Place", "Last.Key[2] = p.Staff;", "RotaSurveyCells(Last, p);")
                 && Occurs(c, "RotaSurveyCells(") == 1 && Occurs(c, "SurveyAll()") == 1,
            "                RotaSurveyCells(Last, p);\n", string.Empty);
        SurveyRule("the row click is the old one: a pick of the business", list,
            c => MemberText(c, "private string RotaList(InfoBox box)").Contains("Pick(\"rota:\" + p.Place, p.Name, RotaGame.TypeName(p.Reg) + \", \" + hours, CompanyText.T(\"reallife_rota_row_staff\""),
            "Pick(\"rota:\" + p.Place, p.Name,", "Pick(\"biz:\" + p.Place, p.Name,");
        string body = MemberText(cells, "private void RotaSurveyCells(");
        SurveyRule("with the survey off the three columns are dashes and the day is empty, before the cache is asked", cells,
            c => SurveyOrder(MemberText(c, "private void RotaSurveyCells("), "if (!_director.SurveyOn)", "RotaColHire, StaffSurveyCells.Dash", "RotaColSurplus, StaffSurveyCells.Dash",
                "RotaColAsOf, string.Empty", "return;", "_director.SurveyOf(place.Place)"),
            "RotaColAsOf, string.Empty", "RotaColAsOf, StaffSurveyCells.Wait");
        SurveyRule("a business with no row yet is dots in all four cells, kept last when sorted", cells,
            c => SurveyOrder(MemberText(c, "private void RotaSurveyCells("), "if (s == null)", "RotaColHire, StaffSurveyCells.Wait, double.NaN", "RotaColShort, StaffSurveyCells.Wait, double.NaN",
                "RotaColSurplus, StaffSurveyCells.Wait, double.NaN", "RotaColAsOf, StaffSurveyCells.Wait, double.NaN", "return;"),
            "RotaColShort, StaffSurveyCells.Wait, double.NaN", "RotaColShort, StaffSurveyCells.Wait, 0");
        SurveyRule("an old or working row shows its old figures and dots as of; the columns sort by their counts and the day", cells,
            c => SurveyOrder(MemberText(c, "private void RotaSurveyCells("), "StaffSurveyCells.Hire(s,", "s.HireSort);", "StaffSurveyCells.Short(s,", "s.ShortSort);",
                     "StaffSurveyCells.Surplus(s,", "s.SurplusSort);", "s.Stale || _director.SurveyWorking(place.Place)", "working ? StaffSurveyCells.Wait : CompanyText.Day(s.Day), s.Day);"),
            "s.Stale || _director.SurveyWorking(place.Place)", "false");
        SurveyRule("the cell words are locale texts, each language's own order of count and name", cells,
            c => c.Contains("CompanyText.T(\"reallife_rota_sv_hire\")") && c.Contains("CompanyText.T(\"reallife_rota_sv_short\")") && c.Contains("CompanyText.T(\"reallife_rota_sv_surplus\")"),
            "CompanyText.T(\"reallife_rota_sv_short\")", "\"{count} {role}\"");
        Check(body.Length > 0 && SurveyLines(cells) <= 400 && SurveyLines(list) <= 500 && SurveyLines(tables) <= 500, "staff survey cells: the files stay in size");
    }
}
