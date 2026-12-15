using System;
using RealLifeOverhaul.Economy;

// The rota planner's memory (RotaHold, owner 2026-12-15): nobody hired in the last 14 days is named to go or to be replaced, a hire
// advised lately stays advised while it brings half of what a hire must, a better plan must bring twice as much for 7 days after a
// rota was written, and the memory goes with the save and with a business that moves.
internal static partial class Program
{
    private static void RotaHoldChecks()
    {
        RotaHoldRules();
        RotaHoldLine();
        RotaHoldHires();
        RotaHoldFresh();
        RotaHoldBetter();
        RotaHoldSource();
    }

    private static void RotaHoldRules()
    {
        Check(RotaHold.Fresh(100, 100) && RotaHold.Fresh(100, 113) && !RotaHold.Fresh(100, 114) && !RotaHold.Fresh(0, 5) && !RotaHold.Fresh(100, 99),
            "rota hold: hired on day 100, fresh on days 100 to 113 and no longer on day 114; never for a hire day the game does not give, nor one ahead");
        var h = new RotaHold();
        h.Advised("A", 10, 5, 2);
        Check(h.Held("A", 10, 5) == 2 && h.Held("A", 16, 5) == 2 && h.Held("A", 17, 5) == 0 && h.Held("B", 10, 5) == 0,
            "rota hold: two hires advised on day 10 are held on days 10 to 16, none on day 17 or for another business");
        Check(h.Held("A", 12, 6) == 1 && h.Held("A", 12, 7) == 0 && h.Held("A", 12, 9) == 0 && h.Held("A", 12, 4) == 2,
            "rota hold: each person taken on since takes one off what is held, never below none; somebody gone adds none");
        h.Advised("A", 14, 5, 1);
        Check(h.Held("A", 16, 5) == 2 && h.Held("A", 17, 5) == 0, "rota hold: advice that pays in full for fewer keeps the note and its day: holding never lengthens itself");
        h.Advised("A", 15, 5, 2);
        Check(h.Held("A", 21, 5) == 2 && h.Held("A", 22, 5) == 0, "rota hold: as many paying in full again renews the note from that day");
        h.Advised("A", 30, 5, 0);
        Check(h.Held("A", 30, 5) == 0, "rota hold: once run out, a ladder that advises nobody leaves nothing held");
        h.Advised("C", 30, 5, 0);
        Check(h.Count == 1, "rota hold: a business advised nobody gets no note");
        h.Wrote("A", 40);
        Check(h.Hurdle("A", 40) && h.Hurdle("A", 46) && !h.Hurdle("A", 47) && !h.Hurdle("A", 39) && !h.Hurdle("B", 40),
            "rota hold: a rota written on day 40 raises the bar on days 40 to 46 only, and only for its business");
        Check(h.Moved("A", "D") == 1 && h.Hurdle("D", 41) && !h.Hurdle("A", 41) && h.Moved("A", "D") == 0 && h.Moved("D", "D") == 0,
            "rota hold: a business that moves takes its note along, once");
        h.Wrote("E", 41);
        Check(h.Moved("D", "E") == 0 && h.Hurdle("D", 41), "rota hold: a note already at the new place stays, and the moved one where it was");
    }

    private static void RotaHoldLine()
    {
        var h = new RotaHold();
        Check(h.Write(5) == "v=1", "rota hold: no notes, the bare line (the director then writes none)");
        h.Advised("Main^Street%1", 10, 4, 3);
        h.Wrote("Main^Street%1", 12);
        h.Wrote("Harbour", 8);
        h.Wrote("Gone", 2);
        h.Advised("Old", 1, 3, 1);
        string line = h.Write(13);
        var back = new RotaHold();
        bool read = back.Read(line);
        Check(read && line == "v=1^-1,0,0,8:Harbour^10,3,4,12:Main%5EStreet%251" && back.Count == 2 && back.Held("Main^Street%1", 16, 4) == 3
              && back.Hurdle("Main^Street%1", 18) && back.Hurdle("Harbour", 8) && back.Held("Old", 7, 3) == 0,
            "rota hold: the save line keeps what is still within its days, with '^' and '%' in a place escaped, and reads back the same (" + line + ")");
        Check(back.Write(13) == line, "rota hold: the line read back writes the same line");
        Check(back.Read("") && back.Count == 0 && back.Read(null), "rota hold: no line, no notes");
        Check(!back.Read("v=2^1,1,1,1:A") && back.Count == 0, "rota hold: a line of another version is not read");
        Check(!back.Read("v=1^1,1,1:A") && !back.Read("v=1^1,x,1,1:A") && !back.Read("v=1^1,1,1,1:") && !back.Read("v=1^1,-1,1,1:A") && !back.Read("v=1^1,1,1,1")
              && back.Count == 0, "rota hold: a damaged line is not read, and leaves no notes");
    }

    // A hire refused for adding too little, but half of what it must: with that hire held it is a rung, held; nothing else changes.
    private static void RotaHoldHires()
    {
        const int Cases = 400;
        int found = 0, rung = 0, never = 0;
        string first = null;
        for (int seed = 1; seed <= Cases; seed++)
        {
            RotaLadderResult l = RotaClimb(RotaHireRandom(seed));
            int hires = l.Count - 2;   // rungs past AsItIs and Best
            RotaCase c = RotaHireRandom(seed);
            c.Shop.HireHold = hires + 1;
            RotaLadderResult h = RotaClimb(c);
            never += h.Count < l.Count ? 1 : 0;
            bool all = true;
            for (int i = 0; i < l.Count && i < h.Count && all; i++)
            {
                all = h.Rungs[i].Sum.Net == l.Rungs[i].Sum.Net && !h.Rungs[i].Held && !l.Rungs[i].ForGuard && !l.Rungs[i].ForClean;
            }
            if (!all || l.Stop != RotaEnd.TooLittle || l.StopGain * 2 < l.StopNeed || hires >= RotaLadder.HiresMost)
            {
                continue;
            }
            found++;
            RotaRung held = h.Count > l.Count ? h.Rungs[l.Count] : null;
            bool ok = held != null && held.Kind == RotaRungKind.Hire && held.Held && held.Gain * 2 >= l.StopNeed && h.Recommended >= l.Count;
            rung += ok ? 1 : 0;
            first = first ?? (!ok ? "seed " + seed : null);
        }
        Check(found > 0 && rung == found && never == 0,
            "rota hold: of " + Cases + " generated businesses, " + found + " stop at a hire that adds too little but half of it; held, each has that hire as a rung, held and"
            + " recommended (" + rung + "; the rungs before it as they were, no guard or cleaner among them), and no business loses a rung by holding (" + never + ", first " + (first ?? "-") + ")");
        int full = 0;
        for (int seed = 1; seed <= Cases; seed++)
        {
            RotaLadderResult l = RotaClimb(RotaHireRandom(seed));
            for (int i = 0; i < l.Count; i++)
            {
                full += l.Rungs[i].Held ? 1 : 0;
            }
        }
        Check(full == 0, "rota hold: with nothing held no rung is held (" + full + ")");
    }

    // Somebody named to go or to be replaced is named no longer once they were hired lately; nobody fresh is ever named.
    private static void RotaHoldFresh()
    {
        RotaCase c = RotaSpareCase(3);
        RotaLadderResult l = RotaClimb(c, RotaMode.StaffFirst);
        int named = l.LetCount > 0 ? l.Lets[0].Worker : -1;
        RotaCase f = RotaSpareCase(3);
        if (named >= 0)
        {
            f.Problem.Worker[named].Fresh = true;
        }
        RotaLadderResult g = RotaClimb(f, RotaMode.StaffFirst);
        bool again = false;
        for (int i = 0; i < g.LetCount; i++)
        {
            again |= g.Lets[i].Worker == named;
        }
        Check(named >= 0 && !again && g.LetCount == 1, "rota let go: the cashier named is not named once hired lately; another is (" + RotaLetText(l) + "; " + RotaLetText(g) + ")");
        RotaCase all = RotaSpareCase(3);
        for (int w = 0; w < 3; w++)
        {
            all.Problem.Worker[w].Fresh = true;
        }
        RotaLadderResult n = RotaClimb(all, RotaMode.StaffFirst);
        Check(n.LetCount == 0 && n.LetTried == 0, "rota let go: three hired lately, nobody is named nor tried (" + RotaLetText(n) + ")");

        const int Cases = 800;
        int swaps = 0, fresh = 0, lets = 0;
        for (int seed = 1; seed <= Cases; seed++)
        {
            RotaLadderResult r = RotaClimb(RotaGenCase(seed));
            if (r.SwapTried == 0 && r.LetCount == 0)
            {
                continue;
            }
            swaps += r.SwapTried > 0 ? 1 : 0;
            lets += r.LetCount > 0 ? 1 : 0;
            RotaCase k = RotaGenCase(seed);
            for (int w = 0; w < k.Problem.Workers; w++)
            {
                k.Problem.Worker[w].Fresh = true;
            }
            RotaLadderResult s = RotaClimb(k);
            fresh += s.SwapTried > 0 || s.LetTried > 0 ? 1 : 0;
        }
        Check(swaps > 0 && lets > 0 && fresh == 0, "rota hold: of " + Cases + " generated businesses, " + swaps + " try somebody's stand-in and " + lets
              + " name somebody to go; with everybody hired lately none tries or names anybody (" + fresh + ")");
    }

    private static void RotaHoldBetter()
    {
        long asItIs = 1000000, least = StaffSurveyStatus.BetterLeast(asItIs);
        var s = new StaffSurvey { Ready = true, AsItIs = asItIs, BestGain = least };
        bool plain = StaffSurveyStatus.Better(s);
        s.Hurdle = true;
        bool low = StaffSurveyStatus.Better(s);
        s.BestGain = least * RotaHold.HurdleTimes - 1;
        bool under = StaffSurveyStatus.Better(s);
        s.BestGain = least * RotaHold.HurdleTimes;
        Check(plain && !low && !under && StaffSurveyStatus.Better(s),
            "rota hold: a better plan worth " + RotaMoneyText(least) + " is one; after a rota written lately it must be worth " + RotaMoneyText(least * RotaHold.HurdleTimes));
    }

    private static void RotaHoldSource()
    {
        string jobs = CompanySource("CompanyDirector.RotaJobs.cs"), fill = CompanySource("CompanyDirector.RotaFill.cs"), survey = CompanySource("CompanyDirector.Survey.cs");
        string rota = CompanySource("CompanyDirector.Rota.cs"), plans = CompanySource("CompanyDirector.RotaPlans.cs"), read = CompanySource("RotaGame.Read.cs");
        Check(InOrder(jobs, "_rotaSolver.Rate(sheet.Problem, sheet.Now);", "RotaHoldBegin(place, sheet);", "_rotaLadder.Begin(")
              && InOrder(jobs, "SurveyKeep(place, sheet);", "RotaHoldKeep(place, sheet);", "return RotaToFill(job, sheet);"),
            "rota hold: every ladder is given what is held before it begins, and renews the note when it is done");
        Check(InOrder(CompanyMethod(fill, "private bool RotaWrite("), "RotaGame.Write(sheet, plan", "RotaHoldWrote(job, place);"),
            "rota hold: a rota written notes the day");
        Check(InOrder(survey, "_surveys[place.Place] = StaffSurvey.Summarize(", "_surveys[place.Place].Hurdle = RotaHoldHurdle(place.Place);"),
            "rota hold: the overview's row knows a rota was written lately");
        Check(InOrder(CompanyMethod(rota, "partial void RotaLoad("), "RotaHoldLoad(save);", "_rotaModes.Clear();") && CompanyMethod(rota, "partial void RotaSave(").Contains("RotaHoldSave(save);")
              && plans.Contains("moved += RotaHoldMoved(from, to);"), "rota hold: read and written with the save, and moved with a business");
        Check(read.Contains("problem.Worker[w].Fresh = Save != null && RotaHold.Fresh(e.dayHired, Save.Day);"), "rota hold: who was hired lately is read from the game's hire day");
    }
}
