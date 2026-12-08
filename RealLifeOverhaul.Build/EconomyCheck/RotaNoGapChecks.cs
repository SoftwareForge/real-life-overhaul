using System;
using RealLifeOverhaul.Economy;

// The ladder's no-gap rule (RotaLadder.Crew.cs): every rung above the week as it is opens only hours in which the smallest
// selling crew is there (Sum.Hours == Sum.Manned); hours nobody can crew are closed, even where that takes somebody below their
// least hours, who is then left out with 0 hours (RotaClash.Closed) and counted as surplus. The paying hours closed stay
// uncovered, so the hires and Short stay. A ladder that kept the rule already is the very ladder it was (KeepGaps). Where these
// checks show somebody left out by the closing, or compare with the ladder before the rule, they plan cleaning in the opening
// hours only (CleanInHours), as the ladder did then: cleaning outside them is RotaCleanOutsideChecks' matter.
internal static partial class Program
{
    private static void RotaNoGapChecks()
    {
        RotaNoGapSupermarket();
        RotaNoGapCleaners();
        RotaNoGapNoCashier();
        // The generated ladders: RotaCleanGenerated, which climbs them once for both (RotaNoGapAdd).
    }

    private static bool RotaGapless(RotaLadderResult l, int from = 1)
    {
        bool gapless = true;
        for (int i = from; i < l.Count; i++)
        {
            gapless &= l.Rungs[i].Sum.Hours == l.Rungs[i].Sum.Manned;
        }
        return gapless;
    }

    private static int RotaHiresFor(RotaLadderResult l, int group)
    {
        RotaRung last = l.Rungs[l.Count - 1];
        int n = 0;
        for (int k = 0; k < last.Hires; k++)
        {
            n += last.Hire[k] == group ? 1 : 0;
        }
        return n;
    }

    // GM Foods IV as the fixture has it: its best week was already gap-free; the rule changes nothing.
    private static void RotaNoGapSupermarket()
    {
        RotaCase c = RotaGapSupermarketCase(), o = RotaGapSupermarketCase();
        o.Maker.KeepGaps = true;
        RotaLadderResult l = RotaClimb(c), before = RotaClimb(o);
        string text = RotaGapLadderText(l);
        int[] shortOf = StaffSurvey.ShortOf(l, c.Shop.Groups);
        Check(RotaGapless(l) && RotaLadderHash(l) == RotaLadderHash(before), "rota no gaps: GM Foods IV, already without uncrewed hours, keeps the very ladder it had (" + text + ")");
        Check(RotaHiresFor(l, 0) == 2 && shortOf[0] == 2 && l.Rungs[1].Uncovered[0] == before.Rungs[1].Uncovered[0],
            "rota no gaps: and still two cashiers advised, Short 2, " + l.Rungs[1].Uncovered[0] + " till hours uncovered");
    }

    // GM Foods IV with Robin and Harry asking for 45 hours: the six open mornings hold only 42 cleaning hours each, so the
    // ladder before the rule kept all 105 hours open, 57 of them with nobody at the till, to give them their 45.
    private static RotaCase RotaGapCleanersCase()
    {
        RotaCase c = RotaGapSupermarketCase();
        for (int w = 4; w < 6; w++)
        {
            c.Problem.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 45, 50), RotaAsk(RotaDemandKind.FreeDays, 2, 0, 0, 0x40) };
        }
        return c;
    }

    private static void RotaNoGapCleaners()
    {
        RotaCase o = RotaGapCleanersCase();
        o.Maker.KeepGaps = true;
        o.Maker.CleanInHours = true;
        RotaLadderResult before = RotaClimb(o);
        Check(before.Rungs[1].Sum.Hours == 105 && before.Rungs[1].Sum.Manned == 48 && before.Rungs[1].Left.Count == 0,
            "rota no gaps: without the rule, the cleaners' 45 hours kept GM Foods IV open 105 hours with a cashier in 48 (" + RotaGapLadderText(before) + ")");
        foreach (int mode in new[] { RotaMode.Auto, RotaMode.Lean, RotaMode.StaffFirst })
        {
            RotaCase c = RotaGapCleanersCase();
            c.Maker.CleanInHours = true;
            RotaLadderResult l = RotaClimb(c, mode);
            RotaRung best = l.Rungs[1];
            string text = " (mode " + mode + ": " + RotaGapLadderText(l) + ")";
            bool closed = best.Left.Count == 2;
            foreach (RotaLeft left in best.Left)
            {
                closed &= (left.Worker == 4 || left.Worker == 5) && left.Why == RotaClash.Closed && left.Least == 45 && left.Room == 42 && best.HoursOf[left.Worker] == 0;
            }
            Check(best.Sum.Hours == 48 && best.Sum.Manned == 48 && best.Usable && RotaLadder.Writable(best), "rota no gaps: with the rule the best week opens only the 48 hours with a cashier, and may be written" + text);
            Check(closed, "rota no gaps: Robin and Harry, who no longer reach their 45 hours, are left out with none, because the plan closed the hours" + text);
            int told = 0;
            bool noCrew = true;
            foreach (RotaChange change in best.Changes)
            {
                told += change.To - change.From;
                noCrew &= change.Why == RotaWhy.NoCrew && change.Group == 0;
            }
            Check(told == 57 && noCrew, "rota no gaps: each of the 57 hours closed is told, nobody to staff a till (" + told + ")" + text);
            int[] shortOf = StaffSurvey.ShortOf(l, c.Shop.Groups);
            Check(RotaGapless(l) && RotaHiresFor(l, 0) >= 2 && shortOf[0] == 2 && best.Uncovered[0] == before.Rungs[1].Uncovered[0] && best.Uncovered[0] == 57,
                "rota no gaps: every hire rung keeps the rule too, two cashiers are still advised and Short stays 2, the closed hours counted as uncovered (" + best.Uncovered[0] + ")" + text);
            Check(l.Count > 2 && l.Rungs[2].HoursOf[4] >= 45 && l.Rungs[2].HoursOf[5] >= 45 && l.Rungs[2].Left.Count == 0,
                "rota no gaps: the first cashier opens the afternoons again, and Robin and Harry have their 45 hours back" + text);
            string[] names = { "Ann", "Bob", "Cid", "Dee", "Robin", "Harry", "Linda" };
            StaffSurvey s = StaffSurvey.Summarize("p", 1, 0, l, shortOf, new[] { "Cashier", "Cleaner" }, names, new bool[7]);
            Check(s.Surplus.Length == 2 && Array.IndexOf(s.Surplus, "Robin") >= 0 && Array.IndexOf(s.Surplus, "Harry") >= 0,
                "rota no gaps: and the staff overview names them as surplus (" + string.Join(", ", s.Surplus) + ")" + text);
        }
    }

    // A till nobody can stand at, and two cleaners: the best week closes every hour, without a fault, and a cashier is advised.
    private static void RotaNoGapNoCashier()
    {
        RotaCase c = RotaShopCase(1, 1, 2);
        c.Shop.Margin = 2000;
        for (int w = 0; w < 2; w++)
        {
            c.Problem.Can[w * 2 + 1] = 50;
            c.Problem.Worker[w].Wage = 900;
            c.Problem.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 10, 30) };
        }
        RotaOpenHours(c, 0x7F, 9, 17);
        RotaRoster(c, 0, 1, 0x0F, 9, 14);
        RotaRoster(c, 1, 1, 0x70, 9, 14);
        RotaLadderResult l = null;
        string fault = null;
        try
        {
            l = RotaClimb(c);
            StaffSurvey.Summarize("p", 1, 0, l, StaffSurvey.ShortOf(l, c.Shop.Groups), new[] { "Cashier", "Cleaner" }, new[] { "A", "B" }, new bool[2]);
        }
        catch (Exception e)
        {
            fault = e.GetType().Name + ": " + e.Message;
        }
        Check(fault == null && l != null && c.Outlook.Advised, "rota no gaps: a shop with nobody for its till makes its ladder and its overview row without a fault" + (fault != null ? " (" + fault + ")" : ""));
        if (l == null)
        {
            return;
        }
        RotaRung best = l.Rungs[1];
        string text = " (" + RotaGapLadderText(l) + ")";
        bool told = true;
        foreach (RotaChange change in best.Changes)
        {
            told &= change.Why == RotaWhy.NoCrew;
        }
        Check(l.Rungs[0].Sum.Hours == 56 && best.Sum.Hours == 0 && best.Sum.Manned == 0 && best.Left.Count == 2 && told,
            "rota no gaps: its best week opens no hour, every hour closed for want of a cashier, and both cleaners are left out" + text);
        Check(RotaGapless(l) && l.Count > 2 && l.Rungs[2].Hire[0] == 0 && l.Rungs[2].Sum.Hours > 0 && StaffSurvey.ShortOf(l, c.Shop.Groups)[0] >= 1,
            "rota no gaps: a cashier is advised, whose rung opens the hours they keep, and the till is short" + text);
    }

    // Generated shops in every mode (climbed by RotaCleanGenerated, which feeds both): no rung above the week as it is keeps an hour
    // without the crew, nobody in one works outside their range, the best week brings no less than a week as it is with a crew in
    // every hour, and "Fill the rota" is the rota it was; all as the game plans (cleaning outside the opening hours too) and with
    // cleaning in the opening hours only. There alone also: a ladder that kept the rule already is the very ladder it was (with
    // cleaning outside, a week the rule cut can come out better than the one chosen without it, seed 130).
    private const int RotaStepsFactor = 4;

    private sealed class RotaGapTally
    {
        public bool InHours;
        public int Ladders, Gaps, Outside, Alike, Kept, HadGaps, Extended, FillMoved, Ties, Worse, Slow, Fair;
        public long Steps, StepsBefore, Most;
        public string FirstGap, FirstUnlike, FirstWorse, FirstSlow, FirstFill;
    }

    private static RotaCase RotaGenCase(int seed) => seed <= 400 ? RotaHireRandom(seed) : RotaRangeCase(seed - 400, true, 3);

    // One generated ladder with the rule (l) against the same without it (before, KeepGaps).
    private static void RotaNoGapAdd(RotaGapTally t, int seed, int mode, RotaCase c, RotaLadderResult l, RotaLadderResult before)
    {
        if (!c.Outlook.Advised)
        {
            return;
        }
        string at = "seed " + seed + ", mode " + mode;
        t.Ladders++;
        t.Steps += l.Steps;
        t.StepsBefore += before.Steps;
        t.Most = Math.Max(t.Most, l.Steps * 100 / Math.Max(1, before.Steps));
        if (l.Steps > RotaStepsFactor * before.Steps)
        {
            t.Slow++;
            t.FirstSlow = t.FirstSlow ?? at + ": " + l.Steps + " against " + before.Steps;
        }
        // The generated weeks as they are have no rota; the best week, written, is one with a crew in every open hour.
        // Where it also has nobody outside their range and nobody left out, the ladder may not advise a week that brings less.
        RotaRung advised = l.Rungs[1];
        if (seed % 5 == 0 && advised.Hires == 0 && advised.Sum.Hours > 0 && advised.Usable)
        {
            RotaCase a = RotaGenCase(seed);
            a.Maker.CleanInHours = t.InHours;
            a.Now.At = (short[])advised.Plan.At.Clone();
            a.Now.Stations = advised.Plan.Stations;
            Array.Copy(advised.Open, a.Shop.Open, RotaCatalogue.Cells);
            RotaLadderResult again = RotaClimb(a, mode);
            RotaRung now = again.Rungs[0];
            if (a.Shop.HasCustomers && now.Sum.Hours == now.Sum.Manned && now.Out == 0 && now.Left.Count == 0)
            {
                t.Fair++;
                if (again.Rungs[1].Sum.Net < now.Sum.Net)
                {
                    t.Worse++;
                    t.FirstWorse = t.FirstWorse ?? at + ": " + RotaGapLadderText(again);
                }
            }
        }
        for (int i = 1; i < l.Count; i++)
        {
            t.Outside += l.Rungs[i].Usable ? 0 : 1;
        }
        if (!RotaGapless(l))
        {
            t.Gaps++;
            t.FirstGap = t.FirstGap ?? at + ": " + RotaGapLadderText(l);
        }
        bool fillSame = l.FillSum.Hours == RotaOpenCount(c.Shop.Open) && l.FillSum.Net == before.FillSum.Net && l.Fill.At.Length == before.Fill.At.Length;
        for (int i = 0; fillSame && i < l.Fill.At.Length; i++)
        {
            fillSame = l.Fill.At[i] == before.Fill.At[i];
        }
        t.FillMoved += fillSame ? 0 : 1;
        t.FirstFill = t.FirstFill ?? (fillSame ? null : at);
        if (!RotaGapless(before))
        {
            t.HadGaps++;
            t.Extended += before.Rungs[1].Source == 4 && before.Rungs[1].Sum.Hours > before.Rungs[1].Sum.Manned ? 1 : 0;
            return;
        }
        if (!t.InHours)
        {
            return;
        }
        t.Kept++;
        bool hashed = RotaLadderHash(l) == RotaLadderHash(before);
        // A week the rule made a candidate of (a lengthened week cut) may tie with the one chosen before: equal in every
        // figure, an hour elsewhere. The earlier candidate keeps a tie, as always.
        bool tied = !hashed && l.Count == before.Count && l.Stop == before.Stop && l.Recommended == before.Recommended;
        for (int i = 0; tied && i < l.Count; i++)
        {
            RotaWeekSum x = l.Rungs[i].Sum, y = before.Rungs[i].Sum;
            tied = x.Net == y.Net && x.Hours == y.Hours && x.Manned == y.Manned && x.Served == y.Served && l.Rungs[i].Hires == before.Rungs[i].Hires;
        }
        bool same = (hashed || tied) && fillSame;
        t.Ties += tied && same ? 1 : 0;
        t.Alike += same ? 1 : 0;
        t.FirstUnlike = t.FirstUnlike ?? (same ? null : at);
    }

    private static void RotaNoGapReport(RotaGapTally t)
    {
        string how = t.InHours ? " (cleaning in the opening hours only)" : "";
        Console.WriteLine("  rota no gaps" + how + " over " + t.Ladders + " advised generated ladders in the three modes: " + t.HadGaps + " kept uncrewed hours before the rule (" + t.Extended
                          + " of them lengthened for somebody's least hours), " + (t.Ladders - t.HadGaps) + " did not");
        Check(t.Gaps == 0, "rota no gaps" + how + ": no rung above the week as it is opens an hour without the smallest selling crew, in any mode (" + t.Gaps
                           + (t.FirstGap != null ? ", " + t.FirstGap : "") + ")");
        Check(t.Outside == 0, "rota no gaps" + how + ": nobody in those rungs works outside their range: whoever the closed hours leave short has none (" + t.Outside + ")");
        Check(t.HadGaps > 0 && t.Extended > 0, "rota no gaps" + how + ": (the rule had something to do: " + t.HadGaps + " ladders, " + t.Extended
                                               + " of them a week lengthened for somebody's least hours)");
        if (t.InHours)
        {
            Check(t.Kept > 0 && t.Alike == t.Kept, "rota no gaps" + how + ": a ladder that kept the rule already is the very ladder it was, rung for rung (or one of equal figures: " + t.Ties
                                                   + "), with the same \"Fill the rota\" (" + t.Alike + " of " + t.Kept + (t.FirstUnlike != null ? ", " + t.FirstUnlike : "") + ")");
        }
        Check(t.Fair > 0 && t.Worse == 0, "rota no gaps" + how + ": where the week as it is has a crew in every open hour, nobody outside their range and nobody left out, "
                                          + "the best week brings no less (" + t.Worse + " of " + t.Fair + (t.FirstWorse != null ? ", " + t.FirstWorse : "") + ")");
        Check(t.Slow == 0 && t.Steps * 2 < t.StepsBefore * 3, "rota no gaps" + how + ": the cut rounds take no ladder past " + RotaStepsFactor
                         + " times the steps it took without the rule, and all of them less than half as many again (" + t.Steps + " steps against " + t.StepsBefore + ", at most " + t.Most + "%, "
                         + t.Slow + " over" + (t.FirstSlow != null ? ", " + t.FirstSlow : "") + ")");
        Check(t.FillMoved == 0, "rota no gaps" + how + ": \"Fill the rota\" keeps today's opening hours and is the rota it was (" + t.FillMoved + " moved"
                                + (t.FirstFill != null ? ", " + t.FirstFill : "") + ")");
    }
}
