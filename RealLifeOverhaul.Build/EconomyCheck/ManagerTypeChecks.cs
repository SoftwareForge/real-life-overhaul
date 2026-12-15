using System.Collections.Generic;
using RealLifeOverhaul.Economy;

// Checks for the managers' switches by type of business (Scripts/Economy/Company/ManagerTypeRules.cs, CompanyDirector.ManagerTypes.cs,
// CompanyApp.ManagerTypes.cs): the counts and how a kind stands; only managers who could have a kind and differ are changed, each
// through the one manager's own switch, the page drawn again once; the page wired into the Managers tab; its texts.
internal static partial class Program
{
    private static void ManagerTypes()
    {
        ManagerTypeCounts();
        ManagerTypeWiring();
        ManagerTypeWords();
    }

    private static void ManagerTypeCounts()
    {
        int shop = ManagerRules.Kinds(ManagedKind.Shop), house = ManagerRules.Kinds(ManagedKind.Warehouse);
        int hiring = ManagerRules.Bit(ManagerTask.Hiring), prices = ManagerRules.Bit(ManagerTask.Prices);
        var n = new ManagerTypeCount();
        ManagerTypeRules.Add(ref n, true, shop, hiring, ManagerTask.Hiring);
        ManagerTypeRules.Add(ref n, true, shop, 0, ManagerTask.Hiring);
        ManagerTypeRules.Add(ref n, false, shop, hiring, ManagerTask.Hiring);
        ManagerTypeRules.Add(ref n, true, house, hiring, ManagerTask.Hiring);
        Check(n.Places == 4 && n.Managers == 3 && n.Applicable == 3 && n.Given == 2,
            "manager types: places, managers, those who could have a kind and those who have it are counted; a place with no manager adds a place only");
        var p = new ManagerTypeCount();
        ManagerTypeRules.Add(ref p, true, house, prices, ManagerTask.Prices);
        ManagerTypeRules.Add(ref p, true, shop, prices, ManagerTask.Prices);
        Check(!ManagerRules.Has(house, ManagerTask.Prices) && p.Managers == 2 && p.Applicable == 1 && p.Given == 1,
            "manager types: a manager whose place has no such kind (a warehouse's prices) is not counted for it, whatever their bits say");
        Check(ManagerTypeRules.State(0, 5) == TypeState.None && ManagerTypeRules.State(5, 5) == TypeState.All && ManagerTypeRules.State(2, 5) == TypeState.Mixed
              && ManagerTypeRules.State(0, 0) == TypeState.None && ManagerTypeRules.State(3, 0) == TypeState.None,
            "manager types: none, all or mixed; with nobody who could have it, none");
        Check(ManagerTypeRules.Changes(true, shop, hiring, ManagerTask.Hiring, false) && !ManagerTypeRules.Changes(true, shop, hiring, ManagerTask.Hiring, true)
              && ManagerTypeRules.Changes(true, shop, 0, ManagerTask.Hiring, true) && !ManagerTypeRules.Changes(false, shop, 0, ManagerTask.Hiring, true)
              && !ManagerTypeRules.Changes(true, house, 0, ManagerTask.Prices, true),
            "manager types: only a manager who could have the kind and differs is changed; no manager, or a kind the place lacks, never");
    }

    private static void ManagerTypeWiring()
    {
        string glue = ModSource(@"Economy\Company\CompanyDirector.ManagerTypes.cs");
        string page = ModSource(@"Economy\Company\CompanyApp.ManagerTypes.cs");
        string tab = ModSource(@"Economy\Company\CompanyApp.Managers.cs");
        string groups = ModSource(@"Economy\Company\CompanyApp.ManagerGroups.cs");
        string director = ModSource(@"Economy\Company\CompanyDirector.cs");
        string set = MemberText(glue, "public void ManagerTaskSetType(");
        Check(set.Contains("ManagerTaskSet(mp.Place.Place, task, on);") && set.Contains("ManagerTypeRules.Changes(") && set.Contains("_batching = true;")
              && set.Contains("_batching = false;") && set.Contains("finally") && set.IndexOf("Changed();") > set.IndexOf("_batching = false;"),
            "manager types wiring: each manager is set through their own switch (its side effects kept), the redraw waits for the end");
        Check(MemberText(director, "internal void Changed()").Contains("_batching"), "manager types wiring: Changed waits while a batch runs");
        Check(tab.Contains("if (WriteTypes(box, ref selected))") && groups.Contains("Go(TypesPick)"),
            "manager types wiring: the page is reached from the Managers tab's directory");
        string type = MemberText(page, "private void WriteType(");
        Check(type.Contains("_director.ManagerTaskSetType(type, task, true)") && type.Contains("_director.ManagerTaskSetType(type, task, false)") && type.Contains("n.Applicable == 0"),
            "manager types wiring: each kind a type's places have gets give and take back for all; a kind none has is left out");
    }

    private static void ManagerTypeWords()
    {
        string[] keys =
        {
            "reallife_mgr_types_open", "reallife_mgr_types_title", "reallife_mgr_types_all", "reallife_mgr_types_what", "reallife_mgr_types_none", "reallife_mgr_types_none_here",
            "reallife_mgr_types_no_manager", "reallife_mgr_types_hiring", "reallife_mgr_types_given", "reallife_mgr_types_give_all", "reallife_mgr_types_take_all",
            "reallife_mgr_types_later", "reallife_mgr_col_type"
        };
        foreach (string code in new[] { "en", "pt", "zh-cn" })
        {
            Dictionary<string, string> words = LocaleFile(code);
            bool all = true;
            foreach (string key in keys)
            {
                all &= words.TryGetValue(key, out string text) && text.Length > 0 && text.IndexOf('–') < 0 && text.IndexOf('—') < 0;
            }
            all &= words["reallife_mgr_types_given"].Contains("{task}") && words["reallife_mgr_types_given"].Contains("{count}") && words["reallife_mgr_types_given"].Contains("{all}");
            Check(all, "manager types words: every text in " + code + ", with its fields and no long dashes");
        }
    }
}
