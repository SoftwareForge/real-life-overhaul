using System;
using RealLifeOverhaul.Economy;

// The rota review of 2026-12-17: faults found in the planner and what keeps them out.
internal static partial class Program
{
    private static void RotaReviewChecks()
    {
        RotaReviewStamp();
        RotaReviewUnmet();
        RotaReviewShiftRange();
        RotaReviewGaps();
        RotaReviewUndo();
        RotaReviewSmall();
        RotaHireModelChecks();   // RotaHireModelChecks.cs
        RotaHolesChecks();       // RotaHolesChecks.cs
        RotaReviewFloorMeasure();
    }

    // The stamp says whether a sheet still stands. Satisfaction moves a little every game hour, so with it in the stamp a
    // large business never finished, a confirmed fill was refused when an hour passed and the managers' rota failed.
    private static void RotaReviewStamp()
    {
        string stamp = CompanyMethod(CompanySource("RotaGame.cs"), "public static long Stamp(");
        Check(!stamp.Contains("satisfaction"), "rota review: the stamp holds no satisfaction, which moves every game hour (the day in it reads the figures afresh)");
        Check(stamp.Contains("if (day == null)") && stamp.Contains("if (shift == null)"),
            "rota review: a missing day or shift in the week is passed over in the stamp, as the read does, not a fault that drops the business for the session");
    }

    // Thirty people who each ask for seven days and work one: every one of them has a demand unmet, though the list the
    // page tells from holds 24. The cost of it and the person's row are read from every one, not from the list.
    private static void RotaReviewUnmet()
    {
        const int people = 30;
        RotaCase c = RotaShopCase(1, 0, people);
        RotaOpenHours(c, 0x7F, 0, 24);
        for (int w = 0; w < people; w++)
        {
            c.Problem.Can[w] = 50;
            c.Problem.Worker[w].Wage = 1500;
            c.Problem.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Days, 2, 7, 7) };
            c.Now.At[w * c.Shop.Stations] = (short)w;   // one hour each, Monday from midnight on
        }
        c.Solver.Rate(c.Problem, c.Now);
        Check(c.Now.UnmetCount == people && c.Now.Unmet.Count == RotaCatalogue.ReasonsMost && c.Now.UnmetMask.Length >= people && c.Now.UnmetMask[people - 1] == 1
              && RotaBrief.UnmetReason(c.Now, people - 1) >= 0,
            "rota review: somebody past the 24 demands the page tells is still known to have one unmet (" + c.Now.UnmetCount + " unmet, " + c.Now.Unmet.Count + " told)");
        RotaLadderResult l = RotaClimb(c);
        RotaRung now = l.Rungs[0];
        Check(now.DemandCost[0] > 0 && now.DemandCost[people - 1] == now.DemandCost[0],
            "rota review: what an unmet demand costs is counted for the last of thirty as for the first (" + RotaMoneyText(now.DemandCost[0]) + ", " + RotaMoneyText(now.DemandCost[people - 1]) + ")");
    }

    // Three cashiers who ask for 20 to 30 hours, one till open 9 to 5 every day, and a plan of 8 hour shifts: 56 hours in
    // whole shifts of 8 cannot give all three their 20. A plan of whole shifts has no fit to keep them in range, so a week
    // that leaves somebody under the hours they ask for is never one to write.
    private static void RotaReviewShiftRange()
    {
        RotaCase c = RotaShopCase(1, 0, 3);
        for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
        {
            int h = cell % 24;
            c.Shop.Wanting[cell] = c.Shop.Customers[cell] = h >= 9 && h < 17 ? 15 : 0;
        }
        RotaOpenHours(c, 0x7F, 9, 17);
        for (int w = 0; w < 3; w++)
        {
            c.Problem.Can[w] = 50;
            c.Problem.Worker[w].Wage = 1500;
            c.Problem.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, RotaCatalogue.PriorityHigh, 20, 30) };
        }
        c.Problem.Shift = new RotaShiftRule { Least = 8, Most = 8 };
        RotaLadderResult l = RotaClimb(c);
        string text = "";
        bool honest = true;
        for (int i = 0; i < l.Count; i++)
        {
            RotaRung r = l.Rungs[i];
            int outside = 0;
            for (int w = 0; w < 3; w++)
            {
                outside += r.HoursOf[w] > 0 && (r.HoursOf[w] < 20 || r.HoursOf[w] > 30) ? 1 : 0;
                text += (w == 0 ? "; rung " + i + ":" : ",") + r.HoursOf[w];
            }
            honest &= outside == 0 || (!r.Usable && !RotaLadder.Writable(r));
        }
        Console.WriteLine("  shift range: " + text + " left " + l.Rungs[1].Left.Count + " usable " + l.Rungs[1].Usable + " src " + l.Rungs[1].Source);
        Check(honest, "rota review: a week of whole shifts that leaves somebody outside the hours they ask for is never one to write (" + text.TrimStart(';', ' ') + ")");
    }

    // BizMan's Fill the gaps fills from the plan the rota page speaks of. It was handed the week as it stands (just written)
    // or nothing, so it never found an hour to fill: now the rota for the hours kept, as "Fill the rota" writes it.
    private static void RotaReviewGaps()
    {
        string jobs = CompanySource("CompanyDirector.RotaJobs.cs");
        Check(jobs.Contains("sheet.Shown = _rotaMade == place.Place && _rotaMadeStamp == sheet.Stamp ? sheet.Now : sheet.Ladder.Fill;"),
            "rota review: Fill the gaps is handed the rota for the hours kept where nothing was just written, not nothing");
    }

    // Put back took every shift of everybody there, so somebody hired since, or left as they were, lost theirs and was
    // sent idle. Each write now keeps its own week and who it touched; a manager's week can be undone for its week only,
    // and only while no later write stands over it.
    private static void RotaReviewUndo()
    {
        string write = CompanySource("RotaGame.Write.cs");
        string back = CompanyMethod(write, "public static int PutBack(");
        string written = CompanyMethod(write, "public static int Write(");
        Check(back.Contains("Coded(shift, reg, undo.Touched)") && write.Contains("|| !touched.Contains(shift.employeeId)"),
            "rota review: put back takes and gives back only the shifts of those the writes touched; anybody else keeps today's");
        Check(written.Contains("touched?.Add(shift.employeeId);") && written.Contains("touched?.Add(sheet.Workers[shift.Worker].id);"),
            "rota review: a write notes whom it took shifts from and whom it gave shifts, as it goes, so a fault half way still puts them back");
        string fill = CompanySource("CompanyDirector.RotaFill.cs");
        string wrote = CompanyMethod(fill, "private bool RotaWrite(");
        Check(wrote.Contains("RotaGame.Write(sheet, plan, useHours ? rung.Open : null, undo.Touched)") && !wrote.Contains("_rotaUndo.RemoveAt(kept)")
              && wrote.Contains("undo.Manager = job.Kind == JobManager;") && wrote.Contains("RotaUndoTrim(place);"),
            "rota review: every write keeps the week just before it, the manager's as the player's, and put back steps back one write");
        Check(CompanyMethod(fill, "private int RotaUndoAt(").Contains("for (int i = _rotaUndo.Count - 1; i >= 0; i--)"),
            "rota review: put back finds the newest week kept of a business");
        string undo = CompanyMethod(CompanySource("CompanyDirector.ManagerDecisions.cs"), "case ManagerTask.Rota:");
        Check(undo.Contains("ManagerRules.InTime(ManagerTask.Rota, d.Day, day)") && undo.Contains("RotaUndoMine(d.Place, d.Day)"),
            "rota review: a manager's rota is undone only in its week and only while it is the last one written there");
        Check(ManagerRules.InTime(ManagerTask.Rota, 10, 10 + ManagerCatalogue.RotaUndoDays) && !ManagerRules.InTime(ManagerTask.Rota, 10, 11 + ManagerCatalogue.RotaUndoDays)
              && ManagerCatalogue.RotaUndoDays < ManagerCatalogue.UndoDays,
            "rota review: a manager's rota can be undone for its week, not for a fortnight");
    }

    // Small faults: a floor block after one that ends at midnight, a logistics manager off sick, and hires that do not pay
    // shown as worth it in the overview.
    private static void RotaReviewSmall()
    {
        var p = new RotaPlanFile();
        p.Blocks.Add(new RotaBlock { From = 18, To = 24, Crew = 2 });
        p.Blocks.Add(new RotaBlock { From = 22, To = 23, Crew = 1 });
        int before = RotaPlanRules.FloorHours(p);
        RotaPlanRules.Tidy(p);
        Check(p.Blocks.Count == 1 && p.Blocks[0].From == 18 && p.Blocks[0].To == 24 && RotaPlanRules.FloorHours(p) < before,
            "rota review: a floor block that starts after one ending at midnight is dropped, not laid over the last hour (" + p.Blocks.Count + " kept)");
        string ware = CompanyMethod(CompanySource("RotaGame.Ware.cs"), "private static bool AtWork(");
        Check(ware.Contains("!manager.isBeingReplaced && !manager.isReplaced") && !ware.Contains("IsEmployeeAvailable"),
            "rota review: a logistics manager off sick still runs the week's routes in the goods forecast; sickness lasts the day");

        RotaLadderResult l = SurveyLadder(3, RotaEnd.TooLittle, 0, 2, 1);
        l.Rungs[3].ForClean = true;
        l.Rungs[4].Held = true;
        StaffSurvey s = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, new string[0], null);
        string[] tags = { null, "{role} (cleaning)", "{role} (security)", "{role} (lately)" };
        string cell = StaffSurveyCells.Hire(s, "{count} · {roles}", tags);
        Check(cell == "3 · Cashier, Cleaner (cleaning), Stocker (lately)" && StaffSurveyCells.Hire(s, "{count} · {roles}") == "3 · Cashier, Cleaner, Stocker",
            "rota review: the Hire (worth it) column says which hires are for cleaning, for security or advised lately (" + cell + ")");
        l.Rungs[2].ForClean = true;
        l.Rungs[4].Held = false;
        l.Rungs[4].Hire[2] = 0;   // a second cashier, who pays: the role is shown plain
        s = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, new string[0], null);
        cell = StaffSurveyCells.Hire(s, "{count} · {roles}", tags);
        Check(cell == "3 · Cashier, Cleaner (cleaning)", "rota review: a role with one hire that pays is shown plain (" + cell + ")");
    }
    // Let go judges the floor as the cleaning hire does, by what the open hours lack in all: a cleaner whose going leaves
    // the floor lacking more is never named, though no more hours fall under 90 and the lowest stays where it was.
    private static void RotaReviewFloorMeasure()
    {
        int lets = 0, worse = 0;
        string first = string.Empty;
        int[][] sets = { new[] { 92, 98 }, new[] { 85, 92, 98 }, new[] { 70, 95 }, new[] { 60, 80, 99 } };
        foreach (int mood in new[] { 40, 80 })
        foreach (float scale in new[] { 1.0f, 2.0f, 3.0f, 5.0f, 8.0f })
        foreach (int[] skills in sets)
        {
            RotaCase a = RotaFloorMeasureCase(skills, mood, scale, -1);
            RotaLadderResult la = RotaClimb(a);
            if (la.LetCount == 0 || la.Lets[0].Worker < 3 || la.Rungs[la.Recommended].Kind == RotaRungKind.Hire)
            {
                continue;
            }
            int gone = la.Lets[0].Worker, before = a.Maker.CleanLeft(la.Rungs[1]);
            RotaCase b = RotaFloorMeasureCase(skills, mood, scale, gone);
            RotaLadderResult lb = RotaClimb(b);
            int after = b.Maker.CleanLeft(lb.Rungs[1]);
            lets++;
            worse += after > before ? 1 : 0;
            first = after > before && first.Length == 0 ? "mood " + mood + " scale " + scale + " skills " + string.Join("/", skills) + ": w" + gone + ", lacking " + before + " then " + after : first;
        }
        Console.WriteLine("  floor measure: " + lets + " cleaners named, " + worse + " leaving the floor lacking more" + (first.Length > 0 ? "; " + first : ""));
        Check(worse == 0, "rota review: no cleaner is named to go whose going leaves the floor lacking more in all (" + worse + " of " + lets + "; " + first + ")");
        Check(CompanyMethod(CompanySource("RotaLadder.LetGo.cs"), "private bool Unharmed(").Contains("CleanLeft(without) <= CleanLeft(before)"),
            "rota review: Let go asks of the floor what the cleaning hire asks: no more lacking in all, where the floor is known");
    }

    // The dirt checks' shop with a floor; `gone` (if any) can stand nowhere and has no hours.
    private static RotaCase RotaFloorMeasureCase(int[] skills, int mood, float scale, int gone)
    {
        RotaCase c = RotaDirtCase(skills);
        RotaDirtFloor(c.Shop, scale);
        for (int w = 3; w < 3 + skills.Length; w++)
        {
            c.Problem.Worker[w].Mood = mood;
        }
        if (gone >= 0)
        {
            for (int s = 0; s < c.Shop.Stations; s++)
            {
                c.Problem.Can[gone * c.Shop.Stations + s] = 0;
            }
            for (int i = 0; i < RotaCatalogue.Cells * c.Shop.Stations; i++)
            {
                c.Now.At[i] = c.Now.At[i] == gone ? (short)-1 : c.Now.At[i];
            }
        }
        return c;
    }
}
