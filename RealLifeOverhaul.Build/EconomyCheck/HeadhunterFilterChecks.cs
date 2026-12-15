using System.Collections.Generic;
using RealLifeOverhaul;
using RealLifeOverhaul.Ui;

// Checks for the headhunters' standard deal breakers (Scripts/Ui/Headhunters/HeadhunterFilterRules.cs, HeadhunterFilters.cs):
// the list and Clear all, what a plan gets from it within its points, the save line, a player's round of
// switching job types, and the watcher's wiring into the game's page, the save and the mod.
internal static partial class Program
{
    private static void HeadhunterFilters()
    {
        HeadhunterFilterLearning();
        HeadhunterFilterPicking();
        HeadhunterFilterStore();
        HeadhunterFilterRound();
        HeadhunterFilterWiring();
    }

    private static List<string> L(params string[] items) => new List<string>(items);

    private static int HuntCost(string type) => type == "free" ? 0 : type == "dear" ? 60 : type == "lost" ? -1 : 20;

    private static void HeadhunterFilterLearning()
    {
        var wanted = L("a", "b");
        HeadhunterFilterRules.Add(wanted, "c");
        HeadhunterFilterRules.Add(wanted, "c");
        HeadhunterFilterRules.Add(wanted, "");
        HeadhunterFilterRules.Add(wanted, null);
        Check(HeadhunterFilterRules.Same(wanted, L("a", "b", "c")), "headhunter filters: a deal breaker ticked is on the list once, and no empty one");
        var full = new List<string>();
        for (int i = 0; i < HeadhunterFilterRules.Most + 3; i++)
        {
            HeadhunterFilterRules.Add(full, "t" + i);
        }
        HeadhunterFilterRules.Add(full, new string('x', HeadhunterFilterRules.LongestName + 1));
        HeadhunterFilterRules.Add(full, "a^b");
        int last = HeadhunterFilterRules.Most + 2;
        Check(full.Count == HeadhunterFilterRules.Most && full[full.Count - 1] == "t" + last && !full.Contains("t0") && !HeadhunterFilterRules.Fits("a^b") && HeadhunterFilterRules.Fits("t1"),
            "headhunter filters: the list is capped, the oldest giving way to a new tick; a name too long or with the line's divider is not taken");
        Check(HeadhunterFilterRules.Same(L("a", "b"), L("b", "a")) && !HeadhunterFilterRules.Same(L("a", "b"), L("a", "c")) && !HeadhunterFilterRules.Same(L("a"), L("a", "b")),
            "headhunter filters: the same deal breakers in any order are the same");
    }

    private static void HeadhunterFilterPicking()
    {
        var groups = new[] { new[] { "c", "a" }, null, new[] { "dear", "b", "free", "lost" } };
        var into = new List<string>();
        HeadhunterFilterRules.Pick(L("a", "b", "c", "x"), groups, HuntCost, 100, null, into);
        Check(into.Count == 3 && into[0] == "c" && into[1] == "a" && into[2] == "b",
            "headhunter filters: a plan gets the listed ones its job type has, in the game's order; one the type lacks is left out");
        HeadhunterFilterRules.Pick(L("a", "b", "c", "dear", "free"), groups, HuntCost, 50, null, into);
        Check(HeadhunterFilterRules.Same(into, L("c", "a", "free")),
            "headhunter filters: they are taken while the plan's points last; one too dear stays out, a cheaper one after it still fits");
        HeadhunterFilterRules.Pick(L("lost", "a"), groups, HuntCost, 100, null, into);
        Check(HeadhunterFilterRules.Same(into, L("a")), "headhunter filters: a deal breaker the game has no cost for is left out");
        HeadhunterFilterRules.Pick(L("a"), null, HuntCost, 100, null, into);
        Check(into.Count == 0, "headhunter filters: a job type with no deal breakers gets none");
        HeadhunterFilterRules.Pick(L("a", "c"), groups, HuntCost, 0, null, into);
        Check(into.Count == 0, "headhunter filters: with no points, none (the list keeps them for a stronger headhunter)");
        HeadhunterFilterRules.Pick(L("c", "a", "b"), groups, HuntCost, 40, L("b", "a"), into);
        Check(HeadhunterFilterRules.Same(into, L("a", "b")),
            "headhunter filters: the ones ticked on the plan go first, so a fresh tick there is never pushed out by one listed earlier");
    }

    private static void HeadhunterFilterStore()
    {
        HeadhunterFilterRules.Reset();
        Check(HeadhunterFilterRules.Read(null) && !HeadhunterFilterRules.Known && HeadhunterFilterRules.Wanted.Count == 0, "headhunter filters store: no line is no list yet");
        var data = new Dictionary<string, string>();
        HeadhunterFilterRules.WriteSave(data);
        Check(!data.ContainsKey(HeadhunterFilterRules.Key), "headhunter filters store: with no list yet nothing is written");
        HeadhunterFilterRules.Add(HeadhunterFilterRules.Wanted, "smoker");
        HeadhunterFilterRules.Add(HeadhunterFilterRules.Wanted, "late");
        HeadhunterFilterRules.Known = true;
        HeadhunterFilterRules.WriteSave(data);
        string line = data[HeadhunterFilterRules.Key];
        HeadhunterFilterRules.Reset();
        HeadhunterFilterRules.ReadSave(data);
        Check(line == "v=1^smoker^late" && HeadhunterFilterRules.Known && HeadhunterFilterRules.Wanted.Count == 2 && HeadhunterFilterRules.Wanted[1] == "late",
            "headhunter filters store: the list comes back as written, in its order");
        Check(HeadhunterFilterRules.Read("v=1") && HeadhunterFilterRules.Known && HeadhunterFilterRules.Wanted.Count == 0, "headhunter filters store: an empty list is a list (nothing wanted)");
        Check(HeadhunterFilterRules.Read("v=1^^a^a^" + new string('x', 90)) && HeadhunterFilterRules.Wanted.Count == 1, "headhunter filters store: empty, twice or too long is left out");
        var odd = new Dictionary<string, string> { { HeadhunterFilterRules.Key, "v=9^a" } };
        HeadhunterFilterRules.ReadSave(odd);
        HeadhunterFilterRules.Known = true;
        HeadhunterFilterRules.WriteSave(odd);
        Check(!HeadhunterFilterRules.Read("v=9^a") && odd[HeadhunterFilterRules.Key] == "v=9^a", "headhunter filters store: a line of another version is kept as it was read");
        HeadhunterFilterRules.Reset();
    }

    // A player's round, as the watcher runs it: the list learns only from clicks, and the plan shown is held to the pick.
    private static void HeadhunterFilterRound()
    {
        HeadhunterFilterRules.Reset();
        var cashier = new[] { new[] { "smoker", "late" }, new[] { "weekend" } };
        var cleaner = new[] { new[] { "smoker" } };
        var plan = L("late");
        foreach (string t in plan)
        {
            HeadhunterFilterRules.Add(HeadhunterFilterRules.Wanted, t);   // the first plan seen gives the list
        }
        HeadhunterFilterRules.Known = true;
        HeadhunterFilterRules.Add(HeadhunterFilterRules.Wanted, "smoker");   // a click: ticked
        plan.Clear();   // the game clears on a switch of job type, or on the same one picked again: not a click, nothing learnt
        HeadhunterFilterRules.Pick(HeadhunterFilterRules.Wanted, cashier, HuntCost, 100, new List<string>(plan), plan);
        bool again = HeadhunterFilterRules.Same(plan, L("smoker", "late"));
        HeadhunterFilterRules.Pick(HeadhunterFilterRules.Wanted, cleaner, HuntCost, 100, new List<string>(plan), plan);
        bool cleanerGot = HeadhunterFilterRules.Same(plan, L("smoker"));
        HeadhunterFilterRules.Pick(HeadhunterFilterRules.Wanted, cashier, HuntCost, 20, new List<string>(plan), plan);
        bool fewer = HeadhunterFilterRules.Same(plan, L("smoker"));
        HeadhunterFilterRules.Pick(HeadhunterFilterRules.Wanted, cashier, HuntCost, 100, new List<string>(plan), plan);
        bool back = HeadhunterFilterRules.Same(plan, L("smoker", "late"));
        HeadhunterFilterRules.Wanted.Remove("late");   // a click: unticked
        Check(again && cleanerGot && fewer && back && HeadhunterFilterRules.Same(HeadhunterFilterRules.Wanted, L("smoker")),
            "headhunter filters: a game clear puts the list back; a tick is kept through a type that lacks it, through fewer points, and comes back");
        HeadhunterFilterRules.Add(HeadhunterFilterRules.Wanted, "late");
        HeadhunterFilterRules.Add(HeadhunterFilterRules.Wanted, "other");
        HeadhunterFilterRules.Drop(HeadhunterFilterRules.Wanted, cashier);
        HeadhunterFilterRules.Drop(HeadhunterFilterRules.Wanted, null);
        Check(HeadhunterFilterRules.Same(HeadhunterFilterRules.Wanted, L("other")), "headhunter filters: Clear all takes that job type's deal breakers off the list, others stay");
        HeadhunterFilterRules.Reset();
    }

    private static void HeadhunterFilterWiring()
    {
        string watch = ModSource(@"Ui\Headhunters\HeadhunterFilters.cs");
        string state = ModSource(@"Core\ModState.cs");
        string mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        string step = MemberText(watch, "private void Step()");
        string apply = MemberText(watch, "private void Apply(HeadhunterPlan plan)");
        string editable = MemberText(watch, "private HeadhunterPlan Editable()");
        string clicked = MemberText(watch, "private void Clicked(string type, bool on)");
        string cleared = MemberText(watch, "private void Cleared()");
        string hook = MemberText(watch, "private void Hook()");
        string find = MemberText(watch, "private bool Find()");
        Check(editable.Contains("plan.isRecruiting") && editable.Contains("string.IsNullOrEmpty(plan.assignedEmployeeId)") && step.Contains("!_tab.isActiveAndEnabled"),
            "headhunter filters wiring: a plan recruiting or with no headhunter, or the page closed, is only looked at");
        Check(step.Contains("if (!HeadhunterFilterRules.Known)") && step.IndexOf("if (!HeadhunterFilterRules.Known)") < step.IndexOf("Apply(plan)")
              && clicked.Contains("Seed(plan)"),
            "headhunter filters wiring: the first plan seen (or clicked on) gives the list before any plan is changed");
        Check(!watch.Contains("HeadhunterFilterRules.Learn(") && clicked.Contains("HeadhunterFilterRules.Wanted.Remove(type)") && clicked.Contains("HeadhunterFilterRules.Add(")
              && cleared.Contains("HeadhunterFilterRules.Drop(") && hook.Contains("_breakers.onDealBreakerToggled += _onClick") && hook.Contains("_clear.onClick.AddListener(_onClear)"),
            "headhunter filters wiring: the list learns only from the player's clicks and Clear all, never from what the game clears");
        Check(find.Contains("_breakers != null && _clear != null)") && find.Contains("GetComponentInChildren<Button>(true)"),
            "headhunter filters wiring: the page counts as found only with Clear all's button, so its listener is always set");
        Check(step.Contains("points != _points") && step.Contains("plan.skillRecruiting != _skill") && step.Contains("_changes != _made")
              && step.Contains("!HeadhunterFilterRules.Same(_pick, plan.dealBreakerTypes)"),
            "headhunter filters wiring: the pick is made again for another plan, job type, points or list, and the plan held to it");
        Check(apply.Contains("plan.dealBreakerTypes.AddRange(_pick)") && apply.Contains("_breakers.toggledDealBreakersTypes = new List<string>(_pick)")
              && apply.Contains("_breakers.SetDealBreakersForSkill(plan.skillRecruiting, true)") && apply.Contains("GameContract.HuntPointsUsed.Method"),
            "headhunter filters wiring: the pick goes to the plan and the page, as the game sets the page up, and to its points bubble");
        Check(!watch.Contains("Harmony") && watch.Contains("Guard.Fail(Kept, e, this)") && watch.Contains("GameContract.HeadhunterFiltersPart.Off")
              && MemberText(watch, "private void OnDestroy()").Contains("Unhook();"),
            "headhunter filters wiring: no Harmony; its own guard, off with its part of the game contract, its listeners taken off");
        Check(state.Contains("Ui.HeadhunterFilterRules.Reset();") && state.Contains("Ui.HeadhunterFilterRules.ReadSave(data);") && state.Contains("Ui.HeadhunterFilterRules.WriteSave(data);")
              && mod.Contains("Guard.Add<Ui.HeadhunterFilters>(_root)"),
            "headhunter filters wiring: the list is reset, read and written with the save, and the watcher made with the mod");
    }
}
