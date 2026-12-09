using System.Collections.Generic;
using System.Globalization;
using System.Text;
using RealLifeOverhaul.GameUi;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The Sales tab: a week of what the player's businesses sold, what a week of the same sales (and of the goods they are made of)
    /// needs and what is in stock, in the table; the buffers on the page, and a product's page when one is picked. Plain throughout:
    /// the page is information, nothing on it is a warning. The sheet is the director's (CompanyDirector.Sales).
    /// </summary>
    public sealed partial class CompanyApp
    {
        private const string SalesNone = "-";
        private const int SalesSteps = SalesBuffers.Most / SalesBuffers.Step;   // the slider's steps over 0 to 200 %
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private readonly List<KeyValuePair<string, float>> _salesPairs = new List<KeyValuePair<string, float>>(8);
        private readonly StringBuilder _salesText = new StringBuilder(64);

        partial void WriteSales(InfoBox box, ref string selected)
        {
            SalesSheet sheet = _director.Sales;
            if (sheet == null)
            {
                string off = CompanyText.T("reallife_sales_off");
                box.Title(CompanyText.T(TabKeys[_tab]));
                box.Line(off);
                Say("off", off);
                return;
            }
            SalesRow picked = SalesRows(sheet, ref selected);
            if (_rows.Count == 0)
            {
                Say("none", CompanyText.T("reallife_sales_row_none"));
            }
            if (picked != null)
            {
                SalesItemPage(box, sheet, picked);
            }
            else
            {
                SalesBufferPage(box, sheet);
            }
        }

        // The rows, one a product; the one picked is returned.
        private SalesRow SalesRows(SalesSheet sheet, ref string selected)
        {
            SalesRow picked = null;
            IReadOnlyList<SalesRow> rows = sheet != null ? sheet.Rows : null;
            string pick = Picked("sale:");
            for (int i = 0; rows != null && i < rows.Count; i++)
            {
                SalesWriteRow(rows[i], ref selected);
                picked = pick != null && rows[i].Item == pick ? rows[i] : picked;
            }
            return picked;
        }

        private void SalesWriteRow(SalesRow r, ref string selected)
        {
            string source = r.Service ? "reallife_sales_service" : r.Source == SalesSource.Made ? "reallife_sales_made" : "reallife_sales_bought";
            Pick("sale:" + r.Item, SalesGame.ItemName(r.Item), SalesTypeNames(r), CompanyText.T(source), null, 0, ref selected);
            TableRow row = Last;
            row.Kind = (int)r.Source;
            row.Set(3, r.Sold.ToString(Inv), r.Sold);
            row.Set(4, CompanyText.Money(r.Revenue), r.Revenue);
            row.Set(5, r.Businesses.ToString(Inv), r.Businesses);
            if (r.Service)
            {
                row.Set(6, SalesNone, double.NaN);
                row.Set(7, SalesNone, double.NaN);
            }
            else
            {
                row.Set(6, r.Need.ToString(Inv), r.Need);
                row.Set(7, r.OnHand.ToString(Inv), r.OnHand);
            }
        }

        private string SalesTypeNames(SalesRow r)
        {
            _salesText.Length = 0;
            for (int i = 0; r.Types != null && i < r.Types.Length; i++)
            {
                _salesText.Append(i > 0 ? ", " : string.Empty).Append(SalesGame.TypeName(r.Types[i]));
            }
            return _salesText.ToString();
        }

        private static string SalesPercent(int percent) => percent.ToString(Inv) + "%";

        // The page with nothing picked: the window and the buffers.
        private void SalesBufferPage(InfoBox box, SalesSheet sheet)
        {
            box.Title(CompanyText.T(TabKeys[_tab]));
            box.Note(CompanyText.T("reallife_sales_window"));
            box.Section("reallife_sales_sec_buffer");
            SalesBuffers b = _director.SalesBuffers;
            if (!box.Slider("reallife_sales_buffer_all", SalesSteps, b.All / SalesBuffers.Step, i => SalesPercent(i * SalesBuffers.Step), i => SalesSlid(null, i * SalesBuffers.Step)))
            {
                box.Row("reallife_sales_buffer_all", SalesPercent(b.All));
            }
            IReadOnlyList<string> types = _director.SalesTypes;
            for (int k = 0; k < types.Count; k++)
            {
                string type = types[k];
                int own = b.ByType.TryGetValue(type, out int percent) ? percent : -1;
                if (!box.Slider(type, SalesSteps + 1, own < 0 ? 0 : own / SalesBuffers.Step + 1,
                        i => i == 0 ? CompanyText.T("reallife_sales_as_all") : SalesPercent((i - 1) * SalesBuffers.Step),
                        i => SalesSlid(type, i == 0 ? -1 : (i - 1) * SalesBuffers.Step)))
                {
                    box.RowWords(SalesGame.TypeName(type), own < 0 ? CompanyText.T("reallife_sales_as_all") : SalesPercent(own));
                }
            }
            box.Note(CompanyText.T("reallife_sales_buffer_note"));
            box.Note(CompanyText.T("reallife_sales_pick"));
            Guide(box);
        }

        // A step slid: the buffer is set and the rows are written again from the new sheet. Not the page, whose slider is being held.
        private void SalesSlid(string type, int percent)
        {
            _director.SetSalesBuffer(type, percent);
            SalesRowsAgain();
        }

        private void SalesRowsAgain()
        {
            if (_shell == null || _table == null || _writing || _tab != CompanyDirector.TabSales)
            {
                return;
            }
            _writing = true;
            try
            {
                for (int i = 0; i < _rows.Count; i++)
                {
                    _pool.Add(_rows[i]);
                }
                _rows.Clear();
                string selected = null;
                SalesSheet sheet = _director.Sales;
                SalesRows(sheet, ref selected);
                if (_rows.Count == 0)
                {
                    Say("none", CompanyText.T(sheet == null ? "reallife_sales_off" : "reallife_sales_row_none"));
                }
                _table.Show(_spec, _rows, selected);
            }
            finally
            {
                _writing = false;
            }
        }

        // A product: its week, what a week of it needs, what it is made of and what uses it.
        private void SalesItemPage(InfoBox box, SalesSheet sheet, SalesRow r)
        {
            box.Title(SalesGame.ItemName(r.Item));
            box.Subtitle(CompanyText.T(r.Service ? "reallife_sales_service" : r.Source == SalesSource.Made ? "reallife_sales_made" : "reallife_sales_bought"));
            box.Section("reallife_sales_sec_week");
            box.RowPair("reallife_sales_col_sold", r.Sold.ToString(Inv), "reallife_sales_col_revenue", CompanyText.Money(r.Revenue));
            box.Row("reallife_sales_col_businesses", r.Businesses.ToString(Inv));
            if (r.Types != null && r.Types.Length > 0)
            {
                box.Row("reallife_sales_col_type", SalesTypeNames(r));
            }
            box.Section("reallife_sales_sec_need");
            box.Row("reallife_sales_col_need", r.Service ? SalesNone : r.Need.ToString(Inv));
            if (!r.Service && r.Used > 0)
            {
                box.Row("reallife_sales_used", r.Used.ToString(Inv));
            }
            box.Row("reallife_sales_col_on_hand", r.Service ? SalesNone : r.OnHand.ToString(Inv));
            sheet.InputsOf(r.Item, _salesPairs);
            if (_salesPairs.Count > 0)
            {
                box.Section("reallife_sales_sec_made");
                SalesPerUnit(box);
            }
            sheet.UsedBy(r.Item, _salesPairs);
            if (_salesPairs.Count > 0)
            {
                box.Section("reallife_sales_sec_used");
                SalesPerUnit(box);
            }
            BackButton(box);
        }

        // One row a name of the pairs: what a unit of the good takes.
        private void SalesPerUnit(InfoBox box)
        {
            for (int i = 0; i < _salesPairs.Count; i++)
            {
                box.RowWords(SalesGame.ItemName(_salesPairs[i].Key), CompanyText.T("reallife_sales_per_unit", "amount", _salesPairs[i].Value.ToString("0.##", Inv)));
            }
        }
    }
}
