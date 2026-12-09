using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The Rota summary's Demand row (RotaOverCapacity): the open hours more customers want in than the stations serve, where ads add
    /// nothing, and for an office the price that would earn most at this demand. Only on the recommended plan, plain: nothing is wrong.
    /// </summary>
    public sealed partial class CompanyApp
    {
        // After the Replace rows; no row when the business is seldom over capacity.
        private void RotaDemandRow(InfoBox box, RotaSheet sheet, int index)
        {
            RotaLadderResult l = sheet.Ladder;
            RotaShop shop = sheet.Shop;
            if (index != l.Recommended || !shop.HasCustomers || sheet.DemandKind == 0 || index < 0 || index >= l.Count)
            {
                return;
            }
            RotaRung rung = l.Rungs[index];
            int cap = RotaServes(shop);
            int over = RotaOverCapacity.Over(rung.Open, shop.Wanting, cap, out int open);
            if (!RotaOverCapacity.Shows(over, open))
            {
                return;
            }
            int peak = 0;
            for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
            {
                peak = System.Math.Max(peak, System.Math.Max(shop.Customers[cell], shop.Wanting[cell]));   // as the box's customers line
            }
            // A shop sells many products at many prices: no one price to name.
            RotaPriceAdvice a = sheet.DemandKind == 2 ? RotaOverCapacity.Advise(sheet.Price, shop.Content, rung.Open, rung.Served, shop.Wanting) : default;
            // With a price note under it the row leaves the price to the note.
            box.Row("reallife_rota_brief_demand", CompanyText.Fill(a.Known ? "reallife_rota_brief_demand_over_office" : "reallife_rota_brief_demand_over",
                "over", over.ToString(), "open", open.ToString(), "peak", peak.ToString(), "cap", cap.ToString()));
            if (!a.Known)
            {
                return;
            }
            box.Note(a.Better
                ? CompanyText.Fill("reallife_rota_brief_demand_price", "price", CompanyText.Wage(a.Best), "now", CompanyText.Wage(a.Now),
                    "share", a.SharePercent.ToString(), "gain", RotaMoney(a.Gain))
                : CompanyText.T("reallife_rota_brief_demand_kept", "now", CompanyText.Wage(a.Now)));
            if (a.Better && sheet.Price.Managed)
            {
                box.Note(CompanyText.T("reallife_rota_brief_demand_manager"));   // the game's pricing manager would set it back
            }
        }
    }
}
