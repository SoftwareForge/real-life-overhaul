using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// A week of a plan against the goods, hour by hour as the game runs it: a logistics round tops each product up to
    /// its target when it arrives (at 2, or at its route's delivery hours), with no more than its warehouse holds (LogisticsManagerPlanDestination.ProcessStockTarget); the
    /// contracts arrive at 8 on a Monday, onto the shelves, then into storage a box at a time, the rest refunded
    /// (DeliverCargoToBuilding), and the warehouse's own at the same hour (RotaWarehouse: its share, never short where a route fills it); a sale takes a unit and an empty shelf refills
    /// at once from all on site (ItemHelper.SubtractFromStock); without a bag, where the type needs one, nobody buys goods
    /// (RetailBusinessSimulator.GetIdealPointOfSale). A run is two weeks, the first from what is there now, the second
    /// counted. Nothing is allocated.
    /// </summary>
    public sealed class RotaStockRun
    {
        private readonly long[] _left = new long[RotaStock.ProductsMost];  // thousandths of a unit on site
        private readonly int[] _store = new int[RotaStock.ProductsMost];   // units in the warehouse of its round
        private readonly long[] _gap = new long[RotaStock.ProductsMost];  // thousandths of a unit wanted since its last round
        private RotaStock _stock;
        private bool _bags;

        /// <summary>True if some goods ran out in the last hour sold.</summary>
        public bool Short { get; private set; }

        public void Start(RotaStock stock)
        {
            _stock = stock;
            _bags = false;
            for (int p = 0; p < RotaStock.ProductsMost; p++)
            {
                _gap[p] = 0;
                _left[p] = p < stock.Products ? (long)Math.Max(0, stock.OnSite[p]) * 1000 : 0;
                _store[p] = p < stock.Products ? Math.Max(0, stock.Warehouse[p]) : 0;
                _bags |= p < stock.Products && stock.Bag[p] && stock.Capped(p);
            }
        }

        /// <summary>Units of a product on site in the run now.</summary>
        public int Left(int p)
        {
            return p >= 0 && p < RotaStock.ProductsMost ? (int)Math.Min(int.MaxValue, _left[p] / 1000) : 0;
        }

        /// <summary>The deliveries due as an hour of the week begins; <paramref name="week"/> (may be null) is told what came and went back.</summary>
        public void Arrive(int cell, RotaStockWeek week)
        {
            RotaStock s = _stock;
            int hour = cell % RotaCatalogue.Hours;
            uint now = 1u << hour;
            for (int p = 0; p < s.Products; p++)
            {
                if (s.Target[p] > 0 && (s.RoundAt(p) & now) != 0)
                {
                    _gap[p] = 0;    // a round ends the gap before it
                    int need = Math.Max(0, s.Target[p] - Left(p)), give = RotaWarehouse.Give(_store[p], need, s.Fed[p]);
                    if (week != null)
                    {
                        week.Dry[p] += need - give;
                    }
                    int taken = Bring(p, give, week);   // what finds no room goes back to the warehouse
                    _store[p] -= s.Fed[p] ? 0 : taken;
                }
            }
            if (cell == RotaStock.DeliveryHour)
            {
                for (int p = 0; p < s.Products; p++)
                {
                    if (s.Weekly[p] > 0)
                    {
                        Bring(p, s.Weekly[p], week);
                    }
                    if (s.Target[p] > 0)
                    {
                        _store[p] = RotaWarehouse.Restocked(_store[p], s.Restock[p], s.RestockTo[p], s.RestockCap[p]);
                    }
                }
            }
        }

        // So many units arrive: onto the shelves, then into storage a box at a time; the rest goes back. Returns those taken in.
        private int Bring(int p, int units, RotaStockWeek week)
        {
            if (units <= 0)
            {
                return 0;
            }
            int room = Room(p), taken = Math.Min(units, room);
            _left[p] += (long)taken * 1000;
            if (week != null)
            {
                week.Delivered[p] += taken;
                week.Refused[p] += units - taken;
            }
            return taken;
        }

        /// <summary>The units of a product that would fit on site now: room on its shelves, in its boxes and in free box places.</summary>
        public int Room(int p)
        {
            RotaStock s = _stock;
            int used = 0;
            for (int q = 0; q < s.Products; q++)
            {
                used += Boxes(q);
            }
            int units = Left(p), box = Math.Max(1, s.Box[p]);
            int onShelf = Math.Min(units, Math.Max(0, s.Shelf[p])), stored = units - onShelf;
            long room = (long)(Math.Max(0, s.Shelf[p]) - onShelf) + ((long)Boxes(p) * box - stored) + (long)Math.Max(0, s.Boxes - used) * box;
            return (int)Math.Max(0, Math.Min(int.MaxValue, room));
        }

        // The whole boxes a product takes in storage: what its shelves cannot hold.
        private int Boxes(int q)
        {
            RotaStock s = _stock;
            int stored = Left(q) - Math.Min(Left(q), Math.Max(0, s.Shelf[q]));
            int box = Math.Max(1, s.Box[q]);
            return stored <= 0 ? 0 : (stored + box - 1) / box;
        }

        /// <summary>
        /// The customers served in an hour buy what is there: hundredths they leave in all, at the cleanliness factor given
        /// (thousandths, as RotaLadder.Factor). <paramref name="week"/> (may be null) counts it.
        /// </summary>
        public long Sell(int cell, int served, int factor, RotaStockWeek week)
        {
            RotaStock s = _stock;
            Short = false;
            if (served <= 0)
            {
                return 0;
            }
            long buyers = (long)served * 1000;  // thousandths of a customer who buy goods
            long value = 0;
            if (week != null)
            {
                week.Hour(cell);
            }
            if (_bags)
            {
                for (int p = 0; p < s.Products; p++)
                {
                    if (!s.Bag[p] || !s.Capped(p))
                    {
                        continue;
                    }
                    long want = (long)served * s.PerCustomer[p], take = Math.Min(want, _left[p]);
                    _left[p] -= take;
                    value += take * s.UnitMargin[p] / 1000;
                    if (want > take && want > 0)
                    {
                        buyers = buyers * take / want;
                        Short = true;
                    }
                    Count(week, p, cell, want, take, 0);
                }
            }
            value += (long)served * s.Other * factor / 1000 + buyers * s.Goods / 1000 * factor / 1000;
            long goodsLost = (long)served * 1000 - buyers > 0 ? ((long)served * 1000 - buyers) * s.Goods / 1000 * factor / 1000 : 0;
            for (int p = 0; p < s.Products; p++)
            {
                if (s.Bag[p] && s.Capped(p))
                {
                    continue;
                }
                // Cleanliness changes how much a customer buys, not that a customer who buys takes one bag (ProcessPaperBag).
                int scale = s.Bag[p] ? 1000 : factor;
                long want = buyers * s.PerCustomer[p] / 1000 * scale / 1000;
                if (_bags)
                {
                    long all = (long)served * s.PerCustomer[p] * scale / 1000;
                    goodsLost += (all - want) * s.UnitMargin[p] / 1000;
                }
                if (!s.Capped(p))
                {
                    value += want * s.UnitMargin[p] / 1000;
                    Count(week, p, cell, want, want, 0);
                    _left[p] = Math.Max(0, _left[p] - want);   // only for how long it lasts: nothing caps it
                    continue;
                }
                long take = Math.Min(want, _left[p]);
                _left[p] -= take;
                value += take * s.UnitMargin[p] / 1000;
                Short |= want > take;
                Count(week, p, cell, want, take, (want - take) * s.UnitMargin[p] / 1000);
            }
            if (week != null && goodsLost > 0)
            {
                // The goods not bought for want of a bag are the bag's to answer for.
                for (int p = 0; p < s.Products; p++)
                {
                    if (s.Bag[p] && s.Capped(p))
                    {
                        week.Lost[p] += goodsLost;
                        week.LostAll += goodsLost;
                        break;
                    }
                }
            }
            return value;
        }

        private void Count(RotaStockWeek week, int p, int cell, long want, long take, long lost)
        {
            _gap[p] += want;
            if (week == null)
            {
                return;
            }
            week.Want[p] += want;
            week.Wanted(p, want);
            week.GapMost[p] = Math.Max(week.GapMost[p], _gap[p]);
            week.Sold[p] += take;
            week.Lost[p] += lost;
            week.LostAll += lost;
            if (want > take && week.Out[p] < 0)
            {
                week.Out[p] = cell;
                week.Short++;
            }
        }
    }
}
