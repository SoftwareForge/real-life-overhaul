using System;

// The staff overview's director side (CompanyDirector.Survey, .SurveyJob and its hooks in the rota jobs) runs only in the
// game, so it is read as source: each rule is run on the source and on a variant that breaks it, which must fail.
internal static partial class Program
{
    private static void SurveySources()
    {
        string jobs = SurveySource("CompanyDirector.RotaJobs.cs"), survey = SurveySource("CompanyDirector.Survey.cs"), job = SurveySource("CompanyDirector.SurveyJob.cs");
        string rota = SurveySource("CompanyDirector.Rota.cs"), game = SurveySource("RotaGame.cs"), pure = SurveySource("StaffSurvey.cs"), app = SurveySource("CompanyApp.cs");
        string director = SurveySource("CompanyDirector.cs");
        Check(jobs.Length > 0 && survey.Length > 0 && job.Length > 0 && rota.Length > 0 && game.Length > 0 && pure.Length > 0 && app.Length > 0 && director.Length > 0,
            "staff survey: the sources are found");
        SurveyQueueRules(jobs, rota);
        SurveyJobRules(jobs, job);
        SurveyPaceRules(survey, job, jobs, app);
        SurveyStaffRules(survey, game, rota, app, director);
        Check(SurveyLines(jobs) <= 400 && SurveyLines(survey) <= 400 && SurveyLines(job) <= 400 && SurveyLines(pure) <= 400, "staff survey: each file stays under 400 lines");
    }

    private static void SurveyQueueRules(string jobs, string rota)
    {
        SurveyRule("every job is queued by the tested order (RotaQueue), and a click that stops a survey starts the head again", jobs,
            c => MemberText(c, "private void RotaAsk(").Contains("if (RotaQueue.Add(_rotaJobs, new RotaJob { Place = place, Kind = kind, Test = test, Rung = rung, Stamp = stamp }, KindOf, _rotaStepping))\n            {\n                RotaBegin();"),
            "KindOf, _rotaStepping))\n            {\n                RotaBegin();", "KindOf, _rotaStepping))\n            {");
        SurveyRule("a click inside a step never moves the job that runs", jobs,
            c => c.Contains("KindOf, _rotaStepping))") && SurveyOrder(MemberText(c, "private bool RotaSlice()"), "_rotaStepping = true;", "done = RotaStep(job);", "_rotaStepping = false;"),
            "KindOf, _rotaStepping))", "KindOf, false))");
        SurveyRule("the job kinds are the queue's", rota,
            c => c.Contains("JobShow = RotaQueue.Show, JobFill = RotaQueue.Fill") && c.Contains("JobSurvey = RotaQueue.Survey;"),
            "JobSurvey = RotaQueue.Survey;", "JobSurvey = 5;");
        SurveyRule("the page's 'working' is not set by a survey", rota,
            c => MemberText(c, "internal bool RotaWorking(string place)").Contains("_rotaJobs[i].Place == place && _rotaJobs[i].Kind != JobSurvey"),
            " && _rotaJobs[i].Kind != JobSurvey", string.Empty);
    }

    private static void SurveyJobRules(string jobs, string job)
    {
        SurveyRule("a survey takes its own steps on its own sheet, before the page's sheet is touched", jobs,
            c => SurveyOrder(MemberText(c, "private bool RotaStep(RotaJob job)"), "if (job.Kind == JobSurvey)\n            {\n                return SurveyStep(job);", "RotaSheet sheet = _rotaSheet;"),
            "                return SurveyStep(job);\n", string.Empty);
        SurveyRule("a survey's steps read, advise and climb the ladder as the page does, and end in the row, never a write", job,
            c => MemberText(c, "private bool SurveyStep(RotaJob job)").Contains("SurveyStage(RotaPlaceAt(job.Place), SurveySheet())")
                 && SurveyOrder(MemberText(c, "private bool SurveyStage("), "SurveyReadSheet(sheet, place);", "RotaRate(sheet, place);", "_rotaLadder.Step(", "RotaCheck(place, sheet);\n                    SurveyKeep(place, sheet);\n                    return true;")
                 && !c.Contains("RotaWrite(") && !c.Contains("_rotaSheetGood") && !c.Contains("_rotaUnread.Add") && !c.Contains("_rotaFailed[") && !c.Contains("Notify("),
            "                    SurveyKeep(place, sheet);\n                    return true;\n            }", "                    return true;\n            }");
        SurveyRule("any full ladder of the player's or a manager's keeps the row too", jobs,
            c => SurveyOrder(MemberText(c, "private bool RotaStep(RotaJob job)"), "RotaPlansLog(place, sheet, false);", "SurveyKeep(place, sheet);   // any full ladder"),
            "SurveyKeep(place, sheet);   // any full ladder", "// any full ladder");
        SurveyRule("a survey that keeps changing gives up quietly after the restarts a job has, leaving dashes tried again later", job,
            c => MemberText(c, "private bool SurveyStage(").Contains("return ++_rotaRestarts > RotaRestartsMost && SurveyGaveUp(place);")
                 && SurveyOrder(MemberText(c, "private bool SurveyGaveUp(RotaPlace place)"), "_surveys[place.Place] = StaffSurvey.GaveUp(place.Place, Save.Day, place.Roster);", "return true;"),
            "RotaRestartsMost && SurveyGaveUp(place);", "RotaRestartsMost;");
        SurveyRule("a row that gave up is due again at the next reading (the once-a-reading rule keeps it from looping)", SurveySource("CompanyDirector.Survey.cs"),
            c => MemberText(c, "private bool SurveyStale(RotaPlace place)").Contains("s.Due(Save.Day, place.Roster)"),
            "s.Due(Save.Day, place.Roster)", "StaffSurvey.IsStale(s.Day, s.Roster, Save.Day, place.Roster)");
        SurveyRule("a fault in a survey's work costs that row: dashes, one line a session, the page's sheet and marks left alone", jobs + job,
            c => SurveyOrder(MemberText(c, "private bool RotaSlice()"), "if (job.Kind == JobSurvey)\n                {\n                    SurveyCaught(at, e);", "RotaFault(", "RotaUnreadable(", "RotaPlannerFailed(")
                 && SurveyOrder(MemberText(c, "private void SurveyCaught("), "SurveyRelease();", "SurveyNone(place);", "if (!_surveyToldFault)", "_surveyToldFault = true;")
                 && Occurs(MemberText(c, "private void SurveyCaught("), "Logger?.") == 1,
            "if (job.Kind == JobSurvey)\n                {\n                    SurveyCaught(at, e);", "if (false)\n                {\n                    SurveyCaught(at, e);");
        SurveyRule("the survey sheet lets go of the game's objects whenever a survey ends", job,
            c => MemberText(c, "private bool SurveyStep(RotaJob job)").Contains("if (done)\n            {\n                SurveyRelease();")
                 && MemberText(c, "private void SurveyRelease()").Contains("_surveySheet.Workers.Clear();") && MemberText(c, "private void SurveyRelease()").Contains("_surveySheet.Reg = null;"),
            "if (done)\n            {\n                SurveyRelease();", "if (done)\n            {");
        SurveyRule("the read of the game is timed in the session record and by its own clock, and told once after ten", job,
            c => SurveyOrder(MemberText(c, "private void SurveyReadSheet("), "_surveyClock.Restart();", "using (HotSpots.Time(HotSurveyRead))", "RotaReadSheet(sheet, place);", "_surveyReadMs = ms;")
                 && MemberText(c, "private void SurveyReadSheet(").Contains("if (_surveyReads >= SurveyToldAfter && !_surveyToldReads && Verbose)")
                 && c.Contains("private const int SurveyToldAfter = 10;") && c.Contains("private float SurveyGap() => StaffSurvey.Gap(_surveyReadMs);"),
            "_surveyReadMs = ms;", string.Empty);
    }

    private static void SurveyPaceRules(string survey, string job, string jobs, string app)
    {
        SurveyRule("the background pass starts a survey only on an empty queue after the gap, and allocates nothing a frame", survey,
            c => SurveyOrder(MemberText(c, "private IEnumerator SurveyPace()"), "if (_rotaJobs.Count > 0)", "next = now + SurveyGap();", "else if (_surveyMore && now >= next)", "yield return null;")
                 && !MemberText(c, "private IEnumerator SurveyPace()").Contains("new ") && MemberText(c, "private IEnumerator SurveyPace()").Contains("_surveyPacing = false;"),
            "next = now + SurveyGap();", string.Empty);
        SurveyRule("the Rota list asking wakes the paced pass, never queues every business at once", survey,
            c => MemberText(c, "internal void SurveyAll()").Contains("SurveyWake();") && !MemberText(c, "internal void SurveyAll()").Contains("SurveyAsk(")
                 && MemberText(c, "internal StaffSurvey SurveyOf(string place)").Contains("if (at != null && (s == null || s.Stale))\n                {\n                    SurveyWake();")
                 && MemberText(c, "private void SurveyWake()").Contains("StartCoroutine(Guard.Routine(SurveyPace()));"),
            "SurveyWake();\n            }\n        }\n\n        /// <summary>\n        /// Every business worked out again", "for (int i = 0; i < _rotaPlaces.Count; i++) { SurveyAsk(_rotaPlaces[i]); }\n            }\n        }\n\n        /// <summary>\n        /// Every business worked out again");
        SurveyRule("a stale row is still given, marked", survey,
            c => MemberText(c, "internal StaffSurvey SurveyOf(string place)").Contains("s.Stale = at == null || StaffSurvey.IsStale(s.Day, s.Roster, Save.Day, at.Roster) || _surveyForced.Contains(place);"),
            "s.Stale = at == null || ", "s.Stale = ");
        SurveyRule("finished surveys redraw only the Rota list, at most once a second, and never the kit's face", jobs + survey,
            c => SurveyOrder(MemberText(c, "private bool RotaSlice()"), "if (job.Kind == JobSurvey)\n                {\n                    SurveyDone();", "else if (job.Kind != JobTell)", "&& job.Kind != JobSurvey)")
                 && MemberText(c, "private IEnumerator SurveyPace()").Contains("if (_surveyRedraw && now >= _surveyRedrawAt + SurveyRedrawSeconds)")
                 && MemberText(c, "private void SurveyRedrawNow(").Contains("if (_view != null && _view.ShowsRotaList)") && c.Contains("private const float SurveyRedrawSeconds = 1f;"),
            "if (_surveyRedraw && now >= _surveyRedrawAt + SurveyRedrawSeconds)", "if (_surveyRedraw)");
        Check(app.Contains("internal bool ShowsRotaList => Showing && _ready && _tab == CompanyDirector.TabRota && _pick == null;"), "staff survey: the app says when its Rota list is on screen");
        SurveyRule("a business is asked for once between two readings of the places, so a failing one never loops", survey,
            c => MemberText(c, "private void SurveyAsk(").Contains("if (_surveyTried.Add(place.Place))") && MemberText(c, "private void SurveyRead()").Contains("_surveyTried.Clear();")
                 && MemberText(c, "private bool SurveyNext()").Contains("!_surveyTried.Contains(p.Place) && SurveyStale(p)"),
            "if (_surveyTried.Add(place.Place))", "if (true)");
        SurveyRule("the off switch logs one line and takes off only queued surveys, never the one its slice removes", survey,
            c => MemberText(c, "private void SurveyFault(").Contains("_surveyOff = true;") && MemberText(c, "private void SurveyFault(").Contains("i >= 1; i--")
                 && Occurs(MemberText(c, "private void SurveyFault("), "Logger?.") == 1 && MemberText(c, "private void SurveyFault(").Contains("if (_surveyOff)")
                 && c.Contains("internal bool SurveyOn => RotaOn && !_surveyOff;"),
            "i >= 1; i--", "i >= 0; i--");
        SurveyRule("the heads short are read from the sheet in one place, the pure part takes counts", survey,
            c => c.Contains("private static int[] SurveyShort(RotaSheet sheet)") && MemberText(c, "private void SurveyKeep(").Contains("SurveyShort(sheet)")
                 && !SurveySource("StaffSurvey.cs").Contains("RotaRole") && SurveySource("StaffSurvey.cs").Contains("int[] shortOf"),
            "SurveyShort(sheet)", "null");
    }

    private static void SurveyStaffRules(string survey, string game, string rota, string app, string director)
    {
        SurveyRule("a staff change queues that business's row at once, past the once-a-reading rule", survey,
            c => MemberText(c, "private void SurveyQueueChanged()").Contains("if (_surveys.TryGetValue(p.Place, out StaffSurvey s) && s.Roster != p.Roster)\n                {\n                    _surveyTried.Remove(p.Place);\n                    SurveyAsk(p);")
                 && MemberText(c, "private void SurveyRead()").Contains("SurveyQueueChanged();") && MemberText(c, "internal void SurveyRosters()").Contains("RotaGame.CountStaff(_rotaPlaces);\n                SurveyQueueChanged();"),
            "s.Roster != p.Roster", "false");
        Check(!survey.Contains("onBuildingRegistrationChange") && !director.Contains("Survey"),
            "staff survey: no listener on the game's registration event, which fires for every building whenever BizMan's view is left (RLO-PERF-019)");
        SurveyRule("showing the Rota tab counts the staff again (a firing raises no event)", app,
            c => MemberText(c, "private void ShowTab(int tab)").Contains("if (tab == CompanyDirector.TabRota)\n                {\n                    _director.SurveyRosters();"),
            "                    _director.SurveyRosters();", string.Empty);
        SurveyRule("the roster is counted with the staff of each place, by the places' reading and on its own", game,
            c => MemberText(c, "public static void CountStaff(").Contains("places[k].Staff = places[k].Roster = 0;") && MemberText(c, "public static void CountStaff(").Contains("places[k].Roster = StaffSurvey.RosterAdd(places[k].Roster, e.id);")
                 && MemberText(c, "public static void ReadPlaces(List<RotaPlace> into, List<RotaPlace> pool, int most)").Contains("CountStaff(into);"),
            "places[k].Staff = places[k].Roster = 0;", "places[k].Staff = 0;");
        SurveyRule("the daily pass sleeps while the kit draws the Company app; the game's Rota list still wakes it", survey,
            c => SurveyOrder(MemberText(c, "private void SurveyRead()"), "try", "if (SurveyKitFace)", "return;", "SurveyQueueChanged();", "SurveyWake();")
                 && !MemberText(c, "internal void SurveyAll()").Contains("SurveyKitFace") && !MemberText(c, "internal StaffSurvey SurveyOf(string place)").Contains("SurveyKitFace")
                 && !MemberText(c, "private bool SurveyNext()").Contains("SurveyKitFace")
                 && c.Contains("SurveyKitFace => RealLifeOverhaul.Ui.UiDirector.On && RealLifeOverhaul.Ui.UiScreenSwitches.On(RealLifeOverhaul.Ui.CompanyScreen.ScreenId);"),
            "                if (SurveyKitFace)\n                {\n                    return;\n                }\n", string.Empty);
        SurveyRule("staff count at every business of their address, as the sheet reads them, not only the first", game,
            c => SurveyOrder(MemberText(c, "public static void CountStaff("), "for (int k = places.Count - 1; k >= 0; k--)", "NextAt[k] = next;", "PlaceAt[(reg.StreetName, reg.StreetNumber)] = k;",
                     "for (; k >= 0; k = NextAt[k])", "places[k].Staff++;", "NextAt.Clear();"),
            "for (; k >= 0; k = NextAt[k])", "for (; k >= 0; k = -1)");
        SurveyRule("the places read start the cache's pass, a stop empties it", rota,
            c => SurveyOrder(MemberText(c, "partial void RotaRead()"), "RotaGame.ReadPlaces(_rotaPlaces, _rotaPool);", "return;", "SurveyRead();") && MemberText(c, "partial void RotaStop()").Contains("SurveyStop();"),
            "SurveyStop();", string.Empty);
    }

    private static int SurveyLines(string code) => code.Split('\n').Length;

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
