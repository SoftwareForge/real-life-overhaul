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
        SurveySurplus();
        SurveyEmpty();
        SurveyStamp();
        SurveySources();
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
        l.Stop = stop;
        return l;
    }

    private static readonly string[] SurveyRoles = { "Cashier", "Stocker", "Cleaner" };

    private static void SurveyHires()
    {
        StaffSurvey none = StaffSurvey.Summarize("p", 5, 0, SurveyLadder(0, RotaEnd.Covered), null, SurveyRoles, new string[0], null);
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
        Check(s.Surplus.Length == 3 && s.Surplus[0] == "Anna" && s.Surplus[1] == "Ben" && s.Surplus[2] == "Dan" && s.SurplusSort == 3,
            "staff survey: surplus is left out for Shared or Service, or no hours in the best week; never their own Hours, a fixed desk or someone with hours");
        names[3] = null;
        Check(StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, names, null).Surplus[2] == "?"
              && StaffSurvey.Summarize("p", 5, 0, l, null, SurveyRoles, names, new bool[1]).Surplus.Length == 4,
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

    private static void SurveySources()
    {
        string jobs = SurveySource("CompanyDirector.RotaJobs.cs"), survey = SurveySource("CompanyDirector.Survey.cs"), rota = SurveySource("CompanyDirector.Rota.cs");
        string game = SurveySource("RotaGame.cs"), pure = SurveySource("StaffSurvey.cs"), app = SurveySource("CompanyApp.cs");
        Check(jobs.Length > 0 && survey.Length > 0 && rota.Length > 0 && game.Length > 0 && pure.Length > 0 && app.Length > 0, "staff survey: the sources are found");

        SurveyRule("the player's click goes before a survey under way (never inside a step) and every other job before queued surveys", jobs,
            c => MemberText(c, "private void RotaAsk(").Contains("if (kind == JobShow && _rotaJobs.Count > 0 && _rotaJobs[0].Kind == JobSurvey && !_rotaStepping)")
                 && MemberText(c, "private void RotaAsk(").Contains("_rotaJobs.Add(_rotaJobs[0]);")
                 && MemberText(c, "private void RotaAsk(").Contains("at = _rotaJobs[i].Kind == JobSurvey ? i : at;")
                 && MemberText(c, "private void RotaAsk(").Contains("_rotaJobs.Insert(at, new RotaJob"),
            "_rotaJobs.Insert(at, new RotaJob", "_rotaJobs.Insert(_rotaJobs.Count, new RotaJob");
        SurveyRule("a click inside a step never moves the job that runs", jobs,
            c => MemberText(c, "private void RotaAsk(").Contains("&& !_rotaStepping)") && SurveyOrder(MemberText(c, "private bool RotaSlice()"), "_rotaStepping = true;", "done = RotaStep(job);", "_rotaStepping = false;"),
            " && !_rotaStepping)", ")");
        SurveyRule("a survey works on a sheet of its own and never spoils the player's", jobs,
            c => MemberText(c, "private bool RotaStep(RotaJob job)").Contains("RotaSheet sheet = survey ? SurveySheet() : _rotaSheet;")
                 && MemberText(c, "private bool RotaAgain(").Contains("if (job.Kind != JobSurvey)"),
            "RotaSheet sheet = survey ? SurveySheet() : _rotaSheet;", "RotaSheet sheet = _rotaSheet;");
        SurveyRule("a survey ends after its ladder: it keeps the row and writes nothing", jobs,
            c => SurveyOrder(MemberText(c, "private bool RotaStep(RotaJob job)"), "if (survey)\n                    {\n                        RotaCheck(place, sheet);\n                        SurveyKeep(place, sheet);\n                        return true;",
                "_rotaSheetGood = true;", "SurveyKeep(place, sheet);   // any full ladder"),
            "                        SurveyKeep(place, sheet);\n                        return true;   // a survey writes nothing", "                        SurveyKeep(place, sheet);");
        SurveyRule("any full ladder of the player's or a manager's keeps the row too", jobs,
            c => SurveyOrder(MemberText(c, "private bool RotaStep(RotaJob job)"), "RotaPlansLog(place, sheet, false);", "SurveyKeep(place, sheet);   // any full ladder"),
            "SurveyKeep(place, sheet);   // any full ladder", "// any full ladder");
        SurveyRule("a survey that keeps changing gives up quietly: no notice to the player", jobs,
            c => SurveyOrder(MemberText(c, "private bool RotaAgain("), "if (job.Kind == JobSurvey)\n            {\n                return true;", "Notify("),
            "if (job.Kind == JobSurvey)\n            {\n                return true;", "if (false)\n            {\n                return true;");
        SurveyRule("a fault of a survey's own switches the overview off, never the planner", jobs,
            c => SurveyOrder(MemberText(c, "private bool RotaSlice()"), "if (job.Kind == JobSurvey && (_rotaStage == StageWrite || at == null))", "SurveyFault(", "RotaFault("),
            "if (job.Kind == JobSurvey && (_rotaStage == StageWrite || at == null))", "if (false)");
        SurveyRule("the off switch logs one line and takes off only queued surveys, never the one its slice removes", survey,
            c => MemberText(c, "private void SurveyFault(").Contains("_surveyOff = true;") && MemberText(c, "private void SurveyFault(").Contains("i >= 1; i--")
                 && Occurs(MemberText(c, "private void SurveyFault("), "Logger?.") == 1 && MemberText(c, "private void SurveyFault(").Contains("if (_surveyOff)")
                 && c.Contains("internal bool SurveyOn => RotaOn && !_surveyOff;"),
            "i >= 1; i--", "i >= 0; i--");
        SurveyRule("a finished survey redraws only the Rota list, and never the kit's face", jobs,
            c => MemberText(c, "private bool RotaSlice()").Contains("(job.Kind != JobSurvey || _view.ShowsRotaList)")
                 && MemberText(c, "private bool RotaSlice()").Contains("if (job.Kind != JobTell && job.Kind != JobSurvey)"),
            "(job.Kind != JobSurvey || _view.ShowsRotaList)", "true");
        Check(app.Contains("internal bool ShowsRotaList => Showing && _ready && _tab == CompanyDirector.TabRota && _pick == null;"), "staff survey: the app says when its Rota list is on screen");
        SurveyRule("the background pass waits for an empty queue and a gap, and allocates nothing a frame", survey,
            c => SurveyOrder(MemberText(c, "private IEnumerator SurveyPace()"), "if (_rotaJobs.Count > 0)", "UnityEngine.Time.unscaledTime >= next && !SurveyNext()", "yield return null;")
                 && !MemberText(c, "private IEnumerator SurveyPace()").Contains("new ") && MemberText(c, "private IEnumerator SurveyPace()").Contains("_surveyPacing = false;")
                 && MemberText(c, "private void SurveyRead()").Contains("if (stale && !_surveyPacing)") && MemberText(c, "private void SurveyRead()").Contains("StartCoroutine(Guard.Routine(SurveyPace()));"),
            "if (_rotaJobs.Count > 0)", "if (false)");
        SurveyRule("a business is asked for once between two readings of the places, so a failing one never loops", survey,
            c => MemberText(c, "private void SurveyAsk(").Contains("if (_surveyTried.Add(place.Place))") && MemberText(c, "private void SurveyRead()").Contains("_surveyTried.Clear();")
                 && MemberText(c, "private bool SurveyNext()").Contains("!_surveyTried.Contains(p.Place) && SurveyStale(p)"),
            "if (_surveyTried.Add(place.Place))", "if (true)");
        SurveyRule("a staff change queues that business's row at once", survey,
            c => MemberText(c, "private void SurveyRead()").Contains("if (_surveys.TryGetValue(p.Place, out StaffSurvey s) && s.Roster != p.Roster)"),
            "s.Roster != p.Roster", "false");
        SurveyRule("the roster is counted with the staff of each place", game,
            c => c.Contains("place.Roster = StaffSurvey.RosterAdd(place.Roster, e.id);") && c.Contains("place.Staff = place.Roster = 0;"),
            "place.Staff = place.Roster = 0;", "place.Staff = 0;");
        SurveyRule("the places read start the cache's pass, a stop empties it", rota,
            c => SurveyOrder(MemberText(c, "partial void RotaRead()"), "RotaGame.ReadPlaces(_rotaPlaces, _rotaPool);", "return;", "SurveyRead();") && MemberText(c, "partial void RotaStop()").Contains("SurveyStop();"),
            "SurveyStop();", string.Empty);
        SurveyRule("the page's 'working' is not set by a survey", rota,
            c => MemberText(c, "internal bool RotaWorking(string place)").Contains("_rotaJobs[i].Place == place && _rotaJobs[i].Kind != JobSurvey"),
            " && _rotaJobs[i].Kind != JobSurvey", string.Empty);
        SurveyRule("a stale row is still given (marked) and queued", survey,
            c => MemberText(c, "internal StaffSurvey SurveyOf(string place)").Contains("s.Stale = at == null || StaffSurvey.IsStale(s.Day, s.Roster, Save.Day, at.Roster);")
                 && MemberText(c, "internal StaffSurvey SurveyOf(string place)").Contains("if (at != null && (s == null || s.Stale))"),
            "if (at != null && (s == null || s.Stale))", "if (at != null && s == null)");
        SurveyRule("the heads short are read from the sheet in one place, the pure part takes counts", survey,
            c => c.Contains("private static int[] SurveyShort(RotaSheet sheet)") && MemberText(c, "private void SurveyKeep(").Contains("SurveyShort(sheet)")
                 && !pure.Contains("RotaRole") && pure.Contains("int[] shortOf"),
            "SurveyShort(sheet)", "null");
        Check(Lines(jobs) <= 500 && Lines(survey) <= 500 && Lines(pure) <= 500 && Lines(rota) <= 500, "staff survey: each file stays under 500 lines");
    }

    // A file of the company's as text, its line ends made one kind.
    private static string SurveySource(string file) => ModSource(@"Economy\Company\" + file).Replace("\r\n", "\n");

    // A rule holds for the source and fails for a variant of it, so the rule can see what it guards.
    private static void SurveyRule(string what, string code, Func<string, bool> rule, string from, string to)
    {
        string variant = code.Replace(from, to);
        Check(rule(code), "staff survey: " + what);
        Check(variant != code && !rule(variant), "staff survey: a variant breaking it is found (" + what + ")");
    }

    // True when the texts stand in this order.
    private static bool SurveyOrder(string code, params string[] texts)
    {
        int at = -1;
        foreach (string t in texts)
        {
            at = code.IndexOf(t, at + 1, StringComparison.Ordinal);
            if (at < 0)
            {
                return false;
            }
        }
        return true;
    }
}
