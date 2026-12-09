using System;
using RealLifeOverhaul.Economy;

// The Rota demand hint's model (Scripts/Economy/Company/RotaOverCapacity.cs): the class odds, the price thresholds, the share of customers
// that pay a price, the over-capacity hours and the best price of an office with its gain, worked by hand in each check.
internal static partial class Program
{
    private static void RotaDemandChecks()
    {
        DemandOdds();
        DemandLimits();
        DemandShare();
        DemandOver();
        DemandAdvice();
        DemandQuiet();
        DemandEdges();
        RotaDemandSourceChecks();
    }

    private static bool Near(double a, double b) => Math.Abs(a - b) < 1e-6;

    // The Air3-like office: R 50.00, limits fed as whole cents 65.00 / 70.00 / 85.00 (R x max(class index, average) per mille: 1300 / 1400 / 1700).
    private static RotaPriceRead DemandRead(int price, double w = 0.7734, double m = 0.1764, double u = 0.0502, int reference = 5000, int avg = 1300)
    {
        var r = new RotaPriceRead { Known = true, Price = price, Reference = reference };
        r.Limit[0] = (int)((long)reference * Math.Max(1200, avg) / 1000);
        r.Limit[1] = (int)((long)reference * Math.Max(1400, avg) / 1000);
        r.Limit[2] = (int)((long)reference * Math.Max(1700, avg) / 1000);
        r.Odds[0] = w;
        r.Odds[1] = m;
        r.Odds[2] = u;
        return r;
    }

    // `open` open hours (cells 0..open-1): the first `over` have Wanting 124, the rest `calm`; every open hour is served 50 (cap 50).
    private static void DemandHours(int open, int over, int calm, out bool[] o, out int[] served, out int[] wanting)
    {
        o = new bool[RotaCatalogue.Cells];
        served = new int[RotaCatalogue.Cells];
        wanting = new int[RotaCatalogue.Cells];
        for (int h = 0; h < open; h++)
        {
            o[h] = true;
            served[h] = 50;
            wanting[h] = h < over ? 124 : calm;
        }
    }

    private static void DemandOdds()
    {
        var p = new double[3];
        RotaOverCapacity.ClassOdds(50, 35, 15, p);
        // Working .51 + the remainder, Middle .49 x .36, Upper .49 x .64 x .16 = .050176
        Check(Near(p[0], 0.773424) && Near(p[1], 0.1764) && Near(p[2], 0.050176) && Near(p[0] + p[1] + p[2], 1),
            "rota demand: the class odds of 50/35/15 are about .7734 .1764 .0502 and sum to 1");
        RotaOverCapacity.ClassOdds(20, 30, 50, p);
        // Upper first (q .51), then Middle (q .31: .49 x .31), then Working (q .21: .49 x .69 x .21); the rest goes to Upper
        Check(Near(p[2], 1 - p[0] - p[1]) && p[2] > 0.5 && p[2] > p[1] && p[2] > p[0] && Near(p[1], 0.49 * 0.31) && Near(p[0], 0.49 * 0.69 * 0.21),
            "rota demand: the biggest class goes first in the order and takes the remainder");
        RotaOverCapacity.ClassOdds(40, 40, 20, p);
        Check(p[0] > p[1] && Near(p[0] + p[1] + p[2], 1) && Near(p[1], 0.59 * 0.41) && Near(p[2], 0.59 * 0.59 * 0.21),
            "rota demand: a tie keeps Working before Middle");
        RotaOverCapacity.ClassOdds(0, 0, 0, p);
        Check(p[0] > 0.98 && p[1] < 0.01 && p[2] < 0.01 && Near(p[0] + p[1] + p[2], 1), "rota demand: no percentages at all give nearly everything to Working");
        RotaOverCapacity.ClassOdds(250, -4, 100, p);
        Check(Near(p[0] + p[1] + p[2], 1) && p[0] >= 0 && p[1] >= 0 && p[2] >= 0, "rota demand: percentages out of range are held to 0..100");
    }

    // The game's class limits are floats a hair under the round figures (CitizenHelper.MaxAcceptableRelativePrice: index x 0.01f; the
    // monopoly's 0.29999998f), so R x rel lands just under the whole cent and the game refuses that cent (price <= limit in floats).
    private static void DemandLimits()
    {
        float pct = 0.01f, working = 120 * pct, middle = 140 * pct, upper = 170 * pct, monopoly = 0.29999998f;
        Check(RotaOverCapacity.LimitCents(50f, working) == 5999 && 6000 / 100f > 50f * working && 5999 / 100f <= 50f * working,
            "rota demand: R 50.00 at the Working index takes 59.99, the game refuses 60.00");
        Check(RotaOverCapacity.LimitCents(120f, working) == 14399, "rota demand: R 120.00 at the Working index takes 143.99, not 144.00");
        // Here the float product rounds onto the whole cent (50 x 1.3f is 65 as a float), so the cent stays
        Check(RotaOverCapacity.LimitCents(50f, 1.3f) == 6500 && RotaOverCapacity.LimitCents(50f, middle) == 7000 && RotaOverCapacity.LimitCents(50f, upper) == 8500,
            "rota demand: the Air3-like office's limits are 65.00 / 70.00 / 85.00 in the game's floats");
        Check(RotaOverCapacity.LimitCents(10f, 1.5f) == 1500, "rota demand: an exact product keeps its whole cent");
        Check(RotaOverCapacity.LimitCents(0f, working) == 0 && RotaOverCapacity.LimitCents(50f, 0f) == 0 && RotaOverCapacity.LimitCents(-5f, working) == 0,
            "rota demand: no reference or no rel, no limit");
        int bad = 0, under = 0, tried = 0;
        foreach (float rel in new[] { working, middle, upper, working + monopoly, upper + monopoly, 1.3f, 1.45f })
        {
            for (int cents = 1; cents <= 30000; cents += 7)
            {
                float reference = cents / 100f, limit = reference * rel;
                int c = RotaOverCapacity.LimitCents(reference, rel);
                bad += c / 100f <= limit && (c + 1) / 100f > limit ? 0 : 1;
                under += c < (int)Math.Floor((double)limit * 100.0 + 1e-6) ? 1 : 0;
                tried++;
            }
        }
        Check(bad == 0, "rota demand: over " + tried + " references and rels the limit is the last cent the game's float accepts (" + bad + " not, " + under + " a cent under the round figure)");
    }

    private static void DemandShare()
    {
        RotaPriceRead r = DemandRead(5000);
        Check(Near(RotaOverCapacity.Share(r, 5000), 1) && Near(RotaOverCapacity.Share(r, 4000), 1) && Near(RotaOverCapacity.Share(r, 0), 1) && Near(RotaOverCapacity.Share(r, -5), 1),
            "rota demand: at or below R, or no price, everybody pays");
        Check(Near(RotaOverCapacity.Share(r, 6500), 1), "rota demand: at the Working threshold everybody still pays");
        Check(Near(RotaOverCapacity.Share(r, 6501), 1 - 0.7734), "rota demand: above the Working threshold Working drops out");
        Check(Near(RotaOverCapacity.Share(r, 7001), 0.0502), "rota demand: above the Middle threshold only Upper pays");
        Check(Near(RotaOverCapacity.Share(r, 8501), 0), "rota demand: above every threshold nobody pays");
        RotaPriceRead high = DemandRead(5000, avg: 1450);
        Check(Near(RotaOverCapacity.Share(high, 7250), 1) && Near(RotaOverCapacity.Share(high, 7251), 0.0502),
            "rota demand: an average index above 1.4 makes Working and Middle drop out together");
    }

    private static void DemandOver()
    {
        DemandHours(60, 30, 40, out bool[] o, out _, out int[] w);
        int over = RotaOverCapacity.Over(o, w, 50, out int open);
        Check(over == 30 && open == 60 && RotaOverCapacity.Shows(over, open), "rota demand: 30 of 60 open hours over capacity are shown");
        DemandHours(60, 14, 40, out o, out _, out w);
        over = RotaOverCapacity.Over(o, w, 50, out open);
        Check(over == 14 && open == 60 && !RotaOverCapacity.Shows(over, open), "rota demand: 14 of 60 is under the quarter and not shown");
        DemandHours(60, 15, 40, out o, out _, out w);
        over = RotaOverCapacity.Over(o, w, 50, out open);
        Check(over == 15 && RotaOverCapacity.Shows(over, open), "rota demand: 15 of 60 is a quarter and shown");
        DemandHours(0, 0, 0, out o, out _, out w);
        over = RotaOverCapacity.Over(o, w, 50, out open);
        Check(over == 0 && open == 0 && !RotaOverCapacity.Shows(over, open), "rota demand: no open hours, no row");
        DemandHours(60, 30, 40, out o, out _, out w);
        over = RotaOverCapacity.Over(o, w, 0, out open);
        Check(over == 0 && !RotaOverCapacity.Shows(over, open), "rota demand: no stations (cap 0) never shows");
        Check(!RotaOverCapacity.Shows(0, 3) && RotaOverCapacity.Shows(1, 3) && RotaOverCapacity.Shows(1, 1) && !RotaOverCapacity.Shows(0, 0),
            "rota demand: at least one hour, and a quarter of the open ones rounded up");
        Check(RotaOverCapacity.Over(null, w, 50, out open) == 0 && open == 0 && RotaOverCapacity.Over(o, null, 50, out open) == 0, "rota demand: missing arrays give no over hours");
    }

    private static void DemandAdvice()
    {
        DemandHours(60, 60, 0, out bool[] o, out int[] s, out int[] w);
        RotaPriceAdvice a = RotaOverCapacity.Advise(DemandRead(5000), 70, o, s, w);
        // Working's threshold 6500 keeps share 1 (k = 1): 60 h x 50 x 6500 = 19 500 000 against 60 x 50 x 5000 = 15 000 000
        Check(a.Known && a.Best == 6500 && a.Now == 5000 && a.SharePercent == 100 && a.TakingsNow == 60L * 50 * 5000 && a.Gain == 60L * 50 * (6500 - 5000) && a.Better,
            "rota demand: the Air3-like office is best at the Working threshold, 60 x 50 x 1500 more");

        // Already above the Middle threshold: only Upper pays now (share .0502)
        a = RotaOverCapacity.Advise(DemandRead(7100), 70, o, s, w);
        // takings now = 3000 x .0502 x 7100 = 150.6 x 7100 = 1 069 260; the best, 6500, takes 3000 x 6500 = 19 500 000
        Check(a.Known && a.Best == 6500 && a.Best < a.Now && a.TakingsNow == 1069260 && a.Gain == 19500000 - 1069260 && a.Better && a.SharePercent == 100,
            "rota demand: a price above the thresholds gets a lower best price");

        // The current price is the best: no gain at itself
        a = RotaOverCapacity.Advise(DemandRead(6500), 70, o, s, w);
        Check(a.Known && a.Best == 6500 && a.Gain == 0 && !a.Better, "rota demand: at the best price the gain is 0 and nothing is advised");

        // An average above 1.4: Working and Middle share the threshold 72.50 where everybody still pays: 3000 x 7250 = 21 750 000 against 15 000 000
        a = RotaOverCapacity.Advise(DemandRead(5000, avg: 1450), 70, o, s, w);
        Check(a.Best == 7250 && a.SharePercent == 100 && a.Gain == 3000L * (7250 - 5000) && a.Better, "rota demand: a high neighbourhood average merges the thresholds");

        // Floor 2 %: now 64.00, best 65.00: 3000 x 100 = 300 000 gain on 19 200 000 takings (floor 384 000)
        a = RotaOverCapacity.Advise(DemandRead(6400), 70, o, s, w);
        Check(a.Best == 6500 && a.Gain == 300000 && a.TakingsNow == 19200000 && !a.Better, "rota demand: a gain under 2 % of the takings is not advised, the best price is still given");

        // Floor 1000: one open hour served 10, now 12.00 -> 13.00 (R 10.00, rel 1300): gain exactly 10 x 100 = 1000; served 9 gives 900
        bool[] one = new bool[RotaCatalogue.Cells];
        int[] s1 = new int[RotaCatalogue.Cells], w1 = new int[RotaCatalogue.Cells];
        one[0] = true;
        s1[0] = 10;
        w1[0] = 30;
        a = RotaOverCapacity.Advise(DemandRead(1200, reference: 1000), 70, one, s1, w1);
        Check(a.Best == 1300 && a.Gain == 1000 && a.Better, "rota demand: a gain of exactly 1000 is advised");
        s1[0] = 9;
        a = RotaOverCapacity.Advise(DemandRead(1200, reference: 1000), 70, one, s1, w1);
        Check(a.Best == 1300 && a.Gain == 900 && !a.Better, "rota demand: a gain of 900 is under the floor");

        // Tie: R 50.00, thresholds 60.00 / 100.00 / 100.00; at 100.00 only Middle pays (.6): 3000 x .6 x 10000 = 3000 x 6000 = the takings at 60.00
        var t = new RotaPriceRead { Known = true, Price = 5000, Reference = 5000 };
        t.Limit[0] = 6000;
        t.Limit[1] = 10000;
        t.Limit[2] = 10000;
        t.Odds[0] = 0.4;
        t.Odds[1] = 0.6;
        t.Odds[2] = 0;
        a = RotaOverCapacity.Advise(t, 70, o, s, w);
        Check(a.Best == 6000 && a.Gain == 3000L * 1000 && a.Better, "rota demand: equal takings go to the lower price");

        // A later, lower candidate ties: R 50.00, thresholds 55.00 / 55.00 / 150.00, odds .6 / 0 / .4; one hour served 1. The current 149.99 is no
        // threshold and takes round(.4 x 149.99) = 6000, as 150.00 does (.4 x 15000); R 5000, 55.00 5500. The current price wins the tie.
        var tie = new RotaPriceRead { Known = true, Price = 14999, Reference = 5000 };
        tie.Limit[0] = 5500;
        tie.Limit[1] = 5500;
        tie.Limit[2] = 15000;
        tie.Odds[0] = 0.6;
        tie.Odds[1] = 0;
        tie.Odds[2] = 0.4;
        a = RotaOverCapacity.Advise(tie, 70, new[] { true }, new[] { 1 }, new[] { 1 });
        Check(a.Known && a.Best == 14999 && a.TakingsNow == 6000 && a.Gain == 0 && !a.Better && a.SharePercent == 40,
            "rota demand: a tie with a lower price read later goes to it (the current price, no threshold)");

        // A limit just under a whole cent (the game's 59.99 for a nominal 60.00) is the price named, and every class pays it
        RotaPriceRead cent = DemandRead(5000);
        cent.Limit[0] = 5999;
        a = RotaOverCapacity.Advise(cent, 70, o, s, w);
        Check(a.Best == 5999 && a.SharePercent == 100 && a.Gain == 3000L * 999 && RotaOverCapacity.Share(cent, 6000) < 1,
            "rota demand: the limit a cent under the round figure is the one named, and the round figure loses Working");

        // BizMan takes no price above 10 000.00: R 6000.00, limits 7800.00 / 8400.00 / 10 200.00, only Upper (odds 1)
        var big = new RotaPriceRead { Known = true, Price = 600000, Reference = 600000 };
        big.Limit[0] = 780000;
        big.Limit[1] = 840000;
        big.Limit[2] = 1020000;
        big.Odds[2] = 1;
        a = RotaOverCapacity.Advise(big, 70, o, s, w);
        Check(a.Known && a.Best == 840000 && RotaOverCapacity.PriceMost == 1000000, "rota demand: a candidate above BizMan's 10 000.00 is dropped (" + a.Best + ")");
        big.Reference = 2000000;
        big.Price = 1500000;
        big.Limit[0] = big.Limit[1] = big.Limit[2] = 2400000;
        Check(!RotaOverCapacity.Advise(big, 70, o, s, w).Known, "rota demand: with every candidate above BizMan's limit there is no advice");
    }

    private static void DemandQuiet()
    {
        // An Upper-heavy district: odds .1 / .2 / .7, R 50.00, rel 1200 / 1400 / 1700 -> thresholds 60.00 / 70.00 / 85.00, price now 50.00, content 70
        RotaPriceRead Upper() => DemandRead(5000, 0.1, 0.2, 0.7, avg: 1000);
        // 20 over-capacity hours (Wanting 124, Served 50) and 40 quiet ones (Wanting 50, Served 50), cap 50. mult(70) = 1.2
        DemandHours(60, 20, 50, out bool[] o, out int[] s, out int[] w);
        RotaPriceAdvice a = RotaOverCapacity.Advise(Upper(), 70, o, s, w);
        // 70.00: Working drops out, share .9, overall 70 + (.9 - 1) x 25 = 67.5, mult 1.175, k = 1.175 / 1.2 = .979167
        //   over hours: min(50, 124k) = 50;  quiet hours: min(50, 50k) = 48.958333
        //   units = 20 x 50 + 40 x 48.958333 = 2958.3333; takings = 2958.3333 x .9 x 7000 = 18 637 500 (60.00: 3000 x 6000 = 18 000 000; 85.00: k .9375 -> 17 106 250)
        //   takings now (50.00, share 1, k 1) = 3000 x 5000 = 15 000 000, so the gain = 3 637 500
        Check(a.Known && a.Best == 7000 && a.SharePercent == 90 && a.TakingsNow == 15000000 && a.Gain == 3637500 && a.Better,
            "rota demand: quiet hours take Wanting x k, not the stations, when the price loses customers");
        // The same fixture, every hour over capacity: 3000 x .9 x 7000 = 18 900 000, the gain 3 900 000
        DemandHours(60, 60, 0, out bool[] o2, out int[] s2, out int[] w2);
        RotaPriceAdvice b = RotaOverCapacity.Advise(Upper(), 70, o2, s2, w2);
        Check(b.Best == 7000 && b.Gain == 3900000 && a.Gain < b.Gain, "rota demand: the gain shrinks when part of the hours cannot carry the full number");
    }

    private static void DemandEdges()
    {
        DemandHours(60, 60, 0, out bool[] o, out int[] s, out int[] w);
        RotaPriceRead known = DemandRead(5000);
        Check(!RotaOverCapacity.Advise(null, 70, o, s, w).Known, "rota demand: no read, no advice");
        RotaPriceRead r = DemandRead(5000);
        r.Known = false;
        Check(!RotaOverCapacity.Advise(r, 70, o, s, w).Known, "rota demand: an unknown read gives no advice");
        Check(!RotaOverCapacity.Advise(DemandRead(5000, reference: 0), 70, o, s, w).Known, "rota demand: no reference price, no advice");
        Check(!RotaOverCapacity.Advise(DemandRead(0), 70, o, s, w).Known, "rota demand: no current price, no advice");
        Check(!RotaOverCapacity.Advise(DemandRead(-5), 70, o, s, w).Known, "rota demand: a negative price gives no advice");
        DemandHours(0, 0, 0, out bool[] none, out int[] sn, out int[] wn);
        Check(!RotaOverCapacity.Advise(known, 70, none, sn, wn).Known, "rota demand: no open hour, no advice");
        Check(!RotaOverCapacity.Advise(known, 70, null, s, w).Known && !RotaOverCapacity.Advise(known, 70, o, null, w).Known && !RotaOverCapacity.Advise(known, 70, o, s, null).Known,
            "rota demand: missing arrays give no advice and no fault");
        Check(!RotaOverCapacity.Advise(known, 70, new bool[3], new int[3], new int[3]).Known && RotaOverCapacity.Advise(known, 70, new[] { true }, new[] { 5 }, new[] { 9 }).Known,
            "rota demand: short arrays are read as far as they go");
        RotaPriceAdvice z = RotaOverCapacity.Advise(known, 0, o, s, w);
        // mult(0) = .5; 70.00 and 85.00 drop overall under 0, held there (k 1): 3000 x .2266 x 7000 and 3000 x .0502 x 8500 lose to 65.00's 19 500 000
        Check(z.Known && z.Best == 6500 && z.Gain == 3000L * 1500 && z.TakingsNow == 15000000, "rota demand: content 0 does not divide by zero");
        // Content is held to 0..100 before anything, so the current price always counts at k = 1: 150 reads as 100, -20 as 0
        DemandHours(60, 20, 50, out bool[] oq, out int[] sq, out int[] wq);
        RotaPriceAdvice hi = RotaOverCapacity.Advise(known, 150, oq, sq, wq), top = RotaOverCapacity.Advise(known, 100, oq, sq, wq);
        RotaPriceAdvice lo = RotaOverCapacity.Advise(known, -20, oq, sq, wq), bottom = RotaOverCapacity.Advise(known, 0, oq, sq, wq);
        Check(hi.Best == top.Best && hi.Gain == top.Gain && hi.TakingsNow == top.TakingsNow && lo.Best == bottom.Best && lo.Gain == bottom.Gain,
            "rota demand: content out of 0..100 is held to it (" + hi.Best + "/" + hi.Gain + " against " + top.Best + "/" + top.Gain + ")");
        z = RotaOverCapacity.Advise(known, 100, new[] { true }, new[] { 0 }, new[] { 0 });
        Check(z.Known && z.Gain == 0 && !z.Better, "rota demand: nobody served, nothing to gain");
    }
}
