using System;
using System.Text.RegularExpressions;

// The week's need on the game's Purchasing agents page (Economy/Sales/SalesNeedChip): the table's scroller delegate hands
// every call on, the chip is written after the game's GetCellView into the open panel, made once per cell without the
// game's scripts, its words from the Sales sheet, and the delegate is given back when the guard is off. Each source rule is
// also run on a broken copy, which it must reject.
internal static partial class Program
{
    private static void SalesNeedChipChecks(string scripts)
    {
        Section("the week's need on the game's Purchasing agents page, in " + scripts);
        string chip = Read(scripts, "Economy/Sales/SalesNeedChip.cs");
        string mod = Read(scripts, "Core/RealLifeOverhaulMod.cs");
        if (chip == null || mod == null)
        {
            Check(false, "the need chip's source is not where it was (Economy/Sales/SalesNeedChip.cs)");
            return;
        }

        string view = Body(chip, "public EnhancedScrollerCellView GetCellView(EnhancedScroller scroller, int dataIndex, int cellIndex)");
        Check(WrittenAfterGame(view), "the chip is written into the cell the game's own GetCellView returned, and a fault goes to the guard");
        Check(!WrittenAfterGame(view == null ? null : Regex.Replace(view, @"EnhancedScrollerCellView cell = Goods\.GetCellView\(scroller, dataIndex, cellIndex\);",
                "EnhancedScrollerCellView cell = null;")), "the write rule rejects a cell not made by the game");
        Check(!WrittenAfterGame(view?.Replace("Guard.Fail(SalesNeedChip.Shown, e);", "")), "the write rule rejects a fault that never reaches the guard");

        string sizes = Body(chip, "public float GetCellViewSize(EnhancedScroller scroller, int dataIndex)");
        string count = Body(chip, "public int GetNumberOfCells(EnhancedScroller scroller)");
        Check(HandsOn(sizes, count), "the row count and the row sizes are the game's own (the open row stays 200 high)");
        Check(!HandsOn(sizes?.Replace("Goods.GetCellViewSize(scroller, dataIndex)", "100f"), count), "the hand-on rule rejects a size of the mod's");

        string write = Body(chip, "internal static void Write(PurchasingAgentProductCellView cell, PurchasingAgentProductModel model)");
        string make = Body(chip, "private static Transform MakeChip(Transform sold)");
        Check(OncePerCell(write, make), "the chip is made once per cell (found by its name first), only in an open panel, without the game's scripts");
        Check(!OncePerCell(write?.Replace("Transform chip = sold.parent.Find(ChipName);", "Transform chip = null;"), make), "the once rule rejects a chip made at every write");
        Check(!OncePerCell(write?.Replace("!cell.bottomPanel.activeSelf", "false"), make), "the once rule rejects a chip written into a closed row");
        Check(!OncePerCell(write, make?.Replace("UiClone.StripGameScripts(copy, null);", "")), "the once rule rejects a copy that keeps the game's scripts");
        Check(!OncePerCell(write, make?.Replace("UiClone.Asleep(sold.gameObject, sleep, ChipName)", "UnityEngine.Object.Instantiate(sold.gameObject, sold.parent, false)")),
            "the once rule rejects a copy made awake (the game's scripts would run before they are taken off)");

        string soldChip = Body(chip, "private static Transform SoldChip(PurchasingAgentProductCellView cell)");
        Check(RowFound(soldChip), "the chips' row is the nearest parent the Sold and Previous labels share, and only a layout in the open panel takes a chip");
        Check(!RowFound(soldChip?.Replace("row.GetComponent<LayoutGroup>() == null", "false")), "the row rule rejects a chip added to a row of no layout (it would overlap)");
        Check(!RowFound(soldChip?.Replace("Shared(sold, previous)", "sold.parent")), "the row rule rejects a row guessed from the Sold label alone");

        string after = Body(chip, "private static void AfterSold(PurchasingAgentProductCellView cell, SalesSheet sheet, string item)");
        Check(after != null && after.Contains("text = text.Substring(0, arrow);") && after.Contains("words.text = need < 0 ? text : text + Arrow"),
            "without a layout, the need after Sold is cut and written again at every write, so a reused cell never keeps another good's need");

        string keep = Body(chip, "public void Keep()");
        Check(TakesOnlyGame(keep), "the delegate is taken only from the game's own table, never from another mod's hand");
        Check(!TakesOnlyGame(keep?.Replace("if (ReferenceEquals(now, Goods))", "if (!ReferenceEquals(now, this))")), "the take rule rejects a delegate taken from anyone");
        Check(!OncePerCell(write, make?.Replace("DestroyImmediate(words);", "")), "the once rule rejects a copy whose localisation would write the game's words again");

        string needOf = Body(chip, "internal static int NeedOf(SalesSheet sheet, string item)");
        string text = Body(chip, "internal static string NeedText(int need)");
        Check(FromSheet(needOf, text, write), "the chip's words are the Sales sheet's need of the good (\"Need/wk: {need}\"), a dash for a made or unknown good, no chip without a sheet");
        Check(!FromSheet(needOf?.Replace("sheet.NeedOf(item)", "0"), text, write), "the sheet rule rejects a need that is not the sheet's");
        Check(!FromSheet(needOf, text, write?.Replace("bool known = sheet != null && item != null;", "bool known = true;")), "the sheet rule rejects a chip shown without a sheet");

        string step = Body(chip, "private void Step()");
        string give = Body(chip, "public void GiveBack()");
        Check(GivenBack(chip, step, give), "the chip has its guard, and with the guard off the game's table is its scroller's delegate again");
        Check(!GivenBack(chip, step?.Replace("_table?.GiveBack();\n                return;", "return;"), give), "the give-back rule rejects a guard that switches off and keeps the delegate");
        Check(!GivenBack(chip?.Replace("Guard.For(null, \"SalesNeedChip\"", "Guard.Fur(null, \"SalesNeedChip\""), step, give), "the give-back rule rejects a chip without its guard");

        Check(mod.Contains("Guard.Add<Economy.SalesNeedChip>(_root)"), "the mod starts the need chip (RealLifeOverhaulMod)");
    }

    private static bool RowFound(string soldChip)
    {
        return soldChip != null && soldChip.Contains("Shared(sold, previous)") && soldChip.Contains("row.GetComponent<LayoutGroup>() == null")
               && soldChip.Contains("!row.IsChildOf(panel)") && soldChip.Contains("previous.IsChildOf(t) ? null : t");
    }

    private static bool TakesOnlyGame(string keep)
    {
        return keep != null && Regex.IsMatch(keep, @"if \(ReferenceEquals\(now, Goods\)\)\s*\{\s*scroller\.Delegate = this;");
    }

    private static bool WrittenAfterGame(string view)
    {
        if (view == null)
        {
            return false;
        }
        int game = view.IndexOf("EnhancedScrollerCellView cell = Goods.GetCellView(scroller, dataIndex, cellIndex);", StringComparison.Ordinal);
        int write = view.IndexOf("SalesNeedChip.Write(cell as PurchasingAgentProductCellView", StringComparison.Ordinal);
        return game >= 0 && write > game && view.Contains("Guard.Fail(SalesNeedChip.Shown, e);") && view.TrimEnd().EndsWith("return cell;", StringComparison.Ordinal);
    }

    private static bool HandsOn(string sizes, string count)
    {
        return sizes != null && count != null && sizes.Contains("return Goods.GetCellViewSize(scroller, dataIndex);") && count.Contains("return Goods.GetNumberOfCells(scroller);")
               && sizes.Contains("Guard.Failed(SalesNeedChip.Shown") && count.Contains("Guard.Failed(SalesNeedChip.Shown");
    }

    private static bool OncePerCell(string write, string make)
    {
        if (write == null || make == null)
        {
            return false;
        }
        int find = write.IndexOf("Transform chip = sold.parent.Find(ChipName);", StringComparison.Ordinal);
        int made = write.IndexOf("chip = MakeChip(sold);", StringComparison.Ordinal);
        return write.Contains("!cell.bottomPanel.activeSelf") && find >= 0 && made > find && write.Contains("if (chip == null)")
               && make.Contains("UiClone.Asleep(sold.gameObject, sleep, ChipName)") && make.Contains("UiClone.StripGameScripts(copy, null);")
               && make.Contains("GetComponentsInChildren<TextLocalizationComponent>(true)") && make.Contains("DestroyImmediate(words);");
    }

    private static bool FromSheet(string needOf, string text, string write)
    {
        return needOf != null && text != null && write != null
               && needOf.Contains("sheet.Makes(item) ? -1 : sheet.NeedOf(item)")
               && text.Contains("\"reallife_sales_note_need\"") && text.Contains("SalesText.NeedNote(need")
               && write.Contains("bool known = sheet != null && item != null;") && write.Contains("NeedText(NeedOf(sheet, item))");
    }

    private static bool GivenBack(string chip, string step, string give)
    {
        return chip != null && step != null && give != null && chip.Contains("Guard.For(null, \"SalesNeedChip\", typeof(SalesNeedChip))")
               && Regex.IsMatch(step, @"if \(Shown\.Off\)\s*\{\s*_table\?\.GiveBack\(\);\s*return;")
               && give.Contains("Goods.scroller.Delegate = Goods;");
    }
}
