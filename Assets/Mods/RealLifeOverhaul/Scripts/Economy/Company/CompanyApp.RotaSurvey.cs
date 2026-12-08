using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Economy
{
    /// <summary>The Rota list's four overview columns (hire, short, surplus, as of), read from the director's day cache.</summary>
    public sealed partial class CompanyApp
    {
        // The cells past the list's old four.
        private const int RotaColHire = 4, RotaColShort = 5, RotaColSurplus = 6, RotaColAsOf = 7;

        private string _surveyHire, _surveyShort, _surveySurplus;   // the cells' formats, looked up once a list

        private void RotaSurveyFormats()
        {
            _surveyHire = CompanyText.T("reallife_rota_sv_hire");
            _surveyShort = CompanyText.T("reallife_rota_sv_short");
            _surveySurplus = CompanyText.T("reallife_rota_sv_surplus");
        }

        // Survey off: dashes. No row yet: dots. A row of an older day or staff, or being worked out: its old figures, and dots as of.
        private void RotaSurveyCells(TableRow row, RotaPlace place)
        {
            if (!_director.SurveyOn)
            {
                row.Set(RotaColHire, StaffSurveyCells.Dash);
                row.Set(RotaColShort, StaffSurveyCells.Dash);
                row.Set(RotaColSurplus, StaffSurveyCells.Dash);
                row.Set(RotaColAsOf, string.Empty);
                return;
            }
            StaffSurvey s = _director.SurveyOf(place.Place);
            if (s == null)
            {
                row.Set(RotaColHire, StaffSurveyCells.Wait, double.NaN);
                row.Set(RotaColShort, StaffSurveyCells.Wait, double.NaN);
                row.Set(RotaColSurplus, StaffSurveyCells.Wait, double.NaN);
                row.Set(RotaColAsOf, StaffSurveyCells.Wait, double.NaN);
                return;
            }
            row.Set(RotaColHire, StaffSurveyCells.Hire(s, _surveyHire), s.HireSort);
            row.Set(RotaColShort, StaffSurveyCells.Short(s, _surveyShort), s.ShortSort);
            row.Set(RotaColSurplus, StaffSurveyCells.Surplus(s, _surveySurplus), s.SurplusSort);
            bool working = s.Stale || _director.SurveyWorking(place.Place);
            row.Set(RotaColAsOf, working ? StaffSurveyCells.Wait : CompanyText.Day(s.Day), s.Day);
        }
    }
}
