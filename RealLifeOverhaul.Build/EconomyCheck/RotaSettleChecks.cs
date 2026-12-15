using System;
using RealLifeOverhaul.Economy;

// The rota planner settled (RotaLadder.Settle.cs, RotaLadder.DirtFrom.cs, RotaQueue.SliceMs): a business comes out the same
// whatever the director's shared solver, advisor and ladder worked out before it; the best week with the people there are,
// written and worked out again, finds nothing better (a player applied three "better" plans in a row, 2026-12-15); a cleaning
// move judged from its first hour gives what the whole week gives; and a job the player waits for takes more of a frame.
internal static partial class Program
{
    private static readonly RotaSolver SettleSolver = new RotaSolver();
    private static readonly RotaAdvisor SettleAdvisor = new RotaAdvisor();
    private static readonly RotaLadder SettleMaker = new RotaLadder();
    private static readonly RotaOutlook SettleOutlook = new RotaOutlook();
    private static readonly RotaLadderResult SettleInto = new RotaLadderResult();

    private static void RotaSettleChecks()
    {
        RotaSettleShared();
        RotaSettleApplied(false);
        RotaSettleApplied(true);
        RotaSettleDirtFrom();
        RotaSettleSlices();
    }

    // As the director's jobs do it: the advice a step at a time, the rating, the ladder a step at a time, on shared objects.
    private static long RotaClimbShared(RotaCase c, int stopAfter = -1)
    {
        SettleAdvisor.Begin(c.Shop, c.Problem, SettleSolver, c.Now.At, c.Barred, SettleOutlook);
        while (!SettleAdvisor.Step(3))
        {
        }
        SettleAdvisor.Grid(c.Shop, c.Shop.Open, c.Problem);
        SettleSolver.Rate(c.Problem, c.Now);
        SettleMaker.Begin(c.Shop, c.Problem, SettleSolver, SettleAdvisor, SettleOutlook, c.Now, c.Barred, RotaMode.Auto, SettleInto);
        for (int k = 0; !SettleMaker.Step(stopAfter < 0 ? 3 : 1) && k != stopAfter; k++)
        {
        }
        return RotaLadderHash(SettleInto);
    }

    private static void RotaSettleShared()
    {
        const int Cases = 120;
        int differ = 0, again = 0, cut = 0;
        string first = null;
        for (int seed = 1; seed <= Cases; seed++)
        {
            long fresh = RotaLadderHash(RotaClimb(RotaGenCase(seed)));
            long shared = RotaClimbShared(RotaGenCase(seed));
            differ += shared != fresh ? 1 : 0;
            again += RotaClimbShared(RotaGenCase(seed)) != shared || RotaClimbShared(RotaGenCase(seed)) != shared ? 1 : 0;
            for (int stop = 1; stop <= 40; stop += 13)
            {
                RotaClimbShared(RotaGenCase(seed + 1000), stop);   // a job cut off in the middle: a click goes before a survey under way
                cut += RotaClimbShared(RotaGenCase(seed)) != fresh ? 1 : 0;
            }
            first = first ?? (shared != fresh || cut > 0 ? "seed " + seed : null);
        }
        Check(differ == 0 && again == 0 && cut == 0, "rota settle: over " + Cases + " generated businesses one comes out the same on the director's shared solver, advisor and ladder"
              + " as on fresh ones, two and three times in a row, and after a job cut off in the middle (" + differ + ", " + again + ", " + cut + ", first " + (first ?? "-") + ")");
    }

    // The best week written (its hours and rota made the week as it is) and the business worked out again, up to three times.
    private static void RotaSettleApplied(bool dirt)
    {
        int tried = 0, again = 0;
        string first = null;
        for (int seed = 1; seed <= (dirt ? 400 : 800); seed++)
        {
            RotaCase c = RotaSettleCase(seed, dirt);
            if (c == null)
            {
                continue;
            }
            RotaLadderResult l = RotaClimb(c);
            if (!c.Outlook.Advised || l.Count < 2 || !RotaLadder.Writable(l.Rungs[1]))
            {
                continue;
            }
            tried++;
            for (int round = 0; round < 3; round++)
            {
                Array.Copy(l.Rungs[1].Open, c.Shop.Open, RotaCatalogue.Cells);
                Array.Copy(l.Rungs[1].Plan.At, c.Now.At, RotaCatalogue.Cells * c.Shop.Stations);
                l = RotaClimb(c);
                if (l.Count >= 2 && RotaLadder.Writable(l.Rungs[1]))
                {
                    again++;
                    first = first ?? "seed " + seed + " round " + round + " gain " + l.Rungs[1].Gain;
                    break;
                }
            }
        }
        Console.WriteLine("  rota settle, applied" + (dirt ? " with the floor known" : string.Empty) + ": " + tried + " businesses with a better week, " + again + " find a better one after it");
        Check(tried >= (dirt ? 20 : 300) && again == 0, "rota settle: the best week with the people there are, written and worked out again, finds no better one"
              + (dirt ? " where the floor is known spot by spot" : string.Empty) + " (" + again + " of " + tried + ", first " + (first ?? "-") + ")");
    }

    // The generated businesses; with dirt, those with a cleaning group and their floor known spot by spot, the others none.
    private static RotaCase RotaSettleCase(int seed, bool dirt)
    {
        if (!dirt)
        {
            return RotaGenCase(seed);
        }
        RotaCase c = RotaHireRandom(seed);
        if (c.Shop.GroupKind[c.Shop.Groups - 1] != RotaGroupKind.Cleaning)
        {
            return null;
        }
        RotaDirtFloor(c.Shop, 0.5f + seed % 4 * 0.25f);
        c.Shop.Content = 70;
        c.Shop.CleanNow = 80;
        return c;
    }

    // A move's hours changed: the week run from the move's first hour on the hours kept is the whole week run again.
    private static void RotaSettleDirtFrom()
    {
        var random = new Random(23);
        int bad = 0, early = 0;
        var served = new int[RotaCatalogue.Cells];
        var power = new int[RotaCatalogue.Cells];
        var whole = new int[RotaCatalogue.Cells];
        var before = new int[RotaCatalogue.Cells];
        var part = new int[RotaCatalogue.Cells];
        var states = new int[RotaCatalogue.Cells * RotaDirt.KindsMost];
        var kept = new int[RotaDirt.KindsMost];
        for (int t = 0; t < 300; t++)
        {
            var spots = new float[60];
            for (int i = 0; i < spots.Length; i++)
            {
                spots[i] = random.Next(3) == 0 ? 0f : (float)random.NextDouble() * 2f;
            }
            var dirt = new RotaDirt();
            dirt.Read(spots, spots.Length, 1 + random.Next(2));
            for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
            {
                served[cell] = cell % 24 >= 7 && cell % 24 < 22 ? random.Next(40) : 0;
                power[cell] = random.Next(4) == 0 ? 20000 + random.Next(60000) : 0;
            }
            dirt.Settle(served, power);
            dirt.Keep(kept);
            dirt.Week(served, power, before, states);
            int last = random.Next(RotaCatalogue.Cells), from = Math.Max(last - random.Next(4), last / 24 * 24);
            for (int cell = from; cell <= last; cell++)
            {
                power[cell] += 30000;
            }
            int same = dirt.WeekFrom(from, last, served, power, part, states);
            dirt.PutBack(kept);
            dirt.Week(served, power, whole);
            for (int cell = from; cell < RotaCatalogue.Cells; cell++)
            {
                // Before the hour it ends on, as the whole week run again; from there on, as the week kept, which the whole week is too.
                bad += (cell < same ? part[cell] : before[cell]) != whole[cell] ? 1 : 0;
            }
            early += same < RotaCatalogue.Cells ? 1 : 0;
        }
        Console.WriteLine("  rota settle, dirt from an hour: " + bad + " hours wrong, " + early + " of 300 weeks ended early");
        Check(bad == 0 && early > 0, "rota settle: a cleaning move judged from its first hour gives the hours the whole week gives, and ends early where the floor is again as kept ("
              + bad + " wrong, " + early + " of 300 ended early)");
    }

    private static void RotaSettleSlices()
    {
        Check(RotaQueue.SliceMs(RotaQueue.Show) == RotaQueue.WaitedSliceMs && RotaQueue.SliceMs(RotaQueue.Fill) == RotaQueue.WaitedSliceMs
              && RotaQueue.SliceMs(RotaQueue.FillHours) == RotaQueue.WaitedSliceMs && RotaQueue.SliceMs(RotaQueue.Survey) == RotaQueue.BackgroundSliceMs
              && RotaQueue.SliceMs(RotaQueue.Manager) == RotaQueue.BackgroundSliceMs && RotaQueue.SliceMs(RotaQueue.Tell) == RotaQueue.BackgroundSliceMs
              && RotaQueue.WaitedSliceMs > RotaQueue.BackgroundSliceMs && RotaQueue.WaitedSliceMs <= 10.0,
            "rota settle: a job the player waits for on the planner page takes up to " + RotaQueue.WaitedSliceMs + " ms of a frame, the overview's and a manager's " + RotaQueue.BackgroundSliceMs);
        string jobs = CompanySource("CompanyDirector.RotaJobs.cs");
        Check(InOrder(CompanyMethod(jobs, "private bool RotaSlice()"), "_rotaSliceMs = RotaQueue.SliceMs(job.Kind);", "while (!done && _rotaClock.Elapsed.TotalMilliseconds < _rotaSliceMs);"),
            "rota settle: each frame's share is the running job's own");
    }
}
