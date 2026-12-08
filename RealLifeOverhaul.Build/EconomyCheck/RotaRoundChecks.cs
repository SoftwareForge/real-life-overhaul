using System.Collections.Generic;
using RealLifeOverhaul.Economy;

// The hours a logistics route's goods reach a shop (RotaStock.Round, filled by RotaGame.ReadRounds from the departures of the trips
// this mod runs): two runs a day against one, the Monday restock carried by the afternoon run, the game's 2:00 where nothing is set,
// and the order of the reasons when a round ran dry and its target is also below what sells between runs.
internal static partial class Program
{
    private static void RotaRoundChecks()
    {
        RotaRoundBits();
        RotaRoundRuns();
        RotaRoundSource();
    }

    private static void RotaRoundBits()
    {
        var two = new List<int> { 2, 14 };
        Check(RotaStock.RoundBits(two, 0) == (1u << 2 | 1u << 14) && RotaStock.RoundBits(two, 1) == (1u << 3 | 1u << 15), "rota rounds: departures at 2 and 14 arrive at 2 and 14, an hour later with a drive of an hour");
        Check(RotaStock.RoundBits(new List<int> { 23 }, 2) == 1u << 1 && RotaStock.RoundBits(new List<int> { 22 }, 26) == 1u << 0, "rota rounds: an arrival past midnight wraps to the next morning's hour");
        Check(RotaStock.RoundBits(new List<int>(), 1) == 0 && RotaStock.RoundBits(null, 1) == 0, "rota rounds: no departure gives no bit");
        var none = new RotaStock { Products = 1 };
        var set = new RotaStock { Products = 1 };
        set.Round[0] = 1u << 14;
        Check(none.RoundAt(0) == 1u << RotaStock.RoundHour && set.RoundAt(0) == 1u << 14, "rota rounds: a product with no hours set takes the game's round at 2");
    }

    // Customers served at these hours of every day, the same number each time.
    private static int[] RotaAtHours(int number, params int[] hours)
    {
        var served = new int[RotaCatalogue.Cells];
        for (int d = 0; d < RotaCatalogue.Days; d++)
        {
            foreach (int h in hours)
            {
                served[d * 24 + h] = number;
            }
        }
        return served;
    }

    private static void RotaRoundRuns()
    {
        var w = new RotaStockWeek();
        // Two runs a day: a target of 500 against 602 a day (301 in the morning, 301 after the second run) does not run out.
        int[] split = RotaAtHours(301, 10, 16);
        RotaStock twice = RotaGoods(0, target: 500);
        twice.Warehouse[0] = 1000000;
        twice.Round[0] = 1u << 2 | 1u << 14;
        RotaGoodsWeek(twice, split, w);
        Check(w.Out[0] < 0 && w.Dry[0] == 0 && w.GapUnits(0) == 301 && RotaLift.Of(twice, w, 0) == RotaLift.None,
            "rota rounds: runs at 2 and 14 keep a target of 500 supplied against 602 a day (" + w.GapUnits(0) + " sell between runs)");
        RotaStock once = RotaGoods(0, target: 500);
        once.Warehouse[0] = 1000000;
        RotaGoodsWeek(once, split, w);
        Check(w.Out[0] >= 0 && w.GapUnits(0) == 602 && RotaLift.Of(once, w, 0) == RotaLift.Target,
            "rota rounds: the same target with the one run at 2 runs out and names the target, 602 sell between runs (" + w.GapUnits(0) + ")");
        // An empty hour set is the game's round at 2, as it was.
        RotaStock explicit2 = RotaGoods(0, target: 500);
        explicit2.Warehouse[0] = 1000000;
        explicit2.Round[0] = 1u << RotaStock.RoundHour;
        var w2 = new RotaStockWeek();
        RotaGoodsWeek(explicit2, split, w2);
        Check(w2.Out[0] == w.Out[0] && w2.Delivered[0] == w.Delivered[0] && w2.Sold[0] == w.Sold[0] && w2.GapMost[0] == w.GapMost[0],
            "rota rounds: no hours set and the hour 2 set give the same week");

        // The Monday 14:00 run brings the Monday 8:00 restock; the 2:00 run of that morning found the store empty.
        int[] evening = RotaAtHours(100, 20);
        RotaStock monday = RotaGoods(0, target: 100);
        monday.Restock[0] = 300;
        RotaGoodsWeek(monday, evening, w);
        int outAt2 = w.Out[0];
        monday.Round[0] = 1u << 2 | 1u << 14;
        RotaGoodsWeek(monday, evening, w);
        Check(outAt2 == 20 && w.Out[0] == 3 * 24 + 20,
            "rota rounds: with the 14:00 run Monday's 8:00 restock is on the shelf that evening, the shop runs out on Thursday not on Monday (" + outAt2 + " then " + w.Out[0] + ")");

        // An arrival at 8:00 on a Monday comes before that hour's restock: the 8:00 round finds the store empty, the restock is for the next.
        RotaStock eight = RotaGoods(0, target: 100);
        eight.Restock[0] = 100;
        eight.Round[0] = 1u << RotaStock.DeliveryHour;
        RotaGoodsWeek(eight, RotaAtHours(100, 20), w);
        Check(w.Dry[0] > 0 && w.Out[0] == 20, "rota rounds: an arrival at Monday 8:00 is run before the 8:00 restock, so that Monday's evening goes short (out at " + w.Out[0] + ")");
        // An hour that wrapped past midnight (a departure at 23:00 and a drive of 2 hours) is a round at 1:00 every day.
        RotaStock wrapped = RotaGoods(0, target: 100);
        wrapped.Warehouse[0] = 1000000;
        wrapped.Round[0] = RotaStock.RoundBits(new List<int> { 23 }, 2);
        RotaGoodsWeek(wrapped, RotaAtHours(100, 10), w);
        Check(w.Out[0] < 0 && w.Delivered[0] == 700 && w.Dry[0] == 0, "rota rounds: a round that arrives at 1:00 supplies the morning's sales all week (" + w.Delivered[0] + " brought)");

        // A round that ran dry and a target below what sells between runs: the dry warehouse is named first.
        RotaStock both = RotaGoods(0, target: 120);
        RotaGoodsWeek(both, RotaNoon(100, 150), w);
        Check(w.Dry[0] > 0 && (long)both.Target[0] * 1000 < w.GapMost[0] && RotaLift.Of(both, w, 0) == RotaLift.Dry,
            "rota rounds: a dry warehouse with a target also below the gap is named dry, not the target");
    }

    // The game-bound read: ReadRounds sets the hours from the route, Drop and the stamp keep them, the director's read makes no entry.
    private static void RotaRoundSource()
    {
        string stock = CompanySource("RotaGame.Stock.cs");
        string rounds = CompanySource("RotaGame.Rounds.cs");
        string director = CompanySource(@"..\Logistics\LogisticsDirector.Departures.cs");
        Check(InOrder(CompanyMethod(stock, "private static void ReadRounds("), "uint arrives = RoundBits(plan, destination);", "stock.Round[p] |= arrives;"),
            "rota rounds: the rounds read sets each product's arrival hours from its route");
        Check(stock.Contains("stock.Round[to] = stock.Round[p];") && InOrder(CompanyMethod(stock, "private static long StockStamp("), "RoundBits(plan, d, false)"),
            "rota rounds: the hours are kept when a product is dropped and are in the shop's stamp");
        Check(InOrder(rounds, "director.Departures(plan, RoundHours)", "LogisticsGame.From(plan) != null", "director.ArriveHours(plan.id, place)", "1u << RotaStock.RoundHour"),
            "rota rounds: a route the mod runs gives its departures and drive, anything else the game's round at 2");
        string read = CompanyMethod(director, "public bool Departures(");
        Check(read.Contains("TryGetValue") && !read.Contains(".Route(") && !read.Contains("Times("), "rota rounds: the departures are read without making an entry for the route");
        Check(director.Contains("Math.Max(1, (minutes + 59) / 60)"), "rota rounds: a drive is at least one hour");
    }
}
