using System;
using RealLifeOverhaul.Economy;

// The Replace phase's cases (RotaLadder.Replace.cs, after RotaReplaceChecks.cs): somebody whose unmet wishes cost; whom it
// tries, and in which order, where more people cost than it tries; somebody who can work two groups, whose stand-in is for
// their home group; and a business whose week as it is is advised, where the best week is the one set against and only a
// swap above the threshold is told.
internal static partial class Program
{
    private static void RotaReplaceCaseChecks()
    {
        RotaReplaceCostly();
        RotaReplaceOrder();
        RotaReplaceTwoGroups();
        RotaReplaceAsItIs();
    }

    // GM Foods IV with no hire advised, lean, its till people's days and hours wishes of low priority: they give way.
    private static RotaCase RotaReplaceLowCase()
    {
        RotaCase c = RotaGapSupermarketCase();
        c.Maker.HeadCountOnly = true;
        for (int w = 0; w < 4; w++)
        {
            c.Problem.Worker[w].Demands[1].Priority = 0;
            c.Problem.Worker[w].Demands[2].Priority = 0;
        }
        return c;
    }

    // Only the Monday and Tuesday till person's wishes give way: what that costs makes them the one tried, and their swap.
    private static void RotaReplaceCostly()
    {
        RotaCase c = RotaGapSupermarketCase();
        c.Maker.HeadCountOnly = true;
        c.Problem.Worker[0].Demands[1].Priority = 0;
        c.Problem.Worker[0].Demands[2].Priority = 0;
        RotaLadderResult l = RotaClimb(c, RotaMode.Lean);
        RotaRung b = RotaSwapBase(l);
        string text = RotaSwapText(l);
        Console.WriteLine("  rota replace, GM Foods IV with one till person's wishes giving way: " + text + "; their wishes cost " + RotaMoneyText(b.DemandCost[0]) + " a week");
        Check(b.DemandCost[0] > 0 && b.HoursOf[0] >= 10 && l.SwapTried == 1 && c.Maker.ReplaceTried(0) == 0,
            "rota replace: the one person whose unmet wishes cost, though inside their hours, is the one tried (" + text + ")");
        Check(l.SwapCount == 1 && l.Swaps[0].Worker == 0 && l.Swaps[0].Group == 0 && l.Swaps[0].BaseHours == b.HoursOf[0] && l.Swaps[0].StandInHours > 0 && RotaSwapsSound(c, l),
            "rota replace: a wish-free cashier in their place adds enough: a swap, with both their hours (" + text + ")");
    }

    // Four people cost (three by unmet wishes, one left without hours): three are tried, the costliest first, ties to fewer
    // hours, then the first; somebody whose wishes cost nothing is never tried.
    private static void RotaReplaceOrder()
    {
        RotaCase c = RotaReplaceLowCase();
        c.Problem.Worker[4].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 30, 50), RotaAsk(RotaDemandKind.FreeDays, 2, 0, 0, 0x40), RotaAsk(RotaDemandKind.Days, 0, 2) };
        RotaLadderResult l = RotaClimb(c, RotaMode.Lean);
        RotaRung b = RotaSwapBase(l);
        int costing = 0;
        string who = "";
        for (int w = 0; w < c.Problem.Workers; w++)
        {
            costing += RotaCosts(c.Problem, b, w) ? 1 : 0;
            who += " " + w + ":" + b.HoursOf[w] + "h/" + RotaMoneyText(b.DemandCost[w]);
        }
        bool ordered = l.SwapTried == RotaLadder.ReplaceMost;
        for (int i = 1; i < l.SwapTried; i++)
        {
            int x = c.Maker.ReplaceTried(i - 1), y = c.Maker.ReplaceTried(i);
            ordered &= b.DemandCost[x] > b.DemandCost[y] || (b.DemandCost[x] == b.DemandCost[y] && (b.HoursOf[x] < b.HoursOf[y] || (b.HoursOf[x] == b.HoursOf[y] && x < y)));
        }
        string tried = c.Maker.ReplaceTried(0) + ", " + c.Maker.ReplaceTried(1) + ", " + c.Maker.ReplaceTried(2);
        Console.WriteLine("  rota replace, the order: tried " + tried + " of " + costing + " who cost (hours and wish cost:" + who + ")");
        Check(costing == 4 && ordered && RotaSwapsSound(c, l), "rota replace: of four people whose wishes cost, three are tried, the costliest first (" + tried + ";" + who + ")");
        bool cheap = true;
        for (int i = 0; i < l.SwapTried; i++)
        {
            cheap &= c.Maker.ReplaceTried(i) != 2 && c.Maker.ReplaceTried(i) != 4;
        }
        Check(cheap && b.DemandCost[2] == 0 && b.HoursOf[2] >= 10, "rota replace: a till person whose wishes cost nothing is never tried, nor the one left over past three (" + tried + ")");
    }

    // The left-out till person can also clean: their home is the till, the group of the first station they can stand at,
    // and the stand-in is a cashier.
    private static void RotaReplaceTwoGroups()
    {
        RotaCase c = RotaReplaceLeftCase();
        c.Problem.Can[1] = c.Problem.Can[2] = 50;
        RotaLadderResult l = RotaClimb(c);
        string text = RotaSwapText(l);
        bool both = c.Problem.Can[0] != 0 && c.Problem.Can[1] != 0 && c.Shop.Group[0] != c.Shop.Group[1];
        Check(both && l.SwapCount >= 1 && l.Swaps[0].Worker == 0 && l.Swaps[0].Group == c.Shop.Group[0] && l.Swaps[0].Group == 0 && RotaSwapsSound(c, l),
            "rota replace: somebody who can work the till and the cleaning gets a stand-in for their home group, the till (" + text + ")");
    }

    // A generated shop climbed again with its best week as the week as it is: that week is advised.
    private static RotaCase RotaReplaceAsItIsCase(int seed, int mode)
    {
        RotaCase first = RotaHireRandom(seed);
        RotaRung best = RotaClimb(first, mode).Rungs[1];
        RotaCase c = RotaHireRandom(seed);
        if (!first.Outlook.Advised || best.Sum.Hours == 0)
        {
            return null;
        }
        c.Now.At = (short[])best.Plan.At.Clone();
        c.Now.Stations = best.Plan.Stations;
        Array.Copy(best.Open, c.Shop.Open, RotaCatalogue.Cells);
        return c;
    }

    // Seed 96's week as it is is advised: the best week is the one set against, its swap is told above the threshold and not a
    // hundredth below, and the advice stays as it was. Over more such shops, a swap is told only where it adds its need.
    private static void RotaReplaceAsItIs()
    {
        RotaCase c = RotaReplaceAsItIsCase(96, RotaMode.Auto);
        RotaLadderResult l = RotaClimb(c), plain = RotaNoReplace(() => RotaReplaceAsItIsCase(96, RotaMode.Auto));
        string text = RotaSwapText(l);
        Console.WriteLine("  rota replace, a week as it is advised (seed 96): " + text);
        Check(RotaBrief.AsItIsAdvised(l) && RotaBrief.AsItIsAdvised(plain) && c.Maker.ReplaceBase == l.Rungs[1] && l.SwapCount == 1
              && l.Swaps[0].BaseNet == l.Rungs[1].Sum.Net && l.Swaps[0].Gain >= l.Swaps[0].Need && RotaSwapsSound(c, l) && RotaLadderHash(l) == RotaLadderHash(plain),
            "rota replace: where the week as it is is advised, the swap is set against the best week, above its need, and the advice stays (" + text + ")");
        RotaCase over = RotaReplaceAsItIsCase(96, RotaMode.Auto);
        over.Maker.ReplaceNeedLeast = l.SwapCount > 0 ? l.Swaps[0].Gain + 1 : 0;
        RotaLadderResult lo = RotaClimb(over);
        Check(lo.SwapCount == 0 && lo.SwapTried == l.SwapTried && RotaBrief.AsItIsAdvised(lo), "rota replace: a hundredth below its need, it is not told there (" + RotaSwapText(lo) + ")");
        int ladders = 0, tried = 0, told = 0, wrong = 0;
        string first = null;
        for (int seed = 1; seed <= 120; seed++)
        {
            RotaCase k = RotaReplaceAsItIsCase(seed, RotaMode.Auto);
            if (k == null)
            {
                continue;
            }
            RotaLadderResult a = RotaClimb(k);
            if (!RotaBrief.AsItIsAdvised(a) || a.SwapTried == 0)
            {
                continue;
            }
            ladders++;
            tried += a.SwapTried;
            told += a.SwapCount;
            long need = Math.Max(RotaLadder.GainLeast, a.Rungs[1].Sum.Net * RotaLadder.ShareLeast / 100);
            for (int i = 0; i < a.SwapTried; i++)
            {
                int w = k.Maker.ReplaceTried(i);
                bool isTold = false;
                for (int j = 0; j < a.SwapCount; j++)
                {
                    isTold |= a.Swaps[j].Worker == w;
                }
                if (isTold != (k.Maker.ReplaceGain(i) >= need) || k.Maker.ReplaceBase != a.Rungs[1])
                {
                    wrong++;
                    first = first ?? "seed " + seed + ": worker " + w + " gain " + RotaMoneyText(k.Maker.ReplaceGain(i)) + " need " + RotaMoneyText(need) + (isTold ? " told" : " not told");
                }
            }
        }
        Console.WriteLine("  rota replace, weeks as they are advised: " + ladders + " ladders, " + tried + " stand-in weeks, " + told + " told");
        Check(ladders > 0 && wrong == 0, "rota replace: where the week as it is is advised, a stand-in week is told exactly when it adds its need over the best week (" + first + ")");
    }
}
