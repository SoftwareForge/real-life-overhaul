using System;
using RealLifeOverhaul.Economy;

// The ladder's Let go phase (Scripts/Economy/Company/RotaLadder.LetGo.cs): the week without somebody and nobody in their
// place. A shop with one cashier more than its hours need names them, with their wage as the gain; one whose people are all
// needed names nobody; a cleaner the floor needs is never named though the week would pay more; nor a fixed person, nor one
// with hours elsewhere. Over generated shops what is named is sound, the rungs stay as they were, in steps as in one go.
internal static partial class Program
{
    private static void RotaLetGoChecks()
    {
        RotaLetGoSpare();
        RotaLetGoNeeded();
        RotaLetGoFloor();
        RotaLetGoNever();
        RotaLetGoGenerated();
        RotaLetGoShown();
    }

    private static string RotaLetText(RotaLadderResult l)
    {
        string text = l.LetCount + " of " + l.LetTried + " tried";
        for (int i = 0; i < l.LetCount; i++)
        {
            text += "; worker " + l.Lets[i].Worker + " +" + RotaMoneyText(l.Lets[i].Gain) + " (" + l.Lets[i].Hours + " h)";
        }
        return text;
    }

    private static RotaLadderResult RotaNoLetGo(RotaCase c, int mode)
    {
        c.Maker.NoLetGo = true;
        return RotaClimb(c, mode);
    }

    // Two tills open ten hours a day for customers one serves, and cashiers who each ask for 35 to 45 hours: two hold the
    // first till, every further one stands at the second, where nobody comes.
    private static RotaCase RotaSpareCase(int cashiers, int wage = 1500)
    {
        RotaCase c = RotaShopCase(2, 0, cashiers);
        c.Shop.Margin = 2000;
        c.Shop.Takings = 4000;
        c.Shop.StationWage[0] = c.Shop.StationWage[1] = 1500;
        for (int cell = 0; cell < RotaCatalogue.Cells; cell++)
        {
            int h = cell % 24;
            c.Shop.Wanting[cell] = c.Shop.Customers[cell] = h >= 10 && h < 20 ? c.Shop.Customers[cell] : 0;
        }
        RotaOpenHours(c, 0x7F, 10, 20);
        for (int w = 0; w < cashiers; w++)
        {
            c.Problem.Can[w * 2] = c.Problem.Can[w * 2 + 1] = 50;
            c.Problem.Worker[w].Wage = wage;
            c.Problem.Worker[w].Demands = new[] { RotaAsk(RotaDemandKind.Hours, 2, 35, 45) };
        }
        return c;
    }

    private static void RotaLetGoSpare()
    {
        RotaCase c = RotaSpareCase(3);
        RotaLadderResult l = RotaClimb(c, RotaMode.StaffFirst);
        RotaRung best = l.Rungs[1];
        string text = RotaLetText(l);
        Console.WriteLine("  rota let go, a cashier too many: " + text + "; the best week " + RotaMoneyText(best.Sum.Net) + ", without them " + RotaMoneyText(c.Maker.LetWeek.Sum.Net));
        Check(best.HoursOf[0] >= 35 && best.HoursOf[1] >= 35 && best.HoursOf[2] >= 35 && RotaBrief.NotNeeded(best, 2, null) == false,
            "rota let go: staff first, all three are given their least hours, so none of them reads as not needed (" + best.HoursOf[0] + ", " + best.HoursOf[1] + ", " + best.HoursOf[2] + ")");
        Check(l.LetCount == 1 && l.Lets[0].Gain >= 35 * 1500 && l.Lets[0].Hours >= 35 && c.Maker.LetWeek.Sum.Manned == best.Sum.Manned
              && c.Maker.LetWeek.Sum.Net == best.Sum.Net + l.Lets[0].Gain,
            "rota let go: one of them is named, worth at least the wage of their least hours, the shop open as long (" + text + ")");
        RotaCase four = RotaSpareCase(4);
        RotaLadderResult f = RotaClimb(four, RotaMode.StaffFirst);
        Check(f.LetCount == 2 && f.Lets[0].Worker != f.Lets[1].Worker, "rota let go: of four, two go, one after the other, and the two the till needs stay (" + RotaLetText(f) + ")");
        long once = RotaLetBytes(c, false), without = RotaLetBytes(c, true);
        Check(once <= without, "rota let go: the phase allocates nothing once grown (" + once + " bytes a ladder against " + without + " without)");
    }

    private static long RotaLetBytes(RotaCase c, bool off)
    {
        c.Maker.NoLetGo = off;
        c.Maker.Make(c.Shop, c.Problem, c.Solver, c.Advisor, c.Outlook, c.Now, c.Barred, RotaMode.StaffFirst, c.Ladder);
        long before = GC.GetAllocatedBytesForCurrentThread();
        c.Maker.Make(c.Shop, c.Problem, c.Solver, c.Advisor, c.Outlook, c.Now, c.Barred, RotaMode.StaffFirst, c.Ladder);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        c.Maker.NoLetGo = false;
        return bytes;
    }

    private static void RotaLetGoNeeded()
    {
        RotaLadderResult l = RotaClimb(RotaSpareCase(2), RotaMode.StaffFirst);
        Check(l.LetCount == 0, "rota let go: two cashiers who hold one till all week are both needed (" + RotaLetText(l) + ")");
        // Somebody whose whole week costs less than a name must bring is not even tried.
        int cheap = (int)(RotaLadder.LetLeast / 45) - 1;
        RotaLadderResult s = RotaClimb(RotaSpareCase(3, cheap), RotaMode.StaffFirst);
        Check(s.LetCount == 0 && s.LetTried == 0, "rota let go: nobody whose week costs less than a name must bring is tried (" + RotaLetText(s) + ")");
    }

    // A floor one cleaner only just keeps at the least: their wage is more than the dirt costs in sales, yet they stay.
    private static RotaCase RotaDearCleanerCase()
    {
        RotaCase c = RotaDirtCase(100);
        c.Shop.Margin = 120;
        c.Problem.Worker[3].Wage = 4000;
        return c;
    }

    private static void RotaLetGoFloor()
    {
        RotaCase c = RotaDearCleanerCase(), gone = RotaDearCleanerCase();
        RotaLadderResult l = RotaClimb(c, RotaMode.StaffFirst);
        Array.Clear(gone.Problem.Can, 3 * 2, 2);
        gone.Problem.Worker[3].Demands = RotaWorker.Empty;
        long more = RotaClimb(gone, RotaMode.StaffFirst).Rungs[1].Sum.Net - l.Rungs[1].Sum.Net;
        bool named = false;
        for (int i = 0; i < l.LetCount; i++)
        {
            named |= l.Lets[i].Worker == 3;
        }
        Console.WriteLine("  rota let go, the only cleaner: " + RotaLetText(l) + ", " + l.Rungs[1].HoursOf[3] + " h in the best week, the floor at " + l.Rungs[1].CleanLow + "; without them +" + RotaMoneyText(more));
        Check(c.Shop.Dirt.Known && l.Rungs[1].HoursOf[3] > 0 && l.LetTried > 0 && more >= RotaLadder.LetLeast && !named, "rota let go: the only cleaner stays though their wage is more than the dirt costs (" + RotaLetText(l) + ")");
    }

    private static void RotaLetGoNever()
    {
        // Every cashier but the two needed is fixed: nobody is named, and nobody fixed is tried.
        RotaCase c = RotaSpareCase(3);
        Array.Clear(c.Problem.Can, 2 * 2, 2);
        RotaLadderResult l = RotaClimb(c, RotaMode.StaffFirst);
        Check(l.LetCount == 0, "rota let go: somebody the planner leaves as they are is never named (" + RotaLetText(l) + ")");
        RotaCase held = RotaSpareCase(3);
        for (int w = 0; w < 3; w++)
        {
            held.Problem.Held[w * 7] = 1u << 3;
        }
        RotaLadderResult h = RotaClimb(held, RotaMode.StaffFirst);
        Check(h.LetCount == 0 && h.LetTried == 0, "rota let go: nor somebody with hours at a station the plan does not fill (" + RotaLetText(h) + ")");
    }

    private static void RotaLetGoGenerated()
    {
        int ladders = 0, named = 0, unsound = 0, changed = 0, unlike = 0, several = 0;
        string first = null;
        for (int seed = 1; seed <= 240; seed++)
        {
            int mode = seed % 3;
            RotaCase c = RotaGenCase(seed + 300);
            RotaLadderResult l = RotaClimb(c, mode), plain = RotaNoLetGo(RotaGenCase(seed + 300), mode), stepped = RotaClimb(RotaGenCase(seed + 300), mode, true);
            ladders++;
            named += l.LetCount;
            several += l.LetCount > 1 ? 1 : 0;
            RotaRung b = RotaSwapBase(l), end = c.Maker.LetWeek;
            bool ok = l.LetTried <= (RotaLadder.LetMost) * RotaLadder.LetTries && l.LetCount <= RotaLadder.LetMost && plain.LetCount == 0;
            long sum = 0;
            for (int i = 0; i < l.LetCount; i++)
            {
                RotaLet let = l.Lets[i];
                sum += let.Gain;
                ok &= let.Gain >= RotaLadder.LetLeast && RotaFitted(c.Problem, let.Worker) && b.HoursOf[let.Worker] > 0 && end.HoursOf[let.Worker] == 0 && let.Hours > 0;
                for (int k = 0; k < b.Hires; k++)
                {
                    ok &= b.Hire[k] != let.Group;
                }
                for (int j = 0; j < i; j++)
                {
                    ok &= l.Lets[j].Worker != let.Worker;
                }
            }
            if (l.LetCount > 0)
            {
                ok &= end.Sum.Net == b.Sum.Net + sum && end.Sum.Manned >= b.Sum.Manned && end.CleanShort <= b.CleanShort && c.Maker.GuardGap(end) <= c.Maker.GuardGap(b) && end.Out <= b.Out;
                for (int w = 0; w < c.Problem.Workers; w++)
                {
                    ok &= end.HoursOf[w] == 0 || RotaFit.Inside(c.Problem.Worker[w], end.HoursOf[w]);
                }
            }
            if (!ok)
            {
                unsound++;
                first = first ?? "seed " + seed + ": " + RotaLetText(l);
            }
            if (RotaLadderHash(l) != RotaLadderHash(plain) || RotaSwapHash(l) != RotaSwapHash(plain))
            {
                changed++;
                first = first ?? "seed " + seed + " rungs changed";
            }
            if (RotaLetText(l) != RotaLetText(stepped))
            {
                unlike++;
                first = first ?? "seed " + seed + ": " + RotaLetText(stepped) + " in steps against " + RotaLetText(l);
            }
        }
        Console.WriteLine("  rota let go, generated: " + ladders + " ladders, " + named + " people named, " + several + " ladder(s) with more than one");
        Check(unsound == 0 && changed == 0 && unlike == 0, "rota let go: over generated shops who is named is sound, the rungs and swaps are as without the phase, and steps change nothing (" + first + ")");
        Check(named > 0 && several > 0, "rota let go: and some shops do have people to do without (" + named + ")");
    }

    // Which plan's page names them, and how the app writes it.
    private static void RotaLetGoShown()
    {
        RotaLadderResult l = BriefSwapLadder(1, 2);
        l.Lets[0] = new RotaLet { Worker = 4, Gain = 42000, Hours = 35 };
        l.Lets[1] = new RotaLet { Worker = 2, Gain = 20000, Hours = 36 };
        l.LetCount = 2;
        Check(RotaBrief.LetCount(l, 1) == 2 && RotaBrief.LetCount(l, 0) == 0 && RotaBrief.LetCount(null, 0) == 0 && RotaBrief.LetOf(l, 1, 4) == 0 && RotaBrief.LetOf(l, 1, 2) == 1
              && RotaBrief.LetOf(l, 1, 3) == -1 && RotaBrief.LetOf(l, 0, 4) == -1, "rota let go: they are named on the recommended plan only, in the order they would go");
        l.LetCount = 99;
        Check(RotaBrief.LetCount(l, 1) == l.Lets.Length, "rota let go: a count past the array is held to it");
        string page = SurveySource("CompanyApp.RotaPlus.cs"), brief = SurveySource("CompanyApp.RotaBrief.cs");
        BriefRule("the summary names who the week does better without before the Replace rows", brief,
            c => SurveyOrder(MemberText(c, "private void RotaSummary("), "RotaLetRows(box, card, sheet, index, onPlan);", "RotaReplaceRows(box, card, sheet, index, onPlan);"),
            "RotaLetRows(box, card, sheet, index, onPlan);", string.Empty);
        BriefRule("a person's box says it too", brief, c => MemberText(c, "private bool RotaPerson(").Contains("RotaLetPerson(box, sheet, index, w);"), "RotaLetPerson(box, sheet, index, w);", string.Empty);
        BriefRule("rows past somebody no longer on the sheet are not written, since each counts on those before", page,
            c => MemberText(c, "private void RotaLetRows(").Contains("i < count && RotaReplaceWho(sheet, l.Lets[i].Worker); i++"), "&& RotaReplaceWho(sheet, l.Lets[i].Worker); i++", "; i++");
        BriefRule("a note under the rows says the planner lets nobody go itself", page,
            c => MemberText(c, "private void RotaLetRows(").Contains("_rotaLet.Count > 1 ? \"reallife_rota_brief_let_notes\" : \"reallife_rota_brief_let_note\""), "_rotaLet.Count > 1", "_rotaLet.Count > 9");
        bool fires = false;
        foreach (string file in new[] { "RotaLadder.LetGo.cs", "CompanyApp.RotaPlus.cs", "RotaPast.cs" })
        {
            string code = SurveySource(file);
            fires |= code.Contains("Fire") || code.Contains("RemoveEmployee") || code.Contains("Dismiss(");
        }
        Check(!fires, "rota let go: nothing in it dismisses anybody");
    }
}
