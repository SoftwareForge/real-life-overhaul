namespace RealLifeOverhaul.Economy
{
    /// <summary>The Rota page's lines about its stations, and after them the ones the owner keeps for themselves by their name (RotaSeatRules).</summary>
    public sealed partial class CompanyApp
    {
        private void RotaSeats(RotaSheet sheet)
        {
            RotaStations(sheet);
            for (int i = 0; i < sheet.Seats.Count && i < 2; i++)
            {
                Say("seat" + i, CompanyText.T("reallife_rota_seat", "station", sheet.Seats[i]));
            }
        }
    }
}
