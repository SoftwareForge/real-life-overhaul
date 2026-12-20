using RealLifeOverhaul.GameUi;

// The game's filter panel in the table kit (Core/GameUi/FilterPanelRules, TableFilterPanel, AppShell.Panel, DataTable.Panel): the
// rules on made-up switches, then the sources; each source rule is also run on a broken copy, which it must reject.
internal static partial class Program
{
    private static void FilterPanelChecks(string scripts)
    {
        Section("the filter panel: the rules (Core/GameUi/FilterPanelRules)");
        var spec = new FilterPanelSpec()
            .Group("g1", ("a", 1UL), ("b", 2UL))
            .Group("g2", ("c", 4UL));
        Check(spec.Groups == 2 && spec.SwitchesIn(0) == 2 && spec.SwitchesIn(1) == 1 && spec.HeadingKey(1) == "g2" && spec.SwitchKey(0, 1) == "b" && spec.SwitchFlag(1, 0) == 4UL,
            "panel: groups and switches are kept as named");
        Check(spec.Passes(0UL) && spec.Passes(7UL) && spec.OnCount == 0, "panel: nothing on lets every row through");
        spec.Set(0, 0, true);
        Check(spec.Passes(1UL) && spec.Passes(3UL) && !spec.Passes(2UL) && !spec.Passes(0UL), "panel: one switch on lets through the rows that carry it");
        spec.Set(0, 1, true);
        Check(spec.Passes(1UL) && spec.Passes(2UL) && !spec.Passes(4UL), "panel: within a group one switch on is enough (or)");
        spec.Set(0, 1, false);
        spec.Set(1, 0, true);
        Check(spec.Passes(5UL) && !spec.Passes(1UL) && !spec.Passes(4UL) && spec.OnCount == 2, "panel: across groups every group with a switch on must pass (and)");
        spec.Set(1, 0, true);
        Check(spec.OnCount == 2 && spec.IsOn(1, 0), "panel: a switch set on twice counts once");
        spec.Clear();
        Check(spec.OnCount == 0 && !spec.IsOn(0, 0) && spec.Passes(0UL), "panel: clearing turns every switch off");
        spec.Set(5, 9, true);
        Check(spec.OnCount == 0 && !spec.IsOn(5, 9) && spec.SwitchKey(5, 0) == null, "panel: a switch it does not have is no switch");
        ulong[] rows = { 1UL, 3UL, 4UL };
        Check(FilterPanelRules.Count(spec, rows, 0, 0) == 2 && FilterPanelRules.Count(spec, rows, 1, 0) == 1 && FilterPanelRules.Count(spec, rows, 0, 1) == 1
              && FilterPanelRules.Count(spec, null, 0, 0) == 0, "panel: each switch counts the rows that carry it");
        spec.Set(1, 0, true);
        bool others = FilterPanelRules.Count(spec, rows, 0, 0) == 0 && FilterPanelRules.Count(spec, rows, 1, 0) == 1;
        spec.Set(0, 1, true);
        others &= FilterPanelRules.Count(spec, rows, 1, 0) == 0 && FilterPanelRules.Count(spec, new[] { 6UL, 4UL }, 1, 0) == 1;
        spec.Clear();
        Check(others, "panel: a switch counts the rows it would leave, with the other groups' switches as they are");

        Section("the filter panel: the sources, in " + scripts);
        string shell = Read(scripts, "Core/GameUi/AppShell.cs");
        string take = Read(scripts, "Core/GameUi/TableFilterPanel.cs");
        string table = Read(scripts, "Core/GameUi/DataTable.cs");
        string shows = Read(scripts, "Core/GameUi/DataTable.Panel.cs");
        if (shell == null || take == null || table == null || shows == null)
        {
            Check(false, "the filter panel's sources are not where they were (Core/GameUi/AppShell.cs, TableFilterPanel.cs, DataTable.cs, DataTable.Panel.cs)");
            return;
        }
        Check(PanelTaken(shell), "the frame takes the game's filter panel before the copy loses the game's scripts, and keeps it through the trim");
        Check(!PanelTaken(shell.Replace("shell.TakePanel(source, root);", "")), "the taking rule rejects a frame without the panel");
        Check(!PanelTaken(shell.Replace("\"TopButtons\", TableFilterPanel.PanelName, TableFilterPanel.ButtonName", "\"TopButtons\"")),
            "the taking rule rejects a panel trimmed away with the rest of MyEmployees");
        Check(PanelSafe(take), "the panel's copy loses the game's switch script, and a panel built otherwise is said once and leaves the drop-downs");
        Check(!PanelSafe(take.Replace("UiClone.Fallback(", "Skip(")), "the panel rule rejects a panel that fails silently");
        Check(!PanelSafe(take.Replace("BaseFilterToggle", "Toggle")), "the panel rule rejects switches that keep the game's script");
        Check(!PanelSafe(take.Replace("if (_missing)", "if (false)")), "the panel rule rejects a missing panel looked for and said again by every app");
        Check(take.Contains("PanelName = \"RloFilterPanel\", ButtonName = \"RloFilterButton\""),
            "the panel and its funnel are named as no part of the game's is, so a panel not taken leaves no dead funnel of the game's behind");
        Check(take.Contains("label \" + (made._labelPath != null)") && take.Contains("switch \" + (made._togglePath != null)") && take.Contains("Scripts(prefab)"),
            "a panel not taken says which part was not found and what the game's switch holds");
        Check(SwitchPlain(take), "a switch with no filter script on it (the game's plain BlueToggleWithLabel) gives its own toggle and words");
        Check(!SwitchPlain(take.Replace("toggle = made.GetComponentInChildren<Toggle>(true);", string.Empty)), "the switch rule rejects a plain switch whose toggle is not looked for");
        Check(!SwitchPlain(take.Replace("words = made.GetComponentInChildren<TMP_Text>(true);", string.Empty)), "the switch rule rejects a plain switch whose words are not looked for");
        Check(PanelReach(take, shows), "the panel is as wide as the game's under the drop-downs, closes by its own button and when an app opens, and its funnel stands left of the drop-downs");
        Check(!PanelReach(take.Replace("UiClone.Rewire(close, made.Close);", string.Empty), shows), "the reach rule rejects a panel whose close button does nothing");
        Check(!PanelReach(take.Replace("if (_opened != PhoneApp.OpenCount)", "if (false)"), shows), "the reach rule rejects a panel still open when the app is opened again");
        Check(!PanelReach(take.Replace("rect.sizeDelta = new Vector2(_width, -Top);", string.Empty), shows), "the reach rule rejects a panel left at the size the copy gave it");
        Check(!PanelReach(take, shows.Replace("panel.Show(spec.Panel, _flagsOf, Refilter, spec.FilterCount);", "panel.Show(spec.Panel, _flagsOf, Refilter, 0);")),
            "the reach rule rejects a funnel placed over the drop-downs");
        Check(PanelShown(table, shows), "a table shows the panel only when it has one, and hides it otherwise");
        Check(!PanelShown(table, shows.Replace("spec.Panel != null", "true")), "the showing rule rejects a panel shown on every table");
        Check(!PanelShown(table.Replace("ShowPanel(", "Panel("), shows), "the showing rule rejects a table that never shows its panel");
        Check(!PanelShown(table.Replace("UiClone.Safe(() => ShowPanel(", "(() => ShowPanel("), shows), "the showing rule rejects a panel fault that stops the table");
        Check(!PanelShown(table, shows.Replace("if (!_source[r].Info && KindsPass(spec, _source[r]))", "if (!_source[r].Info)")),
            "the showing rule rejects switch counts that ignore the drop-downs");
    }

    private static bool PanelTaken(string shell)
    {
        string make = Body(shell, "public static AppShell Make(FullMenu menu, Transform dormant, string name)");
        if (make == null)
        {
            return false;
        }
        int taken = make.IndexOf("shell.TakePanel(source, root);", System.StringComparison.Ordinal);
        int stripped = make.IndexOf("UiClone.StripGameScripts(root,", System.StringComparison.Ordinal);
        return taken >= 0 && stripped > taken && make.Contains("UiClone.KeepOnly(right, \"TableTabs\", \"EmployeesList\", \"TopButtons\", TableFilterPanel.PanelName, TableFilterPanel.ButtonName);");
    }

    private static bool PanelReach(string take, string shows)
    {
        string opened = Body(take, "public void Show(FilterPanelSpec spec, IList<ulong> rows, Action changed, int drops)"), fit = Body(take, "private void Fit()"), place = Body(take, "private void PlaceButton(int drops)");
        return opened != null && fit != null && place != null && take.Contains("Transform close = panel.Find(\"Headline/CloseButton\");")
               && take.Contains("UiClone.Rewire(close, made.Close);") && opened.Contains("if (_opened != PhoneApp.OpenCount)") && opened.Contains("_panel.SetActive(false);")
               && take.Contains("made._width = WidthOf(livePanel);") && fit.Contains("rect.sizeDelta = new Vector2(_width, -Top);") && place.Contains("FilterDrop.LeftOf(drops")
               && shows.Contains("panel.Show(spec.Panel, _flagsOf, Refilter, spec.FilterCount);");
    }

    private static bool SwitchPlain(string take)
    {
        string body = Body(take, "private bool TakeSwitch(GameObject prefab)");
        return body != null && body.Contains("toggle = made.GetComponentInChildren<Toggle>(true);") && body.Contains("words = made.GetComponentInChildren<TMP_Text>(true);");
    }

    private static bool PanelSafe(string take)
    {
        string body = Body(take, "internal static TableFilterPanel Take(GameObject myEmployees, GameObject rootCopy)");
        return body != null && body.Contains("UiClone.Fallback(") && body.Contains("if (_missing)") && Count(body, "_missing = true;") == Count(body, "UiClone.Fallback(")
               && take.Contains("BaseFilterToggle") && take.Contains("DestroyImmediate(") && take.Contains("SetIsOnWithoutNotify(");
    }

    private static bool PanelShown(string table, string shows)
    {
        string shown = Body(table, "private void Shown(string selectedId, bool same)");
        string panel = Body(shows, "private void ShowPanel(TableSpec spec)");
        return shown != null && panel != null && shown.Contains("UiClone.Safe(() => ShowPanel(") && panel.Contains("spec.Panel != null") && panel.Contains(".Hide()")
               && panel.Contains("if (!_source[r].Info && KindsPass(spec, _source[r]))") && shows.Contains(".Chosen;");
    }
}
