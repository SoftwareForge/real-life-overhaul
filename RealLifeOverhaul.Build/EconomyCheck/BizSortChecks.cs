using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;
using SortStep = RealLifeOverhaul.GameUi.BizManListSortRules.SortStep;

// BizMan's business list loses its sort whenever the game refills its rows (a base-game bug): an open, a filter, the search
// all refill them unsorted while the head still shows the arrow. Core/GameUi/BizManListSort hears each refill and sorts the
// rows again by the game's own one-step sort (BaTable.ChangeSortOrder with no flip), or, in a game without it, presses the
// head at most twice once the refill settled (BizManListSortRules). The rules, runs against a table that sorts as the
// game's does, and the sources. Run with --biz-sort.
internal static partial class Program
{
    private static void BizSort()
    {
        BizSortOrder();
        BizSortSteps();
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

    private static SortStep SortNext(string wanted, bool wantedDown, string shown, bool shownDown, bool inOrder, bool canResort, int tries) =>
        BizManListSortRules.Next(wanted, wantedDown, shown, shownDown, inOrder, canResort, tries);

    private static void BizSortSteps()
    {
        foreach (bool can in new[] { true, false })
        {
            string with = can ? " (the game's sort there)" : " (pressing only)";
            Check(SortNext(null, false, null, false, false, can, 0) == SortStep.None, "biz sort: no arrow shown asks for nothing" + with);
            Check(SortNext("Alerts", true, "Alerts", true, true, can, 0) == SortStep.None, "biz sort: rows already in the arrow's order ask for nothing" + with);
            Check(SortNext("Status", false, "Alerts", false, true, can, 0) != SortStep.None, "biz sort: another head's arrow is not the wanted one" + with);
        }
        Check(SortNext("Alerts", true, "Alerts", true, false, true, 0) == SortStep.Resort, "biz sort: rows out of order are sorted again by the game's own sort");
        Check(SortNext("Alerts", true, "Alerts", true, false, true, 1) == SortStep.None && SortNext("Alerts", true, "Alerts", false, true, true, 1) == SortStep.None,
            "biz sort: the game's sort is called once a refill, and never followed by a press");
        Check(SortNext("Alerts", true, "Alerts", true, false, false, 0) == SortStep.Press, "biz sort: without the game's sort, rows out of order ask for a press");
        Check(SortNext("Alerts", true, "Alerts", false, true, false, 1) == SortStep.Press,
            "biz sort: after one press the arrow points the other way, so a second press follows though the rows match that arrow");
        Check(SortNext("Alerts", true, "Alerts", true, false, false, BizManListSortRules.MostPresses) == SortStep.None && BizManListSortRules.MostPresses == 2,
            "biz sort: never more than two presses a refill");
        Check(BizManListSortRules.Counts(false) && !BizManListSortRules.Counts(true), "biz sort: a refill heard during the keeper's own sort is not a refill");
        Check(!BizManListSortRules.Waits(true) && BizManListSortRules.Waits(false),
            "biz sort: the game's sort runs at the refill itself (no unsorted frame); only the presses wait for typing to settle");
    }

    // Keys typed at 0, 0.1, 0.2 and 0.25 s: the search's refills, each one putting the presses off again.
    private static void BizSortSettle()
    {
        float last = 0.25f;
        Check(BizManListSortRules.Settle >= 0.2f && BizManListSortRules.Settle <= 0.5f, "biz sort: a filter's or the search's refill settles in about 0.3 s before a press");
        Check(!BizManListSortRules.Settled(0.3f, last, false) && !BizManListSortRules.Settled(0.5f, last, false),
            "biz sort: no press while the keys come quicker than the settling time");
        Check(BizManListSortRules.Settled(last + BizManListSortRules.Settle, last, false) && BizManListSortRules.Settled(2f, last, false),
            "biz sort: the press comes once the last refill has settled");
        Check(BizManListSortRules.Settled(0f, 0f, true), "biz sort: the open's own refill is pressed at once (the next frame)");
    }

    // A table as BaTable.ChangeSortOrder works it: the head pressed flips the order if it is the sorted one, another sorts up;
    // the game's sort with no flip keeps the order's direction; the rows sorted at once.
    private sealed class SortHead
    {
        public string Order;
        public bool Down;
        public List<object> Rows;
        public int Pressed, Resorted;
        public bool Dead;        // a call that does nothing
        public Action Refilled;  // a call that the game (or a mod) also reports as a refill

        public void Press(string head)
        {
            Pressed++;
            Sort(head, true);
        }

        public void Resort(string head)
        {
            Resorted++;
            Sort(head, false);
        }

        private void Sort(string head, bool flip)
        {
            if (!Dead)
            {
                Down = Order == head && Down != flip;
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

    // The keeper's loop as BizManListSort runs it: the wanted head read once, then decide, sort or press, read again.
    // Returns the refills it counted while sorting.
    private static int SortRun(SortHead h, bool canResort)
    {
        string wanted = h.Order;
        bool wantedDown = h.Down;
        bool sorting = false;
        int counted = 0;
        h.Refilled = () => counted += BizManListSortRules.Counts(sorting) ? 1 : 0;
        for (int tries = 0; ; tries++)
        {
            bool inOrder = BizManListSortRules.InOrder(h.Rows, wantedDown);
            SortStep step = BizManListSortRules.Next(wanted, wantedDown, h.Order, h.Down, inOrder, canResort, tries);
            if (step == SortStep.None)
            {
                return counted;
            }
            sorting = true;
            if (step == SortStep.Resort)
            {
                h.Resort(wanted);
            }
            else
            {
                h.Press(wanted);
            }
            sorting = false;
        }
    }

    private static void BizSortRuns()
    {
        foreach (bool down in new[] { false, true })
        {
            string way = down ? " down" : " up";
            var h = new SortHead { Order = "Alerts", Down = down, Rows = new List<object> { 4, 1, 9, 1, 7 } };
            SortRun(h, true);
            Check(h.Resorted == 1 && h.Pressed == 0 && h.Order == "Alerts" && h.Down == down && BizManListSortRules.InOrder(h.Rows, down),
                "biz sort: an unsorted refill comes back in the arrow's order" + way + " in one call of the game's sort, no press, the arrow as it was");
            SortRun(h, true);
            Check(h.Resorted == 1, "biz sort: a list in order is left alone" + way);
            h.Rows = new List<object> { 7, 1, 4 };   // a search narrowing the list
            SortRun(h, true);
            Check(h.Resorted == 2 && h.Down == down && BizManListSortRules.InOrder(h.Rows, down), "biz sort: a filter's or the search's refill is sorted again too" + way);

            var p = new SortHead { Order = "Alerts", Down = down, Rows = new List<object> { 4, 1, 9, 1, 7 } };
            SortRun(p, false);
            Check(p.Pressed == 2 && p.Resorted == 0 && p.Down == down && BizManListSortRules.InOrder(p.Rows, down),
                "biz sort: without the game's sort, two presses put the order" + way + " back, the arrow as it was");
        }
        var dead = new SortHead { Order = "Satisfaction", Down = true, Rows = new List<object> { 1, 3, 2 }, Dead = true };
        SortRun(dead, true);
        Check(dead.Resorted == 1 && dead.Pressed == 0, "biz sort: a game's sort that does nothing is called once, then left");
        var deadPress = new SortHead { Order = "Satisfaction", Down = true, Rows = new List<object> { 1, 3, 2 }, Dead = true };
        SortRun(deadPress, false);
        Check(deadPress.Pressed == 2, "biz sort: a head that does not sort is pressed twice at most, then left");
        foreach (bool can in new[] { true, false })
        {
            var loud = new SortHead { Order = "Satisfaction", Rows = new List<object> { 3, 1, 2 } };
            Check(SortRun(loud, can) == 0 && loud.Resorted + loud.Pressed >= 1,
                "biz sort: a sort reported as a refill is not counted, so it never starts another round" + (can ? "" : " (pressing)"));
        }
        var none = new SortHead { Rows = new List<object> { 3, 1 } };
        SortRun(none, true);
        Check(none.Pressed + none.Resorted == 0, "biz sort: a list with no arrow is never sorted");
    }

    private static void BizSortSources()
    {
        string keeper = ModSource(@"Core\GameUi\BizManListSort.cs"), mod = ModSource(@"Core\RealLifeOverhaulMod.cs");
        string kit = ModSource(@"Ui\BizMan\BizManScreen.Portfolio.cs");
        Check(keeper.Contains("GameContract.BizShops.Field") && keeper.Contains(".bizMan") && keeper.Contains(".list"),
            "biz sort: the keeper reaches the game's list through the contract's BizShops");
        Check(keeper.Contains("onDataChanged += ") && keeper.Contains("onDataChanged -= ") && keeper.Contains("Guard.Wrap("),
            "biz sort: every refill is heard on the game's own onDataChanged, guarded, and let go again");
        Check(keeper.Contains("BizManListSortRules.Counts(") && keeper.Contains("BizManListSortRules.Settled(") && keeper.Contains("BizManListSortRules.Next(")
              && keeper.Contains("BizManListSortRules.InOrder(") && keeper.Contains("BizManListSortRules.Waits("),
            "biz sort: the keeper asks the rules: counted, waits, settled, in order, the next step");
        Check(keeper.Contains(".ChangeSortOrder(wanted, false)") && keeper.Contains("NoInlining") && keeper.Contains("Guard.DoesWithout("),
            "biz sort: the game's own sort with no flip, and the press kept for a game that lacks it (one line said)");
        Check(keeper.Contains("Is(head, \"BusinessType\")") && keeper.Contains("typeof(BusinessCellView.BusinessModel).GetField(head,"),
            "biz sort: every column's key is read, Business Type too, and a head unknown to the keeper by its field as the game's sort reads it");
        Check(!keeper.Contains("TypingNow"), "biz sort: neither way touches the search field's focus or caret, so typing does not hold it back");
        Check(keeper.Contains("onClick.Invoke()") && keeper.Contains("HotSpots.Game()") && keeper.Contains("interactable") && keeper.Contains("finally"),
            "biz sort: the fallback presses the game's own head as a click does, the keeper's own sort marked until it is done");
        Check(keeper.Contains("private void OnEnable()") && keeper.Contains("StartCoroutine(Guard.Routine(") && keeper.Contains("UiClone.Fallback("),
            "biz sort: the presses' wait runs on the list's own object, guarded, with one fallback line");
        Check(keeper.Contains("Unhooked") && keeper.Contains("0.1f"), "biz sort: the list is looked for every tenth of a second until it is heard, so a quick first open is caught");
        Check(mod.Contains("Guard.Add<GameUi.BizManListSort>(_root)"), "biz sort: the keeper starts with the city, whether the RLO interface is on or off");
        Check(!kit.Contains("BizManListSortRules") && kit.Contains("BizManListSort.Presses"),
            "biz sort: the kit keeps nothing itself and draws again after a sort");
    }
}
