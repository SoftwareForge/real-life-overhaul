using System;
using RealLifeOverhaul.Economy;

// The owner's test of the stop sales columns (2026-12-08): the head read "Runs out inIn shop" (the game's sort arrow moves "Runs out in"
// right by its room, and TMP keeps its preferred width from before), and a click on In shop or Sold/day sorted by Runs out in (our labels
// let the click through to the game's head under them). Now the words are measured as drawn and each column sorts by its own figures.
internal static partial class Program
{
    private static void StopSalesSort()
    {
        int by = StopSales.ByNone;
        bool down = false;
        StopSales.Click(StopSales.BySold, ref by, ref down);
        bool first = by == StopSales.BySold && down;
        StopSales.Click(StopSales.BySold, ref by, ref down);
        bool second = by == StopSales.BySold && !down;
        StopSales.Click(StopSales.ByStock, ref by, ref down);
        Check(first && second && by == StopSales.ByStock && down, "stop sales sort: a first click sorts largest first as the game's heads do, a second turns round, another column starts largest first");
        Check(StopSales.Key(StopSales.Columns, StopSales.BySold) == StopSales.BySold && StopSales.Key(StopSales.Combined, StopSales.BySold) == StopSales.ByStock
              && StopSales.Key(StopSales.Hidden, StopSales.ByStock) == StopSales.ByNone && StopSales.Key(StopSales.Columns, StopSales.ByNone) == StopSales.ByNone,
            "stop sales sort: the combined label sorts by In shop, a hidden form by nothing");
        Check(StopSales.ArrowDown == -90f && StopSales.ArrowUp == 90f && StopSales.ArrowUnits == 40f, "stop sales sort: the arrow turned and its room as the game's SortBy has them");
        Check(StopSales.Before(5, 3, true) && !StopSales.Before(3, 5, true) && StopSales.Before(3, 5, false) && StopSales.Before(0, -1, true) && StopSales.Before(0, -1, false)
              && !StopSales.Before(-1, 0, true) && !StopSales.Before(-1, 0, false) && !StopSales.Before(-1, -1, true) && !StopSales.Before(4, 4, true),
            "stop sales sort: larger first or smaller first, a row without a figure last either way, ties not moved");
        var keys = new[] { 3, -1, 12, 3, 0, -1, 7 };
        var order = new[] { 0, 1, 2, 3, 4, 5, 6 };
        StopSales.Order(keys, order, keys.Length, true);
        bool downOk = string.Join(",", order) == "2,6,0,3,4,1,5";
        order = new[] { 0, 1, 2, 3, 4, 5, 6 };
        StopSales.Order(keys, order, keys.Length, false);
        Check(downOk && string.Join(",", order) == "4,0,3,6,2,1,5", "stop sales sort: a card's rows in order, ties and rows without a figure in the order they stood");
        Check(StopSales.Ascending(90f) && StopSales.Ascending(450f) && StopSales.Ascending(-270f) && StopSales.Ascending(89.5f)
              && !StopSales.Ascending(-90f) && !StopSales.Ascending(270f) && !StopSales.Ascending(0f),
            "stop sales sort: the game's arrow read for smallest first at any turn of the same angle");
        Check(StopSales.ArrowAt(200f, 100f) == 50f && StopSales.ArrowAt(140f, 100f) == 20f && StopSales.ArrowAt(100f, 100f) == 20f,
            "stop sales sort: our arrow just left of the centred words, never out of the label");
        Check(SortsWell(), "stop sales sort: over 5,000 cards, every order is the rows all once, in order, the dashes last, ties as they stood");
        StopSalesSortSources();
    }

    private static void StopSalesSortSources()
    {
        string page = ModSource(@"Economy\Logistics\StopSalesPage.cs"), layout = ModSource(@"Economy\Logistics\StopSalesPage.Layout.cs");
        string labels = ModSource(@"Economy\Logistics\StopSalesPage.Labels.cs"), sort = ModSource(@"Economy\Logistics\StopSalesPage.Sort.cs");
        Check(HeadsPress(labels, sort), "stop sales sort: our head labels take their own click, the game's Runs out in under them never gets it");
        Check(!HeadsPress(labels, sort.Replace("label.raycastTarget = true;", "")), "stop sales sort: a head label the click falls through is found");
        Check(!HeadsPress(labels.Replace("Press(card, card.HeadB, StopSales.BySold);", ""), sort), "stop sales sort: a column that does not sort is found");
        Check(HandsBack(sort, page), "stop sales sort: our arrow hides the game's, a click on one of the game's heads hands the sort back with its arrow, the page as the game left it when the city goes");
        Check(!HandsBack(sort.Replace("press.onClick.AddListener(back);", ""), page), "stop sales sort: a game head's click that leaves our sort on is found");
        Check(!HandsBack(sort.Replace("                HideGameArrow(card);\n", "").Replace("                HideGameArrow(card);\r\n", ""), page), "stop sales sort: two arrows at once are found");
        Check(!HandsBack(sort, page.Replace("                Unhook(c);", "")), "stop sales sort: our calls left on the game's heads after the city goes are found");
        Check(SortsOnChange(page, sort), "stop sales sort: rows put in order again only where rows came or figures changed, a row moved only where it is out of place, no allocation");
        Check(!SortsOnChange(page.Replace("if (card.By != StopSales.ByNone && !card.Sorted)", "if (card.By != StopSales.ByNone)"), sort), "stop sales sort: rows sorted every second are found");
        Check(!SortsOnChange(page, sort.Replace("if (row.GetSiblingIndex() != first + k)", "if (true)")), "stop sales sort: every row moved on every sort is found");
        Check(!SortsOnChange(page, sort.Replace("if (_keys.Length < n)", "if (true)")), "stop sales sort: buffers made on every sort are found");
        Check(!SortsOnChange(page.Replace("card.Sorted &= count == r.Count && tenths == r.Tenths;", ""), sort), "stop sales sort: changed figures left out of order are found");
        Check(RoundOne(page, sort, labels), "stop sales fix round 1: the game's old head resumes largest first, any sort lays the card out again, a sort ended without a click puts the game's order back, teardown always completes, the arrow beside the words and without the game's scripts or raycast");
        Check(!RoundOne(page, sort.Replace("                    GameSort(card, head);   // the game turned", "                    // the game turned"), labels),
            "stop sales fix round 1: the game's old head resumed smallest first is found");
        Check(!RoundOne(page, sort.Replace("            card.Dirty = true;   // any of the game's sorts", "            // any of the game's sorts"), labels),
            "stop sales fix round 1: a game sort on a head other than Runs out in left unlaid is found");
        Check(!RoundOne(page, sort.Replace("                Return(card);\n                return;", "                Leave(card, card.GameHead);\n                return;").Replace("                Return(card);\r\n                return;", "                Leave(card, card.GameHead);\r\n                return;"), labels),
            "stop sales fix round 1: the game's arrow back over our order is found");
        Check(!RoundOne(page.Replace("                Drop(c.HeadA);   // the labels first", "                Unhook(c);\n                Drop(c.HeadA);   // the labels first"), sort, labels),
            "stop sales fix round 1: labels dropped after the sort's teardown is found");
        Check(!RoundOne(page, sort, labels.Replace("look.raycastTarget = false;", "")), "stop sales fix round 1: an arrow that takes the click is found");
        Check(SortGuarded(sort), "stop sales sort: a fault in a click is one line in Player.log and the feature off");
        Check(!SortGuarded(sort.Replace("Off(\"sorting a stop card's rows by its stock or sales failed (\" + FaultWords.Of(e) + \")\");", "")), "stop sales sort: a click's fault swallowed is found");
        Check(DrawnWords(layout), "stop sales head gap: the room starts at the words as drawn, laid out again when the game's arrow moves them, again a second later where they were not drawn yet");
        Check(!DrawnWords(layout.Replace("StopSales.Words(drawn, drawnStart, drawnEnd, Align(words), xMin, xMax,", "StopSales.Span(Align(words), xMin, xMax,")),
            "stop sales head gap: words measured by their preferred width alone are found");
        Check(!DrawnWords(layout.Replace("card.HeadShown == head && margin == card.Margin", "card.HeadShown == head")), "stop sales head gap: the game's arrow moving Runs out in unseen is found");
        Check(!DrawnWords(layout.Replace("                card.Settle = Math.Max(card.Settle, 1);", "")), "stop sales head gap: words not drawn yet never measured again are found");
    }

    private static bool RoundOne(string page, string sort, string labels)
    {
        string back = MemberText(sort, "private static void Back("), ret = MemberText(sort, "private static void Return(Card card)");
        string remove = MemberText(page, "public static void Remove()"), unhook = MemberText(sort, "private static void Unhook(");
        int dirty = back.IndexOf("card.Dirty = true;", StringComparison.Ordinal), none = back.IndexOf("if (card.By == StopSales.ByNone)", StringComparison.Ordinal);
        int drop = remove.IndexOf("Drop(c.HeadA);", StringComparison.Ordinal), un = remove.IndexOf("Unhook(c);", StringComparison.Ordinal);
        return dirty >= 0 && none > dirty && back.Contains("StopSales.Ascending(arrow.eulerAngles.z)") && back.Contains("GameSort(card, head);")
            && Occurs(ret, "GameSort(card, head);") == 2 && MemberText(sort, "private static void Fit(").Contains("Return(card);")
            && unhook.Contains("Return(card);") && unhook.Contains("catch (Exception e)") && drop >= 0 && un > drop
            && MemberText(sort, "private static void GameSort(").Contains("list.SortBy(head.name);")
            && MemberText(sort, "private static void Pressed(").Contains("card.Dirty = true;")
            && MemberText(sort, "private static void ShowArrow(").Contains("StopSales.ArrowAt(label.rectTransform.rect.width,")
            && MemberText(labels, "private static Card MakeCard(").Contains("UiClone.StripGameScripts(_arrow, null);") && labels.Contains("look.raycastTarget = false;");
    }

    private static bool HeadsPress(string labels, string sort)
    {
        string make = MemberText(labels, "private static void MakeHead(Card card)"), press = MemberText(sort, "private static void Press(");
        return make.Contains("Press(card, card.HeadA, StopSales.ByStock);") && make.Contains("Press(card, card.HeadB, StopSales.BySold);") && make.Contains("Hook(card);")
            && press.Contains("label.raycastTarget = true;") && press.Contains("press.onClick = new Button.ButtonClickedEvent();")
            && press.Contains("press.onClick.AddListener(Guard.Listener(() => Pressed(card, column)));") && MemberText(labels, "private static GameObject Template(").Contains("words.raycastTarget = false;");
    }

    private static bool HandsBack(string sort, string page)
    {
        string hook = MemberText(sort, "private static void Hook(Card card)"), back = MemberText(sort, "private static void Back("), leave = MemberText(sort, "private static void Leave(");
        string pressed = MemberText(sort, "private static void Pressed("), hide = MemberText(sort, "private static void HideGameArrow(");
        return hook.Contains("press.onClick.AddListener(back);") && hook.Contains("UnityAction back = Guard.Listener(() => Back(card, head));") && hook.Contains("if (card.Hooked.Count > 0)") && back.Contains("Leave(card, head);")
            && leave.Contains("arrow.gameObject.SetActive(true);") && leave.Contains("words.margin = new Vector4(StopSales.ArrowUnits, 0f, 0f, 0f);") && leave.Contains("Arrows(card);")
            && pressed.Contains("HideGameArrow(card);") && hide.Contains("arrow.gameObject.SetActive(false);") && hide.Contains("words.margin = Vector4.zero;")
            && MemberText(sort, "private static void Unhook(").Contains("RemoveListener(card.Hooks[i]);") && MemberText(page, "public static void Remove()").Contains("Unhook(c);")
            && MemberText(sort, "private static void Fit(").Contains("StopSales.Key(card.Form, card.By)");
    }

    private static bool SortsOnChange(string page, string sort)
    {
        string tend = MemberText(page, "private static void Tend(Card card)"), order = MemberText(sort, "private static void Order(Card card)");
        return tend.Contains("if (card.By != StopSales.ByNone && !card.Sorted)") && tend.Contains("card.Sorted = false;")
            && MemberText(page, "private static void Values(Card card)").Contains("card.Sorted &= count == r.Count && tenths == r.Tenths;")
            && order.Contains("card.Sorted = true;") && order.Contains("if (row.GetSiblingIndex() != first + k)") && order.Contains("if (_keys.Length < n)")
            && Occurs(order, "new ") == 3 && order.Contains("StopSales.Order(_places, _order, n, false);") && order.Contains("StopSales.Order(_keys, _order, n, card.Down);");
    }

    private static bool SortGuarded(string sort)
    {
        string pressed = MemberText(sort, "private static void Pressed("), back = MemberText(sort, "private static void Back(");
        return pressed.Contains("if (_failed") && pressed.Contains("Off(\"sorting a stop card's rows by its stock or sales failed (\" + FaultWords.Of(e) + \")\");")
            && back.Contains("if (_failed") && back.Contains("Off(\"handing a stop card's sort back to the game failed (\" + FaultWords.Of(e) + \")\");");
    }

    private static bool DrawnWords(string layout)
    {
        string scan = MemberText(layout, "private static void Scan("), drawn = MemberText(layout, "private static bool Drawn("), lay = MemberText(layout, "private static void Lay(Card card)");
        return scan.Contains("StopSales.Words(drawn, drawnStart, drawnEnd, Align(words), xMin, xMax,") && scan.Contains("pending |= !drawn && words.havePropertiesChanged;")
            && drawn.Contains("words.textBounds") && drawn.Contains("words.havePropertiesChanged") && drawn.Contains("rect.TransformPoint(")
            && lay.Contains("card.HeadShown == head && margin == card.Margin") && lay.Contains("card.Settle = Math.Max(card.Settle, 1);") && lay.Contains("Fit(card);");
    }

    private static bool SortsWell()
    {
        var random = new Random(11);
        for (int t = 0; t < 5000; t++)
        {
            int n = random.Next(0, 40);
            bool down = random.Next(2) == 0;
            var keys = new int[n + 3];
            var order = new int[n + 3];
            for (int i = 0; i < n; i++)
            {
                keys[i] = random.Next(-1, 6);
                order[i] = i;
            }
            StopSales.Order(keys, order, n, down);
            var seen = new bool[n];
            for (int i = 0; i < n; i++)
            {
                if (seen[order[i]])
                {
                    return false;
                }
                seen[order[i]] = true;
                if (i > 0 && (StopSales.Before(keys[order[i]], keys[order[i - 1]], down) || (keys[order[i]] == keys[order[i - 1]] && order[i] < order[i - 1])))
                {
                    return false;
                }
            }
        }
        return true;
    }

    // The owner's head: "Runs out in" from 1243, its words 152 wide drawn 40 to the right for the game's sort arrow; TMP's preferred
    // width still has no arrow in it. The columns must start a gap right of the words as drawn.
    private static void StopSalesHeadGap()
    {
        const float xMin = 1243f, xMax = 1900f, words = 152.3f, gap = 12f;
        StopSales.Words(false, 0f, 0f, -1, xMin, xMax, words, out float _, out float staleEnd);
        StopSales.Words(true, xMin + 40f, xMin + 40f + words, -1, xMin, xMax, words, out float drawnStart, out float drawnEnd);
        StopSales.Words(true, 5f, 5f, -1, xMin, xMax, words, out float emptyStart, out float emptyEnd);
        Check(staleEnd == xMin + words && drawnStart == xMin + 40f && drawnEnd == xMin + 40f + words && emptyStart == xMin && emptyEnd == xMin + words,
            "stop sales head gap: the words as drawn where they are drawn, by their preferred width only where nothing is drawn yet");
        const float column = 122.6f + 40f, both = 243.2f + 40f;
        int form = StopSales.Form(xMax + 30f - drawnEnd, column, both, gap);
        StopSales.Place(drawnEnd, xMax + 30f, form, column, both, gap, out float a, out float _, out float width);
        float inShop = 98.5f + 40f, wordsStart = a - inShop / 2f;   // In shop's words centred in its label, the arrow's room left of them
        Check(form != StopSales.Hidden && wordsStart >= drawnEnd + gap - 0.01f && a - width / 2f >= drawnEnd + gap - 0.01f,
            "stop sales head gap: In shop starts a gap right of Runs out in as drawn with the game's arrow (the owner's head read \"Runs out inIn shop\")");
        StopSales.Place(staleEnd, xMax + 30f, StopSales.Columns, 122.6f, 243.2f, gap, out float stale, out float _, out float _);
        Check(stale - 98.5f / 2f < drawnEnd + gap, "stop sales head gap: as it was (the stale preferred width, no arrow's room), In shop runs into the words as the owner saw");
    }
}
