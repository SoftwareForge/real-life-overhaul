using System;

// The Rota list's Recalculate (owner 2026-12-12): every business worked out again whatever its day and staff, one after
// another as the background pass goes; a row keeps its figures, marked as being worked out, until its new ones. Read as source
// (the director is the game's), each rule with a variant that breaks it.
internal static partial class Program
{
    private static void SurveyRecalcChecks()
    {
        string survey = SurveySource("CompanyDirector.Survey.cs"), list = SurveySource("CompanyApp.Rota.cs");
        string recalc = MemberText(survey, "internal void SurveyRecalculate(");
        SurveyRule("Recalculate marks every business to be worked out again and wakes the pass", survey,
            c => SurveyOrder(MemberText(c, "internal void SurveyRecalculate("), "for (int i = 0; i < _rotaPlaces.Count; i++)", "_surveyForced.Add(_rotaPlaces[i].Place);", "SurveyWake();"),
            "_surveyForced.Add(_rotaPlaces[i].Place);", string.Empty);
        SurveyRule("Recalculate counts the staff anew, drops the page's sheet and forgets what was tried and failed", survey,
            c => MemberText(c, "internal void SurveyRecalculate(").Contains("RotaGame.CountStaff(_rotaPlaces);") && MemberText(c, "internal void SurveyRecalculate(").Contains("_rotaSheetGood = false;")
                 && MemberText(c, "internal void SurveyRecalculate(").Contains("_rotaFailed.Clear();") && MemberText(c, "internal void SurveyRecalculate(").Contains("_surveyTried.Clear();"),
            "_rotaSheetGood = false;", string.Empty);
        SurveyRule("a business marked is due whatever its day and staff", survey,
            c => MemberText(c, "private bool SurveyStale(").Contains("|| _surveyForced.Contains(place.Place)"), "|| _surveyForced.Contains(place.Place);", ";");
        SurveyRule("a business marked keeps its row, shown as being worked out", survey,
            c => MemberText(c, "internal StaffSurvey SurveyOf(").Contains("|| _surveyForced.Contains(place);"), "|| _surveyForced.Contains(place);", ";");
        SurveyRule("the mark goes when the new row is there, a summary or dashes", survey,
            c => SurveyOrder(MemberText(c, "private void SurveyKeep("), "_surveyForced.Remove(place.Place);", "StaffSurvey.Summarize(")
                 && SurveyOrder(MemberText(c, "private void SurveyNone("), "_surveyForced.Remove(place.Place);", "StaffSurvey.None("),
            "_surveyForced.Remove(place.Place);", string.Empty);
        Check(MemberText(survey, "private void SurveyStop(").Contains("_surveyForced.Clear();") && MemberText(survey, "private void SurveyFault(").Contains("_surveyForced.Clear();")
              && recalc.Contains("SurveyFault(\"recalculating\", e);"), "staff survey: the marks are dropped with the overview, and a fault in Recalculate switches it off like any");
        SurveyRule("the Rota list has the button, while the overview runs and there is a business", list,
            c => SurveyOrder(MemberText(c, "private string RotaList(InfoBox box)"), "if (_director.SurveyOn && places.Count > 0)", "\"reallife_rota_recalc\"",
                     "_director.SurveyRecalculate();", "Refresh();", "\"reallife_rota_recalc_note\""),
            "_director.SurveyRecalculate();", string.Empty);
        Check(SurveyLines(survey) <= 400, "staff survey: the survey file stays in size");
    }
}
