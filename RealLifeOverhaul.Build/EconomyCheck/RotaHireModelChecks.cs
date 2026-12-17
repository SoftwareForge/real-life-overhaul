using System;
using RealLifeOverhaul.Economy;

// The hire as the player hires (RotaHireModel, 2026-12-17): learned from the people taken on lately, else from the staff,
// part time for a gap smaller than the hours they ask, and the round trip: a hire the ladder advises, taken on as advised,
// makes nobody of its group surplus who was not before.
internal static partial class Program
{
    private static void RotaHireModelChecks()
    {
        RotaHireModelMiddle();
        RotaHireModelLearn();
        RotaHireModelRoundTrip();
        RotaHireModelWords();
    }

    private static void RotaHireModelMiddle()
    {
        int[] odd = { 9, 1, 5 }, even = { 40, 30, 35, 20 }, one = { 7 };
        Check(RotaHireModel.Middle(odd, 3) == 5 && RotaHireModel.Middle(even, 4) == 30 && RotaHireModel.Middle(one, 1) == 7 && RotaHireModel.Middle(new int[0], 0) == 0,
            "hire model: the middle value, the lower of two middle ones, none of nothing");
    }

    private static void RotaHireModelLearn()
    {
        RotaCase c = RotaHireCleanCase(3, 0);
        RotaProblem p = c.Problem;
        // Cleaners: 60% for years (10 to 40 h), 96% and 98% taken on lately, full time (35 to 40 h).
        p.Can[2 * 3 + 1] = p.Can[2 * 3 + 2] = 60;
        p.Worker[2].Joined = 400;
        for (int w = 3; w < 5; w++)
        {
            p.Can[w * 3 + 1] = p.Can[w * 3 + 2] = (byte)(93 + w);
            p.Worker[w].Joined = 10 * w;
            p.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 35, 40) };
        }
        RotaHireModel.Learn(c.Shop, p);
        RotaDemand[] clean = RotaHireModel.Asks(c.Shop, 1, null), till = RotaHireModel.Asks(c.Shop, 0, null);
        Check(RotaHireModel.Skill(c.Shop, 1) == 96 && clean != null && clean.Length == 1 && clean[0].Kind == RotaDemandKind.Hours && clean[0].A == 35 && clean[0].B == 40,
            "hire model: a cleaner is taken on as the cleaners taken on lately were: 96%, 35 to 40 hours (" + RotaHireModel.Skill(c.Shop, 1) + ")");
        Check(RotaHireModel.Skill(c.Shop, 0) == 50 && till != null && till[0].A == 30 && till[0].B == 50,
            "hire model: with nobody taken on lately, as the group's staff are: the tills' 50%, 30 to 50 hours");
        RotaCase none = RotaHireCleanCase(0, 0);
        RotaHireModel.Learn(none.Shop, none.Problem);
        var fallback = new RotaDemand[0];
        Check(RotaHireModel.Skill(none.Shop, 1) == RotaLadder.HireSkill && RotaHireModel.Asks(none.Shop, 1, fallback) == fallback,
            "hire model: a group with nobody keeps the planner's own guess");
        none.Shop.Size(3, 2);
        Check(RotaHireModel.Skill(none.Shop, 0) == RotaLadder.HireSkill && RotaHireModel.Asks(none.Shop, 0, fallback) == fallback && RotaHireModel.Skill(none.Shop, 9) == RotaLadder.HireSkill,
            "hire model: a shop read afresh has learned nothing yet, and a group past its groups is the planner's own guess");
    }

    // The case of the owner's report (2026-12-16): cleaners free on some days, a cleaner advised, taken on full time at the
    // skill the player hires at, and an old cleaner named surplus right after. Taken on as the model has them, nobody of
    // the cleaners is named who was not named before.
    private static void RotaHireModelRoundTrip()
    {
        int tried = 0, hired = 0, named = 0, partTime = 0;
        string first = string.Empty;
        foreach (int dirt in new[] { 3, 12 })
        foreach (bool byWorth in new[] { false, true })
        foreach (int least in new[] { 10, 30, 40 })
        foreach (ulong free in new ulong[] { 0, 0x60, 0x40, 0x07 })
        for (int n = 1; n <= 2; n++)
        {
            RotaCase a = RotaHireTripCase(n, least, byWorth, free, -1, dirt);
            RotaHireModel.Learn(a.Shop, a.Problem);
            RotaLadderResult la = RotaClimb(a);
            tried++;
            int at = -1;
            for (int i = 2; i < la.Count && at < 0; i++)
            {
                at = la.Rungs[i].Kind == RotaRungKind.Hire && la.Rungs[i].Hire[la.Rungs[i].Hires - 1] == 1 ? i : -1;
            }
            if (at < 0)
            {
                continue;
            }
            hired++;
            RotaRung rung = la.Rungs[at];
            RotaCase b = RotaHireTripCase(n + 1, least, byWorth, free, at, dirt);
            int fresh = 2 + n, skill = RotaHireModel.Skill(a.Shop, 1);
            b.Problem.Can[fresh * 3 + 1] = b.Problem.Can[fresh * 3 + 2] = (byte)skill;
            b.Problem.Worker[fresh].Demands = rung.HirePart[rung.Hires - 1] > 0 ? new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 0, rung.HirePart[rung.Hires - 1]) }
                : RotaHireModel.Asks(a.Shop, 1, b.Problem.Worker[fresh].Demands);   // taken on as advised: part time for a small gap
            b.Problem.Worker[fresh].Fresh = true;
            b.Problem.Worker[fresh].Joined = 0;
            Array.Copy(rung.Plan.At, b.Now.At, RotaCatalogue.Cells * b.Shop.Stations);
            RotaHireModel.Learn(b.Shop, b.Problem);
            RotaLadderResult lb = RotaClimb(b);
            string[] names = RotaHireNames(3 + n);
            StaffSurvey s = StaffSurvey.Summarize("p", 1, 1, lb, StaffSurvey.ShortOf(lb, b.Shop.Groups), new[] { "till", "clean" }, names, new bool[names.Length]);
            StaffSurvey was = StaffSurvey.Summarize("p", 1, 1, la, StaffSurvey.ShortOf(la, a.Shop.Groups), new[] { "till", "clean" }, RotaHireNames(2 + n), new bool[2 + n]);
            bool bad = false;
            for (int w = 2; w < 2 + n; w++)
            {
                bad |= Array.IndexOf(s.Surplus, names[w]) >= 0 && Array.IndexOf(was.Surplus, names[w]) < 0;   // named for the hire, not before it
            }
            partTime += rung.HirePart[rung.Hires - 1] > 0 ? 1 : 0;
            named += bad ? 1 : 0;
            first = bad && first.Length == 0
                ? "dirt " + dirt + " free " + free.ToString("X") + " least " + least + " worth " + byWorth + " n " + n
                  + ": hire " + skill + "% " + rung.HoursOf[2 + n] + " h (part " + rung.HirePart[rung.Hires - 1] + "), then surplus ["
                  + string.Join(",", s.Surplus) + "]"
                : first;
        }
        Console.WriteLine("  hire round trip: " + tried + " shops, " + hired + " with a cleaner advised (" + partTime + " part time), "
                          + named + " naming an old cleaner after" + (first.Length > 0 ? "; " + first : ""));
        Check(named == 0 && partTime > 0 && partTime < hired,
            "hire model: a cleaner taken on as advised, full or part time, names none of the old cleaners surplus who was not before (" + named + " of " + hired + "; " + first + ")");
    }

    // A part-time hire says so: on the rota page ("1 Cleaner part time for 4 h") and in the overview's Hire column.
    private static void RotaHireModelWords()
    {
        RotaLadderResult l = SurveyLadder(2, RotaEnd.TooLittle, 2, 0);
        l.Rungs[2].ForClean = true;
        l.Rungs[3].HirePart[0] = 4;
        StaffSurvey s = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, new string[0], null);
        string[] tags = { null, "{role} (cleaning)", "{role} (security)", "{role} (lately)", "{role}, part time" };
        string cell = StaffSurveyCells.Hire(s, "{count} · {roles}", tags);
        Check(cell == "2 · Cleaner, part time (cleaning), Cashier", "hire model: the Hire column says a role is hired part time, before why (" + cell + ")");
        var into = new System.Collections.Generic.List<RotaShortage>();
        RotaRung r = l.Rungs[3];
        r.Workers = 2;
        RotaBrief.Missing(r, 0, 3, into);
        RotaShortage cleaner = into.Count == 2 ? (into[0].Group == 2 ? into[0] : into[1]) : default(RotaShortage);
        Check(cleaner.Hires == 1 && cleaner.Part == 1, "hire model: the rota page counts the part-time hires of a profession");
        Check(CompanySource("CompanyApp.RotaBrief.cs").Contains("s.Part == s.Hires ? \"reallife_rota_brief_hire_part\""),
            "hire model: the rota page words a profession hired part time as such");
        string ladder = CompanySource("RotaLadder.LetGo.cs");
        Check(ladder.Contains("!HiresFull(home)") && !ladder.Contains("Array.IndexOf(_hired, home"),
            "hire model: a part-time hire leaves the others of its group to be judged as they are; only a full one keeps them from Let go");
    }

    private static string[] RotaHireNames(int count)
    {
        var names = new string[count];
        for (int w = 0; w < count; w++)
        {
            names[w] = "w" + w;
        }
        return names;
    }

    // The hire checks' shop: cleaners at 91% and up, free on the days of `free` and asking `least` to 40 hours; a dirtying
    // takes `cleanHours` thousandths of an hour to clean away (3: a few hours a day, 12: a full-timer's week and more).
    private static RotaCase RotaHireTripCase(int cleaners, int least, bool byWorth, ulong free, int hiredAt, int cleanHours)
    {
        RotaCase c = RotaHireCleanCase(cleaners, 0);
        c.Shop.DirtEvents = 200;
        c.Shop.CleanHours = cleanHours;
        if (!byWorth)
        {
            c.Shop.DirtPerCustomer = c.Shop.CleanPerHour = 0;
        }
        int old = hiredAt >= 0 ? cleaners - 1 : cleaners;
        for (int w = 2; w < 2 + old; w++)
        {
            c.Problem.Worker[w].Demands = free != 0
                ? new[] { RotaAsk(RotaDemandKind.Hours, 2, least, 40), RotaAsk(RotaDemandKind.FreeDays, 2, 0, 0, free) }
                : new[] { RotaAsk(RotaDemandKind.Hours, 2, least, 40) };
            c.Problem.Can[w * 3 + 1] = c.Problem.Can[w * 3 + 2] = (byte)(89 + w);
        }
        return c;
    }
}
