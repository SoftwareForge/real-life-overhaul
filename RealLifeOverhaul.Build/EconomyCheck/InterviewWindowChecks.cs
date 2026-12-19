using System;
using System.IO;

// The owner, on an interview from Open Roles' Applicants tab: the window was tall-rowed and small on the HUD, and its end left the player in
// the city when the next step (an offer, the next interview) is in Open Roles. Now the window is compact as the pricing strategy's, stands on
// the full menu's canvas over Open Roles, and Open Roles is there after it, on the Applicants tab with the same person picked.
internal static partial class Program
{
    private static void TechInterviewWindow()
    {
        string meeting = ModSource(@"Tech\Hiring\InterviewMeeting.cs"), desk = ModSource(@"Ui\Dialog\SceneDesk.cs"), stand = ModSource(@"Core\GameUi\MenuStand.cs");
        // Compact: one-line rows, room under the headline for what was said, the window as tall as its rows on the canvas it stands on.
        Check(InterviewCompact(meeting, desk), "tech, interview: one-line rows, room under the headline for what was said, and the window fitted to its rows before it opens");
        Check(!InterviewCompact(meeting.Replace(" { OneLine = true, InfoHeight = InfoRoom }", ""), desk), "tech, interview: a window with the tall rows is found");
        Check(!InterviewCompact(meeting.Replace("list.FitHeight(Least, Margin);", ""), desk), "tech, interview: a window not fitted to its rows is found");
        Check(!InterviewCompact(meeting.Replace("list.FitHeight(Least, Margin);   // on the canvas it stands on\r\n            list.Open(_onPick, _onClosed);",
            "list.Open(_onPick, _onClosed);\r\n            list.FitHeight(Least, Margin);"), desk), "tech, interview: a window fitted after it opens is found");
        Check(!InterviewCompact(meeting, desk.Replace("set => _desk.OneLine = value;", "set { }")), "tech, interview: a scene desk that drops one-line rows is found");
        Check(!InterviewCompact(meeting.Replace("detail, ButtonAsk, true);", "detail, ButtonAsk, true, list.HeightFor(detail.Length, true));"), desk),
            "tech, interview: questions sized for wrapped lines are found");
        // On the full menu's canvas, moved as a scene's window so the kit follows, and back on the HUD's when it closes.
        Check(InterviewOnMenu(meeting, desk, stand), "tech, interview: the full menu stays open, the window stands on its canvas as the kit follows, and goes back to the HUD's when it closes");
        Check(!InterviewOnMenu(meeting.Replace("            _heard = TechText.T(\"reallife_hire_meet_opening\"",
            "            InstanceBehavior<UIs>.Instance.fullMenu.Toggle(false);\r\n            _heard = TechText.T(\"reallife_hire_meet_opening\""), desk, stand),
            "tech, interview: an interview that closes the full menu is found");
        Check(!InterviewOnMenu(meeting.Replace("list.Stand(_stood);", ""), desk, stand), "tech, interview: a window opened without standing on the menu's canvas is found");
        Check(!InterviewOnMenu(meeting.Replace("            _stood.PutBack();\r\n            if (Active && !_leaving)", "            if (Active && !_leaving)"), desk, stand),
            "tech, interview: a window not put back on the HUD's canvas when it closes is found");
        Check(!InterviewOnMenu(meeting, desk.Replace("stand.Stand(List, MoveTo);", "stand.Stand(List);"), stand), "tech, interview: a window moved past the scene kit is found");
        Check(!InterviewOnMenu(meeting, desk, stand.Replace("_move(null);", "_stood.MoveTo(null);")), "tech, interview: a window put back past the scene kit is found");
        // Open Roles after it; the game's menu closed over the locked window gives the window back to the HUD and the interview goes on.
        Check(InterviewBackToRoles(meeting), "tech, interview: Open Roles is open after an interview the player ended, on the Applicants tab with the same person picked");
        Check(!InterviewBackToRoles(meeting.Replace("RolesApp.ApplicantRow + _a.Id", "null")), "tech, interview: Open Roles without the person picked is found");
        Check(!InterviewBackToRoles(meeting.Replace("TechDirector.TabApplicants", "TechDirector.TabJobs")), "tech, interview: Open Roles on another tab is found");
        Check(!InterviewBackToRoles(meeting.Replace("if (_stood.OnMenu && !FullMenu.IsOpen)", "if (false)")),
            "tech, interview: a window left on the closed menu's canvas, unseen, is found");
        // Short words on the buttons, and the close's line says where it goes now.
        string locales = LocalesFolder(), en = File.ReadAllText(System.IO.Path.Combine(locales, "en.json"));
        Check(InterviewWords(meeting, en, locales), "tech, interview: short button words (Ask, End, Close) and the close goes back to Open Roles, in every language");
        Check(!InterviewWords(meeting.Replace("ButtonEnd = \"reallife_hire_meet_end\"", "ButtonEnd = \"reallife_hire_meet_do\""), en, locales), "tech, interview: End the interview with Choose is found");
        Check(!InterviewWords(meeting, en.Replace("\"reallife_hire_meet_close_detail\": \"Back to Open Roles.\"", "\"reallife_hire_meet_close_detail\": \"Back to the city.\""), locales),
            "tech, interview: a close that says it goes back to the city is found");
    }

    private static bool InterviewCompact(string meeting, string desk)
    {
        string open = MemberText(meeting, "private void Open(SceneList list)"), show = MemberText(meeting, "private bool Show()");
        int stood = open.IndexOf("list.Stand(_stood);", StringComparison.Ordinal), fit = open.IndexOf("list.FitHeight(Least, Margin);", StringComparison.Ordinal);
        int opens = open.IndexOf("list.Open(_onPick, _onClosed);", StringComparison.Ordinal);
        return meeting.Contains("new SceneDesk(\"RealLifeOverhaul Interview\", 1250f, RowHeight) { OneLine = true, InfoHeight = InfoRoom };")
            && stood >= 0 && fit > stood && opens > fit && !show.Contains("HeightFor(") && show.Contains("detail, ButtonAsk, true);")
            && desk.Contains("set => _desk.OneLine = value;") && desk.Contains("set => _desk.InfoHeight = value;")
            && desk.Contains("public void FitHeight(float least, float margin) => List.FitHeight(least, margin);");
    }

    private static bool InterviewOnMenu(string meeting, string desk, string stand)
    {
        string begin = MemberText(meeting, "public bool Begin("), closed = MemberText(meeting, "private void Closed()");
        string moved = MemberText(stand, "public void Stand(TravelList list, Action<Transform> move)"), back = MemberText(stand, "public void PutBack()");
        return !begin.Contains("fullMenu.Toggle(false)") && meeting.Contains("private readonly MenuStand _stood = new MenuStand();")
            && MemberText(meeting, "private void Open(SceneList list)").Contains("list.Stand(_stood);") && closed.Contains("_stood.PutBack();")
            && desk.Contains("public void Stand(MenuStand stand) => stand.Stand(List, MoveTo);")
            && moved.Contains("move(menu ? uis.fullMenu.canvasGroup.transform : null);") && moved.Contains("_move = menu ? move : null;")
            && back.Contains("_move(null);") && back.Contains("_move = null;");
    }

    private static bool InterviewBackToRoles(string meeting)
    {
        string free = MemberText(meeting, "private void Free(bool held)"), watch = MemberText(meeting, "public void Watch()");
        int held = free.IndexOf("if (held)", StringComparison.Ordinal), roles = free.IndexOf("_director.OpenRoles(TechDirector.TabApplicants, RolesApp.ApplicantRow + _a.Id);", StringComparison.Ordinal);
        int menu = watch.IndexOf("if (_stood.OnMenu && !FullMenu.IsOpen)", StringComparison.Ordinal), back = watch.IndexOf("_stood.PutBack();", StringComparison.Ordinal);
        return held >= 0 && roles > held && free.Contains("!FullMenu.IsOpen") && menu >= 0 && back > menu;
    }

    private static bool InterviewWords(string meeting, string en, string locales)
    {
        bool every = true;
        foreach (string file in Directory.GetFiles(locales, "*.json"))
        {
            string text = File.ReadAllText(file);
            every &= text.Contains("\"reallife_hire_meet_end\":") && !text.Contains("\"reallife_hire_meet_do\":")
                     && (System.IO.Path.GetFileName(file) == "en.json" || !text.Contains("\"reallife_hire_meet_close_detail\": \"Back to the city.\""));
        }
        return every && meeting.Contains("ButtonEnd = \"reallife_hire_meet_end\"") && meeting.Contains("ButtonClose = \"reallife_hire_meet_close\"")
            && !meeting.Contains("reallife_hire_meet_do") && meeting.Contains("leave, ButtonEnd, true);") && meeting.Contains("ButtonClose, true);")
            && en.Contains("\"reallife_hire_meet_end\": \"End\"") && en.Contains("\"reallife_hire_meet_close_detail\": \"Back to Open Roles.\"");
    }
}
