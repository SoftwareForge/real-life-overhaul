using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// The weekly sales overview (docs/superpowers/specs/2026-12-09-sales-overview-design.md): the week's sales sheet, built from
    /// the game on the company's day and on first use, and the buffers saved per save. A buffer change builds the sheet again from
    /// what was read, without reading the game. A fault switches the overview off for the session; the rest of the company goes on.
    /// </summary>
    public sealed partial class CompanyDirector
    {
        public const int TabSales = 7;

        private static readonly int HotSales = HotSpots.Slot("Economy: Company, sales sheet");

        private SalesBuffers _salesBuffers = new SalesBuffers();
        private SalesSheet _sales;
        private int _salesDay = -1;
        private bool _salesUnread, _salesBroken;
        private readonly List<SaleLine> _salesLines = new List<SaleLine>(256);
        private readonly List<SalesRecipe> _salesRecipes = new List<SalesRecipe>(16);
        private readonly Dictionary<string, int> _salesStock = new Dictionary<string, int>(256, StringComparer.Ordinal);
        private readonly HashSet<string> _salesService = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> _salesTypes = new List<string>(16);

        /// <summary>The week's sheet: built on first use and again on a new day. Null while the company does not run, or after a fault.</summary>
        public SalesSheet Sales
        {
            get
            {
                if (!_running || _broken || _salesBroken || Save == null)
                {
                    return null;
                }
                if (_sales == null || _salesDay != Save.Day)
                {
                    SalesRead("building the sheet");
                }
                return _sales;
            }
        }

        public SalesBuffers SalesBuffers => _salesBuffers;

        /// <summary>The business types the player runs now (the factory too), in the game's order: those a buffer can be set for.</summary>
        public IReadOnlyList<string> SalesTypes
        {
            get
            {
                return Sales != null ? _salesTypes : Array.Empty<string>();   // the sheet's read fills them
            }
        }

        /// <summary>
        /// Sets a buffer, 0 to 200 % in 5 % steps: the global one for a null type, else the type's override; -1 removes a type's
        /// override (for no type, the default). The sheet is built again from the lines, recipes and stock already read.
        /// </summary>
        public void SetSalesBuffer(string type, int percent)
        {
            int p = SalesBuffers.Clamp(percent);
            if (type == null)
            {
                _salesBuffers.All = percent < 0 ? SalesBuffers.Default : p;
            }
            else if (percent < 0)
            {
                _salesBuffers.ByType.Remove(type);
            }
            else
            {
                _salesBuffers.ByType[type] = p;
            }
            if (_salesUnread)
            {
                SaveLines.Release(Save != null ? Save.modData : null, SalesStore.Key);   // the player chose afresh: the unread line is let go
                _salesUnread = false;
            }
            if (_sales == null || _salesBroken)
            {
                return;   // built with these buffers on its first use
            }
            try
            {
                _sales = SalesSheet.Build(_salesLines, _salesRecipes, _salesStock, _salesService, _salesBuffers);
            }
            catch (Exception e)
            {
                SalesFault("a buffer change", e);
            }
        }

        private void SalesRead(string where)
        {
            using var hotSpot = HotSpots.Time(HotSales);
            try
            {
                int day = Save.Day;
                SalesGame.ReadLines(_salesLines, day);
                SalesGame.ReadRecipes(_salesRecipes);
                SalesGame.ReadStock(_salesStock);
                SalesGame.ReadService(_salesService, day);
                SalesGame.ReadTypes(_salesTypes, _salesLines);
                _sales = SalesSheet.Build(_salesLines, _salesRecipes, _salesStock, _salesService, _salesBuffers);
                _salesDay = day;
                if (Verbose)
                {
                    Logger?.Info("Company check (sales, day " + day + "): " + _salesLines.Count + " line(s), " + _salesRecipes.Count + " recipe(s), "
                                 + _salesStock.Count + " item(s) in stock, " + _salesService.Count + " service(s), " + _salesTypes.Count + " type(s), "
                                 + _sales.Rows.Count + " row(s): PASS");
                }
            }
            catch (Exception e)
            {
                SalesFault(where, e);
            }
        }

        private void SalesFault(string where, Exception e)
        {
            _salesBroken = true;
            _sales = null;
            Logger?.Error(e);
            Logger?.Warn("Company: the sales overview switched off for this session after an error in " + where
                         + ". The buffers are kept; the rest of the company is not affected.");
        }

        // The company's day: yesterday's sales are in the game's history now.
        private void SalesDay(int day)
        {
            _sales = null;
            if (!_salesBroken && Save != null && Save.Day == day)
            {
                SalesRead("the day");
            }
        }

        private void SalesLoad(GameInstance save)
        {
            _sales = null;
            _salesDay = -1;
            _salesBroken = false;
            _salesBuffers = SalesStore.Load(save.modData, out int version);
            _salesUnread = SaveLines.IsKept(save.modData, SalesStore.Key);
            if (_salesUnread)
            {
                Logger?.Warn("Company: the sales buffers in this save could not be read; the defaults apply, and the line is kept as it is until a buffer is set.");
            }
            else if (Verbose)
            {
                Logger?.Info("Company check (sales): buffers loaded (version " + version + "), " + _salesBuffers.All + " % for everything, "
                             + _salesBuffers.ByType.Count + " type(s) with their own: PASS");
            }
        }

        private void SalesSave(GameInstance save)
        {
            if (_salesUnread || _salesBuffers == null || save == null || save.modData == null)
            {
                return;
            }
            save.modData[SalesStore.Key] = SalesStore.Write(_salesBuffers);
        }
    }
}
