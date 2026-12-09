using System;

// F9 opens Company, Rota (StaffOverviewKey, Core/Keys). The watch and the binding run only in the game, so they are read as
// source: each rule is run on the source and on a variant that breaks it, which must fail.
internal static partial class Program
{
    private static void SurveyKeyRules()
    {
        string watch = SurveySource("StaffOverviewKey.cs"), director = SurveySource("CompanyDirector.cs");
        string keys = ModSource(@"Core\Keys.cs").Replace("\r\n", "\n"), features = ModSource(@"Meta\FeatureList.cs").Replace("\r\n", "\n");
        string options = ModSource(@"Meta\OptionsTree.cs").Replace("\r\n", "\n");
        Check(watch.Length > 0 && director.Length > 0 && keys.Length > 0 && features.Length > 0 && options.Length > 0, "staff overview key: the sources are found");
        SurveyRule("one key read a frame, and on the press only Company, Rota is opened", watch,
            c => SurveyOrder(MemberText(c, "private void OnUpdate()"), "try", "if (Keys.Down(KeyAction.StaffOverview))", "CompanyDirector.Instance?.Open(CompanyDirector.TabRota, null);", "catch (Exception e)")
                 && Occurs(c, "Keys.Down(") == 1,
            "CompanyDirector.TabRota, null", "CompanyDirector.TabCover, null");
        SurveyRule("the key read sits inside the press's own catch too", watch,
            c => SurveyOrder(MemberText(c, "private void OnUpdate()"), "try", "Keys.Down(", "catch (Exception e)"),
            "            try\n            {\n                if (Keys.Down", "            if (Keys.Down");
        SurveyRule("the frame's guard is the rota's: a key fault never stops Company", watch,
            c => c.Contains("Guard.For(\"economy_rota\", \"StaffOverviewKey\"") && !c.Contains("Guard.For(\"economy_company\""),
            "Guard.For(\"economy_rota\"", "Guard.For(\"economy_company\"");
        SurveyRule("the frame is guarded and timed like the other watches", watch,
            c => SurveyOrder(MemberText(c, "private void Update()"), "using var hotSpot = HotSpots.Time(HotUpdate);", "if (FrameGuard.Off || _failed)", "enabled = false;", "OnUpdate();", "Guard.Fail(FrameGuard, e, this);"),
            "Guard.Fail(FrameGuard, e, this);", string.Empty);
        SurveyRule("a fault on the press says so once and the key does nothing for the session", watch,
            c => SurveyOrder(MemberText(c, "private void OnUpdate()"), "catch (Exception e)", "SwitchOff(e);")
                 && SurveyOrder(MemberText(c, "private void SwitchOff(Exception e)"), "_failed = true;", "enabled = false;", "CompanyDirector.Logger?.Warn(") && Occurs(c, "Warn(") == 1,
            "_failed = true;", string.Empty);
        SurveyRule("the director puts the watch beside itself when it starts", director,
            c => SurveyOrder(MemberText(c, "private void Awake()"), "EconomyDirector.AfterDay += _onDay;", "Guard.Add<StaffOverviewKey>(gameObject);"),
            "Guard.Add<StaffOverviewKey>(gameObject);", string.Empty);
        SurveyRule("the action follows the driver's in KeyAction and in the bindings, on F9 alone", keys,
            c => SurveyOrder(c, "        Driver,", "        StaffOverview,", "        HistoryBack,", "new Binding(\"driver\"", "new Binding(\"staff_overview\", \"reallife_keys_staff_overview\", KeyCode.F9)", "new Binding(\"history_back\""),
            "\"reallife_keys_staff_overview\", KeyCode.F9)", "\"reallife_keys_staff_overview\", KeyCode.F10)");
        SurveyRule("the character report moved to Shift+F9", keys,
            c => c.Contains("new Binding(\"character_report\", \"reallife_keys_character_report\", KeyCode.F9, KeyModifier.Shift)"),
            "KeyCode.F9, KeyModifier.Shift)", "KeyCode.F9)");
        SurveyRule("the key is not a diagnostic key: it works without Developer diagnostics", features,
            c => !c.Contains("KeyAction.StaffOverview") && c.Contains(".Diagnostic(KeyAction.PerfProbe, KeyAction.PerfBench, KeyAction.CharacterReport)"),
            ".Diagnostic(KeyAction.PerfProbe,", ".Diagnostic(KeyAction.StaffOverview, KeyAction.PerfProbe,");
        SurveyRule("the key is listed on the options page with the other keys", options,
            c => c.Contains("\"reallife_keys_driver\", \"reallife_keys_staff_overview\""),
            "\"reallife_keys_driver\", \"reallife_keys_staff_overview\"", "\"reallife_keys_driver\"");
    }
}
