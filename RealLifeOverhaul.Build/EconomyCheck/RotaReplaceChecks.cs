using System;
using RealLifeOverhaul.Economy;

// The ladder's Replace phase (Scripts/Economy/Company/RotaLadder.Replace.cs): for a few people whose own wishes cost the
// business, the week without them and with one wish-free stand-in of their group, against the recommended hire rung or else
// the best week. GM Foods IV as it is gets none: at its hire rung nobody's wishes cost anything. A till person whose days
// cannot hold their least hours makes way for a cashier. A shop with no wishes, or with only fixed people, gets none and the
// very ladder it had; nothing below the hire threshold; the same in steps as in one go. The cases: RotaReplaceCaseChecks.cs.
internal static partial class Program
{
    private static void RotaReplaceChecks()
    {
        RotaReplaceSupermarket();
        RotaReplaceLeft();
        RotaReplaceNoWishes();
        RotaReplaceFixed();
        RotaReplaceEdge();
        RotaReplaceGenerated();
        RotaReplaceCaseChecks();
    }

    private static string RotaSwapText(RotaLadderResult l)
    {
        string text = l.SwapCount + " swap(s) of " + l.SwapTried + " tried";
        for (int i = 0; i < l.SwapCount; i++)
        {
            RotaSwap s = l.Swaps[i];
            text += "; worker " + s.Worker + " group " + s.Group + " gain " + RotaMoneyText(s.Gain) + " need " + RotaMoneyText(s.Need) + " base " + RotaMoneyText(s.BaseNet)
                    + ", stand-in " + s.StandInHours + " h for " + s.BaseHours + " h";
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
            hash = RotaLedger.Mix(hash, s.StandInHours * 1000 + s.BaseHours);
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

    // Somebody whose wishes cost in a week: unmet ones, or fewer hours than their least.
    private static bool RotaCosts(RotaProblem p, RotaRung b, int w)
    {
        RotaFit.Range(p.Worker[w], out int least, out _);
        return b.DemandCost[w] > 0 || b.HoursOf[w] < least;
    }

    // Every swap at least its need (a hire's), against the baseline, the best gain first, never a fixed person, its hours
    // as the weeks have them; at most ReplaceMost tried, each with a cost.
    private static bool RotaSwapsSound(RotaCase c, RotaLadderResult l)
    {
        bool ok = l.SwapTried <= RotaLadder.ReplaceMost && l.SwapCount <= l.SwapTried;
        RotaRung b = RotaSwapBase(l);
        for (int i = 0; i < l.SwapCount; i++)
        {
            RotaSwap s = l.Swaps[i];
            ok &= s.Gain >= s.Need && s.BaseNet == b.Sum.Net && s.Need >= Math.Max(RotaLadder.GainLeast, s.BaseNet * RotaLadder.ShareLeast / 100);
            ok &= i == 0 || l.Swaps[i - 1].Gain >= s.Gain;
            ok &= s.Worker < c.Problem.Workers && RotaFitted(c.Problem, s.Worker);
            ok &= s.BaseHours == b.HoursOf[s.Worker] && s.StandInHours >= 0 && s.StandInHours <= RotaCatalogue.FullWeek;
        }
        for (int i = 0; i < l.SwapTried; i++)
        {
            ok &= RotaCosts(c.Problem, b, c.Maker.ReplaceTried(i));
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

    // GM Foods IV as the owner's game has it: at the hire rung everybody works inside their range and no wish goes unmet,
    // so nobody's wishes cost and no stand-in week is made at all.
    private static void RotaReplaceSupermarket()
    {
        RotaCase c = RotaGapSupermarketCase();
        RotaLadderResult l = RotaClimb(c);
        RotaLadderResult plain = RotaNoReplace(RotaGapSupermarketCase);
        RotaRung rec = l.Rungs[l.Recommended];
        Console.WriteLine("  rota replace, GM Foods IV: " + RotaSwapText(l) + "; against rung " + l.Recommended + " (" + (rec.Kind == RotaRungKind.Hire ? "hire " + rec.Hires : "best") + ", "
                          + rec.Sum.Manned + "/" + rec.Sum.Hours + " h manned, net " + RotaMoneyText(rec.Sum.Net) + "), " + l.Steps + " steps against " + plain.Steps + " without");
        bool costs = false;
        for (int w = 0; w < c.Problem.Workers; w++)
        {
            costs |= RotaCosts(c.Problem, rec, w);
        }
        Check(rec.Kind == RotaRungKind.Hire && rec.Hires == 2 && !costs && l.SwapCount == 0 && l.SwapTried == 0,
            "rota replace: GM Foods IV with two cashiers advised, where nobody's wishes cost anything, tries no stand-in (" + RotaSwapText(l) + ")");
        Check(RotaLadderHash(l) == RotaLadderHash(plain) && l.Steps == plain.Steps,
            "rota replace: so its ladder is the very one it had, step for step (" + l.Steps + " against " + plain.Steps + ")");
    }

    // GM Foods IV where no hire is advised (the head count alone) and the Monday and Tuesday till person asks for 30 to 40
    // hours, which their mornings cannot hold: left without hours, they make way for a cashier.
    private static RotaCase RotaReplaceLeftCase()
    {
        RotaCase c = RotaGapSupermarketCase();
        c.Maker.HeadCountOnly = true;
        RotaDemand[] asked = c.Problem.Worker[0].Demands;
        c.Problem.Worker[0].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 30, 40), asked[1], asked[2] };
        return c;
    }

    private static void RotaReplaceLeft()
    {
        RotaCase c = RotaReplaceLeftCase();
        RotaLadderResult l = RotaClimb(c), plain = RotaNoReplace(RotaReplaceLeftCase);
        string text = RotaSwapText(l);
        RotaRung best = l.Rungs[1];
        Console.WriteLine("  rota replace, GM Foods IV with a till person left out: " + text + "; against the best week (source " + best.Source + ", " + best.Sum.Manned + "/"
                          + best.Sum.Hours + " h manned, net " + RotaMoneyText(best.Sum.Net) + "), " + l.Steps + " steps against " + plain.Steps + " without");
        Check(l.Rungs[l.Recommended].Kind != RotaRungKind.Hire && l.SwapCount == 1 && l.Swaps[0].Worker == 0 && l.Swaps[0].Group == 0 && l.Swaps[0].Gain >= l.Swaps[0].Need
              && l.Swaps[0].BaseNet == best.Sum.Net && l.Swaps[0].Need == Math.Max(RotaLadder.GainLeast, best.Sum.Net * RotaLadder.ShareLeast / 100),
            "rota replace: a till person whose days cannot hold their least hours is told to make way for a cashier, against the best week (" + text + ")");
        Check(l.SwapCount == 1 && l.Swaps[0].BaseHours == 0 && l.Swaps[0].StandInHours == RotaCatalogue.FullWeek,
            "rota replace: the swap keeps the hours: none for them in the best week, a full week for the cashier in their place (" + text + ")");
        Check(RotaSwapsSound(c, l) && RotaLadderHash(l) == RotaLadderHash(plain) && l.Steps > plain.Steps,
            "rota replace: it is sound, and the phase changes no rung, only adds its steps (" + l.Steps + " against " + plain.Steps + ")");
        RotaLadderResult stepped = RotaClimb(RotaReplaceLeftCase(), RotaMode.Auto, true);
        Check(RotaSwapHash(stepped) == RotaSwapHash(l), "rota replace: the swap is the same made a step at a time (" + RotaSwapText(stepped) + ")");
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
        Func<RotaCase> make = () =>
        {
            RotaCase k = RotaReplaceLeftCase();
            Array.Clear(k.Problem.Can, 0, k.Problem.Stations);
            return k;
        };
        RotaCase c = make();
        RotaLadderResult f = RotaClimb(c);
        bool never = true;
        for (int i = 0; i < f.SwapTried; i++)
        {
            never &= c.Maker.ReplaceTried(i) != 0;
        }
        Check(never && RotaSwapsSound(c, f), "rota replace: the till person left out, made somebody the planner leaves alone, is never tried (" + RotaSwapText(f) + ")");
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
        RotaLadderResult l = RotaClimb(RotaReplaceLeftCase());
        if (l.SwapCount == 0)
        {
            Check(false, "rota replace: the threshold edge needs the left-out till person's swap");
            return;
        }
        RotaSwap top = l.Swaps[0];
        RotaCase at = RotaReplaceLeftCase(), over = RotaReplaceLeftCase();
        at.Maker.ReplaceNeedLeast = top.Gain;
        over.Maker.ReplaceNeedLeast = top.Gain + 1;
        RotaLadderResult la = RotaClimb(at), lo = RotaClimb(over);
        Check(la.SwapCount == 1 && la.Swaps[0].Worker == top.Worker && la.Swaps[0].Gain == top.Gain && la.Swaps[0].Need == top.Gain,
            "rota replace: a swap worth just its need is told (" + RotaSwapText(la) + ")");
        Check(lo.SwapCount == 0 && lo.SwapTried == l.SwapTried && over.Maker.ReplaceGain(0) == top.Gain,
            "rota replace: a swap a hundredth short of its need is not, though tried (" + RotaSwapText(lo) + ")");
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
