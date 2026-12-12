using System;
using RealLifeOverhaul.Economy;

// The owner hires and fires across many businesses and wants each one's staffing at a glance (F9, Company > Rota). StaffSurvey
// sums a finished rota sheet up into one row (hires worth it, heads short, surplus); the director keeps a row per business for
// the day, made by a background rota job. The director's part is read as source, each rule with a variant that must fail.
internal static partial class Program
{
    private static void StaffSurveyChecks()
    {
        SurveyHires();
        SurveyShorts();
        SurveyShortOf();
        SurveySurplus();
        SurveyEmpty();
        SurveyStamp();
        SurveyQueue();
        SurveyGap();
        SurveyCellWords();
        SurveyCellRules();
        SurveySources();
        SurveyKeyRules();
        StaffSurveyStatusChecks();
        SurveyReplaceChecks();
        SurveyRecalcChecks();
    }

    private static RotaLadderResult SurveyLadder(int hires, int stop, params int[] groups)
    {
        var l = new RotaLadderResult();
        l.Rungs[0].Kind = RotaRungKind.AsItIs;
        l.Rungs[1].Kind = RotaRungKind.Best;
        for (int i = 0; i < hires; i++)
        {
            RotaRung r = l.Rungs[2 + i];
            r.Kind = RotaRungKind.Hire;
            r.Hires = i + 1;
            for (int k = 0; k <= i; k++)
            {
                r.Hire[k] = groups[k];
            }
        }
        l.Count = 2 + hires;
        l.Recommended = l.Count - 1;   // the ladder advises its last rung, as a ladder whose every rung pays does
        l.Stop = stop;
        return l;
    }

    private static readonly string[] SurveyRoles = { "Cashier", "Stocker", "Cleaner" };

    private static void SurveyHires()
    {
        StaffSurvey none = StaffSurvey.Summarize("p", 5, 0, SurveyLadder(0, RotaEnd.Covered), null, SurveyRoles, new string[0], null);
        Check(!none.AsItIsAdvised && !StaffSurvey.Summarize("p", 5, 0, null, null, null, null, null).AsItIsAdvised && !StaffSurvey.None("p", 5, 0).AsItIsAdvised,
            "staff survey: the week as it is is advised only where the ladder says so, never for no ladder or a row not made");
        Check(none.Ready && none.HireCount == 0 && !none.HireMore && none.HireGroups.Length == 0 && none.HireSort == 0,
            "staff survey: no hire rung, no hire (shown as the dash)");
        StaffSurvey two = StaffSurvey.Summarize("p", 5, 0, SurveyLadder(2, RotaEnd.TooLittle, 0, 1), null, SurveyRoles, new string[0], null);
        Check(two.HireCount == 2 && !two.HireMore && two.HireGroups.Length == 2 && two.HireGroups[0] == "Cashier" && two.HireGroups[1] == "Stocker"
              && two.HireSort == 4, "staff survey: two hire rungs, the last one's roles in order");
        StaffSurvey same = StaffSurvey.Summarize("p", 5, 0, SurveyLadder(3, RotaEnd.TooLittle, 0, 0, 2), null, SurveyRoles, new string[0], null);
        Check(same.HireCount == 3 && same.HireGroups.Length == 2 && same.HireGroups[0] == "Cashier" && same.HireGroups[1] == "Cleaner",
            "staff survey: a role hired twice is named once");
        StaffSurvey most = StaffSurvey.Summarize("p", 5, 0, SurveyLadder(4, RotaEnd.Most, 0, 1, 0, 1), null, SurveyRoles, new string[0], null);
        StaffSurvey four = StaffSurvey.Summarize("p", 5, 0, SurveyLadder(4, RotaEnd.TooLittle, 0, 1, 0, 1), null, SurveyRoles, new string[0], null);
        Check(most.HireCount == 4 && most.HireMore && !four.HireMore && most.HireSort > four.HireSort && four.HireSort > two.HireSort,
            "staff survey: a ladder that ends at its limit is \"4+\", sorted above 4");
        StaffSurvey full = StaffSurvey.Summarize("p", 5, 0, SurveyLadder(0, RotaEnd.Most), null, SurveyRoles, new string[0], null);
        Check(full.HireCount == 0 && !full.HireMore, "staff survey: the limit with no hire (too many people for the planner) is no \"+\"");
        StaffSurvey odd = StaffSurvey.Summarize("p", 5, 0, SurveyLadder(2, RotaEnd.TooLittle, 7, -1), null, new[] { "Cashier", "" }, new string[0], null);
        Check(odd.HireGroups.Length == 1 && odd.HireGroups[0] == "?", "staff survey: a group without a role's name is a question mark, never a fault");
    }

    private static void SurveyShorts()
    {
        StaffSurvey s = StaffSurvey.Summarize("p", 5, 0, SurveyLadder(0, RotaEnd.Covered), new[] { 3, 0, 1, -2 }, SurveyRoles, new string[0], null);
        Check(s.Short.Length == 2 && s.Short[0].role == "Cashier" && s.Short[0].count == 3 && s.Short[1].role == "Cleaner" && s.Short[1].count == 1
              && s.ShortSort == 4, "staff survey: heads short by role, groups short of none left out");
        StaffSurvey merged = StaffSurvey.Summarize("p", 5, 0, SurveyLadder(0, RotaEnd.Covered), new[] { 2, 0, 1 }, new[] { "Cashier", "Stocker", "Cashier" },
            new string[0], null);
        Check(merged.Short.Length == 1 && merged.Short[0].count == 3, "staff survey: two groups of the same role are one line");
        StaffSurvey zero = StaffSurvey.Summarize("p", 5, 0, SurveyLadder(0, RotaEnd.Covered), new[] { 0, 0 }, SurveyRoles, new string[0], null);
        Check(zero.Short.Length == 0 && zero.ShortSort == 0, "staff survey: nobody short, no line (shown as the dash)");
    }

    // Short from the best week's uncovered paying hours, a full week of 40 a head, rounded up (StaffSurvey.ShortOf).
    private static void SurveyShortOf()
    {
        RotaLadderResult l = SurveyLadder(0, RotaEnd.TooLittle);
        l.Rungs[1].Uncovered = new[] { 57, 0, 1, 40, 41, -3 };
        int[] heads = StaffSurvey.ShortOf(l, 7);
        Check(heads.Length == 7 && heads[0] == 2 && heads[1] == 0 && heads[2] == 1 && heads[3] == 1 && heads[4] == 2 && heads[5] == 0 && heads[6] == 0,
            "staff survey: Short is the best week's uncovered hours over 40, rounded up, by group (" + string.Join(",", heads) + ")");
        Check(StaffSurvey.ShortOf(l, 2).Length == 2 && StaffSurvey.ShortOf(null, 3)[0] == 0 && StaffSurvey.ShortOf(l, -1).Length == 0,
            "staff survey: Short fits the groups asked for, and a missing ladder is short of nobody");
        RotaLadderResult noBest = SurveyLadder(0, RotaEnd.NoAdvice);
        noBest.Rungs[1].Kind = RotaRungKind.AsItIs;
        noBest.Rungs[1].Uncovered = new[] { 80 };
        Check(StaffSurvey.ShortOf(noBest, 1)[0] == 0, "staff survey: without a best week nobody is short");
        RotaLadderResult hired = SurveyLadder(3, RotaEnd.TooLittle, 0, 2, 0);
        hired.Rungs[1].Uncovered = new[] { 41, 0, 0 };
        int[] floor = StaffSurvey.ShortOf(hired, 3);
        Check(floor[0] == 2 && floor[1] == 0 && floor[2] == 1, "staff survey: Short is never below the hires advised for a role (" + string.Join(",", floor) + ")");
    }

    private static void SurveySurplus()
    {
        RotaLadderResult l = SurveyLadder(0, RotaEnd.Covered);
        RotaRung best = l.Rungs[1];
        best.Size(7);
        best.Workers = 6;   // the seventh is not in the week at all
        best.HoursOf[5] = 20;
        best.Left.Add(new RotaLeft { Worker = 0, Why = RotaClash.Shared });
        best.Left.Add(new RotaLeft { Worker = 1, Why = RotaClash.Service });
        best.Left.Add(new RotaLeft { Worker = 2, Why = RotaClash.Hours });
        l.Rungs[0].Size(7);   // the week as it is gives nobody hours: only the best week counts
        var names = new[] { "Anna", "Ben", "Cleo", "Dan", "Eve", "Finn", "Gus" };
        var fixedOf = new[] { false, false, false, false, true, false, false };
        StaffSurvey s = StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, names, fixedOf);
        Check(s.Surplus.Length == 4 && s.Surplus[0] == "Anna" && s.Surplus[1] == "Ben" && s.Surplus[2] == "Cleo" && s.Surplus[3] == "Dan" && s.SurplusSort == 4,
            "staff survey: surplus is the page's Not needed and No hours: left out for Shared, Service or their own Hours, or no hours in the best week; never a fixed desk or someone with hours");
        var cleoFixed = new[] { false, false, true, false, true, false, false };
        Check(StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, names, cleoFixed).Surplus.Length == 3, "staff survey: a fixed desk left out for their own Hours is no surplus");
        names[3] = null;
        Check(StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, names, null).Surplus[3] == "?"
              && StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, names, new bool[1]).Surplus.Length == 5,
            "staff survey: a missing name is a question mark; without the fixed list the desk counts too");
        l.Count = 1;
        Check(StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, names, fixedOf).Surplus.Length == 0, "staff survey: no best week, no surplus");
    }

    private static void SurveyEmpty()
    {
        StaffSurvey empty = StaffSurvey.Summarize(null, 9, 0, new RotaLadderResult(), new int[0], new string[0], new string[0], new bool[0]);
        StaffSurvey bare = StaffSurvey.Summarize("p", 9, 0, null, null, null, null, null);
        Check(empty.Ready && empty.Place == string.Empty && empty.HireCount == 0 && empty.Short.Length == 0 && empty.Surplus.Length == 0
              && bare.Ready && bare.HireGroups.Length == 0 && bare.Short.Length == 0 && bare.Surplus.Length == 0,
            "staff survey: a business with no staff and no stations, or nothing read, is all dashes and never a fault");
        StaffSurvey no = StaffSurvey.None("q", 9, 77);
        Check(!no.Ready && no.Place == "q" && no.Day == 9 && no.Roster == 77 && no.HireCount == 0 && no.Short.Length == 0 && no.Surplus.Length == 0
              && StaffSurvey.None(null, 1, 0).Place == string.Empty, "staff survey: a business the planner cannot plan is a row that is not ready");
        StaffSurvey gave = StaffSurvey.GaveUp("q", 9, 77);
        Check(!gave.Ready && gave.Retry && gave.Place == "q" && gave.Day == 9 && gave.Roster == 77 && gave.HireCount == 0 && gave.Short.Length == 0 && gave.Surplus.Length == 0
              && !no.Retry, "staff survey: a survey that gave up is a row of dashes marked to try again");
        Check(gave.Due(9, 77) && !no.Due(9, 77) && no.Due(10, 77) && no.Due(9, 78),
            "staff survey: a row is due when stale, and a row that gave up is due at once");
    }

    private static void SurveyStamp()
    {
        StaffSurvey s = StaffSurvey.Summarize("shop:1", 12, 345, SurveyLadder(0, RotaEnd.Covered), null, SurveyRoles, new string[0], null);
        Check(s.Place == "shop:1" && s.Day == 12 && s.Roster == 345 && !s.Stale, "staff survey: the row carries its business, day and roster");
        Check(!StaffSurvey.IsStale(12, 345, 12, 345) && StaffSurvey.IsStale(12, 345, 13, 345) && StaffSurvey.IsStale(12, 345, 12, 346),
            "staff survey: a row is stale on another day or with other staff, and only then");
        int ab = StaffSurvey.RosterAdd(StaffSurvey.RosterAdd(0, "a"), "b"), ba = StaffSurvey.RosterAdd(StaffSurvey.RosterAdd(0, "b"), "a");
        int ac = StaffSurvey.RosterAdd(StaffSurvey.RosterAdd(0, "a"), "c");
        Check(ab == ba && ab != ac && StaffSurvey.RosterAdd(0, "a") != 0 && StaffSurvey.RosterAdd(5, null) == 5 && StaffSurvey.RosterAdd(5, "") == 5
              && StaffSurvey.RosterAdd(0, "a") == StaffSurvey.RosterAdd(0, "a"),
            "staff survey: the roster is the same in any order and changes when one person is swapped for another");
    }

    // The queue as labels: S a survey, F a fill, M a manager's week, C a click (Show).
    private static string SurveyQueueOf(string jobs, string add, bool stepping, out bool restarted)
    {
        var list = new System.Collections.Generic.List<string>(jobs.Length == 0 ? new string[0] : jobs.Split(','));
        restarted = RotaQueue.Add(list, add, QueueKind, stepping);
        return string.Join(",", list);
    }

    private static int QueueKind(string label) => label[0] == 'S' ? RotaQueue.Survey : label[0] == 'F' ? RotaQueue.Fill : label[0] == 'H' ? RotaQueue.FillHours
        : label[0] == 'M' ? RotaQueue.Manager : label[0] == 'T' ? RotaQueue.Tell : RotaQueue.Show;

    private static void SurveyQueue()
    {
        Check(SurveyQueueOf("S1", "C", false, out bool r1) == "C,S1" && r1, "rota queue: a click goes before the one survey under way, which starts again after it");
        Check(SurveyQueueOf("S1,S2,S3", "C", false, out bool r2) == "C,S1,S2,S3" && r2, "rota queue: a click goes first; the survey it stopped is the next survey");
        Check(SurveyQueueOf("C1,S1", "C2", false, out bool r3) == "C1,C2,S1" && !r3, "rota queue: a click waits for the click under way, never for a survey");
        Check(SurveyQueueOf("F,S1", "C", false, out bool r4) == "F,C,S1" && !r4, "rota queue: a click waits for a fill under way, never for a survey");
        Check(SurveyQueueOf("S1,F,S2", "C", false, out bool r5) == "C,F,S1,S2" && r5, "rota queue: a fill queued behind a survey under way stays before it once a click stops it");
        Check(SurveyQueueOf("S1,S2", "F", false, out bool r6) == "F,S1,S2" && r6 && SurveyQueueOf("S1,S2", "H", false, out bool r6h) == "H,S1,S2" && r6h,
            "rota queue: the player's fills stop a survey under way like a click");
        Check(SurveyQueueOf("S1,S2", "M", false, out bool r6m) == "S1,M,S2" && !r6m && SurveyQueueOf("S1,S2", "T", false, out bool r6t) == "S1,T,S2" && !r6t,
            "rota queue: managers' weeks and test reports go before queued surveys, after the one under way");
        Check(SurveyQueueOf("S1,S2", "F", true, out bool r6s) == "S1,F,S2" && !r6s, "rota queue: a fill asked from inside a step waits for the survey under way");
        Check(SurveyQueueOf("C,S1", "F", false, out bool r6c) == "C,F,S1" && !r6c, "rota queue: a fill waits for a click under way");
        Check(RotaQueue.Preempts(RotaQueue.Show) && RotaQueue.Preempts(RotaQueue.Fill) && RotaQueue.Preempts(RotaQueue.FillHours)
              && !RotaQueue.Preempts(RotaQueue.Tell) && !RotaQueue.Preempts(RotaQueue.Manager) && !RotaQueue.Preempts(RotaQueue.Survey),
            "rota queue: only the planner page's jobs stop a survey");
        Check(SurveyQueueOf("F,S1", "S2", false, out bool r7) == "F,S1,S2" && !r7, "rota queue: a survey waits behind everything");
        Check(SurveyQueueOf("S1", "C", true, out bool r8) == "S1,C" && !r8, "rota queue: from inside a step the job under way is never moved");
        Check(SurveyQueueOf("", "C", false, out bool r9) == "C" && !r9 && SurveyQueueOf("", "S1", false, out _) == "S1", "rota queue: an empty queue takes any job");
        Check(SurveyQueueOf("C1,F", "C2", false, out _) == "C1,F,C2", "rota queue: jobs other than surveys keep their order");
    }

    private static void SurveyGap()
    {
        Check(StaffSurvey.Gap(0) == 1f && StaffSurvey.Gap(20) == 1f && StaffSurvey.Gap(-5) == 1f && StaffSurvey.Gap(40) == 2f && StaffSurvey.Gap(100) == 5f,
            "staff survey: the gap before the next survey is a second at least, fifty times the last read's milliseconds beyond");
    }

    private static void SurveyCellWords()
    {
        const string hireFormat = "{count} · {roles}", shortFormat = "{count} {role}", surplusFormat = "{count}: {names}";
        string dash = StaffSurveyCells.Dash, wait = StaffSurveyCells.Wait;
        Check(dash == "–" && wait == "…", "staff survey cells: a dash for nothing, three dots for not yet");
        var none = new StaffSurvey();
        Check(StaffSurveyCells.Hire(none, hireFormat) == dash && StaffSurveyCells.Short(none, shortFormat) == dash && StaffSurveyCells.Surplus(none, surplusFormat) == dash
              && StaffSurveyCells.Hire(null, hireFormat) == dash && StaffSurveyCells.Short(null, shortFormat) == dash && StaffSurveyCells.Surplus(null, surplusFormat) == dash,
            "staff survey cells: a business with nothing to hire, no heads short and nobody surplus (or no row) is all dashes");
        StaffSurvey two = StaffSurvey.Summarize("p", 5, 0, SurveyLadder(2, RotaEnd.Covered, 0, 1), null, SurveyRoles, new string[0], null);
        Check(StaffSurveyCells.Hire(two, hireFormat) == "2 · Cashier, Stocker", "staff survey cells: hire is the count and the roles");
        StaffSurvey more = StaffSurvey.Summarize("p", 5, 0, SurveyLadder(3, RotaEnd.Most, 0, 1, 2), null, SurveyRoles, new string[0], null);
        Check(more.HireMore && StaffSurveyCells.Hire(more, hireFormat) == "3+ · Cashier, Stocker, Cleaner",
            "staff survey cells: a ladder that ran to its limit prints its own count and a plus, not a fixed 4+");
        var heads = new StaffSurvey { Short = new[] { ("Cashier", 3), ("Stocker", 1) } };
        Check(StaffSurveyCells.Short(heads, shortFormat) == "3 Cashier, 1 Stocker" && StaffSurveyCells.Short(heads, "{role}: {count}") == "Cashier: 3, Stocker: 1",
            "staff survey cells: short lists the heads by role, the order of the text being the language's");
        var anna = new StaffSurvey { Surplus = new[] { "Anna", "Ben" } };
        Check(StaffSurveyCells.Surplus(anna, surplusFormat) == "2: Anna, Ben", "staff survey cells: surplus is the count and the names");
        var five = new StaffSurvey { Surplus = new[] { "A", "B", "C", "D", "E" } };
        Check(StaffSurveyCells.Surplus(five, surplusFormat) == "5: A, B, C, +2" && StaffSurveyCells.Surplus(new StaffSurvey { Surplus = new[] { "A", "B", "C" } }, surplusFormat) == "3: A, B, C",
            "staff survey cells: surplus names stop at three, the rest is a count");
        Check(five.SurplusSort == 5 && more.HireSort == 7 && two.HireSort == 4 && heads.ShortSort == 4,
            "staff survey cells: the columns sort by the counts, 3+ above 3");
    }
}
