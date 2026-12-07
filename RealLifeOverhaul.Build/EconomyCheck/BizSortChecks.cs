using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

// BizMan's business list forgets its sort on reopen (a base-game bug): the game rebuilds the rows unsorted but its head still
// shows the arrow. Core/GameUi/BizManListSort presses that head again, at most twice an open, when the rows are not in its
// order (BizManListSortRules). The rules, a run against a head that flips as the game's does, and the sources. Run with --biz-sort.
internal static partial class Program
{
    private static void BizSort()
    {
        BizSortOrder();
        BizSortPresses();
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
        Check(!BizManListSortRules.Press(null, false, null, false, false, 0, false), "biz sort: no arrow shown asks for no press");
        Check(!BizManListSortRules.Press("Alerts", true, "Alerts", true, true, 0, false), "biz sort: rows already in the arrow's order ask for no press");
        Check(BizManListSortRules.Press("Alerts", true, "Alerts", true, false, 0, false), "biz sort: rows not in the arrow's order ask for a press");
        Check(BizManListSortRules.Press("Alerts", true, "Alerts", false, true, 1, false),
            "biz sort: after one press the arrow points the other way, so a second press follows though the rows match that arrow");
        Check(!BizManListSortRules.Press("Alerts", true, "Alerts", true, false, BizManListSortRules.MostPresses, false)
              && BizManListSortRules.MostPresses == 2, "biz sort: never more than two presses an open");
        Check(!BizManListSortRules.Press("Alerts", true, "Alerts", true, false, 0, true), "biz sort: never a press while the player types");
        Check(BizManListSortRules.Press("Status", false, "Alerts", false, true, 0, false), "biz sort: another head's arrow is not the wanted one");
        Check(!BizManListSortRules.Typing(true, string.Empty) && !BizManListSortRules.Typing(false, "abc"),
            "biz sort: the search the game focuses empty on each open is not typing, nor words in a field not focused");
        Check(BizManListSortRules.Typing(true, "abc") && BizManListSortRules.Typing(true, null), "biz sort: words in a focused field, or a field not read, are typing");
    }

    // A head as BaTable.ChangeSortOrder works it: the same head flips the order, another head sorts up; the rows sorted at once.
    private sealed class SortHead
    {
        public string Order;
        public bool Down;
        public List<object> Rows;
        public int Pressed;
        public bool Dead;   // a press that does nothing

        public void Press(string head)
        {
            Pressed++;
            if (Dead)
            {
                return;
            }
            Down = Order == head && !Down;
            Order = head;
            Rows.Sort(Comparer<object>.Default);
            if (Down)
            {
                Rows.Reverse();
            }
        }
    }

    // The keeper's loop as BizManListSort runs it: the wanted head read once at the open, then decide, press, read again.
    private static void SortRun(SortHead h, bool typing = false)
    {
        string wanted = h.Order;
        bool wantedDown = h.Down;
        for (int presses = 0; ; presses++)
        {
            bool inOrder = BizManListSortRules.InOrder(h.Rows, wantedDown);
            if (!BizManListSortRules.Press(wanted, wantedDown, h.Order, h.Down, inOrder, presses, typing))
            {
                return;
            }
            h.Press(wanted);
        }
    }

    private static void BizSortRuns()
    {
        foreach (bool down in new[] { false, true })
        {
            var h = new SortHead { Order = "Alerts", Down = down, Rows = new List<object> { 4, 1, 9, 1, 7 } };
            SortRun(h);
            Check(h.Pressed == 2 && h.Order == "Alerts" && h.Down == down && BizManListSortRules.InOrder(h.Rows, down),
                "biz sort: an unsorted list on reopen comes back in the arrow's order " + (down ? "down" : "up") + " in two presses, the arrow as it was");
            int before = h.Pressed;
            SortRun(h);
            Check(h.Pressed == before, "biz sort: a list in order is left alone " + (down ? "down" : "up"));
        }
        var dead = new SortHead { Order = "Satisfaction", Down = true, Rows = new List<object> { 1, 3, 2 }, Dead = true };
        SortRun(dead);
        Check(dead.Pressed == 2, "biz sort: a head that does not sort is pressed twice at most, then left");
        var typed = new SortHead { Order = "Satisfaction", Rows = new List<object> { 3, 1 } };
        SortRun(typed, true);
        Check(typed.Pressed == 0, "biz sort: nothing pressed while the player types");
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
        Check(keeper.Contains("TypingNow.Now") && keeper.Contains("BizManListSortRules.Typing(") && keeper.Contains("BizManListSortRules.Press(") && keeper.Contains("BizManListSortRules.InOrder("),
            "biz sort: the keeper asks the rules, and whether the player types");
        Check(keeper.Contains("onClick.Invoke()") && keeper.Contains("HotSpots.Game()") && keeper.Contains("interactable"),
            "biz sort: the keeper presses the game's own head as a click does");
        Check(keeper.Contains("private void OnEnable()") && keeper.Contains("StartCoroutine(Guard.Routine(") && keeper.Contains("UiClone.Fallback("),
            "biz sort: once per open by the list's own OnEnable, guarded, with one fallback line");
        Check(mod.Contains("Guard.Add<GameUi.BizManListSort>(_root)"), "biz sort: the keeper starts with the city, whether the RLO interface is on or off");
        Check(!kit.Contains("BizManListSortRules") && kit.Contains("BizManListSort.Presses"),
            "biz sort: the kit keeps nothing itself and draws again after a press");
    }
}
