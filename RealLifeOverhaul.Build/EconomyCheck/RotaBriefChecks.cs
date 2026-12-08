using System;
using System.Collections.Generic;
using RealLifeOverhaul.Economy;

// The Rota page's summary of a plan (RotaBrief: Missing, Not needed, No hours, Plan), the short cells of the people rows, a person picked
// and Back, and the link to the person (the game's MyEmployees, else the mod's Staff page). The game-free part is run; the
// app's side (CompanyApp.Rota*.cs) is read as source, each rule with a variant that breaks it.
internal static partial class Program
{
    private static void RotaBriefChecks()
    {
        RotaBriefDoes();
        RotaBriefMissing();
        RotaBriefUnneeded();
        RotaBriefRange();
        RotaBriefDays();
        RotaBriefPicks();
        RotaBriefGenerated();
        RotaBriefSources();
        RotaBriefLocales();
    }

    private static RotaRung BriefRung(int kind, int source = 1, int workers = 3)
    {
        var r = new RotaRung { Kind = kind, Source = source };
        BriefSize(r, workers);
        r.Staff = workers;
        return r;
    }

    private static void BriefSize(RotaRung r, int workers)
    {
        r.HoursOf = new int[workers];
        r.DemandCost = new long[workers];
        r.QuitHours = new int[workers];
        r.Workers = workers;
    }

    private static void RotaBriefDoes()
    {
        Check(RotaBrief.Does(BriefRung(RotaRungKind.AsItIs, 0), 3) == RotaBrief.DoNow, "rota brief: the week as it is is the rota you have");
        Check(RotaBrief.Does(BriefRung(RotaRungKind.Best, 0), 3) == RotaBrief.DoSame, "rota brief: a best week no better than the one you have says so");
        Check(RotaBrief.Does(BriefRung(RotaRungKind.Best, 1), 3) == RotaBrief.DoFill, "rota brief: a new rota for the hours kept is what Fill the rota writes");
        RotaRung hours = BriefRung(RotaRungKind.Best, 3);
        Check(RotaBrief.Does(hours, 3) == RotaBrief.DoUse, "rota brief: a plan without changed hours is written by Use this plan");
        hours.Changes.Add(new RotaChange { Day = 0, From = 8, To = 9, Why = RotaWhy.Opened });
        Check(RotaBrief.Does(hours, 3) == RotaBrief.DoUseHours, "rota brief: a plan with other hours says Use this plan changes them");
        RotaRung hire = BriefRung(RotaRungKind.Hire, 3, 4);
        hire.Hires = 1;
        Check(RotaBrief.Does(hire, 3) == RotaBrief.DoHire, "rota brief: a hire's plan is written by no button before the hire");
        RotaRung outside = BriefRung(RotaRungKind.Best, 2);
        outside.Out = 1;
        RotaRung fillOutside = BriefRung(RotaRungKind.Best, 1);
        fillOutside.Out = 1;
        Check(RotaBrief.Does(fillOutside, 3) == RotaBrief.DoFill && RotaBrief.Does(BriefRung(RotaRungKind.Best, 1), 4) == RotaBrief.DoFill,
            "rota brief: the rota Fill writes says so even with somebody outside their hours (Fill asks first, then writes it)");
        Check(RotaBrief.Does(outside, 3) == RotaBrief.DoNone && RotaBrief.Does(BriefRung(RotaRungKind.Best, 2), 4) == RotaBrief.DoNone && RotaBrief.Does(null, 3) == RotaBrief.DoNone,
            "rota brief: a plan no button can write (outside somebody's hours, other staff, none) says so");
    }

    private static void RotaBriefMissing()
    {
        var into = new List<RotaShortage>();
        RotaRung hire = BriefRung(RotaRungKind.Hire, 3, 6);
        hire.Hires = 3;
        hire.Hire[0] = 0;
        hire.Hire[1] = 0;
        hire.Hire[2] = 2;
        hire.HoursOf[3] = 30;
        hire.HoursOf[4] = 20;
        hire.HoursOf[5] = 10;
        hire.Uncovered = new[] { 0, 6, 0 };
        int open = RotaBrief.Missing(hire, 3, 3, into);
        Check(open == 0 && into.Count == 2 && into[0].Group == 0 && into[0].Hires == 2 && into[0].HireHours == 50
              && into[1].Group == 2 && into[1].Hires == 1 && into[1].HireHours == 10,
            "rota brief: a hire's plan names each hire's job with their hours, and not the paying hours nobody covers (group 1's 6)");
        RotaRung now = BriefRung(RotaRungKind.AsItIs, 0);
        now.Plan.WantedHours = 50;
        now.Plan.CoveredHours = 44;
        now.Uncovered = new[] { 9, 9, 9 };
        Check(RotaBrief.Missing(now, 3, 3, into) == 6 && into.Count == 0, "rota brief: the week as it is says its uncovered hours in sum");
        // Two till groups and a cleaning group: the two tills are one Cashier line, counts and hours summed.
        string[] jobs = { "Cashier", "Cleaner", "Cashier" };
        RotaBrief.Missing(hire, 3, 3, into);
        RotaBrief.MergeByName(into, g => jobs[g]);
        Check(into.Count == 1 && into[0].Group == 0 && into[0].Hires == 3 && into[0].HireHours == 60,
            "rota brief: Missing names a profession once where two groups share it, as the list's Hire counts by role");
        var none = new List<RotaShortage>();
        RotaBrief.MergeByName(none, g => jobs[g]);
        Check(none.Count == 0, "rota brief: merging nothing is nothing");
        RotaRung best = BriefRung(RotaRungKind.Best, 1);
        Check(RotaBrief.Missing(best, 3, 3, into) == 0 && into.Count == 0 && RotaBrief.Missing(null, 3, 3, into) == 0, "rota brief: nothing missing is Nobody, never a fault");
        // The owner's Boozeshack II: the advised best week, 100 paying station hours nobody covers, no hire rung worth it.
        best.Uncovered = new[] { 100, 0, 0 };
        Check(RotaBrief.Missing(best, 3, 3, into) == 0 && into.Count == 0 && RotaBrief.FirstRow(best) == RotaBrief.FirstNobody,
            "rota brief: the best week with 100 uncovered paying hours says Nobody, not hours nobody covers");
        RotaBriefFirstRow();
    }

    // The first row by rung kind, and the note where hiring pays more than the best week.
    private static void RotaBriefFirstRow()
    {
        var into = new List<RotaShortage>();
        RotaRung now = BriefRung(RotaRungKind.AsItIs, 0);
        now.Plan.WantedHours = 150;
        now.Plan.CoveredHours = 50;
        now.Uncovered = new[] { 100, 0, 0 };
        Check(RotaBrief.FirstRow(now) == RotaBrief.FirstMissing && RotaBrief.Missing(now, 3, 3, into) == 100 && into.Count == 0,
            "rota brief: the week as it is keeps Missing with its hours in sum (warning)");
        RotaRung hire = BriefRung(RotaRungKind.Hire, 3, 4);
        hire.Hires = 1;
        hire.Hire[0] = 0;
        hire.HoursOf[3] = 32;
        hire.Uncovered = new[] { 40, 0, 0 };
        Check(RotaBrief.FirstRow(hire) == RotaBrief.FirstHire && RotaBrief.Hiring(hire) && RotaBrief.Missing(hire, 3, 3, into) == 0
              && into.Count == 1 && into[0].Hires == 1 && into[0].HireHours == 32,
            "rota brief: a hire rung reads To hire, its hires by job with hours, no uncovered paying hours");
        Check(!RotaBrief.Hiring(null) && RotaBrief.FirstRow(null) == RotaBrief.FirstNobody && !RotaBrief.Hiring(BriefRung(RotaRungKind.Best)),
            "rota brief: no rung and the best week are not hiring");
        // Ladder: as it is, best, two hire rungs; the note names the one worth most, only if it beats the best week.
        RotaLadderResult l = SurveyLadder(2, RotaEnd.TooLittle, 0, 1);
        l.Rungs[0].Sum.Net = 100;
        l.Rungs[1].Sum.Net = 500;
        l.Rungs[2].Sum.Net = 400;
        l.Rungs[3].Sum.Net = 450;
        Check(RotaBrief.HirePaysMore(l, 1) == -1, "rota brief: no hire rung worth more than the best week, no note");
        l.Rungs[2].Sum.Net = 600;
        l.Rungs[3].Sum.Net = 700;
        Check(RotaBrief.HirePaysMore(l, 1) == 3, "rota brief: the hire rung worth most is named when it beats the best week");
        l.Rungs[3].Sum.Net = 500;
        Check(RotaBrief.HirePaysMore(l, 1) == 2, "rota brief: a hire rung worth only as much as the best week is not named, the better one is");
        l.Rungs[2].Sum.Net = 500;
        Check(RotaBrief.HirePaysMore(l, 1) == -1 && RotaBrief.HirePaysMore(l, 0) == -1 && RotaBrief.HirePaysMore(l, 2) == -1
              && RotaBrief.HirePaysMore(l, 9) == -1 && RotaBrief.HirePaysMore(null, 1) == -1,
            "rota brief: the note is for the best week only, and equal worth is no note");
        RotaBriefAdvisedNow();
    }

    // The week as it is warns of what it lacks unless it is itself the advised plan (nothing does better).
    private static void RotaBriefAdvisedNow()
    {
        RotaLadderResult l = SurveyLadder(0, RotaEnd.TooLittle);   // as it is, best; the best is advised
        Check(!RotaBrief.AsItIsAdvised(l) && RotaBrief.MissingWarns(l, 0) && !RotaBrief.MissingWarns(l, 1),
            "rota brief: where a better plan is advised the week as it is still warns, the best week never does");
        l.Recommended = 0;
        Check(RotaBrief.AsItIsAdvised(l) && !RotaBrief.MissingWarns(l, 0) && !RotaBrief.MissingWarns(l, 1),
            "rota brief: where the week as it is is the advised plan, what it lacks is no warning (GM Foods II)");
        RotaLadderResult hires = SurveyLadder(2, RotaEnd.TooLittle, 0, 1);
        hires.Recommended = 0;
        Check(RotaBrief.AsItIsAdvised(hires) && !RotaBrief.MissingWarns(hires, 0) && !RotaBrief.MissingWarns(hires, 2),
            "rota brief: advised as it is also with hire rungs in the ladder that do not pay enough to be advised");
        hires.Recommended = 3;
        Check(!RotaBrief.AsItIsAdvised(hires) && RotaBrief.MissingWarns(hires, 0) && !RotaBrief.MissingWarns(hires, 3), "rota brief: a hire rung advised keeps the warning");
        RotaLadderResult one = SurveyLadder(0, RotaEnd.NoAdvice);
        one.Count = 1;
        one.Recommended = 0;
        Check(!RotaBrief.AsItIsAdvised(one) && RotaBrief.MissingWarns(one, 0),
            "rota brief: a ladder of the one rung advises nothing (the page does not title it advised): the warning stays");
        Check(!RotaBrief.AsItIsAdvised(null) && !RotaBrief.MissingWarns(null, 0) && !RotaBrief.MissingWarns(l, -1) && !RotaBrief.MissingWarns(l, 9),
            "rota brief: no ladder or a rung that is not there warns of nothing, never a fault");
    }

    private static void RotaBriefUnneeded()
    {
        RotaRung r = BriefRung(RotaRungKind.Best, 1, 5);
        r.Left.Add(new RotaLeft { Worker = 0, Why = RotaClash.Shared });
        r.Left.Add(new RotaLeft { Worker = 1, Why = RotaClash.Hours });
        r.HoursOf[4] = 20;
        bool[] fixedOf = { false, false, false, true, false };
        Check(RotaBrief.NotNeeded(r, 0, fixedOf) && !RotaBrief.NotNeeded(r, 1, fixedOf) && RotaBrief.NotNeeded(r, 2, fixedOf) && !RotaBrief.NotNeeded(r, 3, fixedOf)
              && !RotaBrief.NotNeeded(r, 4, fixedOf) && !RotaBrief.NotNeeded(null, 0, null),
            "rota brief: Not needed is left out as shared (or service, closed), or no hours without a fixed rota; left out for their own hours is not");
        Check(RotaBrief.NoHours(r, 1, fixedOf) && !RotaBrief.NoHours(r, 0, fixedOf) && !RotaBrief.NoHours(r, 2, fixedOf) && !RotaBrief.NoHours(r, 4, fixedOf)
              && !RotaBrief.NoHours(null, 1, fixedOf) && !RotaBrief.NoHours(r, -1, fixedOf),
            "rota brief: No hours is left out for their own hours only (Neil at Coffeehut), never Not needed too");
        bool[] neilFixed = { false, true, false, true, false };
        Check(!RotaBrief.NoHours(r, 1, neilFixed) && !RotaBrief.NotNeeded(r, 1, neilFixed), "rota brief: a fixed rota left out for their own hours is in neither row");
        RotaLadderResult l = SurveyLadder(1, RotaEnd.TooLittle, 0);
        BriefSize(l.Rungs[0], 2);
        l.Rungs[0].HoursOf[0] = l.Rungs[0].HoursOf[1] = 20;
        l.Rungs[0].Left.Add(new RotaLeft { Worker = 0, Why = RotaClash.Shared });
        RotaRung h = l.Rungs[2];
        BriefSize(h, 3);
        h.HoursOf[0] = h.HoursOf[2] = 20;
        Check(RotaBrief.NotNeeded(l.Rungs[0], 0, null) && !RotaBrief.NotNeeded(l.Rungs[0], 1, null) && !RotaBrief.NotNeeded(h, 0, null) && RotaBrief.NotNeeded(h, 1, null),
            "rota brief: Not needed of a hire's plan is that plan's, not the week as it is");
    }

    private static void RotaBriefRange()
    {
        RotaRung r = BriefRung(RotaRungKind.Best, 1, 6);
        r.HoursOf[0] = 6;
        r.HoursOf[1] = 12;
        r.HoursOf[2] = 35;
        r.HoursOf[5] = 8;
        r.Left.Add(new RotaLeft { Worker = 3, Why = RotaClash.Hours, Least = 10, Room = 4 });
        var part = new RotaWorker { Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 10, 30) } };
        var any = new RotaWorker();
        bool[] fixedOf = { false, false, false, false, false, true };
        Check(RotaBrief.Range(r, part, 0, fixedOf, out int h0, out int l0, out int m0) == RotaBrief.RangeOut && h0 == 6 && l0 == 10 && m0 == 30,
            "rota brief: 6 hours against 10 to 30 is outside, with the figures for \"6 of 10-30 h\"");
        Check(RotaBrief.Range(r, part, 1, fixedOf, out _, out _, out _) == RotaBrief.RangeIn && RotaBrief.Range(r, part, 2, fixedOf, out _, out _, out _) == RotaBrief.RangeOut,
            "rota brief: inside the range is in, above it is out");
        Check(RotaBrief.Range(r, part, 3, fixedOf, out _, out _, out _) == RotaBrief.RangeNoRoom, "rota brief: left out for their own hours is too few hours open");
        Check(RotaBrief.Range(r, part, 4, fixedOf, out _, out _, out _) == RotaBrief.RangeUnneeded, "rota brief: no hours for somebody who asks is not needed");
        Check(RotaBrief.Range(r, part, 5, fixedOf, out _, out _, out _) == RotaBrief.RangeFixed, "rota brief: a fixed rota is left as it is");
        Check(RotaBrief.Range(r, any, 0, fixedOf, out _, out _, out _) == RotaBrief.RangePlain, "rota brief: somebody who asks for no hours has plain hours");
        RotaRung plan = BriefRung(RotaRungKind.Best, 1, 2);
        plan.Plan.Unmet.Add(new RotaUnmet { Worker = 1, Demand = 0, Reason = RotaReason.Short });
        plan.Plan.Unmet.Add(new RotaUnmet { Worker = 1, Demand = 1, Reason = RotaReason.Needed });
        Check(RotaBrief.UnmetReason(plan.Plan, 0) == -1 && RotaBrief.UnmetReason(plan.Plan, 1) == (int)RotaReason.Short && RotaBrief.UnmetReason(null, 1) == -1,
            "rota brief: the short demand cell tells the first unmet demand's reason (\"Not enough work\")");
    }

    private static void RotaBriefDays()
    {
        var plan = new RotaPlan();
        plan.Size(2);
        for (int i = 0; i < plan.At.Length; i++)
        {
            plan.At[i] = -1;
        }
        for (int h = 9; h < 12; h++)
        {
            plan.At[(2 * 24 + h) * 2 + 0] = 1;
        }
        for (int h = 14; h < 16; h++)
        {
            plan.At[(2 * 24 + h) * 2 + 1] = 1;
        }
        plan.At[(2 * 24 + 10) * 2 + 1] = 0;
        uint mask = RotaBrief.DayMask(plan, 1, 2);
        Check(mask == ((7u << 9) | (3u << 14)) && RotaBrief.Count(mask) == 5 && RotaBrief.DayMask(plan, 1, 1) == 0 && RotaBrief.DayMask(plan, 0, 2) == 1u << 10
              && RotaBrief.DayMask(null, 1, 2) == 0 && RotaBrief.DayMask(plan, 1, 9) == 0,
            "rota brief: a person's hours by day are the hours they stand at any station");
    }

    private static void RotaBriefPicks()
    {
        string place = "Main St:12~", neil = "Xy7+/Abc=";   // a place with a colon and the mark, an id as the game makes them (base64)
        string a = RotaBrief.Person(place, neil), b = RotaBrief.PersonIn(place, 2, neil);
        Check(RotaBrief.Parse(a, out string pa, out int ra, out string ia) && pa == place && ra == -1 && ia == neil
              && RotaBrief.Parse(b, out string pb, out int rb, out string ib) && pb == place && rb == 2 && ib == neil,
            "rota brief: a person picked on the business's page and on a plan's page reads back, by their employee id");
        Check(RotaBrief.BackOf(a) == "rota:" + place && RotaBrief.BackOf(b) == "rung:" + place + ":2",
            "rota brief: Back from a person goes to the page they were picked on, its summary");
        Check(!RotaBrief.Parse("rung:" + place + ":1", out _, out _, out string _) && !RotaBrief.Parse("rota:" + place, out _, out _, out string _)
              && !RotaBrief.Parse(null, out _, out _, out string _) && !RotaBrief.Parse("rwho:" + place + "~", out _, out _, out string _)
              && !RotaBrief.Parse("rwho:~" + neil, out _, out _, out string _) && !RotaBrief.Parse("rpwho:" + place + ":-1~" + neil, out _, out _, out string _)
              && !RotaBrief.Parse("rpwho:Main~" + neil, out _, out _, out string _) && RotaBrief.BackOf("emp:1") == null,
            "rota brief: other picks are not a person, and a broken one is nothing");
        // Pick Neil (third), then somebody before him leaves: the pick follows Neil, never the one now third; Neil gone: nobody.
        var staff = new List<string> { "ann", "bo", neil, "cy" };
        Check(RotaBrief.WorkerOf(staff.Count, w => staff[w], neil) == 2, "rota brief: a pick resolves to the person by id");
        staff.RemoveAt(0);
        int after = RotaBrief.WorkerOf(staff.Count, w => staff[w], neil);
        Check(after == 1 && staff[after] == neil, "rota brief: somebody before the picked person leaves: the pick is still that person, not the next one");
        staff.Remove(neil);
        Check(RotaBrief.WorkerOf(staff.Count, w => staff[w], neil) == -1 && RotaBrief.WorkerOf(staff.Count, w => staff[w], string.Empty) == -1
              && RotaBrief.WorkerOf(staff.Count, w => staff[w], null) == -1,
            "rota brief: the picked person gone: the pick resolves to nobody (the page's own box), never somebody else");
    }

    // Over generated businesses: every rung's summary agrees with its ladder and with the list's Surplus.
    private static void RotaBriefGenerated()
    {
        int rungs = 0, hireRungs = 0, wrongHires = 0, wrongHours = 0, wrongSurplus = 0, wrongDoes = 0, wrongRange = 0, noHours = 0;
        var into = new List<RotaShortage>();
        for (int seed = 1; seed <= 40; seed++)
        {
            RotaCase c = RotaRangeCase(seed, seed % 2 == 0, 3);
            RotaLadderResult l = RotaClimb(c);
            int staff = c.Problem.Workers;
            var names = new string[staff];
            for (int w = 0; w < staff; w++)
            {
                names[w] = "w" + w;
            }
            for (int i = 0; i < l.Count; i++)
            {
                RotaRung r = l.Rungs[i];
                rungs++;
                hireRungs += r.Hires > 0 ? 1 : 0;
                RotaBrief.Missing(r, staff, c.Shop.Groups, into);
                int hires = 0, hours = 0, hiredHours = 0;
                foreach (RotaShortage s in into)
                {
                    hires += s.Hires;
                    hours += s.HireHours;
                }
                for (int w = staff; w < r.Workers; w++)
                {
                    hiredHours += r.HoursOf[w];
                }
                wrongHires += hires == r.Hires ? 0 : 1;
                wrongHours += hours == hiredHours ? 0 : 1;
                int does = RotaBrief.Does(r, staff);
                wrongDoes += (does == RotaBrief.DoHire) == (r.Hires > 0) && (i > 0 || does == RotaBrief.DoNow) ? 0 : 1;
                for (int w = 0; w < staff; w++)
                {
                    int kind = RotaBrief.Range(r, c.Problem.Worker[w], w, null, out _, out _, out _);
                    wrongRange += (kind == RotaBrief.RangeUnneeded) == RotaBrief.NotNeeded(r, w, null) ? 0 : 1;
                    wrongRange += (kind == RotaBrief.RangeNoRoom) == RotaBrief.NoHours(r, w, null) ? 0 : 1;
                    wrongRange += RotaBrief.NotNeeded(r, w, null) && RotaBrief.NoHours(r, w, null) ? 1 : 0;
                    noHours += RotaBrief.NoHours(r, w, null) ? 1 : 0;
                }
                if (r.Kind == RotaRungKind.Best)
                {
                    StaffSurvey s = StaffSurvey.Summarize("p", 1, 0, l, null, SurveyRoles, names, null);
                    var listed = new List<string>();
                    for (int w = 0; w < staff; w++)
                    {
                        if (RotaBrief.NotNeeded(r, w, null) || RotaBrief.NoHours(r, w, null))
                        {
                            listed.Add(names[w]);
                        }
                    }
                    wrongSurplus += string.Join(",", listed) == string.Join(",", s.Surplus) ? 0 : 1;
                }
            }
        }
        Check(hireRungs > 0 && wrongHires == 0 && wrongHours == 0, "rota brief: over " + rungs + " generated rungs (" + hireRungs
              + " with hires) Missing counts every hire and their hours (" + wrongHires + ", " + wrongHours + " wrong)");
        Check(wrongSurplus == 0, "rota brief: the best plan's Not needed and No hours are the list's Surplus (" + wrongSurplus + " differ)");
        Check(wrongDoes == 0 && wrongRange == 0, "rota brief: every rung says what writes it, and Not needed or Too few hours open in a row is Not needed or No hours in the summary, never both ("
              + wrongDoes + ", " + wrongRange + " wrong, " + noHours + " with no hours)");
    }
}
