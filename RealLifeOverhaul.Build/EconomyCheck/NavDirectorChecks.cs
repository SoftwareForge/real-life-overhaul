using System;

// Back and Forward on two keys of the mod's (Scripts/Core/GameUi/History/NavDirector.cs): the tick, the keys, the option.
// The game cannot run here: the sources are read, each rule with a variant that breaks it and must be found.
internal static partial class Program
{
    private static void NavDirectorChecks()
    {
        string director = ModSource(@"Core\GameUi\History\NavDirector.cs"), read = ModSource(@"Core\GameUi\History\NavGame.cs");
        string keys = ModSource(@"Core\Keys.cs"), settings = ModSource(@"Core\Settings.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        string tree = ModSource(@"Meta\OptionsTree.cs"), features = ModSource(@"Meta\FeatureList.cs");
        Check(director.Length > 0 && read.Length > 0 && keys.Length > 0, "nav director: the director, the reader and the keys are where they belong");

        // Pages are recorded only while no move is under way: a move's own pages are no new steps (no forward lost).
        Check(ObservesIdle(director), "nav director: a page is recorded (Observe) only while no Back or Forward is under way");
        Check(!ObservesIdle(director.Replace("if (!_history.Pending)", "if (true)")), "nav director: an Observe while a move is under way is found");
        Check(!ObservesIdle(director + "\n_history.Observe(now);"), "nav director: a second Observe outside the test is found");

        // The rest of a move goes before the page is read.
        Check(FollowFirst(director), "nav director: NavGame.Follow runs before NavGame.Measure in the frame");
        Check(!FollowFirst(director.Replace("NavGame.Follow();", "//").Replace("Track(now, blocked);", "Track(now, blocked);\n            NavGame.Follow();")),
            "nav director: a Follow after Measure is found");

        // Back with nothing behind closes the menu, as Escape: CloseFullMenu asks BizMan's question itself, so nothing is asked first.
        Check(BackCloses(director), "nav director: Back with nothing behind closes the menu (NavGame.Close), before and without BizMan's question");
        Check(!BackCloses(director.Replace("NavGame.Close();\n", "\n").Replace("NavGame.Close();\r\n", "\r\n")), "nav director: a Back at the start that does not close is found");
        Check(!BackCloses(director.Replace("if (back ? _history.Cursor == 0", "if (NavGame.AskUnsaved(null) && back ? _history.Cursor == 0")),
            "nav director: a question asked before the menu closes is found");

        // The keys wait while the game's help is up (it pages its own help on the same buttons) and while anything else blocks.
        Check(HelpGates(director, read), "nav director: the keys do nothing while the game's help is up (NavGame.Blocked, HelpSystem.IsVisible), this frame or the last");
        Check(!HelpGates(director, read.Replace("HelpSystem.IsVisible || ", string.Empty)), "nav director: a Blocked without the game's help is found");
        Check(!HelpGates(director.Replace("&& !blocked && !_blockedBefore", string.Empty), read), "nav director: keys read without the gate are found");

        // A move begins only on the way BizMan's question runs on yes: a No leaves the page and the history as they were.
        Check(BeginsInGo(director), "nav director: Back and Forward begin a move only in Move, the action BizMan's question runs on yes");
        Check(!BeginsInGo(director.Replace("Action go = back ? _back : _forward;", "_history.BeginBack(out NavStep early);\n            Action go = back ? _back : _forward;")),
            "nav director: a move begun before the question is answered is found");
        Check(!BeginsInGo(director.Replace("if (!NavGame.AskUnsaved(go))", "if (true)")), "nav director: a move without BizMan's question is found");

        // A page gone is dropped and the next one tried once; a fault ends the move without moving.
        Check(DropsAndCancels(director), "nav director: an unreachable page is dropped and the next tried once more; a failed one cancelled");
        Check(!DropsAndCancels(director.Replace("_history.Drop();", "_history.Cancel();")), "nav director: an unreachable page kept is found");
        Check(!DropsAndCancels(director.Replace("tries < 2", "tries < 9")), "nav director: more than one more try is found");

        // A move that does not land in 2 s with no question up counts as landed where it is.
        Check(LandsAfter(director), "nav director: after 2 s without a question up, the page showing counts as landed, and the move's follow-up is dropped");
        Check(!LandsAfter(director.Replace("LandAfter = 2f", "LandAfter = 20f")), "nav director: another wait than 2 s is found");
        Check(!LandsAfter(director.Replace("if (!blocked)", "if (true)")), "nav director: a wait counted while a question is up is found");

        // A load or the option off clears; the menu closed keeps the pages.
        Check(ClearsOnLoad(director), "nav director: another save (a load) and the option off clear the history; the menu closed only ends a move");
        Check(!ClearsOnLoad(director.Replace("_save = save;\n                Forget();", "_save = save;").Replace("_save = save;\r\n                Forget();", "_save = save;")),
            "nav director: a load that keeps the history is found");

        // The keys: appended at the end, on the mouse's side buttons; the option on by default; the director started.
        Check(KeysAppended(keys), "nav director: HistoryBack (Mouse3) and HistoryForward (Mouse4) are the last actions and the last bindings");
        Check(!KeysAppended(keys.Replace("new Binding(\"history_forward\", \"reallife_keys_history_forward\", KeyCode.Mouse4)",
                                         "new Binding(\"history_forward\", \"reallife_keys_history_forward\", KeyCode.F8)")), "nav director: Forward off Mouse4 is found");
        Check(!KeysAppended(keys.Replace("        HistoryBack,", "        Zzz,\n        HistoryBack,")), "nav director: an action between Driver and the history keys is found");
        Check(settings.Contains("NavHistoryId = \"nav_history\"") && settings.Contains("public static bool NavHistory = true;")
              && settings.Contains("NavHistory = Bool(modId, NavHistoryId, NavHistory);"), "nav director: the option nav_history is saved and on by default");
        Check(mod.Contains("AddToggle(Settings.NavHistoryId, \"reallife_nav_history\"") && mod.Contains("Guard.Add<GameUi.History.NavDirector>(_root)")
              && tree.Contains("\"nav_history\"") && tree.Contains("\"reallife_keys_history_back\", \"reallife_keys_history_forward\"") && features.Contains("Settings.NavHistoryId"),
            "nav director: the option's switch, its place on the options page with the two keys, its owner, and the director started with the city");
        Check(!director.Contains("Harmony") && !director.Contains(".ShowApp(") && !director.Contains(".Toggle("), "nav director: no Harmony, no app switch and no Toggle of its own");
    }

    private static bool ObservesIdle(string director)
    {
        string track = MemberText(director, "private void Track(NavStep now, bool blocked)");
        int idle = track.IndexOf("if (!_history.Pending)", StringComparison.Ordinal), seen = track.IndexOf("_history.Observe(now);", StringComparison.Ordinal);
        return Occurs(director, ".Observe(") == 1 && idle >= 0 && seen > idle && track.Substring(idle, seen - idle).IndexOf('}') < 0;
    }

    private static bool FollowFirst(string director)
    {
        string tick = MemberText(director, "private void OnUpdate()");
        int follow = tick.IndexOf("NavGame.Follow();", StringComparison.Ordinal), measure = tick.IndexOf("NavGame.Measure(", StringComparison.Ordinal);
        return Occurs(director, "NavGame.Follow();") == 1 && follow >= 0 && measure > follow;
    }

    private static bool BackCloses(string director)
    {
        string press = MemberText(director, "private void Press(bool back)");
        int start = press.IndexOf("if (back ? _history.Cursor == 0", StringComparison.Ordinal), close = press.IndexOf("NavGame.Close();", StringComparison.Ordinal);
        int ask = press.IndexOf("NavGame.AskUnsaved(", StringComparison.Ordinal);
        return start >= 0 && close > start && ask > close && press.Substring(start, ask - start).Contains("return;") && !press.Substring(0, close).Contains("AskUnsaved");
    }

    private static bool HelpGates(string director, string read)
    {
        string gates = MemberText(read, "private static bool GameGates()"), tick = MemberText(director, "private void OnUpdate()");
        int blocked = tick.IndexOf("bool blocked = NavGame.Blocked();", StringComparison.Ordinal), key = tick.IndexOf("Keys.Down(KeyAction.HistoryBack)", StringComparison.Ordinal);
        int gate = tick.IndexOf("&& !blocked && !_blockedBefore && !_history.Pending)", StringComparison.Ordinal), press = tick.IndexOf("Press(back);", StringComparison.Ordinal);
        return gates.Contains("HelpSystem.IsVisible") && MemberText(read, "internal static bool Blocked()").Contains("GameGates()")
               && blocked >= 0 && key > blocked && gate > key && press > gate && tick.Contains("_blockedBefore = blocked;");
    }

    private static bool BeginsInGo(string director)
    {
        string move = MemberText(director, "private void Move(bool back)"), press = MemberText(director, "private void Press(bool back)");
        return Occurs(director, "_history.BeginBack(") == 1 && Occurs(director, "_history.BeginForward(") == 1
               && move.Contains("_history.BeginBack(out NavStep target)") && move.Contains("_history.BeginForward(out target)")
               && press.Contains("if (!NavGame.AskUnsaved(go))") && director.Contains("_back = () => Go(true);") && director.Contains("_forward = () => Go(false);")
               && MemberText(director, "private void Go(bool back)").Contains("Move(back);");
    }

    private static bool DropsAndCancels(string director)
    {
        string move = MemberText(director, "private void Move(bool back)");
        int unreachable = move.IndexOf("case RestoreResult.Unreachable:", StringComparison.Ordinal), drop = move.IndexOf("_history.Drop();", StringComparison.Ordinal);
        int fault = move.IndexOf("default:", StringComparison.Ordinal), cancel = move.IndexOf("_history.Cancel();", StringComparison.Ordinal);
        return move.Contains("for (int tries = 0; tries < 2; tries++)") && unreachable >= 0 && drop > unreachable && fault > drop && cancel > fault
               && move.Contains("NavGame.Restore(target)") && move.Contains("case RestoreResult.Started:");
    }

    private static bool LandsAfter(string director)
    {
        string track = MemberText(director, "private void Track(NavStep now, bool blocked)");
        int reached = track.IndexOf("NavGame.Reached(_history.Target, now)", StringComparison.Ordinal), count = track.IndexOf("if (!blocked)", StringComparison.Ordinal);
        int late = track.IndexOf("if (_waited >= LandAfter)", StringComparison.Ordinal), abandon = track.IndexOf("NavGame.Abandon();", StringComparison.Ordinal);
        return director.Contains("private const float LandAfter = 2f;") && reached >= 0 && count > reached && track.Contains("_waited += Time.unscaledDeltaTime;")
               && late > count && abandon > late && track.IndexOf("Land(now);", late, StringComparison.Ordinal) > abandon
               && MemberText(director, "private void Land(NavStep now)").Contains("_history.Landed(now);");
    }

    private static bool ClearsOnLoad(string director)
    {
        string tick = MemberText(director, "private void OnUpdate()"), forget = MemberText(director, "private void Forget()"), stop = MemberText(director, "private void Stop()");
        int off = tick.IndexOf("if (!Settings.NavHistory || !NavGame.Ready)", StringComparison.Ordinal);
        string other = "_save = save;" + (tick.Contains("_save = save;\r\n") ? "\r\n" : "\n") + "                Forget();";
        return off >= 0 && tick.IndexOf("Forget();", off, StringComparison.Ordinal) > off && tick.Contains("if (!ReferenceEquals(save, _save))") && tick.Contains(other)
               && forget.Contains("_history.Clear();") && !stop.Contains("_history.Clear();") && stop.Contains("_history.Cancel();")
               && MemberText(director, "private void OnDestroy()").Contains("Forget();");
    }

    private static bool KeysAppended(string keys)
    {
        int action = keys.IndexOf("public enum KeyAction", StringComparison.Ordinal);
        int enumEnd = action >= 0 ? keys.IndexOf('}', action) : -1;
        string actions = enumEnd > action ? keys.Substring(action, enumEnd - action) : string.Empty;
        int all = keys.IndexOf("private static readonly Binding[] All =", StringComparison.Ordinal);
        int allEnd = all >= 0 ? keys.IndexOf("};", all, StringComparison.Ordinal) : -1;
        string bindings = allEnd > all ? keys.Substring(all, allEnd - all) : string.Empty;
        int driver = actions.IndexOf("Driver,", StringComparison.Ordinal), back = actions.IndexOf("HistoryBack,", StringComparison.Ordinal);
        int forward = actions.IndexOf("HistoryForward,", StringComparison.Ordinal);
        string between = driver >= 0 && back > driver ? actions.Substring(driver + 7, back - driver - 7) : "x";
        string tail = forward >= 0 ? actions.Substring(forward + 15) : "x";
        int bDriver = bindings.IndexOf("new Binding(\"driver\"", StringComparison.Ordinal);
        int bBack = bindings.IndexOf("new Binding(\"history_back\", \"reallife_keys_history_back\", KeyCode.Mouse3)", StringComparison.Ordinal);
        int bForward = bindings.IndexOf("new Binding(\"history_forward\", \"reallife_keys_history_forward\", KeyCode.Mouse4)", StringComparison.Ordinal);
        return back > driver && forward > back && between.Split('\n').Length <= 2 && !tail.Contains(",") && bBack > bDriver && bForward > bBack
               && !bindings.Substring(Math.Max(bForward, 0)).Substring(1).Contains("new Binding(") && bDriver >= 0;
    }
}
