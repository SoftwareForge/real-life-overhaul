using System;
using System.Linq;
using RealLifeOverhaul.GameUi.History;

// Reading and opening the full menu's pages for Back and Forward (Scripts/Core/GameUi/History/NavGame*): the game's app
// switch never onto the app showing (it would build the page again), no action button of a game app (a second offer or
// hire), BizMan's question about settings not saved asked by the one helper the mod's apps use too, the menu closed with
// the game's question, a business opened only while the player's. The game's code cannot run here: the sources are read,
// each rule with a variant that breaks it and must be found. NavKeys (addresses, landing) is run.
internal static partial class Program
{
    private static readonly string[] NavActions = { "OnPositiveActionButtonClick", "OnAdditionalActionButtonClick", "NegotiateWithCandidate", "HireCandidate" };

    private static void NavGameChecks()
    {
        string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, @"..\..\..\..\..\Assets\Mods\RealLifeOverhaul\Scripts\Core\GameUi\History"));
        string[] files = System.IO.Directory.Exists(dir) ? System.IO.Directory.GetFiles(dir, "*.cs") : new string[0];
        string history = string.Join("\n", files.Select(System.IO.File.ReadAllText));
        string read = ModSource(@"Core\GameUi\History\NavGame.cs"), restore = ModSource(@"Core\GameUi\History\NavGame.Restore.cs");
        string phone = ModSource(@"Core\GameUi\PhoneApps.cs"), shared = ModSource(@"Core\GameUi\BizManUnsaved.cs"), keys = ModSource(@"Core\GameUi\History\NavKeys.cs");
        Check(read.Length > 0 && restore.Length > 0 && shared.Length > 0 && keys.Length > 0, "nav game: the reader, the restorer, the shared question and the keys are where they belong");

        // The app showing is never switched to again.
        Check(ShowAppGuarded(history, restore), "nav game: FullMenu.ShowApp is called in one place only, and there not when its app is the one showing");
        Check(!ShowAppGuarded(history, restore.Replace("if (Active(menu, app.ToString()))", "if (false)")), "nav game: a ShowApp without the test of the app showing is found");
        string twice = restore.Replace("biz.Open(null, null);   // the list", "menu.ShowApp(AppName.BizMan);");
        Check(!ShowAppGuarded(restore.Length > 0 ? history.Replace(restore, twice) : history, twice), "nav game: a second ShowApp that bypasses the test is found");

        // Never an action button: no second negotiation text, no hire.
        Check(NoNavActions(history), "nav game: nothing in History calls an app's action buttons, a negotiation or a hire");
        foreach (string action in NavActions)
        {
            Check(!NoNavActions(history + "\nstaff." + action + "(person);"), "nav game: a call of " + action + " in History is found");
        }

        // One question for BizMan's settings not saved, shared with the mod's apps.
        Check(QuestionShared(read, phone, shared),
            "nav game: Back and Forward and the mod's apps ask about BizMan's settings through BizManUnsaved.Held, the one place with the game's question");
        string ownAsk = read.Replace("return BizManUnsaved.Held(Menu(), ",
            "return GameConfirm.TryShow(null, \"change_character_clothes_unsaved_changes_warning\", () => Yes(go), null, null, null, true, true) || Own(");
        Check(!QuestionShared(ownAsk, phone, shared), "nav game: an AskUnsaved with a copy of the question is found");
        string ownPhone = phone.Replace("return BizManUnsaved.Held(_menu, ",
            "if (!GameConfirm.TryShow(null, \"change_character_clothes_unsaved_changes_warning\", SelectAnswered, null, null, null, true, true)) { } return Own(");
        Check(!QuestionShared(read, ownPhone, shared), "nav game: PhoneApps with a copy of the question again is found");
        Check(!QuestionShared(read, phone, shared.Replace("\"bizman_settings_notification_name_empty\"", "\"x\"")),
            "nav game: a shared question without the game's word on a business with no name is found");
        Check(YesLeavesFirst(read), "nav game: on yes the business page is left the game's way (BizMan.Open to the list) before the move, so no second question comes");
        Check(!YesLeavesFirst(read.Replace("LeaveSettings();\n                go?.Invoke();", "go?.Invoke();\n                LeaveSettings();")
                                  .Replace("LeaveSettings();\r\n                go?.Invoke();", "go?.Invoke();\r\n                LeaveSettings();")),
            "nav game: a move before the settings page is left is found");

        // The menu closes as Escape closes it; a business only while the player's; a person only while on the list.
        Check(ClosesWithQuestion(history, read), "nav game: Back at the start closes the menu with FullMenu.CloseFullMenu, never Toggle(false), which skips BizMan's question");
        Check(!ClosesWithQuestion(history + "\nmenu.Toggle(false);", read), "nav game: a Toggle(false) in History is found");
        Check(BusinessMine(restore), "nav game: a business is opened again only while rented by the player and the player's own (GoingPublic.Mine), as CompanyGame.OpenBizMan");
        Check(!BusinessMine(restore.Replace("GoingPublic.Mine(reg)", "true")), "nav game: a business opened again without GoingPublic.Mine is found");
        Check(PersonChecked(history, restore), "nav game: DelayShowEmployee only for a person found on the tab's list (hired or gone: the list without one)");
        Check(!PersonChecked(history, restore.Replace("if (person != null)", "if (true)")), "nav game: a DelayShowEmployee without the person found is found");
        Check(ReachedWaits(read), "nav game: a move does not count as landed while its business or tab is still to be set");
        Check(!ReachedWaits(read.Replace("_stage == Stage.TabCheck", "false")), "nav game: a landing before the tab check is found");
        Check(!history.Contains("Harmony") && !keys.Contains("using UnityEngine") && !keys.Contains("using UI"), "nav game: no Harmony in History, and NavKeys stands without the game");
        Check(files.All(f => System.IO.File.ReadAllLines(f).Length <= 500), "nav game: no file in History over 500 lines");

        NavKeyChecks();
    }

    private static void NavKeyChecks()
    {
        Check(NavKeys.Address("Main Street", 12) == "Main Street#12" && NavKeys.Address(null, 3) == null && NavKeys.Address(string.Empty, 3) == null,
            "nav keys: an address is street#number, none without a street");
        Check(NavKeys.Split("Main Street#12", out string s1, out int n1) && s1 == "Main Street" && n1 == 12, "nav keys: an address kept is its street and number again");
        Check(NavKeys.Split(NavKeys.Address("A#B", -4), out string s2, out int n2) && s2 == "A#B" && n2 == -4, "nav keys: a street with the mark in it comes back whole");
        Check(!NavKeys.Split(null, out _, out _) && !NavKeys.Split("Main Street", out _, out _) && !NavKeys.Split("#5", out _, out _) && !NavKeys.Split("Main#x", out _, out _),
            "nav keys: no address, one without a number, without a street or with a word for a number is no address");

        var target = new NavStep { App = "BizMan", Address = "Main#1", Tab = "Schedule" };
        var same = new NavStep { App = "BizMan", Address = "Main#1", Tab = "Schedule", Person = "p", Scroll = 3f };
        var other = new NavStep { App = "BizMan", Address = "Main#1", Tab = "Presentation" };
        var elsewhere = new NavStep { App = "BizMan", Address = "Main#2", Tab = "Presentation" };
        Check(NavKeys.Reached(target, same, false), "nav keys: the page with the target's keys has landed, whatever its payload");
        Check(!NavKeys.Reached(target, other, false) && NavKeys.Reached(target, other, true), "nav keys: another tab of the business lands only where the business lacked the target's");
        Check(!NavKeys.Reached(target, elsewhere, true), "nav keys: another business never counts as landed");
        var staff = new NavStep { App = "MyEmployees", StaffTab = "Candidates", Person = "x" };
        Check(NavKeys.Reached(staff, new NavStep { App = "MyEmployees", StaffTab = "Candidates" }, false)
              && !NavKeys.Reached(staff, new NavStep { App = "MyEmployees", StaffTab = "Employees" }, true),
            "nav keys: My Employees lands on its tab without the person (one hired is gone), never on the other tab");
    }

    private static bool ShowAppGuarded(string history, string restore)
    {
        string show = MemberText(restore, "private static void Show(FullMenu menu, AppName app)");
        int guard = show.IndexOf("if (Active(menu, app.ToString()))", StringComparison.Ordinal), call = show.IndexOf("menu.ShowApp(app);", StringComparison.Ordinal);
        return Occurs(history, ".ShowApp(") == 1 && guard >= 0 && call > guard && show.Substring(guard, call - guard).Contains("return;");
    }

    private static bool NoNavActions(string history) => NavActions.All(a => !history.Contains(a + "("));

    private static bool QuestionShared(string read, string phone, string shared)
    {
        string ask = MemberText(read, "private static bool Ask(Action go)"), held = MemberText(phone, "private bool HeldByBizMan()");
        const string key = "change_character_clothes_unsaved_changes_warning";
        return ask.Contains("BizManUnsaved.Held(") && held.Contains("BizManUnsaved.Held(") && !read.Contains(key) && !phone.Contains(key) && !read.Contains("HasUnsavedChanges")
               && shared.Contains("GameConfirm.TryShow(null, \"" + key + "\", onYes") && shared.Contains("HasUnsavedChanges") && shared.Contains("\"bizman_settings_notification_name_empty\"");
    }

    private static bool YesLeavesFirst(string read)
    {
        string yes = MemberText(read, "private static void Yes(Action go)"), leave = MemberText(read, "private static void LeaveSettings()");
        int left = yes.IndexOf("LeaveSettings();", StringComparison.Ordinal), went = yes.IndexOf("go?.Invoke();", StringComparison.Ordinal);
        return left >= 0 && went > left && leave.Contains("biz.Open(null, null);") && read.Contains("() => Yes(go)");
    }

    private static bool ClosesWithQuestion(string history, string read) =>
        MemberText(read, "private static void CloseMenu()").Contains("menu.CloseFullMenu();") && !history.Contains(".Toggle(");

    private static bool BusinessMine(string restore)
    {
        string mine = MemberText(restore, "private static BuildingRegistration RegistrationOf(string address)");
        return mine.Contains("reg.RentedByPlayer") && mine.Contains("GoingPublic.Mine(reg)") && MemberText(restore, "private static RestoreResult Business(").Contains("RestoreResult.Unreachable");
    }

    private static bool PersonChecked(string history, string restore)
    {
        string show = MemberText(restore, "private static void ShowPerson(MyEmployees staff)"), of = MemberText(restore, "private static EmployeeInstance PersonOf(");
        int found = show.IndexOf("if (person != null)", StringComparison.Ordinal), call = show.IndexOf("DelayShowEmployee(person)", StringComparison.Ordinal);
        return Occurs(history, "DelayShowEmployee(") == 1 && show.Contains("PersonOf(") && found >= 0 && call > found
               && of.Contains("save.CandidateEmployeeInstances") && of.Contains("save.EmployeeInstances") && of.Contains("p.IsCandidate == candidate");
    }

    private static bool ReachedWaits(string read)
    {
        string reached = MemberText(read, "internal static bool Reached(NavStep target, NavStep now)");
        return reached.Contains("_stage == Stage.BizOpen") && reached.Contains("_stage == Stage.TabCheck") && reached.Contains("return false;") && reached.Contains("NavKeys.Reached(");
    }
}
