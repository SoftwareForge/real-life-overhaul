using System;
using RealLifeOverhaul.Economy;

// Checks for staff gaps (Scripts/Economy/Company/GapNeedRules.cs, CompanyDirector.GapNeed.cs): a gap counts only what the staff
// planner can use, capped by the keep number; people fill it only by a main role the place wants, each role as often as wanted;
// "Replacing staff" off raises no gap; the manager page says when the keep number is above the need; every fill path goes through it.
internal static partial class Program
{
    private static void GapNeed()
    {
        GapNeedHires();
        GapNeedTarget();
        GapNeedWants();
        GapNeedWiring();
    }

    private static StaffSurvey GapSurvey(int roster, int hires, int surplus, bool ready = true)
    {
        var s = new StaffSurvey { Place = "p", Day = 3, Roster = roster, Ready = ready, HireCount = hires, Surplus = new string[surplus] };
        s.HireBy = hires > 0 ? new[] { ("Cleaner", hires) } : new (string role, int count)[0];
        return s;
    }

    private static void GapNeedHires()
    {
        Check(GapNeedRules.Hires(null, 5) == GapNeedRules.Unknown && GapNeedRules.Hires(GapSurvey(4, 2, 0), 5) == GapNeedRules.Unknown,
            "gap need: no survey, or one of other staff, knows no gap");
        StaffSurvey retry = StaffSurvey.GaveUp("p", 3, 5);
        Check(GapNeedRules.Hires(retry, 5) == GapNeedRules.Unknown && GapNeedRules.Hires(StaffSurvey.None("p", 3, 5), 5) == GapNeedRules.Unplanned,
            "gap need: a survey that gave up knows nothing; one the planner cannot plan leaves the keep number standing");
        Check(GapNeedRules.Hires(GapSurvey(5, 0, 0), 5) == 0 && GapNeedRules.Hires(GapSurvey(5, 3, 1), 5) == 3,
            "gap need: a planned survey of today's staff gives the hires it recommends");
        Check(GapNeedRules.Needed(GapSurvey(5, 2, 1), 8, 5) == 9 && GapNeedRules.Needed(GapSurvey(5, 0, 0), 8, 5) == 8
              && GapNeedRules.Needed(GapSurvey(4, 0, 0), 8, 5) == GapNeedRules.Unknown && GapNeedRules.Needed(StaffSurvey.None("p", 3, 5), 8, 5) == GapNeedRules.Unknown
              && GapNeedRules.Needed(GapSurvey(5, 0, 12), 8, 5) == 0,
            "gap need: needed now is the staff the best week gives hours plus the hires, never under nothing, unknown without a planned survey");
        Check(GapNeedRules.KeepOver(12, 8) && !GapNeedRules.KeepOver(8, 8) && !GapNeedRules.KeepOver(6, 8) && !GapNeedRules.KeepOver(12, GapNeedRules.Unknown),
            "gap need: the hint shows only where the keep number is above a known need");
    }

    private static void GapNeedTarget()
    {
        // The case from play: 24H Fitness UT keeps 12, runs fully with 8, the planner recommends nobody.
        Check(GapNeedRules.Target(12, 8, 0) == 8, "gap need: a gym that keeps 12 and runs fully with 8 has no gap");
        Check(GapNeedRules.Target(12, 8, 2) == 10 && GapNeedRules.Target(12, 8, 9) == 12 && GapNeedRules.Target(6, 4, 1) == 5,
            "gap need: the gap is the hires the planner recommends, never past the keep number");
        Check(GapNeedRules.Target(12, 8, GapNeedRules.Unplanned) == 12 && GapNeedRules.Target(0, 8, GapNeedRules.Unplanned) == 0,
            "gap need: unplanned, the keep number as before; without a keep number no gap");
        Check(GapNeedRules.Target(12, 8, GapNeedRules.Unknown) == 8 && GapNeedRules.Target(0, 8, 3) == 0 && GapNeedRules.Target(5, -1, 2) == 2,
            "gap need: no gap known is no gap; a keep number of none is none");
        bool fine = true;
        for (int keep = 0; keep <= 25; keep++)
        {
            for (int staff = 0; staff <= 25; staff++)
            {
                for (int hires = -2; hires <= 12; hires++)
                {
                    int t = GapNeedRules.Target(keep, staff, hires);
                    fine &= t >= 0 && t <= Math.Max(keep, staff) && (keep > 0 || t == 0) && (hires < 0 || t <= staff + hires || t <= staff);
                }
            }
        }
        Check(fine, "gap need: over every keep number, staff and hires the target is never past the keep number or the staff plus the hires");
    }

    private static void GapNeedWants()
    {
        GapWants w = GapWants.Counted(new[] { ("Cleaner", 1), ("Fitness instructor", 2), ("Cleaner", 1), ("", 3), ("Cashier", 0) });
        Check(w.Count == 2 && w.Allows("Cleaner") && w.Allows("Fitness instructor") && !w.Allows("Security guard") && !w.Allows("Cashier") && !w.Allows(null),
            "gap wants: only the survey's hired roles fill the gap; a security guard never fills a gym's");
        w.Took("Cleaner");
        bool oneLeft = w.Allows("Cleaner");
        w.Took("Cleaner");
        w.Took("Cleaner");
        Check(oneLeft && !w.Allows("Cleaner") && w.Allows("Fitness instructor") && w.Left == 2, "gap wants: each person taken uses up one count of their role, never under none");
        GapWants any = GapWants.AnyOf(new[] { "Cashier", "Cleaner", "Cashier", null });
        any.Took("Cashier");
        any.Took("Cashier");
        Check(any.Count == 2 && any.Allows("Cashier") && any.Allows("Cleaner") && !any.Allows("Security guard"),
            "gap wants: without a survey any role a station takes, as often as the gap lasts; no other");
        Check(GapWants.Counted(new[] { ("Cleaner", 2), ("Cashier", 1) }).Left == 3 && any.Left > 1000, "gap wants: how many more may come, counted or not");
        GapWants within = GapWants.Counted(new[] { ("?", 2), ("Cash register", 1), ("Cleaner", 1) }, GapWants.AnyOf(new[] { "Cleaner", "Cashier" }));
        Check(within.Count == 1 && within.Left == 1 && !within.Allows("?"), "gap wants: a survey role no station takes is left out, so it holds no gap nobody can fill");
        GapWants back = GapWants.Counted(new (string role, int count)[0]);
        back.Gave("Cashier");
        bool gave = back.Allows("Cashier") && back.Left == 1;
        back.Took("Cashier");
        any.Gave("Waiter");
        Check(gave && !back.Allows("Cashier") && !any.Allows("Waiter"), "gap wants: a late one let go makes their role wanted once more; uncounted wants stay as they are");
        Check(GapWants.Counted(null).Count == 0 && !GapWants.AnyOf(null).Allows("Cleaner"), "gap wants: none named, nobody fills");
    }

    // Every fill path goes through the target and the wants; the watch asks for "Replacing staff"; the page shows the hint.
    private static void GapNeedWiring()
    {
        string esc = ModSource(@"Economy\Company\CompanyDirector.Escalations.cs");
        string hier = ModSource(@"Economy\Company\CompanyDirector.Hierarchy.cs");
        string regions = ModSource(@"Economy\Company\CompanyDirector.Regions.cs");
        string decisions = ModSource(@"Economy\Company\CompanyDirector.ManagerDecisions.cs");
        string glue = ModSource(@"Economy\Company\CompanyDirector.GapNeed.cs");
        string app = ModSource(@"Economy\Company\CompanyApp.Managers.cs");
        string watch = MemberText(esc, "private void WatchPlace(");
        Check(watch.Contains("GapWatch(mp, out int keepNow)") && !watch.Contains("staff < m.Keep"),
            "gap need wiring: the day's watch counts the gap against the target, not the keep number");
        Check(MemberText(glue, "private bool GapWatch(").Contains("ManagerRules.Has(m.Tasks, ManagerTask.Hiring)"),
            "gap need wiring: with Replacing staff off no gap is raised and an open one clears");
        Check(MemberText(esc, "private bool GapFilled(").Contains("GapClosed(mp)") && MemberText(glue, "private bool GapClosed(").Contains("known &&") && MemberText(esc, "private void HireFromRegion(").Contains("KeepNow(mp)")
              && MemberText(esc, "internal int FillGap(").Contains("KeepNow(mp)") && !MemberText(esc, "internal int FillGap(").Contains("< m.Keep"),
            "gap need wiring: the holders fill up to the target");
        string boards = MemberText(esc, "private int HireFromBoards("), move = MemberText(esc, "private bool MoveOne(");
        Check(boards.Contains("GapKeep(mp, _boards)") && boards.Contains("GapTook(mp, e)") && !boards.Contains("< m.Keep")
              && move.Contains("GapWantsOf(mp)") && move.Contains("GapTakes(wants, _movable[k])") && move.Contains("GapTook(mp, pick)"),
            "gap need wiring: the region's boards and moves take only wanted roles, each used up");
        string own = MemberText(hier, "private int HireOwnBoard("), now = MemberText(hier, "public void HierarchyFillNow(");
        Check(own.Contains("GapKeep(mp, _candidates)") && own.Contains("KeepNow(mp)") && !own.Contains("< m.Keep") && now.Contains("KeepNow(mp)") && !now.Contains("Own.Keep"),
            "gap need wiring: the place's own board and its Fill press go by the target and the wants");
        Check(regions.Contains("KeepNow(mp)") && !regions.Contains("mp.Place.Staff < mp.Own.Keep") && !regions.Contains("mp.Own.Keep <= mp.Place.Staff"),
            "gap need wiring: the regional Fill gaps press goes by the target");
        Check(MemberText(decisions, "private void DecideHiring(").Contains("KeepNow(mp)") && MemberText(decisions, "private int ReadCandidates(").Contains("GapKeep(mp, _candidates)")
              && MemberText(decisions, "private bool TakeCandidate(").Contains("GapTook(_letGoFor, e)"),
            "gap need wiring: the manager's own hiring goes by the target and the wants");
        Check(MemberText(decisions, "private bool HasReplacement(").Contains("_lateRole = LateRole(mp)") && MemberText(decisions, "private bool LetGoLate(").Contains("GapGave(mp, role)")
              && MemberText(glue, "internal void GapKeep(").Contains("role != _lateRole"),
            "gap need wiring: a late one is let go only for somebody of their own role, and that role is wanted once more for the hire");
        Check(MemberText(glue, "private int GapState(").Contains("RotaPlaceAt(place) != null") && MemberText(glue, "private int GapState(").Contains("GapWants.Counted(s.HireBy, StationWants(mp))")
              && MemberText(ModSource(@"Economy\Company\CompanyDirector.Survey.cs"), "private void SurveyStop(").Contains("GapForget();"),
            "gap need wiring: a place past the planner's keeps its keep number, a role no station takes holds no gap, a loaded save forgets the needs");
        Check(MemberText(app, "private void WriteTask(").Contains("_director.KeepOverNote(place)") || app.Contains("_director.KeepOverNote(place)"),
            "gap need wiring: the manager page says when the keep number is above the need");
    }
}
