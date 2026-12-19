using RealLifeOverhaul.GameUi;

// Open Roles › Team (Tech/People/RolesApp*): the press clock and one refresh per press. The rules on made-up figures, then the
// sources; each source rule is also run on a broken copy, which it must reject.
internal static partial class Program
{
    private static void RolesTeamChecks(string scripts)
    {
        Section("Open Roles: the press clock (Core/GameUi/PressClock)");
        var clock = new PressClock();
        clock.Feed(30, 10, 40);
        string fast = clock.Line("Open Roles", 114);
        Check(fast.Contains("took 80.0 ms") && fast.Contains("for 114 rows") && fast.Contains("writing 30.0, card 10.0, table 40.0") && fast.EndsWith("PASS."),
            "clock: a press is told whole and in its parts, under 100 ms it passes");
        clock.Feed(60, 10, 40);
        Check(clock.Line("Open Roles", 114).EndsWith("FAIL.") && clock.Total > PressClock.GoodMs, "clock: a press over 100 ms fails");

        Section("Open Roles: one refresh a press, the press clocked, in " + scripts);
        string app = Read(scripts, "Tech/People/RolesApp.cs");
        string team = Read(scripts, "Tech/People/RolesApp.Team.cs");
        if (app == null || team == null)
        {
            Check(false, "the Open Roles sources are not where they were (Tech/People/RolesApp.cs, RolesApp.Team.cs)");
            return;
        }
        Check(RolesClocked(app), "Open Roles clocks each refresh in its parts and says so in verbose mode");
        Check(!RolesClocked(app.Replace("_clock.Lap(PressClock.Table);", "")), "the clock rule rejects a refresh whose table is not clocked");
        Check(RolesOnce(app, team), "a press in Open Roles refreshes once: the director's word while the press acts waits for the press's own refresh");
        Check(!RolesOnce(app.Replace("!_acting", "true"), team), "the once rule rejects a press that refreshes twice");
        Check(!RolesOnce(app, team.Replace("_acting = false;", "")), "the once rule rejects a press that never lets the director refresh again");

        Section("the selector: a pick written after the game's own pick, in " + scripts);
        string drop = Read(scripts, "Core/GameUi/SelectorDrop.cs");
        string late = Read(scripts, "Core/GameUi/SelectorDrop.Late.cs");
        if (drop == null || late == null)
        {
            Check(false, "the selector's sources are not where they were (Core/GameUi/SelectorDrop.cs, SelectorDrop.Late.cs)");
            return;
        }
        Check(PickLater(drop, late), "a pick from the game's list is told to the page once, after the game's SelectOption has returned (the page is not rebuilt inside it)");
        Check(!PickLater(drop.Replace("Later(i);", "_changed?.Invoke(i);"), late), "the pick rule rejects a page rebuilt inside the game's pick");
        Check(!PickLater(drop, late.Replace("_pending = -1;", "")), "the pick rule rejects a pick told every frame");
        Check(!PickLater(drop, late.Replace("call = _pendingCall;", "call = _changed;")), "the pick rule rejects a pick told to a page written after it");

        Section("Open Roles: ticks and bulk actions, in " + scripts);
        string marks = Read(scripts, "Tech/People/RolesApp.Marks.cs");
        if (marks == null)
        {
            Check(false, "the bulk actions' source is not where it was (Tech/People/RolesApp.Marks.cs)");
            return;
        }
        Check(BulkSafe(marks), "a bulk action counts a ticked person no longer on the team as left out, asks first with the names when it costs money or lays off, and runs as one press");
        Check(!BulkSafe(marks.Replace("TeamBulkWhy.Gone", "TeamBulkWhy.None")), "the bulk rule rejects a person who left counted as reached");
        Check(!BulkSafe(marks.Replace("GameConfirm.Show(", "Skip(")), "the bulk rule rejects a lay-off or a payment without its question");
        Check(!BulkSafe(marks.Replace("TeamBulkRules.Names(", "string.Join(\", \", ")), "the bulk rule rejects a question that does not name them as the rules do");
        Check(!BulkSafe(marks.Replace("Do(() => RunBulk(", "(() => RunBulk(")), "the bulk rule rejects a bulk action that refreshes once a person");
        Check(FilterRefresh(app), "a filter click writes the card again only where it speaks of those shown (change roles) or of the ticked ones");
        Check(!FilterRefresh(app.Replace("(_page == PageMoves || (_table.Marked > 0 && _picked == null))", "true")), "the filter rule rejects a card written again on every filter click");
    }

    private static bool BulkSafe(string marks)
    {
        string ask = Body(marks, "private void AskBulk(");
        string run = Body(marks, "private void RunBulk(");
        string plan = Body(marks, "private void PlanBulk(");
        string one = Body(marks, "private bool RunOne(");
        return ask != null && run != null && plan != null && one != null && plan.Contains("_director.PersonOf(") && plan.Contains("TeamBulkWhy.Gone")
               && ask.Contains("GameConfirm.Show(") && ask.Contains("TeamBulkRules.Names(") && ask.Contains("Do(() => RunBulk(")
               && one.Contains("_director.LetGo(") && run.Contains("TeamBulkWhy.Refused") && run.Contains("RunOne(") && Count(marks, "_director.LetGo(") == 1;
    }

    private static bool FilterRefresh(string app)
    {
        string build = Body(app, "public GameObject Build(FullMenu menu, Transform dormant)");
        return build != null && build.Contains("(_page == PageMoves || (_table.Marked > 0 && _picked == null))") && build.Contains("MarksOn();");
    }

    private static int Count(string text, string what)
    {
        int n = 0;
        for (int at = text.IndexOf(what, System.StringComparison.Ordinal); at >= 0; at = text.IndexOf(what, at + what.Length, System.StringComparison.Ordinal))
        {
            n++;
        }
        return n;
    }

    private static bool PickLater(string drop, string late)
    {
        string picked = Body(drop, "private void Picked(int i)");
        string later = Body(late, "private void Later(int i)");
        string frame = Body(late, "private IEnumerator Tell()");
        if (picked == null || later == null || frame == null)
        {
            return false;
        }
        int cleared = frame.IndexOf("_pending = -1;", System.StringComparison.Ordinal);
        int told = frame.IndexOf("call(", System.StringComparison.Ordinal);
        return picked.Contains("Later(i);") && !picked.Contains("_changed?.Invoke(") && later.Contains("_pendingCall = _changed;")
               && frame.Contains("call = _pendingCall;") && cleared >= 0 && cleared < told && frame.Contains("UiClone.Safe(") && frame.Contains("yield return null;") && later.Contains("StartCoroutine(");
    }

    private static bool RolesClocked(string app)
    {
        string refresh = Body(app, "private void Refresh()");
        if (refresh == null)
        {
            return false;
        }
        int start = refresh.IndexOf("_clock.Start();", System.StringComparison.Ordinal);
        int write = refresh.IndexOf("_clock.Lap(PressClock.Write);", System.StringComparison.Ordinal);
        int card = refresh.IndexOf("_clock.Lap(PressClock.Card);", System.StringComparison.Ordinal);
        int table = refresh.IndexOf("_clock.Lap(PressClock.Table);", System.StringComparison.Ordinal);
        return start >= 0 && start < write && write < card && card < table && refresh.Contains("Meta.Dev.Verbose");
    }

    private static bool RolesOnce(string app, string team)
    {
        string changed = Body(app, "public void Changed()");
        string act = Body(team, "private void Do(System.Action act)");
        if (changed == null || act == null)
        {
            return false;
        }
        int on = act.IndexOf("_acting = true;", System.StringComparison.Ordinal);
        int safe = act.IndexOf("UiClone.Safe(act);", System.StringComparison.Ordinal);
        int fin = act.IndexOf("finally", System.StringComparison.Ordinal);
        int off = act.IndexOf("_acting = false;", System.StringComparison.Ordinal);
        return changed.Contains("!_acting") && on >= 0 && on < safe && safe < fin && fin < off && act.Contains("Refresh();");
    }
}
