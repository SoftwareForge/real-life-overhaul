using System;
using System.Text.RegularExpressions;

// The headquarters key (Ui/BizMan/HeadquartersKey, Core/Keys): Delete by default, opens BizMan at the player's headquarters on
// the tab last open there, only where the game's own BizMan key would open BizMan, and closes it again from the headquarters.
// Each source rule is also run on a broken copy, which it must reject.
internal static partial class Program
{
    private static void HeadquartersKeyChecks(string scripts)
    {
        Section("the headquarters key (Ui/BizMan/HeadquartersKey), in " + scripts);
        string key = Read(scripts, "Ui/BizMan/HeadquartersKey.cs");
        string keys = Read(scripts, "Core/Keys.cs");
        string options = Read(scripts, "Meta/OptionsTree.cs");
        string mod = Read(scripts, "Core/RealLifeOverhaulMod.cs");
        if (key == null || keys == null || options == null || mod == null)
        {
            Check(false, "the headquarters key's sources are not where they were (Ui/BizMan/HeadquartersKey.cs, Core/Keys.cs, Meta/OptionsTree.cs)");
            return;
        }

        Check(Bound(keys), "the key follows the staff overview's in KeyAction and in the bindings, on Delete alone");
        Check(!Bound(keys.Replace("\"reallife_keys_headquarters\", KeyCode.Delete)", "\"reallife_keys_headquarters\", KeyCode.F10)")),
            "the binding rule rejects the photo mode's F10");
        Check(!Bound(keys.Replace("        Headquarters,       //", "        //")), "the binding rule rejects a binding with no action of its own (the order would shift)");

        Check(options.Contains("\"reallife_keys_staff_overview\", \"reallife_keys_headquarters\")"), "the key is listed on the options page with the other interface keys");
        Check(mod.Contains("Guard.Add<Ui.HeadquartersKey>(_root)"), "the mod starts the headquarters key");

        string update = Body(key, "private void OnUpdate()");
        Check(AsGameKey(update), "the key is read once a frame, inside the press's own catch, and not while the game blocks its shortcuts");
        Check(!AsGameKey(update?.Replace(" && !GameManager.ShouldBlockKeyboardShortcuts()", "")), "the key rule rejects a press while the game blocks its shortcuts");
        Check(!AsGameKey(update?.Replace("SwitchOff(e);", "")), "the key rule rejects a fault on the press that is not switched off");

        string press = Body(key, "private void Press(BizManBusiness shown)");
        Check(OpensHeadquarters(press), "the press closes BizMan from the headquarters, else opens the headquarters on the tab last open there, only where BizMan may open");
        Check(!OpensHeadquarters(press?.Replace("menu.bizMan.Open(headquarters.Address, _lastTab);", "menu.bizMan.Open(headquarters.Address, null);")),
            "the press rule rejects a headquarters opened on its first tab whatever was open last");
        Check(!OpensHeadquarters(press?.Replace("|| BizMan.CanOpenFromShortcut()", "|| true")), "the press rule rejects BizMan opened where the game's own key would not");
        Check(!OpensHeadquarters(press?.Replace("menu.CloseFullMenu();", "")), "the press rule rejects a headquarters opened again over itself");

        Check(update != null && Regex.IsMatch(update, @"IsHeadquarters\(shown\.buildingRegistration\) && TabField != null\)\s*\{\s*_lastTab = TabField\.GetValue\(shown\) as string \?\? _lastTab;"),
            "the tab is remembered only while BizMan shows the headquarters");
        Check(key.Contains("TabField = GameContract.BizTab.Field") && key.Contains("reg.businessTypeName == HeadquartersType")
              && key.Contains("HeadquartersType = \"ba:businesstype_headquarters\""), "the tab is the game contract's BizManBusiness._selectedTab, the headquarters the game's business type");
    }

    private static bool Bound(string keys)
    {
        int staffAction = keys.IndexOf("        StaffOverview,", StringComparison.Ordinal);
        int hqAction = keys.IndexOf("        Headquarters,", StringComparison.Ordinal);
        int backAction = keys.IndexOf("        HistoryBack,", StringComparison.Ordinal);
        int staffBind = keys.IndexOf("new Binding(\"staff_overview\"", StringComparison.Ordinal);
        int hqBind = keys.IndexOf("new Binding(\"headquarters\", \"reallife_keys_headquarters\", KeyCode.Delete)", StringComparison.Ordinal);
        int backBind = keys.IndexOf("new Binding(\"history_back\"", StringComparison.Ordinal);
        return staffAction >= 0 && hqAction > staffAction && backAction > hqAction && staffBind >= 0 && hqBind > staffBind && backBind > hqBind;
    }

    private static bool AsGameKey(string update)
    {
        if (update == null)
        {
            return false;
        }
        int at = update.IndexOf("try", StringComparison.Ordinal);
        int down = update.IndexOf("Keys.Down(KeyAction.Headquarters) && !GameManager.ShouldBlockKeyboardShortcuts()", StringComparison.Ordinal);
        int caught = update.IndexOf("SwitchOff(e);", StringComparison.Ordinal);
        return at >= 0 && down > at && caught > down && Regex.Matches(update, @"Keys\.Down\(").Count == 1;
    }

    private static bool OpensHeadquarters(string press)
    {
        if (press == null)
        {
            return false;
        }
        int close = press.IndexOf("menu.CloseFullMenu();", StringComparison.Ordinal);
        int open = press.IndexOf("menu.bizMan.Open(headquarters.Address, _lastTab);", StringComparison.Ordinal);
        return close >= 0 && open > close && press.Contains("GetPlayerBuildingRegistrations(IsHeadquarters)")
               && press.Contains("menu.bizMan.gameObject.activeInHierarchy || BizMan.CanOpenFromShortcut()");
    }
}
