using System;
using RealLifeOverhaul.Economy;

// The ladder's Replace phase (Scripts/Economy/Company/RotaLadder.Replace.cs): for a few people whose own wishes cost the
// business, the week without them and with one wish-free stand-in of their group, against the recommended hire rung or else
// the best week. GM Foods IV with its two cashiers advised gets none (they keep every paying till hour already); without a
// hire advised it gets one for a wish-bound till person. A shop with no wishes, or with only fixed people, gets none and the
// very ladder it had; at most three stand-in weeks; nothing below the hire threshold; the same in steps as in one go.
internal static partial class Program
{
    private static void RotaReplaceChecks()
    {
        RotaReplaceSupermarket();
        RotaReplaceNoHire();
        RotaReplaceNoWishes();
        RotaReplaceFixed();
        RotaReplaceEdge();
        RotaReplaceGenerated();
    }

    private static string RotaSwapText(RotaLadderResult l)
    {
        string text = l.SwapCount + " swap(s) of " + l.SwapTried + " tried";
        for (int i = 0; i < l.SwapCount; i++)
        {
            RotaSwap s = l.Swaps[i];
            text += "; worker " + s.Worker + " group " + s.Group + " gain " + RotaMoneyText(s.Gain) + " need " + RotaMoneyText(s.Need) + " base " + RotaMoneyText(s.BaseNet);
        }
        return text;
    }

    private static long RotaSwapHash(RotaLadderResult l)
    {
        long hash = RotaLedger.Mix(RotaLedger.StampStart, l.SwapCount * 16 + l.SwapTried);
        for (int i = 0; i < l.SwapCount; i++)
        {
            RotaSwap s = l.Swaps[i];
            hash = RotaLedger.Mix(hash, s.Worker * 64 + s.Group);
            hash = RotaLedger.Mix(hash, (int)(s.Gain % 1000000007L));
            hash = RotaLedger.Mix(hash, (int)(s.Need % 1000000007L));
            hash = RotaLedger.Mix(hash, (int)(s.BaseNet % 1000000007L));
        }
        return hash;
    }

    // The same case climbed with the Replace phase switched off.
    private static RotaLadderResult RotaNoReplace(Func<RotaCase> make, int mode = RotaMode.Auto)
    {
        RotaCase c = make();
        c.Maker.NoReplace = true;
        return RotaClimb(c, mode);
    }

    // The week a swap is set against: the recommended rung if it is a hire, else the best week.
    private static RotaRung RotaSwapBase(RotaLadderResult l)
    {
        RotaRung rec = l.Rungs[l.Recommended];
        return rec.Kind == RotaRungKind.Hire ? rec : l.Rungs[1];
    }

    // Every swap at least its need (a hire's), against the baseline, the best gain first, never a fixed person, at most ReplaceMost tried.
    private static bool RotaSwapsSound(RotaCase c, RotaLadderResult l)
    {
        bool ok = l.SwapTried <= RotaLadder.ReplaceMost && l.SwapCount <= l.SwapTried;
        long baseNet = RotaSwapBase(l).Sum.Net;
        for (int i = 0; i < l.SwapCount; i++)
        {
            RotaSwap s = l.Swaps[i];
            ok &= s.Gain >= s.Need && s.BaseNet == baseNet && s.Need >= Math.Max(RotaLadder.GainLeast, s.BaseNet * RotaLadder.ShareLeast / 100);
            ok &= i == 0 || l.Swaps[i - 1].Gain >= s.Gain;
            ok &= s.Worker < c.Problem.Workers && RotaFitted(c.Problem, s.Worker);
        }
        return ok;
    }

    // True for somebody the planner may place: some station they can stand at.
    private static bool RotaFitted(RotaProblem p, int worker)
    {
        for (int s = 0; s < p.Stations; s++)
        {
            if (p.Can[worker * p.Stations + s] != 0)
            {
                return true;
            }
        }
        return false;
    }

    // GM Foods IV as the owner's game has it: the two cashiers advised already keep every paying till hour, so against that
    // hire rung no stand-in adds what a hire must. Three people with wishes are tried, the costliest first.
    private static void RotaReplaceSupermarket()
    {
        RotaCase c = RotaGapSupermarketCase();
        RotaLadderResult l = RotaClimb(c);
        RotaLadderResult plain = RotaNoReplace(RotaGapSupermarketCase);
        string text = RotaSwapText(l);
        RotaRung rec = l.Rungs[l.Recommended];
        Console.WriteLine("  rota replace, GM Foods IV: " + text + " (" + c.Maker.ReplaceTried(0) + ", " + c.Maker.ReplaceTried(1) + ", " + c.Maker.ReplaceTried(2) + "); against rung "
                          + l.Recommended + " (" + (rec.Kind == RotaRungKind.Hire ? "hire " + rec.Hires : "best") + ", " + rec.Sum.Manned + "/" + rec.Sum.Hours + " h manned, net "
                          + RotaMoneyText(rec.Sum.Net) + ", need " + RotaMoneyText(Math.Max(RotaLadder.GainLeast, rec.Sum.Net * RotaLadder.ShareLeast / 100)) + "), " + l.Steps + " steps against "
                          + plain.Steps + " without");
        Check(rec.Kind == RotaRungKind.Hire && rec.Hires == 2 && l.SwapCount == 0 && RotaSwapsSound(c, l),
            "rota replace: GM Foods IV with two cashiers advised, who keep every paying till hour, is told to replace nobody (" + text + ")");
        Check(l.SwapTried == RotaLadder.ReplaceMost, "rota replace: of the seven people with wishes, three stand-in weeks are made, no more (" + l.SwapTried + ")");
        bool ordered = true;
        for (int i = 1; i < l.SwapTried; i++)
        {
            int a = c.Maker.ReplaceTried(i - 1), b = c.Maker.ReplaceTried(i);
            ordered &= rec.DemandCost[a] > rec.DemandCost[b] || (rec.DemandCost[a] == rec.DemandCost[b] && (rec.HoursOf[a] < rec.HoursOf[b] || (rec.HoursOf[a] == rec.HoursOf[b] && a < b)));
        }
        Check(ordered, "rota replace: the people tried are those whose unmet wishes cost the most, then those with fewer hours, then the first");
        Check(RotaLadderHash(l) == RotaLadderHash(plain) && l.Steps > plain.Steps && plain.SwapCount == 0 && plain.SwapTried == 0,
            "rota replace: the Replace phase changes no rung, only adds its steps (" + l.Steps + " against " + plain.Steps + ")");
    }

    // GM Foods IV where no hire is advised (the head count alone, which misses the till): against the best week a wish-bound
    // till person makes way for a cashier.
    private static RotaCase RotaReplaceNoHireCase()
    {
        RotaCase c = RotaGapSupermarketCase();
        c.Maker.HeadCountOnly = true;
        return c;
    }

    private static void RotaReplaceNoHire()
    {
        RotaCase c = RotaReplaceNoHireCase();
        RotaLadderResult l = RotaClimb(c);
        string text = RotaSwapText(l);
        RotaRung best = l.Rungs[1];
        Console.WriteLine("  rota replace, GM Foods IV with no hire advised: " + text + "; against the best week (source " + best.Source + ", " + best.Sum.Manned + "/" + best.Sum.Hours
                          + " h manned, net " + RotaMoneyText(best.Sum.Net) + ")");
        Check(l.Rungs[l.Recommended].Kind != RotaRungKind.Hire && l.SwapCount >= 1 && l.Swaps[0].Worker < 4 && l.Swaps[0].Group == 0 && l.Swaps[0].Gain >= l.Swaps[0].Need
              && l.Swaps[0].BaseNet == best.Sum.Net && l.Swaps[0].Need == Math.Max(RotaLadder.GainLeast, best.Sum.Net * RotaLadder.ShareLeast / 100),
            "rota replace: GM Foods IV with no hire advised is told to replace a wish-bound till person with a cashier, against the best week, for more than a hire must add (" + text + ")");
        Check(RotaSwapsSound(c, l), "rota replace: those swaps are each worth their need, the best first, nobody fixed (" + text + ")");
        RotaLadderResult stepped = RotaClimb(RotaReplaceNoHireCase(), RotaMode.Auto, true);
        Check(RotaSwapHash(stepped) == RotaSwapHash(l), "rota replace: GM Foods IV's swaps are the same made a step at a time (" + RotaSwapText(stepped) + ")");
        // Once grown, the stand-in weeks allocate no more than the ladder without them.
        long with = RotaLadderBytes(c, false), without = RotaLadderBytes(c, true);
        Console.WriteLine("  rota replace, allocated once grown: " + with + " bytes a ladder, " + without + " without the stand-in weeks");
        Check(with <= without, "rota replace: the stand-in weeks allocate nothing once grown (" + with + " bytes a ladder against " + without + " without)");
    }

    // What a ladder of a case already climbed allocates when made again.
    private static long RotaLadderBytes(RotaCase c, bool noReplace)
    {
        c.Maker.NoReplace = noReplace;
        c.Maker.Make(c.Shop, c.Problem, c.Solver, c.Advisor, c.Outlook, c.Now, c.Barred, RotaMode.Auto, c.Ladder);
        long before = GC.GetAllocatedBytesForCurrentThread();
        c.Maker.Make(c.Shop, c.Problem, c.Solver, c.Advisor, c.Outlook, c.Now, c.Barred, RotaMode.Auto, c.Ladder);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        c.Maker.NoReplace = false;
        return bytes;
    }

    // GM Foods IV with nobody asking for anything: no candidate, no extra step, the same ladder.
    private static RotaCase RotaReplaceNoWishCase()
    {
        RotaCase c = RotaGapSupermarketCase();
        for (int w = 0; w < c.Problem.Workers; w++)
        {
            c.Problem.Worker[w].Demands = RotaWorker.Empty;
        }
        return c;
    }

    private static void RotaReplaceNoWishes()
    {
        RotaLadderResult l = RotaClimb(RotaReplaceNoWishCase()), plain = RotaNoReplace(RotaReplaceNoWishCase);
        Check(l.SwapCount == 0 && l.SwapTried == 0 && l.Steps == plain.Steps && RotaLadderHash(l) == RotaLadderHash(plain),
            "rota replace: a shop where nobody asks for anything gets no swap, no stand-in week and the very ladder it had (" + RotaSwapText(l) + ", " + l.Steps + " against " + plain.Steps + " steps)");
        // Hours asked for without a least or a most restrict nobody either.
        RotaCase open = RotaReplaceNoWishCase();
        for (int w = 0; w < open.Problem.Workers; w++)
        {
            open.Problem.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 0, 0) };
        }
        RotaLadderResult o = RotaClimb(open);
        Check(o.SwapTried == 0, "rota replace: an hours wish of any number restricts nobody, so nobody is tried (" + RotaSwapText(o) + ")");
    }

    private static void RotaReplaceFixed()
    {
        RotaCase first = RotaReplaceNoHireCase();
        RotaLadderResult l = RotaClimb(first);
        int top = l.SwapCount > 0 ? l.Swaps[0].Worker : -1;
        Func<RotaCase> make = () =>
        {
            RotaCase k = RotaReplaceNoHireCase();
            if (top >= 0)
            {
                Array.Clear(k.Problem.Can, top * k.Problem.Stations, k.Problem.Stations);
            }
            return k;
        };
        RotaCase c = make();
        RotaLadderResult f = RotaClimb(c);
        bool never = top >= 0;
        for (int i = 0; i < f.SwapTried; i++)
        {
            never &= c.Maker.ReplaceTried(i) != top;
        }
        Check(never && RotaSwapsSound(c, f), "rota replace: the best swap's person, made somebody the planner leaves alone, is never tried (worker " + top + "; " + RotaSwapText(f) + ")");
        Func<RotaCase> all = () =>
        {
            RotaCase k = RotaGapSupermarketCase();
            Array.Clear(k.Problem.Can, 0, k.Problem.Can.Length);
            return k;
        };
        RotaLadderResult a = RotaClimb(all()), plain = RotaNoReplace(all);
        Check(a.SwapCount == 0 && a.SwapTried == 0 && a.Steps == plain.Steps && RotaLadderHash(a) == RotaLadderHash(plain),
            "rota replace: a shop of only fixed people gets no swap, no stand-in week and the very ladder it had (" + RotaSwapText(a) + ")");
    }

    // The threshold: a swap worth exactly its need is told, one a hundredth short of it is not.
    private static void RotaReplaceEdge()
    {
        RotaLadderResult l = RotaClimb(RotaReplaceNoHireCase());
        if (l.SwapCount == 0)
        {
            Check(false, "rota replace: the threshold edge needs GM Foods IV's swap");
            return;
        }
        RotaSwap top = l.Swaps[0];
        RotaCase at = RotaReplaceNoHireCase(), over = RotaReplaceNoHireCase();
        at.Maker.ReplaceNeedLeast = top.Gain;
        over.Maker.ReplaceNeedLeast = top.Gain + 1;
        RotaLadderResult la = RotaClimb(at), lo = RotaClimb(over);
        Check(la.SwapCount == 1 && la.Swaps[0].Worker == top.Worker && la.Swaps[0].Gain == top.Gain && la.Swaps[0].Need == top.Gain,
            "rota replace: a swap worth just its need is told, nothing less (" + RotaSwapText(la) + ")");
        Check(lo.SwapCount == 0 && lo.SwapTried == l.SwapTried, "rota replace: a swap a hundredth short of its need is not, though tried (" + RotaSwapText(lo) + ")");
    }

    // Generated shops in every mode: swaps sound and set against the recommended hire rung where there is one, rungs
    // untouched, and the same in steps as in one go.
    private static void RotaReplaceGenerated()
    {
        int ladders = 0, tried = 0, swaps = 0, hired = 0, unsound = 0, changed = 0, unlike = 0;
        string first = null;
        for (int seed = 1; seed <= 60; seed++)
        {
            int mode = seed % 3, s = seed;
            RotaCase c = RotaHireRandom(s);
            RotaLadderResult l = RotaClimb(c, mode), stepped = RotaClimb(RotaHireRandom(s), mode, true), plain = RotaNoReplace(() => RotaHireRandom(s), mode);
            ladders++;
            tried += l.SwapTried;
            swaps += l.SwapCount;
            hired += l.SwapCount > 0 && l.Rungs[l.Recommended].Kind == RotaRungKind.Hire ? 1 : 0;
            if (!RotaSwapsSound(c, l))
            {
                unsound++;
                first = first ?? "seed " + seed + " unsound: " + RotaSwapText(l);
            }
            if (RotaLadderHash(l) != RotaLadderHash(plain))
            {
                changed++;
                first = first ?? "seed " + seed + " rungs changed";
            }
            if (RotaSwapHash(l) != RotaSwapHash(stepped) || RotaLadderHash(l) != RotaLadderHash(stepped))
            {
                unlike++;
                first = first ?? "seed " + seed + " stepped: " + RotaSwapText(stepped) + " against " + RotaSwapText(l);
            }
        }
        Console.WriteLine("  rota replace, generated: " + ladders + " ladders, " + tried + " stand-in weeks, " + swaps + " swaps, " + hired + " ladder(s) with swaps against a hire rung");
        Check(unsound == 0 && changed == 0, "rota replace: generated shops' swaps are sound and their rungs those without the phase (" + first + ")");
        Check(unlike == 0, "rota replace: a ladder made a step at a time has the swaps of the one made in one go (" + first + ")");
        Check(tried > 0 && swaps > 0 && hired > 0, "rota replace: the generated shops try stand-ins, and find some worth it against the recommended hire rung (" + tried + " tried, " + swaps + " swaps, " + hired + ")");
    }
}
