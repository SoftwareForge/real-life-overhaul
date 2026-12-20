using System;
using RealLifeOverhaul.Economy;

// Somebody gone leaves holes (owner 2026-12-18, Apex Electronics IC): their shifts stand empty in the rota as it is, which
// keeps everybody else in their hours and so beat every week made afresh. A guard was advised for the empty hours, the one
// hired made an old guard surplus, and letting them go brought the advice back. Now the best week made settles too where
// the week as it is leaves guard hours empty or cleaning undone (RotaLadder.Runner.cs).
internal static partial class Program
{
    private static void RotaHolesChecks()
    {
        RotaHolesGuard();
        RotaHolesClean();
        RotaHolesRoundTrip();
        RotaHolesCost();
    }

    // Tills and `lockers` guard's lockers, open 7 to 24 all week (119 hours): four cashiers and `guards` guards at 100% asking
    // `least` to `most` hours, the one numbered `skip` gone; `fresh` one more taken on lately at `skill`, asking `ask`.
    private static RotaCase RotaHolesShop(int lockers, int guards, int least, int most, int skip, bool fresh = false, int skill = 0, RotaDemand[] ask = null)
    {
        int stations = 1 + lockers, cashiers = 4, workers = cashiers + guards + (fresh ? 1 : 0) - (skip >= 0 ? 1 : 0);
        var c = new RotaCase { Shop = new RotaShop(), Problem = new RotaProblem() };
        RotaShop shop = c.Shop;
        shop.Size(stations, 2);
        shop.GroupKind[0] = RotaGroupKind.Service;
        shop.GroupKind[1] = RotaGroupKind.Support;
        shop.GroupGuard[1] = true;
        shop.Cap[0] = 40;
        shop.StationWage[0] = 1500;
        for (int s = 1; s < stations; s++)
        {
            shop.Group[s] = 1;
            shop.StationWage[s] = 1200;
        }
        shop.Margin = 600;
        shop.Takings = 1200;
        shop.HasCustomers = true;
        for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
        {
            int come = RotaCurve[cell % 24] * 3;
            shop.Wanting[cell] = come;
            shop.Customers[cell] = Math.Min(come, 40);
        }
        RotaOpenHours(c, 0x7F, 7, 24);
        RotaProblem p = c.Problem;
        p.Size(stations, workers);
        int w = 0;
        for (int i = 0; i < cashiers; i++, w++)
        {
            p.Worker[w].Wage = 1500;
            p.Can[w * stations] = 80;
            p.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 0, 40) };
            p.Worker[w].Joined = 300;
        }
        for (int g = 0; g < guards + (fresh ? 1 : 0); g++)
        {
            if (g == skip)
            {
                continue;
            }
            bool late = g == guards;
            p.Worker[w].Wage = 1200;
            for (int s = 1; s < stations; s++)
            {
                p.Can[w * stations + s] = (byte)(late ? skill : 100);
            }
            p.Worker[w].Demands = late ? ask : new[] { RotaAsk(RotaDemandKind.Hours, 2, least, most) };
            p.Worker[w].Fresh = late;
            p.Worker[w].Joined = late ? 0 : 200;
            w++;
        }
        c.Now.Size(stations);
        RotaHireModel.Learn(shop, p);
        return c;
    }

    // The first rung that hires for group 1 (the guards' or the cleaners'); -1 where none does.
    private static int RotaHolesHireAt(RotaLadderResult l)
    {
        for (int i = 1; i < l.Count; i++)
        {
            RotaRung r = l.Rungs[i];
            if (r.Kind == RotaRungKind.Hire && r.Hire[r.Hires - 1] == 1)
            {
                return i;
            }
        }
        return -1;
    }

    // The rota as it is after worker `gone` left: everybody else's shifts as in `plan`, theirs empty.
    private static void RotaHolesNow(RotaCase c, RotaPlan plan, int gone)
    {
        for (int i = 0; i < RotaCatalogue.Cells * c.Shop.Stations; i++)
        {
            short at = plan.At[i];
            c.Now.At[i] = at == gone ? (short)-1 : at > gone ? (short)(at - 1) : at;
        }
    }

    // All the guards man every guard hour; the last one leaves. Their shifts empty, no guard is advised where the guards
    // there are, planned afresh, need none. The ladder as it was advised one (the check fails without the runner).
    private static void RotaHolesGuard()
    {
        int tried = 0, bad = 0, badBefore = 0;
        long steps = 0, stepsBefore = 0;
        string first = string.Empty;
        foreach (int lockers in new[] { 1, 2 })
        foreach (int most in new[] { 40, 50 })
        foreach (int least in new[] { 0, 30, 40 })
        for (int guards = 2; guards <= 7; guards++)
        {
            RotaCase full = RotaHolesShop(lockers, guards, least, most, -1);
            RotaRung best = RotaClimb(full).Rungs[1];
            if (full.Maker.GuardGap(best) > 0)
            {
                continue;
            }
            RotaCase left = RotaHolesShop(lockers, guards, least, most, guards - 1), before = RotaHolesShop(lockers, guards, least, most, guards - 1);
            RotaCase fresh = RotaHolesShop(lockers, guards, least, most, guards - 1);
            RotaHolesNow(left, best.Plan, 4 + guards - 1);
            RotaHolesNow(before, best.Plan, 4 + guards - 1);
            before.Maker.NoRunner = true;
            bool afresh = RotaHolesHireAt(RotaClimb(fresh)) >= 0;
            RotaLadderResult ll = RotaClimb(left), lb = RotaClimb(before);
            int kept = RotaHolesHireAt(ll), was = RotaHolesHireAt(lb);
            steps += ll.Steps;
            stepsBefore += lb.Steps;
            tried++;
            bad += kept >= 0 && !afresh ? 1 : 0;
            badBefore += was >= 0 && !afresh ? 1 : 0;
            first = kept >= 0 && !afresh && first.Length == 0 ? "lockers " + lockers + " most " + most + " least " + least + " guards " + guards : first;
        }
        Console.WriteLine("  rota holes, guards: " + tried + " shops a guard left, " + bad + " advising a guard for the empty shifts the guards there are can fill ("
                          + badBefore + " before); " + steps + " steps (" + stepsBefore + " before)");
        Check(tried > 20 && bad == 0 && badBefore > 0,
            "rota holes: a guard gone leaves shifts the guards there are can fill, and no guard is advised for them, as the ladder before did (" + first + ")");
    }

    // The same for a cleaner gone (the hire checks' shop): no cleaner advised for the cleaning those there are can do.
    private static void RotaHolesClean()
    {
        int tried = 0, bad = 0;
        string first = string.Empty;
        foreach (int dirt in new[] { 3, 12 })
        foreach (bool byWorth in new[] { false, true })
        foreach (int least in new[] { 10, 30, 40 })
        foreach (ulong free in new ulong[] { 0, 0x60, 0x40, 0x07 })
        for (int n = 1; n <= 3; n++)
        {
            RotaCase full = RotaHireTripCase(n + 1, least, byWorth, free, -1, dirt);
            RotaHireModel.Learn(full.Shop, full.Problem);
            RotaRung best = RotaClimb(full).Rungs[1];
            int gone = 2 + n;
            if (best.HoursOf[gone] == 0 || full.Maker.CleanLeft(best) > 0)
            {
                continue;
            }
            RotaCase left = RotaHireTripCase(n, least, byWorth, free, -1, dirt), fresh = RotaHireTripCase(n, least, byWorth, free, -1, dirt);
            RotaHolesNow(left, best.Plan, gone);
            RotaHireModel.Learn(left.Shop, left.Problem);
            RotaHireModel.Learn(fresh.Shop, fresh.Problem);
            tried++;
            bool wrong = RotaHolesHireAt(RotaClimb(left)) >= 0 && RotaHolesHireAt(RotaClimb(fresh)) < 0;
            bad += wrong ? 1 : 0;
            first = wrong && first.Length == 0 ? "dirt " + dirt + " worth " + byWorth + " least " + least + " free " + free.ToString("X") + " n " + n : first;
        }
        Console.WriteLine("  rota holes, cleaners: " + tried + " shops a cleaner left, " + bad + " advising a cleaner for the cleaning those there are can do");
        Check(tried > 20 && bad == 0, "rota holes: a cleaner gone leaves cleaning the cleaners there are can do, and no cleaner is advised for it (" + first + ")");
    }

    // A guard advised for security, taken on as advised: no old guard is named whose going brings the advice back.
    private static void RotaHolesRoundTrip()
    {
        int hired = 0, named = 0, loops = 0;
        string first = string.Empty;
        foreach (int lockers in new[] { 1, 2 })
        foreach (int most in new[] { 40, 50 })
        foreach (int least in new[] { 0, 30, 40 })
        for (int guards = 1; guards <= 7; guards++)
        {
            RotaCase a = RotaHolesShop(lockers, guards, least, most, -1);
            RotaLadderResult la = RotaClimb(a);
            int at = RotaHolesHireAt(la);
            if (at < 0)
            {
                continue;
            }
            hired++;
            RotaRung rung = la.Rungs[at];
            int skill = RotaHireModel.Skill(a.Shop, 1), part = rung.HirePart[rung.Hires - 1];
            RotaDemand[] ask = part > 0 ? new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 0, part) } : RotaHireModel.Asks(a.Shop, 1, null);
            RotaLadderResult lb = RotaClimb(RotaHolesShop(lockers, guards, least, most, -1, true, skill, ask));
            int old = -1;
            for (int i = 0; i < lb.LetCount && old < 0; i++)
            {
                old = lb.Lets[i].Worker >= 4 && lb.Lets[i].Worker < 4 + guards ? lb.Lets[i].Worker - 4 : -1;
            }
            if (old < 0)
            {
                continue;
            }
            named++;
            bool again = RotaHolesHireAt(RotaClimb(RotaHolesShop(lockers, guards, least, most, old, true, skill, ask))) >= 0;
            loops += again ? 1 : 0;
            first = again && first.Length == 0 ? "lockers " + lockers + " most " + most + " least " + least + " guards " + guards + ", old guard " + old : first;
        }
        Console.WriteLine("  rota holes, round trip: " + hired + " shops with a guard advised, " + named + " naming an old guard after the hire, " + loops + " advising one again");
        Check(hired > 20 && loops == 0, "rota holes: a guard taken on as advised makes no old guard surplus whose going brings the advice back (" + first + ")");
    }

    // What settling the best week made costs where the guards can never man every hour: the best week written, the rota as it
    // is then keeps guard hours empty at every reading, and the best week made settles each time.
    private static void RotaHolesCost()
    {
        long steps = 0, stepsBefore = 0;
        int shops = 0, same = 0;
        foreach (int lockers in new[] { 1, 2 })
        foreach (int most in new[] { 40, 50 })
        foreach (int least in new[] { 0, 30, 40 })
        for (int guards = 1; guards <= 3; guards++)
        {
            RotaCase c = RotaHolesShop(lockers, guards, least, most, -1);
            RotaRung best = RotaClimb(c).Rungs[1];
            Array.Copy(best.Plan.At, c.Now.At, RotaCatalogue.Cells * c.Shop.Stations);
            RotaLadderResult l = RotaClimb(c);
            int recommended = l.Recommended, hires = l.Rungs[l.Recommended].Hires;
            steps += l.Steps;
            c.Maker.NoRunner = true;
            l = RotaClimb(c);
            stepsBefore += l.Steps;
            same += l.Recommended == recommended && l.Rungs[l.Recommended].Hires == hires ? 1 : 0;
            shops++;
        }
        Console.WriteLine("  rota holes, cost over " + shops + " shops too few guards for every hour, the best week written: " + steps + " steps (" + stepsBefore + " before), "
                          + same + " with the same advice");
        Check(same == shops && steps <= stepsBefore * 125 / 100,
            "rota holes: where the guards can never man every hour, settling the best week made changes no advice and costs at most a quarter more");
    }
}
