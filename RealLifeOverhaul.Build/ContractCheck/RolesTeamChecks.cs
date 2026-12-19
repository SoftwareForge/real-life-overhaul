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
