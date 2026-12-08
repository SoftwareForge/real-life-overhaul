using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.Economy
{
    /// <summary>
    /// One shop's goods as the planner counts them, filled by RotaGame.ReadStock, so that no plan counts sales of goods
    /// the shop will not have. Only what a repeating contract or a round brings caps sales: an Urgent Order is a delivery
    /// once, and the rest is restocked by hand. Money in hundredths; a customer's share of a unit in thousandths.
    /// </summary>
    public sealed class RotaStock
    {
        public const int ProductsMost = 32;
        public const int DeliveryHour = 8;      // hour of a Monday, the planner's day 0 (DeliveryHelper.DeliveryHour)
        public const int RoundHour = 2;         // hour of every day the game runs its rounds (LogisticsManagerHelper.DoAllWarehouseDeliveries)

        public int Products;
        public readonly int[] PerCustomer = new int[ProductsMost];  // thousandths of a unit a customer served takes (a bag: a customer who buys goods)
        public readonly int[] UnitMargin = new int[ProductsMost];   // hundredths a unit sold leaves after its cost
        public readonly int[] OnSite = new int[ProductsMost];       // units there now: shelves, storage, a vehicle parked there
        public readonly int[] Shelf = new int[ProductsMost];        // units the shelves that sell it hold at most
        public readonly int[] Box = new int[ProductsMost];          // units a box of it holds in storage
        public readonly int[] Weekly = new int[ProductsMost];       // units the delivery contracts bring at 8 on a Monday
        public readonly int[] Target = new int[ProductsMost];       // units a logistics round tops it up to when it arrives; 0: no round
        public readonly int[] Most = new int[ProductsMost];         // units the contracts' wholesalers deliver in a week at most, each line its own; 0: no figure
        public readonly uint[] Round = new uint[ProductsMost];     // a bit for each hour of the day its rounds arrive at; 0: only the game's, at 2
        public readonly int[] Warehouse = new int[ProductsMost];    // units the warehouses of its rounds hold now, each counted once, this shop's share by targets
        public readonly int[] Restock = new int[ProductsMost];      // units their contracts, imports and supply contracts bring them at 8 on a Monday, the same share
        public readonly int[] RestockTo = new int[ProductsMost];    // units their target imports then top them up to, the same share; 0: none
        public readonly int[] RestockCap = new int[ProductsMost];   // units those target imports may bring a week at most, the same share
        public readonly bool[] Fed = new bool[ProductsMost];        // a route of the player's brings it into a warehouse of its rounds: never short there
        public readonly bool[] Bag = new bool[ProductsMost];        // a paper bag
        public readonly bool[] Backorder = new bool[ProductsMost];  // the wholesaler has none this week (said, not counted: a week's event)
        public readonly bool[] Shortage = new bool[ProductsMost];   // the wholesaler is short this week and sends less (said, not counted)
        public int Boxes;       // box places in the business's storage these goods may use
        public int Goods;       // hundredths a customer leaves for goods not counted here one by one (they still need a bag)
        public int Other;       // hundredths a customer leaves for what needs neither goods nor a bag: entrance fees, services

        /// <summary>True for a product whose sales a plan caps: a delivery or a round brings it.</summary>
        public bool Capped(int p)
        {
            return p >= 0 && p < Products && (Weekly[p] > 0 || Target[p] > 0);
        }

        /// <summary>The hours of the day a product's rounds arrive at, a bit each: the game's own at 2 where none is set.</summary>
        public uint RoundAt(int p)
        {
            return Round[p] != 0 ? Round[p] : 1u << RoundHour;
        }

        /// <summary>
        /// The arrival hours of a route's departures <paramref name="hours"/> (0 to 23), each <paramref name="after"/> hours later and
        /// wrapped to the day, a bit each; 0 for none.
        /// </summary>
        public static uint RoundBits(List<int> hours, int after)
        {
            uint bits = 0;
            for (int i = 0; hours != null && i < hours.Count; i++)
            {
                bits |= 1u << (((hours[i] + after) % 24 + 24) % 24);
            }
            return bits;
        }

        /// <summary>True if any product's sales are capped.</summary>
        public bool Any
        {
            get
            {
                for (int p = 0; p < Products; p++)
                {
                    if (Capped(p))
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public void Clear()
        {
            Products = Boxes = Goods = Other = 0;
            Array.Clear(PerCustomer, 0, ProductsMost);
            Array.Clear(UnitMargin, 0, ProductsMost);
            Array.Clear(OnSite, 0, ProductsMost);
            Array.Clear(Shelf, 0, ProductsMost);
            Array.Clear(Box, 0, ProductsMost);
            Array.Clear(Weekly, 0, ProductsMost);
            Array.Clear(Target, 0, ProductsMost);
            Array.Clear(Most, 0, ProductsMost);
            Array.Clear(Round, 0, ProductsMost);
            Array.Clear(Warehouse, 0, ProductsMost);
            Array.Clear(Restock, 0, ProductsMost);
            Array.Clear(RestockTo, 0, ProductsMost);
            Array.Clear(RestockCap, 0, ProductsMost);
            Array.Clear(Fed, 0, ProductsMost);
            Array.Clear(Bag, 0, ProductsMost);
            Array.Clear(Backorder, 0, ProductsMost);
            Array.Clear(Shortage, 0, ProductsMost);
        }

        /// <summary>
        /// A repeating contract's line for a product: what it brings on a Monday and its wholesaler's weekly limit (0: none).
        /// Each line has a limit of its own, so the most is their sum.
        /// </summary>
        public void Contract(int p, int amount, int limit)
        {
            Weekly[p] += Math.Max(0, amount);
            Most[p] += Math.Max(0, limit);
        }

        /// <summary>
        /// What sales leave after their goods: the takings at today's prices (the city's takings line, <paramref name="factor"/>
        /// thousandths) less what the goods cost, at today's prices already. A customer's margin and each product's are made
        /// the same way, so the one splits into the others.
        /// </summary>
        public static double Left(double takings, double goods, int factor)
        {
            return takings * factor / 1000.0 - goods;
        }

        /// <summary>Splits a customer's <paramref name="margin"/>, <paramref name="goods"/> of it goods, into the products, Goods and Other.</summary>
        public void Split(int margin, int goods)
        {
            long counted = 0;
            for (int p = 0; p < Products; p++)
            {
                counted += (long)PerCustomer[p] * UnitMargin[p] / 1000;
            }
            goods = Math.Max(goods, (int)Math.Min(int.MaxValue, counted));
            Goods = (int)Math.Max(0L, goods - counted);
            Other = (int)Math.Max(int.MinValue / 2, Math.Min(int.MaxValue / 2, (long)margin - goods));
        }

        /// <summary>What a customer leaves in all by the split: the margin it was made from, give or take rounding.</summary>
        public long Margin
        {
            get
            {
                long all = (long)Goods + Other;
                for (int p = 0; p < Products; p++)
                {
                    all += (long)PerCustomer[p] * UnitMargin[p] / 1000;
                }
                return all;
            }
        }
    }

    /// <summary>What the goods came to in one week of a plan, product by product.</summary>
    public sealed class RotaStockWeek
    {
        public readonly long[] Want = new long[RotaStock.ProductsMost];     // thousandths of a unit the week's customers would buy
        public readonly long[] Sold = new long[RotaStock.ProductsMost];     // and of those, what was there for them
        public readonly long[] Lost = new long[RotaStock.ProductsMost];     // hundredths the rest would have left (a bag: the goods not bought for want of one)
        public readonly int[] Out = new int[RotaStock.ProductsMost];        // the first hour of the week it ran out in; -1: it did not
        public readonly int[] Delivered = new int[RotaStock.ProductsMost];  // units the deliveries and rounds brought
        public readonly int[] Refused = new int[RotaStock.ProductsMost];    // units of a delivery that found no room and went back
        public readonly long[] DayMost = new long[RotaStock.ProductsMost];  // thousandths of a unit the busiest day's customers would buy
        public readonly int[] Dry = new int[RotaStock.ProductsMost];        // units a round wanted for its target but its warehouse lacked
        public readonly long[] GapMost = new long[RotaStock.ProductsMost]; // thousandths of a unit its customers would buy between two rounds, the most
        private readonly long[] _dayWant = new long[RotaStock.ProductsMost];
        private int _day = -1;
        public int Products;
        public long LostAll;    // hundredths in all
        public int Short;       // products that ran out

        public void Clear(int products)
        {
            Products = products;
            LostAll = 0;
            Short = 0;
            Array.Clear(Want, 0, RotaStock.ProductsMost);
            Array.Clear(Sold, 0, RotaStock.ProductsMost);
            Array.Clear(Lost, 0, RotaStock.ProductsMost);
            Array.Clear(Delivered, 0, RotaStock.ProductsMost);
            Array.Clear(Refused, 0, RotaStock.ProductsMost);
            Array.Clear(DayMost, 0, RotaStock.ProductsMost);
            Array.Clear(Dry, 0, RotaStock.ProductsMost);
            Array.Clear(GapMost, 0, RotaStock.ProductsMost);
            Array.Clear(_dayWant, 0, RotaStock.ProductsMost);
            _day = -1;
            for (int p = 0; p < RotaStock.ProductsMost; p++)
            {
                Out[p] = -1;
            }
        }

        // An hour of the week begins: a new day starts its count of what the customers would buy.
        internal void Hour(int cell)
        {
            int day = cell / RotaCatalogue.Hours;
            if (day != _day)
            {
                _day = day;
                Array.Clear(_dayWant, 0, RotaStock.ProductsMost);
            }
        }

        internal void Wanted(int p, long want)
        {
            _dayWant[p] += want;
            DayMost[p] = Math.Max(DayMost[p], _dayWant[p]);
        }

        public void CopyFrom(RotaStockWeek from)
        {
            Products = from.Products;
            LostAll = from.LostAll;
            Short = from.Short;
            Array.Copy(from.Want, Want, RotaStock.ProductsMost);
            Array.Copy(from.Sold, Sold, RotaStock.ProductsMost);
            Array.Copy(from.Lost, Lost, RotaStock.ProductsMost);
            Array.Copy(from.Out, Out, RotaStock.ProductsMost);
            Array.Copy(from.Delivered, Delivered, RotaStock.ProductsMost);
            Array.Copy(from.Refused, Refused, RotaStock.ProductsMost);
            Array.Copy(from.DayMost, DayMost, RotaStock.ProductsMost);
            Array.Copy(from.Dry, Dry, RotaStock.ProductsMost);
            Array.Copy(from.GapMost, GapMost, RotaStock.ProductsMost);
        }

        public int WantUnits(int p)
        {
            return (int)Math.Min(int.MaxValue, (Want[p] + 500) / 1000);
        }

        public int DayUnits(int p)
        {
            return (int)Math.Min(int.MaxValue, (DayMost[p] + 500) / 1000);
        }

        /// <summary>Units its customers would buy between two rounds, the most; rounded up, so that a target below it is never shown as equal.</summary>
        public int GapUnits(int p)
        {
            return (int)Math.Min(int.MaxValue, (GapMost[p] + 999) / 1000);
        }

        /// <summary>Days the units given last at this week's sales; 7 for a week or more.</summary>
        public int DaysOf(int p, int units)
        {
            long want = Want[p];
            if (want <= 0)
            {
                return 7;
            }
            long days = (long)units * 1000 * 7 / want;
            return (int)Math.Max(0, Math.Min(7, days));
        }
    }

    /// <summary>What would let a product that runs out sell to every customer, in the order the planner looks.</summary>
    public static class RotaLift
    {
        public const int None = 0;
        public const int Room = 1;          // a delivery or a round finds no room for all of it: more storage
        public const int Target = 2;        // the round's target is below what its customers buy between two rounds
        public const int Order = 3;         // the Monday delivery is smaller than a week's sales: a larger amount, or an Urgent Order in the week
        public const int Second = 4;        // the Monday delivery is the most one wholesaler sends a week: a second wholesaler, or a round from a warehouse
        public const int Dry = 5;           // a round wanted more than its warehouse held: the warehouse needs filling (the order of the lifts is in Of)

        /// <summary>
        /// Which of the above holds back a product the week ran out of; <see cref="None"/> if it did not run out. The order is
        /// Room, Dry, Target, Second, Order: a round that found its warehouse empty is named before its target.
        /// </summary>
        public static int Of(RotaStock stock, RotaStockWeek week, int p)
        {
            if (p < 0 || p >= stock.Products || week.Out[p] < 0)
            {
                return None;
            }
            if (week.Refused[p] > 0)
            {
                return Room;
            }
            if (stock.Target[p] > 0 && week.Dry[p] > 0)
            {
                return Dry;
            }
            // Nothing else could be named for a product only a round brings, so it is the target then.
            if (stock.Target[p] > 0 && ((long)stock.Target[p] * 1000 < week.GapMost[p] || stock.Weekly[p] <= 0))
            {
                return Target;
            }
            if (stock.Weekly[p] > 0 && stock.Most[p] > 0 && stock.Weekly[p] >= stock.Most[p])   // every line at its wholesaler's limit
            {
                return Second;
            }
            return Order;
        }
    }
}
