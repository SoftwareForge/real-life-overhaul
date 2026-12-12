using System;
using RealLifeOverhaul.Economy;

// Security every open hour (owner 2026-12-12): a guard's station (a security locker, RotaShop.GroupGuard) is valued right
// after the smallest selling crew, and where the guards' hours leave some of it empty a guard is advised even when the hire
// adds less than a rung must (RotaRung.ForGuard). A support station that is not a guard's keeps the ladder it had.
internal static partial class Program
{
    private static void RotaGuardChecks()
    {
        RotaGuardValues();
        RotaGuardHire();
        RotaGuardGenerated();
        RotaGuardSources();
    }

    // A till and a guard's locker, open 8 to 20 all week (84 hours): three cashiers and one guard, each up to 40 hours.
    private static RotaCase RotaGuardShop(bool guard)
    {
        var c = new RotaCase { Shop = new RotaShop(), Problem = new RotaProblem() };
        RotaShop shop = c.Shop;
        shop.Size(2, 2);
        shop.GroupKind[0] = RotaGroupKind.Service;
        shop.GroupKind[1] = RotaGroupKind.Support;
        shop.GroupGuard[1] = guard;
        shop.Group[0] = 0;
        shop.Group[1] = 1;
        shop.Cap[0] = 20;
        shop.StationWage[0] = 1500;
        shop.StationWage[1] = 1200;
        shop.Margin = 600;
        shop.Takings = 1200;
        shop.HasCustomers = true;
        for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
        {
            int come = RotaCurve[cell % 24] * 2;
            shop.Wanting[cell] = come;
            shop.Customers[cell] = Math.Min(come, 20);
        }
        RotaOpenHours(c, 0x7F, 8, 20);
        RotaProblem p = c.Problem;
        p.Size(2, 4);
        p.Kind[0] = p.Kind[1] = RotaKind.Work;
        for (int w = 0; w < 4; w++)
        {
            p.Worker[w].Wage = w < 3 ? 1500 : 1200;
            p.Can[w * 2 + (w < 3 ? 0 : 1)] = 80;
            p.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 0, 40) };
        }
        c.Now.Size(2);
        return c;
    }

    private static void RotaGuardValues()
    {
        RotaCase c = RotaGuardShop(true);
        c.Advisor.Grid(c.Shop, c.Shop.Open, c.Problem);
        int noon = 12, till = c.Problem.Value[noon * 2], locker = c.Problem.Value[noon * 2 + 1];
        Check(locker == Math.Max(RotaCatalogue.ValueSupport + 1, till - 1) && locker > RotaCatalogue.ValueSupport && locker < till,
            "rota guard: a guard's station is worth just under the smallest selling crew, above any other support station (till " + till + ", locker " + locker + ")");
        RotaCase plain = RotaGuardShop(false);
        plain.Advisor.Grid(plain.Shop, plain.Shop.Open, plain.Problem);
        Check(plain.Problem.Value[noon * 2 + 1] == RotaCatalogue.ValueSupport && plain.Problem.Value[noon * 2] == till,
            "rota guard: a support station that is not a guard's stays at the least worth, the till as it was");
        Check(c.Problem.Value[3 * 2 + 1] == 0, "rota guard: no guard is wanted while the shop is shut");
    }

    private static void RotaGuardHire()
    {
        RotaCase c = RotaGuardShop(true);
        RotaLadderResult l = RotaClimb(c);
        RotaRung best = null, hire = null;
        for (int i = 0; i < l.Count; i++)
        {
            RotaRung r = l.Rungs[i];
            best = r.Kind == RotaRungKind.Best ? r : best;
            hire = hire == null && r.Kind == RotaRungKind.Hire && r.ForGuard ? r : hire;
        }
        bool forGuard = hire != null && hire.Hire[hire.Hires - 1] == 1;
        Check(best != null && best.Uncovered.Length > 1 && best.Uncovered[1] > 0 && forGuard && hire.Uncovered[1] < best.Uncovered[1]
              && c.Maker.GuardGap(hire) < c.Maker.GuardGap(best) && hire.HoursOf[hire.Workers - 1] > 0 && l.Recommended >= Array.IndexOf(l.Rungs, hire),
            "rota guard: one guard for 84 open hours leaves the locker empty, and a second guard is advised though it adds too little ("
            + (best != null && best.Uncovered.Length > 1 ? best.Uncovered[1] : -1) + " hours empty, ladder of " + l.Count + ")");

        RotaCase plain = RotaGuardShop(false);
        RotaLadderResult p = RotaClimb(plain);
        bool guardHire = false;
        for (int i = 0; i < p.Count; i++)
        {
            RotaRung r = p.Rungs[i];
            guardHire |= r.ForGuard;
            for (int k = 0; r.Kind == RotaRungKind.Hire && k < r.Hires; k++)
            {
                guardHire |= r.Hire[k] == 1;
            }
        }
        Check(!guardHire, "rota guard: a support station that is not a guard's is not hired for unless it pays, as before");

        // Every advised rung that hires for security gives the person to hire hours: one for whom the guard hours are only
        // filled by the longer opening hours of the hire rung is not advised (Threads III, 2026-12-12: "1 Security Guard for 0 h").
        bool working = true;
        for (int i = 0; i < l.Count; i++)
        {
            RotaRung r = l.Rungs[i];
            working &= !r.ForGuard || r.HoursOf[r.Workers - 1] > 0;
        }
        Check(working, "rota guard: a hire for security always works some of the guard hours left empty");
        string log = CompanySource("CompanyDirector.RotaLog.cs");
        Check(log.Contains("r.Gain >= RotaLadder.GainLeast || r.ForGuard") && log.Contains("(r.ForGuard ? \" for security\" : string.Empty)"),
            "rota guard: the self-check line lets a hire for security add too little, and names it");
    }

    // The hire checks' generated shops with their support group made a guard's: every hire for security works, leaves fewer
    // guard hours empty than the rung before, and no rung is advised for it while the guard hours are all manned.
    private static void RotaGuardGenerated()
    {
        int shops = 0, hires = 0, bad = 0;
        string first = null;
        for (int seed = 1; seed <= 200; seed++)
        {
            RotaCase c = RotaHireRandom(seed);
            if (c.Shop.Groups < 2 || c.Shop.GroupKind[1] != RotaGroupKind.Support)
            {
                continue;
            }
            c.Shop.GroupGuard[1] = true;
            RotaLadderResult l = RotaClimb(c);
            shops++;
            for (int i = 1; i < l.Count; i++)
            {
                RotaRung r = l.Rungs[i], before = l.Rungs[i - 1];
                if (!r.ForGuard)
                {
                    continue;
                }
                hires++;
                bool ok = r.HoursOf[r.Workers - 1] > 0 && r.Hire[r.Hires - 1] == 1 && c.Maker.GuardGap(r) < c.Maker.GuardGap(before) && before.Uncovered[1] > 0;
                bad += ok ? 0 : 1;
                first = first ?? (ok ? null : "seed " + seed + " rung " + i);
            }
        }
        Console.WriteLine("  rota guard over " + shops + " generated shops with a guard's station: " + hires + " hire(s) for security, " + bad + " wrong");
        Check(shops > 20 && bad == 0, "rota guard: over generated shops every hire for security works and leaves fewer guard hours empty" + (first != null ? " (" + first + ")" : string.Empty));
    }

    private static void RotaGuardSources()
    {
        string read = CompanySource("RotaGame.Read.cs"), deep = CompanySource("RotaGame.Deep.cs");
        string plans = CompanySource("CompanyApp.RotaPlans.cs"), week = CompanySource("CompanyApp.RotaWeek.cs");
        Check(read.Contains("shop.GroupGuard[GroupOf[s]] |= GroupKinds[GroupOf[s]] == RotaGroupKind.Support") && read.Contains("sheet.StationSkill[s] == GuardSkill")
              && deep.Contains("private const string GuardSkill = \"ba:skill_securityguard\";"),
            "rota guard: a support station is a guard's where its profession in the business is the security guard's");
        Check(plans.Contains("r.ForGuard ? \"reallife_rota_plan_guard\"") && week.Contains("RotaGuardLines(box, sheet, r);")
              && week.Contains("\"reallife_rota_sum_guard_hire\"") && week.Contains("\"reallife_rota_sum_guard_gap\""),
            "rota guard: the plans table and the plan's page say a hire is for security, and how many hours its stations stand empty");
    }
}
