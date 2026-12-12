using System;
using RealLifeOverhaul.Economy;

// Cleaning as much as the dirt needs (owner 2026-12-12, as for security): each open day the hours a cleaner takes to clean away
// that day's dirt (RotaLadder.DirtNeed, the advisor's count). A week picking its cleaning by what it brings cleans at least
// that much, a rung says what it leaves undone (RotaRung.CleanShort), and a cleaner is advised for it even where the hire
// adds less than a rung must (RotaRung.ForClean). The business's summary and the staff overview say so.
internal static partial class Program
{
    private static void RotaCleanNeedChecks()
    {
        RotaCleanNeedAdvisor();
        RotaCleanNeedHire();
        RotaCleanNeedFloor();
        RotaCleanNeedOwnCleaner();
        RotaCleanNeedNone();
        RotaCleanNeedGenerated();
        RotaCleanNeedSources();
    }

    // The hire checks' till open 9 to 21 with two cleaning stations, its dirt counted as the game reads it: 200 hundredths of
    // a dirtying a customer, 3 thousandths of a cleaner's hour for each. byWorth: the ladder's own dirt model as well.
    private static RotaCase RotaCleanNeedCase(int cleaners, bool byWorth)
    {
        RotaCase c = RotaHireCleanCase(cleaners, 0);
        c.Shop.DirtEvents = 200;
        c.Shop.CleanHours = 3;
        if (!byWorth)
        {
            c.Shop.DirtPerCustomer = c.Shop.CleanPerHour = 0;
        }
        return c;
    }

    private static int RotaCleanNeedWeek(RotaCase c, bool[] open)
    {
        var need = new int[RotaCatalogue.Days];
        c.Maker.DirtNeed(open, need);
        int sum = 0;
        for (int d = 0; d < need.Length; d++)
        {
            sum += need[d];
        }
        return sum;
    }

    // The need is the advisor's own count of cleaning hours, day by day, where no dirt model picks them.
    private static void RotaCleanNeedAdvisor()
    {
        RotaCase c = RotaCleanNeedCase(0, false);
        RotaClimb(c);
        var need = new int[RotaCatalogue.Days];
        c.Maker.DirtNeed(c.Shop.Open, need);
        c.Advisor.Grid(c.Shop, c.Shop.Open, c.Problem);
        int stations = c.Shop.Stations;
        bool same = true;
        for (int d = 0; d < RotaCatalogue.Days; d++)
        {
            int wanted = 0;
            for (int i = d * 24 * stations; i < (d + 1) * 24 * stations; i++)
            {
                wanted += c.Shop.GroupKind[c.Shop.Group[i % stations]] == RotaGroupKind.Cleaning && c.Problem.Value[i] > 0 ? 1 : 0;
            }
            same &= wanted == need[d] && need[d] > 0;
        }
        Check(same, "rota clean need: each day's need is the advisor's own cleaning hours (" + string.Join(",", need) + ")");
    }

    // No cleaner, and cleaning brings nothing the ladder can count: a cleaner is advised all the same, works, and leaves less undone.
    private static void RotaCleanNeedHire()
    {
        RotaCase c = RotaCleanNeedCase(0, false);
        RotaLadderResult l = RotaClimb(c);
        RotaRung best = null, hire = null;
        for (int i = 0; i < l.Count; i++)
        {
            RotaRung r = l.Rungs[i];
            best = r.Kind == RotaRungKind.Best ? r : best;
            hire = hire == null && r.Kind == RotaRungKind.Hire && r.ForClean ? r : hire;
        }
        string text = RotaGapLadderText(l);
        Check(best != null && best.CleanNeed > 0 && best.CleanShort == best.CleanNeed && hire != null && hire.Hire[hire.Hires - 1] == 1
              && hire.HoursOf[hire.Workers - 1] > 0 && hire.Gain < RotaLadder.GainLeast && c.Maker.CleanLeft(hire) < c.Maker.CleanLeft(best)
              && hire.CleanShort < best.CleanShort && l.Recommended >= Array.IndexOf(l.Rungs, hire),
            "rota clean need: with nobody to clean a cleaner is advised though the hire adds too little, works, and leaves less undone ("
            + (best != null ? best.CleanShort + " of " + best.CleanNeed : "-") + "; " + text + ")");
        bool cleanerFirst = l.Count > 2 && l.Rungs[2].Kind == RotaRungKind.Hire && l.Rungs[2].Hire[0] == 1;
        Check(cleanerFirst, "rota clean need: the first hire is the cleaner (" + text + ")");
        bool working = true;
        for (int i = 0; i < l.Count; i++)
        {
            working &= !l.Rungs[i].ForClean || l.Rungs[i].HoursOf[l.Rungs[i].Workers - 1] > 0;
        }
        Check(working, "rota clean need: a hire for cleaning always works");
    }

    // Where cleaning by what it brings would take fewer hours (a customer barely dirties the floor the ladder's model counts),
    // the week still cleans what the dirt needs as the game reads it.
    private static void RotaCleanNeedFloor()
    {
        RotaCase c = RotaCleanNeedCase(1, true), plain = RotaCleanNeedCase(1, true);
        c.Shop.DirtPerCustomer = plain.Shop.DirtPerCustomer = 1;
        c.Problem.Worker[2].Demands = plain.Problem.Worker[2].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 0, 40) };
        plain.Shop.CleanHours = 0;
        RotaLadderResult l = RotaClimb(c), p = RotaClimb(plain);
        RotaRung best = l.Rungs[1], before = p.Rungs[1];
        Check(best.CleanNeed > 0 && best.CleanShort == 0 && best.Sum.CleanHours >= best.CleanNeed && before.Sum.CleanHours < best.CleanNeed && before.CleanNeed == 0,
            "rota clean need: a week picking its cleaning by what it brings cleans what the dirt needs (" + best.Sum.CleanHours + " h for " + best.CleanNeed
            + ", by worth alone " + before.Sum.CleanHours + ")");
    }

    // A cleaner the rota as it is gives no hours: the best week puts them to it, though it costs more than it brings, and
    // nobody is advised for cleaning.
    private static void RotaCleanNeedOwnCleaner()
    {
        RotaCase c = RotaCleanNeedCase(1, false);
        c.Problem.Worker[2].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 0, 40) };
        RotaLadderResult l = RotaClimb(c);
        RotaRung now = l.Rungs[0], best = l.Rungs[1];
        bool forClean = false;
        for (int i = 0; i < l.Count; i++)
        {
            forClean |= l.Rungs[i].ForClean;
        }
        Check(now.CleanShort == now.CleanNeed && now.CleanNeed > 0 && best.CleanShort == 0 && best.HoursOf[2] > 0 && best.Sum.Net < now.Sum.Net && !forClean,
            "rota clean need: a cleaner with no hours is put to the cleaning the dirt needs before what the week comes to, and nobody is hired for it ("
            + now.CleanShort + " of " + now.CleanNeed + " undone now, " + best.CleanShort + " in the best week, " + RotaGapLadderText(l) + ")");
    }

    // A service cleans the business: nothing is needed, nothing undone, no hire for it.
    private static void RotaCleanNeedNone()
    {
        RotaCase c = RotaCleanNeedCase(0, false);
        c.Shop.Cleaned = true;
        RotaLadderResult l = RotaClimb(c);
        bool none = true;
        for (int i = 0; i < l.Count; i++)
        {
            none &= l.Rungs[i].CleanNeed == 0 && l.Rungs[i].CleanShort == 0 && !l.Rungs[i].ForClean;
        }
        Check(none && RotaCleanNeedWeek(c, c.Shop.Open) == 0, "rota clean need: where a service cleans, nothing is needed and no cleaner advised");
    }

    // The hire checks' generated shops with a cleaning group, their dirt read as the game does: every hire for cleaning works,
    // is for the cleaning group, and leaves less undone than the rung before.
    private static void RotaCleanNeedGenerated()
    {
        int shops = 0, hires = 0, bad = 0;
        string first = null;
        for (int seed = 1; seed <= 200; seed++)
        {
            RotaCase c = RotaHireRandom(seed);
            int g = c.Shop.Groups - 1;
            if (c.Shop.GroupKind[g] != RotaGroupKind.Cleaning)
            {
                continue;
            }
            c.Shop.DirtEvents = 200;
            c.Shop.CleanHours = 3;
            RotaLadderResult l = RotaClimb(c);
            shops++;
            for (int i = 1; i < l.Count; i++)
            {
                RotaRung r = l.Rungs[i], before = l.Rungs[i - 1];
                if (!r.ForClean)
                {
                    continue;
                }
                hires++;
                bool ok = r.HoursOf[r.Workers - 1] > 0 && r.Hire[r.Hires - 1] == g && c.Maker.CleanLeft(r) < c.Maker.CleanLeft(before);
                bad += ok ? 0 : 1;
                first = first ?? (ok ? null : "seed " + seed + " rung " + i);
            }
        }
        Console.WriteLine("  rota clean need over " + shops + " generated shops with cleaning: " + hires + " hire(s) for cleaning, " + bad + " wrong");
        Check(shops > 20 && hires > 0 && bad == 0, "rota clean need: over generated shops every hire for cleaning works and leaves less undone" + (first != null ? " (" + first + ")" : string.Empty));
    }

    private static void RotaCleanNeedSources()
    {
        string log = CompanySource("CompanyDirector.RotaLog.cs"), plans = CompanySource("CompanyApp.RotaPlans.cs"), brief = CompanySource("CompanyApp.RotaBrief.cs");
        string steps = CompanySource("RotaLadder.Steps.cs"), clean = CompanySource("RotaLadder.Clean.cs"), week = CompanySource("RotaLadder.Week.cs");
        Check(log.Contains("r.Gain >= RotaLadder.GainLeast || r.ForGuard || r.ForClean") && log.Contains("r.ForClean ? \" for cleaning\""),
            "rota clean need: the self-check line lets a hire for cleaning add too little, and names it");
        Check(plans.Contains("r.ForClean ? \"reallife_rota_plan_clean\"") && MemberText(brief, "private void RotaSummary(").Contains("RotaCleanRow(box, r);")
              && brief.Contains("\"reallife_rota_brief_clean_short\"") && brief.Contains("\"reallife_rota_brief_clean_ok\"") && brief.Contains("\"reallife_rota_brief_clean_hire\""),
            "rota clean need: the plans table says a hire is for cleaning, and the summary what the dirt needs and what is left undone");
        Check(SurveyOrder(MemberText(clean, "private void CleanOne("), "CleanToNeed();", "Array.Copy(_dayClean, _dayPaid, Days);", "CleanLeast(false);")
              && week.Contains("DirtNeed(_open, _needDay);") && SurveyOrder(steps, "Guarding();", "Cleaning();"),
            "rota clean need: the need is laid before the cleaners' least hours and counted as wanted; the hire is judged after the guards'");
    }
}
