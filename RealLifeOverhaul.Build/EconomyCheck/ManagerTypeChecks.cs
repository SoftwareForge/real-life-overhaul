using System.Collections.Generic;
using RealLifeOverhaul.Economy;

// Checks for the managers' switches by type of business (Scripts/Economy/Company/ManagerTypeRules.cs, CompanyDirector.ManagerTypes.cs,
// CompanyApp.ManagerTypes.cs): the counts and how a kind stands; only managers who could have a kind and differ are changed, each
// through the one manager's own switch, the page drawn again once; what was set is remembered by type and a new manager starts
// with it, kept in the save; the page wired into the Managers tab and the owner's overview; its texts.
internal static partial class Program
{
    private static void ManagerTypes()
    {
        ManagerTypeCounts();
        ManagerTypeStarts();
        ManagerTypeStore();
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
        Check(n.Places == 4 && n.Managers == 3 && n.Applicable == 3 && n.Given == 2 && n.Kinds == (shop | house),
            "manager types: places, managers, those who could have a kind and those who have it are counted; a place with no manager adds a place and its kinds");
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

    private static void ManagerTypeStarts()
    {
        int shop = ManagerRules.Kinds(ManagedKind.Shop), house = ManagerRules.Kinds(ManagedKind.Warehouse);
        int hiring = ManagerRules.Bit(ManagerTask.Hiring), rota = ManagerRules.Bit(ManagerTask.Rota), prices = ManagerRules.Bit(ManagerTask.Prices);
        var list = new List<TypeSwitches>();
        Check(ManagerTypeRules.StartTasks(list, "Gym", shop) == shop && ManagerTypeRules.StartTasks(null, "Gym", shop) == shop && ManagerTypeRules.StartsWith(list, "Gym", ManagerTask.Hiring),
            "manager types starts: with nothing set a new manager starts with every kind the place has, as before");
        ManagerTypeRules.Record(list, "Gym", ManagerTask.Hiring, false);
        Check(ManagerTypeRules.StartTasks(list, "Gym", shop) == (shop & ~hiring) && ManagerTypeRules.StartTasks(list, "Shop", shop) == shop
              && !ManagerTypeRules.StartsWith(list, "Gym", ManagerTask.Hiring) && ManagerTypeRules.StartsWith(list, "Gym", ManagerTask.Rota),
            "manager types starts: a kind taken back for a type starts off there only, the others as before");
        ManagerTypeRules.Record(list, "Gym", ManagerTask.Hiring, true);
        Check(list.Count == 1 && ManagerTypeRules.StartTasks(list, "Gym", shop) == shop, "manager types starts: set again, a type's kind follows the last setting, one entry a type");
        ManagerTypeRules.Record(list, "Gym", ManagerTask.Hiring, false);
        ManagerTypeRules.Record(list, "Gym", ManagerTask.Rota, false);
        ManagerTypeRules.Record(list, ManagerTypeRules.Every, ManagerTask.Hiring, true);
        Check(ManagerTypeRules.StartTasks(list, "Gym", shop) == (shop & ~rota) && ManagerTypeRules.Find(list, "Gym").Set == rota,
            "manager types starts: set for every business, a kind replaces what single types had of it; their other kinds stay");
        ManagerTypeRules.Record(list, ManagerTypeRules.Every, ManagerTask.Prices, false);
        ManagerTypeRules.Record(list, "Gym", ManagerTask.Prices, true);
        Check(ManagerTypeRules.StartTasks(list, "Shop", shop) == (shop & ~prices) && ManagerTypeRules.StartTasks(list, "Gym", shop) == (shop & ~rota)
              && ManagerTypeRules.StartTasks(list, "Store", house) == (house & ~prices),
            "manager types starts: a type's own setting goes over every business's; a place never starts with a kind it lacks");
        ManagerTypeRules.Record(list, ManagerTypeRules.Every, ManagerTask.Rota, true);
        Check(ManagerTypeRules.Find(list, "Gym") != null && ManagerTypeRules.Find(list, "Gym").Set == prices, "manager types starts: a type's entry with kinds left is kept");
        ManagerTypeRules.Record(list, ManagerTypeRules.Every, ManagerTask.Prices, true);
        Check(ManagerTypeRules.Find(list, "Gym") == null, "manager types starts: a type's entry with no kind left is let go");
        var full = new List<TypeSwitches>();
        for (int i = 0; i < ManagerTypeRules.TypesMost + 5; i++)
        {
            ManagerTypeRules.Record(full, "T" + i, ManagerTask.Hiring, false);
        }
        ManagerTypeRules.Record(full, "", ManagerTask.Hiring, false);
        ManagerTypeRules.Record(full, "T1", ManagerTask.Count, false);
        Check(full.Count == ManagerTypeRules.TypesMost - 1 && ManagerTypeRules.Find(full, "") == null && ManagerTypeRules.Find(full, "T1").Set == hiring,
            "manager types starts: types remembered are capped, a place kept for every business; no type or no such kind is not remembered");
        ManagerTypeRules.Record(full, ManagerTypeRules.Every, ManagerTask.Rota, false);
        ManagerTypeRules.Record(full, "T999", ManagerTask.Rota, false);
        Check(full.Count == ManagerTypeRules.TypesMost && ManagerTypeRules.Find(full, ManagerTypeRules.Every) != null && ManagerTypeRules.Find(full, "T999") == null,
            "manager types starts: a full list still takes every business's setting, then no more types");
    }

    private static void ManagerTypeStore()
    {
        var s = new ManagerState();
        ManagerTypeRules.Record(s.Types, "Gym", ManagerTask.Hiring, false);
        ManagerTypeRules.Record(s.Types, "Gym", ManagerTask.Rota, true);
        ManagerTypeRules.Record(s.Types, ManagerTypeRules.Every, ManagerTask.Stock, false);
        string line = ManagerStore.Write(s);
        ManagerState back = ManagerStore.Read(line, out int version);
        TypeSwitches gym = back != null ? ManagerTypeRules.Find(back.Types, "Gym") : null;
        TypeSwitches every = back != null ? ManagerTypeRules.Find(back.Types, ManagerTypeRules.Every) : null;
        Check(line.Contains("^t:") && version == ManagerStore.Version && back.Types.Count == 2 && gym != null && every != null
              && gym.Set == (ManagerRules.Bit(ManagerTask.Hiring) | ManagerRules.Bit(ManagerTask.Rota)) && gym.On == ManagerRules.Bit(ManagerTask.Rota)
              && every.Set == ManagerRules.Bit(ManagerTask.Stock) && every.On == 0,
            "manager types store: the switches by type come back as written");
        Check(!ManagerStore.Write(new ManagerState()).Contains("^t:"), "manager types store: with nothing set the line has no such part");
        ManagerState old = ManagerStore.Read("v=1^h:0|1|0^m:^d:", out _);
        Check(old != null && old.Types.Count == 0, "manager types store: a line from before has none, and reads as before");
        int all = (1 << (int)ManagerTask.Count) - 1;
        ManagerState odd = ManagerStore.Read("v=1^h:0|1|0^t:Gym|x|1;|4|4;Gym|8|8;Shop|0|1;Bar|" + (all + 4096) + "|" + int.MaxValue + ";Pub;Inn|2|3;Gym|1|1^q:new", out _);
        TypeSwitches bar = odd != null ? ManagerTypeRules.Find(odd.Types, "Bar") : null, inn = odd != null ? ManagerTypeRules.Find(odd.Types, "Inn") : null;
        Check(odd != null && odd.Types.Count == 3 && ManagerTypeRules.Find(odd.Types, "Gym").Set == 8
              && bar != null && bar.Set == all && (bar.On & ~bar.Set) == 0 && inn != null && inn.Set == 2 && inn.On == 2,
            "manager types store: a record with no type or no kinds is left out (a later one of that type is read), a type twice keeps the first; kinds are bounded, a part it does not know skipped");
    }

    private static void ManagerTypeWiring()
    {
        string glue = ModSource(@"Economy\Company\CompanyDirector.ManagerTypes.cs");
        string page = ModSource(@"Economy\Company\CompanyApp.ManagerTypes.cs");
        string tab = ModSource(@"Economy\Company\CompanyApp.Managers.cs");
        string groups = ModSource(@"Economy\Company\CompanyApp.ManagerGroups.cs");
        string director = ModSource(@"Economy\Company\CompanyDirector.cs");
        string owner = MemberText(ModSource(@"Economy\Company\CompanyApp.Executives.cs"), "private void WriteOwnerOverview(");
        string appointed = MemberText(ModSource(@"Economy\Company\CompanyDirector.Managers.cs"), "private ManagerFile Appointed(");
        string set = MemberText(glue, "public void ManagerTaskSetType(");
        Check(set.Contains("ManagerTaskSet(mp.Place.Place, task, on);") && set.Contains("ManagerTypeRules.Changes(") && set.Contains("_batching = true;")
              && set.Contains("_batching = false;") && set.Contains("finally") && set.IndexOf("Changed();") > set.IndexOf("_batching = false;"),
            "manager types wiring: each manager is set through their own switch (its side effects kept), the redraw waits for the end");
        Check(set.Contains("ManagerTypeRules.Record(_mgr.Types, type, task, on);") && set.IndexOf("Changed();") > set.IndexOf("finally"),
            "manager types wiring: what was set is remembered for the type, and the page is drawn again even if a switch throws");
        Check(appointed.Contains("ManagerTypeRules.StartTasks(_mgr.Types, TypeOf(mp), ManagerRules.Kinds(mp.Kind))"),
            "manager types wiring: a newly appointed manager starts with the switches of their type");
        Check(owner.Contains("Pick(TypesPick,") && owner.Contains("c.AllPlaces > 0") && groups.Contains("if (c.AllPlaces > 0)"),
            "manager types wiring: the page is reached from the owner's overview too");
        Check(MemberText(director, "internal void Changed()").Contains("_batching"), "manager types wiring: Changed waits while a batch runs");
        Check(tab.Contains("if (WriteTypes(box, ref selected))") && groups.Contains("Go(TypesPick)"),
            "manager types wiring: the page is reached from the Managers tab's directory");
        string type = MemberText(page, "private void WriteType(");
        Check(type.Contains("ManagerRules.Has(n.Kinds, task)") && type.Contains("reallife_mgr_types_given_none")
              && !type.Contains("return;"),
            "manager types wiring: a type with no manager yet still lists its kinds, so the first ones can be given a start");
        Check(type.Contains("_director.TypeStartsWith(type, task)") && type.Contains("reallife_mgr_types_start_off") && type.Contains("state != TypeState.None || starts"),
            "manager types wiring: a kind new managers start without is said, and can be set again even when every manager already matches");
        Check(type.Contains("_director.ManagerTaskSetType(type, task, true)") && type.Contains("_director.ManagerTaskSetType(type, task, false)") && type.Contains("n.Applicable == 0"),
            "manager types wiring: each kind a type's places have gets give and take back for all; a kind none has is left out");
        Check(InOrder(type, "bool on = (n.Applicable == 0 || state == TypeState.All) && starts;", "Action<bool> set = v => _director.ManagerTaskSetType(type, task, v);",
                "if (box.Toggle(TaskKeys[t], note, on, set))", "continue;", "box.ButtonRow()")
              && type.Contains("reallife_mgr_types_note_none") && type.Contains("\"reallife_mgr_types_note\", \"count\""),
            "manager types wiring: each kind is a switch named after it, as on a business's own page, with how many have it under the name;"
            + " on only while all have it and new ones start with it; buttons only where the game's switch row cannot be built (owner 2026-12-15)");
    }

    private static void ManagerTypeWords()
    {
        string[] keys =
        {
            "reallife_mgr_types_open", "reallife_mgr_types_title", "reallife_mgr_types_all", "reallife_mgr_types_what", "reallife_mgr_types_none", "reallife_mgr_types_none_here",
            "reallife_mgr_types_no_manager", "reallife_mgr_types_hiring", "reallife_mgr_types_given", "reallife_mgr_types_give_all", "reallife_mgr_types_take_all",
            "reallife_mgr_types_later", "reallife_mgr_col_type", "reallife_mgr_types_start_off", "reallife_mgr_types_given_none",
            "reallife_mgr_types_note", "reallife_mgr_types_note_none"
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
            all &= words["reallife_mgr_types_note"].Contains("{count}") && words["reallife_mgr_types_note"].Contains("{all}") && !words["reallife_mgr_types_note"].Contains("{task}");
            Check(all, "manager types words: every text in " + code + ", with its fields and no long dashes");
        }
    }
}
