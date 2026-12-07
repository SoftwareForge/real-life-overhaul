using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

// BizMan's business list loses its sort whenever the game refills its rows (a base-game bug): an open, a filter, the search
// all refill them unsorted while the head still shows the arrow. Core/GameUi/BizManListSort hears each refill, waits for it to
// settle and presses that head again, at most twice a refill, when the rows are not in its order (BizManListSortRules). The
// rules, runs against a head that flips as the game's does, and the sources. Run with --biz-sort.
internal static partial class Program
{
    private static void BizSort()
    {
        BizSortOrder();
        BizSortPresses();
        BizSortSettle();
        BizSortRuns();
        BizSortSources();
    }

    private static bool SortedAs(bool down, params object[] keys) => BizManListSortRules.InOrder(keys, down);

    private static void BizSortOrder()
    {
        Check(SortedAs(false, 1, 2, 3) && SortedAs(true, 3, 2, 1), "biz sort: rows sorted up and down are in order");
        Check(!SortedAs(true, 1, 2, 3) && !SortedAs(false, 3, 2, 1), "biz sort: rows the other way round are not in order");
        Check(!SortedAs(false, 2, 1, 3) && !SortedAs(true, 2, 1, 3) && !SortedAs(false, 1, 3, 2), "biz sort: shuffled rows are not in order");
        Check(SortedAs(false, 1, 2, 2, 3) && SortedAs(true, 3, 2, 2, 1) && SortedAs(false, 5, 5, 5) && SortedAs(true, 5, 5, 5), "biz sort: ties are in order");
        Check(SortedAs(false) && SortedAs(true) && SortedAs(false, 7) && SortedAs(true, 7), "biz sort: no row or one row is in order");
        Check(SortedAs(false, 1.5f, 20.25f, 300f) && !SortedAs(false, 300f, 1.5f), "biz sort: the daily income's floats compare as numbers");
        Check(SortedAs(false, null, "Alpha", "beta", "Gamma") && SortedAs(true, "Gamma", "beta", "Alpha", null),
            "biz sort: names compare as the game's sort does, a building with no business name first going up");
        Check(!SortedAs(false, "beta", "Alpha"), "biz sort: names out of order are not in order");
    }

    private static void BizSortPresses()
    {
        Check(!BizManListSortRules.Press(null, false, null, false, false, 0), "biz sort: no arrow shown asks for no press");
        Check(!BizManListSortRules.Press("Alerts", true, "Alerts", true, true, 0), "biz sort: rows already in the arrow's order ask for no press");
        Check(BizManListSortRules.Press("Alerts", true, "Alerts", true, false, 0), "biz sort: rows not in the arrow's order ask for a press");
        Check(BizManListSortRules.Press("Alerts", true, "Alerts", false, true, 1),
            "biz sort: after one press the arrow points the other way, so a second press follows though the rows match that arrow");
        Check(!BizManListSortRules.Press("Alerts", true, "Alerts", true, false, BizManListSortRules.MostPresses) && BizManListSortRules.MostPresses == 2,
            "biz sort: never more than two presses a refill");
        Check(BizManListSortRules.Press("Status", false, "Alerts", false, true, 0), "biz sort: another head's arrow is not the wanted one");
        Check(BizManListSortRules.Counts(false) && !BizManListSortRules.Counts(true), "biz sort: a refill heard during the keeper's own press is not a refill");
    }

    // Keys typed at 0, 0.1, 0.2 and 0.25 s: the search's refills, each one putting the check off again.
    private static void BizSortSettle()
    {
        float last = 0.25f;
        Check(BizManListSortRules.Settle >= 0.2f && BizManListSortRules.Settle <= 0.5f, "biz sort: a filter's or the search's refill settles in about 0.3 s");
        Check(!BizManListSortRules.Settled(0.3f, last, false) && !BizManListSortRules.Settled(0.5f, last, false),
            "biz sort: no check while the keys come quicker than the settling time");
        Check(BizManListSortRules.Settled(last + BizManListSortRules.Settle, last, false) && BizManListSortRules.Settled(2f, last, false),
            "biz sort: the check comes once the last refill has settled");
        Check(BizManListSortRules.Settled(0f, 0f, true), "biz sort: the open's own refill is checked at once (the next frame)");
    }

    // A head as BaTable.ChangeSortOrder works it: the same head flips the order, another head sorts up; the rows sorted at once.
    private sealed class SortHead
    {
        public string Order;
        public bool Down;
        public List<object> Rows;
        public int Pressed;
        public bool Dead;        // a press that does nothing
        public Action Refilled;  // a press that the game (or a mod) also reports as a refill

        public void Press(string head)
        {
            Pressed++;
            if (!Dead)
            {
                Down = Order == head && !Down;
                Order = head;
                Rows.Sort(Comparer<object>.Default);
                if (Down)
                {
                    Rows.Reverse();
                }
            }
            Refilled?.Invoke();
        }
    }

    // The keeper's loop as BizManListSort runs it after a refill settled: the wanted head read once, then decide, press, read
    // again. Returns the refills it counted while pressing.
    private static int SortRun(SortHead h)
    {
        string wanted = h.Order;
        bool wantedDown = h.Down;
        bool pressing = false;
        int counted = 0;
        h.Refilled = () => counted += BizManListSortRules.Counts(pressing) ? 1 : 0;
        for (int presses = 0; ; presses++)
        {
            bool inOrder = BizManListSortRules.InOrder(h.Rows, wantedDown);
            if (!BizManListSortRules.Press(wanted, wantedDown, h.Order, h.Down, inOrder, presses))
            {
                return counted;
            }
            pressing = true;
            h.Press(wanted);
            pressing = false;
        }
    }

    private static void BizSortRuns()
    {
        foreach (bool down in new[] { false, true })
        {
            var h = new SortHead { Order = "Alerts", Down = down, Rows = new List<object> { 4, 1, 9, 1, 7 } };
            SortRun(h);
            Check(h.Pressed == 2 && h.Order == "Alerts" && h.Down == down && BizManListSortRules.InOrder(h.Rows, down),
                "biz sort: an unsorted refill comes back in the arrow's order " + (down ? "down" : "up") + " in two presses, the arrow as it was");
            int before = h.Pressed;
            SortRun(h);
            Check(h.Pressed == before, "biz sort: a list in order is left alone " + (down ? "down" : "up"));

            // A search narrowing the list: the rows refilled unsorted again, sorted again on the next settled refill.
            h.Rows = new List<object> { 7, 1, 4 };
            SortRun(h);
            Check(h.Pressed == before + 2 && h.Down == down && BizManListSortRules.InOrder(h.Rows, down),
                "biz sort: a filter's or the search's refill is sorted again too " + (down ? "down" : "up"));
        }
        var dead = new SortHead { Order = "Satisfaction", Down = true, Rows = new List<object> { 1, 3, 2 }, Dead = true };
        SortRun(dead);
        Check(dead.Pressed == 2, "biz sort: a head that does not sort is pressed twice at most, then left");
        var loud = new SortHead { Order = "Satisfaction", Rows = new List<object> { 3, 1, 2 } };
        int counted = SortRun(loud);
        Check(counted == 0 && loud.Pressed == 2, "biz sort: a press reported as a refill is not counted, so it never starts another round");
        var none = new SortHead { Rows = new List<object> { 3, 1 } };
        SortRun(none);
        Check(none.Pressed == 0, "biz sort: a list with no arrow is never pressed");
    }

    private static void BizSortSources()
    {
        string keeper = ModSource(@"Core\GameUi\BizManListSort.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        string kit = ModSource(@"Ui\BizMan\BizManScreen.Portfolio.cs");
        Check(keeper.Contains("GameContract.BizShops.Field") && keeper.Contains(".bizMan") && keeper.Contains(".list"),
            "biz sort: the keeper reaches the game's list through the contract's BizShops");
        Check(keeper.Contains("onDataChanged += ") && keeper.Contains("onDataChanged -= ") && keeper.Contains("Guard.Wrap("),
            "biz sort: every refill is heard on the game's own onDataChanged, guarded, and let go again");
        Check(keeper.Contains("BizManListSortRules.Counts(") && keeper.Contains("BizManListSortRules.Settled(") && keeper.Contains("BizManListSortRules.Press(")
              && keeper.Contains("BizManListSortRules.InOrder("), "biz sort: the keeper asks the rules: counted, settled, in order, press");
        Check(!keeper.Contains("TypingNow"), "biz sort: a press does not touch the search field's focus or caret, so typing does not hold it back");
        Check(keeper.Contains("onClick.Invoke()") && keeper.Contains("HotSpots.Game()") && keeper.Contains("interactable") && keeper.Contains("finally"),
            "biz sort: the keeper presses the game's own head as a click does, its own press marked until it is done");
        Check(keeper.Contains("private void OnEnable()") && keeper.Contains("StartCoroutine(Guard.Routine(") && keeper.Contains("UiClone.Fallback("),
            "biz sort: the wait runs on the list's own object, guarded, with one fallback line");
        Check(mod.Contains("Guard.Add<GameUi.BizManListSort>(_root)"), "biz sort: the keeper starts with the city, whether the RLO interface is on or off");
        Check(!kit.Contains("BizManListSortRules") && kit.Contains("BizManListSort.Presses"),
            "biz sort: the kit keeps nothing itself and draws again after a press");
    }
}
