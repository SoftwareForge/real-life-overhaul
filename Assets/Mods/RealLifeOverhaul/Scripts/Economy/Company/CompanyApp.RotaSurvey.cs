using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The Rota list's status column and its five overview columns (hire, short, surplus, replace, as of), read from the director's day
    /// cache.
    /// </summary>
    public sealed partial class CompanyApp
    {
        // The status, and the cells past the list's old four.
        private const int RotaColRota = 3, RotaColHire = 4, RotaColShort = 5, RotaColSurplus = 6, RotaColReplace = 7, RotaColAsOf = 8;
        private static readonly System.Func<long, string> RotaStatusMoney = RotaMoney;

        private string _surveyHire, _surveyShort, _surveySurplus, _surveyReplace;   // the cells' formats, looked up once a list
        private string[] _surveyHireFor;   // by StaffSurvey.HireFor: a hire's reason where it does not pay in money
        private readonly StaffSurveyWords _statusWords = new StaffSurveyWords();

        private void RotaSurveyFormats()
        {
            _surveyHire = CompanyText.T("reallife_rota_sv_hire");
            _surveyHireFor = new[] { null, CompanyText.T("reallife_rota_sv_hire_clean"), CompanyText.T("reallife_rota_sv_hire_guard"), CompanyText.T("reallife_rota_sv_hire_held"),
                CompanyText.T("reallife_rota_sv_hire_part") };
            _surveyShort = CompanyText.T("reallife_rota_sv_short");
            _surveySurplus = CompanyText.T("reallife_rota_sv_surplus");
            _surveyReplace = CompanyText.T("reallife_rota_sv_replace");
            _statusWords.Gaps = CompanyText.T("reallife_rota_row_gaps");
            _statusWords.Hire = CompanyText.T("reallife_rota_st_hire");
            _statusWords.HireItem = CompanyText.T("reallife_rota_st_hire_item");
            _statusWords.Surplus = CompanyText.T("reallife_rota_st_surplus");
            _statusWords.Idle = CompanyText.T("reallife_rota_st_idle");
            _statusWords.Clean = CompanyText.T("reallife_rota_st_clean");
            _statusWords.Floor = CompanyText.T("reallife_rota_st_floor");
            _statusWords.Fill = CompanyText.T("reallife_rota_st_fill");
            _statusWords.Better = CompanyText.T("reallife_rota_st_better");
            _statusWords.Optimal = CompanyText.T("reallife_rota_st_optimal");
            _statusWords.Money = RotaStatusMoney;
        }

        // Survey off: dashes. No row yet: dots. A row of an older day or staff, or being worked out: its old figures, and dots as of.
        private void RotaSurveyCells(TableRow row, RotaPlace place)
        {
            if (!_director.SurveyOn)
            {
                row.Set(RotaColHire, StaffSurveyCells.Dash);
                row.Set(RotaColShort, StaffSurveyCells.Dash);
                row.Set(RotaColSurplus, StaffSurveyCells.Dash);
                row.Set(RotaColReplace, StaffSurveyCells.Dash);
                row.Set(RotaColAsOf, string.Empty);
                RotaStatus(row, place, null);
                return;
            }
            StaffSurvey s = _director.SurveyOf(place.Place);
            RotaStatus(row, place, s);
            if (s == null)
            {
                row.Set(RotaColHire, StaffSurveyCells.Wait, double.NaN);
                row.Set(RotaColShort, StaffSurveyCells.Wait, double.NaN);
                row.Set(RotaColSurplus, StaffSurveyCells.Wait, double.NaN);
                row.Set(RotaColReplace, StaffSurveyCells.Wait, double.NaN);
                row.Set(RotaColAsOf, StaffSurveyCells.Wait, double.NaN);
                return;
            }
            row.Set(RotaColHire, StaffSurveyCells.Hire(s, _surveyHire, _surveyHireFor), s.HireSort);
            row.Set(RotaColShort, StaffSurveyCells.Short(s, _surveyShort), s.ShortSort);
            row.Set(RotaColSurplus, StaffSurveyCells.Surplus(s, _surveySurplus), s.SurplusSort);
            row.Set(RotaColReplace, StaffSurveyCells.Replace(s, _surveyReplace, RotaStatusMoney), s.ReplaceSort);
            bool working = s.Stale || _director.SurveyWorking(place.Place);
            row.Set(RotaColAsOf, working ? StaffSurveyCells.Wait : CompanyText.Day(s.Day), s.Day);
        }

        // The worst open issue in its tone, the others after it (StaffSurveyStatus); an old row's figures until the new one.
        private void RotaStatus(TableRow row, RotaPlace place, StaffSurvey s)
        {
            int gaps = place.Type != RotaType.Warehouse && !place.Shut && place.Staff > 0 ? place.GapHours : 0;
            string words = StaffSurveyStatus.Text(s, place.Staff, gaps, _statusWords, out CellTone tone);
            row.Set(RotaColRota, words, StaffSurveyStatus.Rank(tone, s, gaps), tone);
        }
    }
}
