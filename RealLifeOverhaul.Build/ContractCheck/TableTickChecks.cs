using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

// The game's own tick boxes in the apps' tables (Core/GameUi/TableTickRules, TableTickBox, DataTable.Ticks, DataCellView.Box):
// the rules on made-up rows, and the sources. Each source rule is also run on a broken copy, which it must reject.
internal static partial class Program
{
    private static void TableTickChecks(string scripts)
    {
        Section("the game's tick boxes in the apps' tables: the rules (Core/GameUi/TableTickRules)");
        Check(TableTickRules.PadLeft(false) == TableWidths.PadLeft && TableTickRules.PadLeft(true) == TableTickRules.BoxPadLeft
              && TableTickRules.BoxPadLeft >= TableTickRules.BoxSize + 2 * 20f, "ticks: 40 without, room for the box with");
        Check(!TableTickRules.HasTicks(new List<string>()) && !TableTickRules.HasTicks(new List<string> { null, null })
              && TableTickRules.HasTicks(new List<string> { null, "a" }), "ticks: only a tickable row shown counts");
        var marks = new HashSet<string> { "a", "c" };
        Check(TableTickRules.AllOn(marks, new List<string> { "a", null, "c" }) && !TableTickRules.AllOn(marks, new List<string> { "a", "b" })
              && !TableTickRules.AllOn(marks, new List<string> { null }) && !TableTickRules.AllOn(new HashSet<string>(), new List<string>()),
              "ticks: all on only when every shown tickable row is ticked");

        Section("the game's tick boxes in the apps' tables: the sources, in " + scripts);
        string shell = Read(scripts, "Core/GameUi/AppShell.cs");
        string columns = Read(scripts, "Core/GameUi/AppShell.Columns.cs");
        string box = Read(scripts, "Core/GameUi/TableTickBox.cs");
        if (shell == null || columns == null || box == null)
        {
            Check(false, "the tick boxes' sources are not where they were (Core/GameUi/AppShell*.cs, TableTickBox.cs)");
            return;
        }
        string make = Body(shell, "public static AppShell Make(FullMenu menu, Transform dormant, string name)");
        Check(TicksTaken(make), "the frame takes the game's two boxes before its copy is trimmed, and its rows stop growing on hover");
        Check(!TicksTaken(make?.Replace("TableTickBox.KeepRowSize(shell.RowPrefab);", "")), "the frame rule rejects rows that still grow on hover");
        Check(!TicksTaken(make?.Replace("shell.TickAll = TableTickBox.TakeAllBox(source, root, headers);", "")), "the frame rule rejects a header without the all box");
        string prepare = Body(columns, "public static bool PrepareRow(GameObject row, int cells, string app)");
        Check(prepare != null && prepare.Contains("UiClone.KeepOnly(t, \"Background\", \"RaycastTarget\", \"EmployeeName\", TableTickBox.RowName);"),
            "a table's row keeps the game's box when it is made plain cells");
        Check(TicksBox(box), "the boxes stand outside the layout, over the row's click, rows keep their size, a missing box is one log line");
        Check(!TicksBox(box.Replace("SetAsLastSibling()", "")), "the box rule rejects a box under the row's click");
        Check(!TicksBox(box.Replace("ignoreLayout = true", "")), "the box rule rejects a box that moves the columns");
        Check(!TicksBox(box.Replace("Vector2 size = rect.rect.size;", "")), "the box rule rejects a box measured against its new parent");

        string table = Read(scripts, "Core/GameUi/DataTable.cs");
        string tableMarks = Read(scripts, "Core/GameUi/DataTable.Marks.cs");
        string ticks = Read(scripts, "Core/GameUi/DataTable.Ticks.cs");
        string cell = Read(scripts, "Core/GameUi/DataCellView.cs");
        string cellBox = Read(scripts, "Core/GameUi/DataCellView.Box.cs");
        if (table == null || tableMarks == null || ticks == null || cell == null || cellBox == null)
        {
            Check(false, "the tick boxes' table sources are not where they were (Core/GameUi/DataTable*.cs, DataCellView*.cs)");
            return;
        }
        Check(After(Body(table, "private void Shown(string selectedId, bool same)"), "PruneMarks();", "ShowTickBoxes();")
              && After(Body(table, "private void Reshow(bool filter)"), "Fill();", "ShowTickBoxes();"),
            "the boxes and the left room follow every table written or filtered");
        string moved = Body(tableMarks, "private void MarksMoved()");
        Check(After(moved, "ShowTickBoxes();", "MarksChanged?.Invoke();"), "the all box follows every tick");
        Check(!After(moved?.Replace("ShowTickBoxes();", ""), "ShowTickBoxes();", "MarksChanged?.Invoke();"), "the tick rule rejects an all box that does not follow");
        Check(After(Body(cell, "public void ShowMark()"), "if (ShowBox(on))", "if (!on && _mark == null)"),
            "a row with the game's box shows it, and every row of the table gets its left room, before the square is thought of");
        Check(TicksRow(cellBox), "the row's box shows the table's tick and answers only the player's click");
        Check(!TicksRow(cellBox.Replace("_box.SetIsOnWithoutNotify(_table.IsMarked(_row.Id));", "_box.isOn = _table.IsMarked(_row.Id);")),
            "the row rule rejects a box set with its listeners (the game's click sound on every tick the mod makes)");
        Check(TicksAll(ticks), "the all box is on only when every shown row is ticked; on ticks the shown rows, off clears the ticks");
        Check(!TicksAll(ticks.Replace("ClearMarks();", "")), "the all rule rejects an all box that does not clear");
        Check(!TicksAll(ticks.Replace("all.SetIsOnWithoutNotify(", "all.isOn = (")), "the all rule rejects an all box set with its listeners");
    }

    private static bool After(string text, string first, string then)
    {
        int a = text != null ? text.IndexOf(first, StringComparison.Ordinal) : -1;
        return a >= 0 && text.IndexOf(then, a + first.Length, StringComparison.Ordinal) > a;
    }

    private static bool TicksRow(string box)
    {
        return box != null && box.Contains("_box.SetIsOnWithoutNotify(_table.IsMarked(_row.Id));") && !box.Contains(".isOn = ")
               && box.Contains("_table.MarkClicked(_row.Id)");
    }

    private static bool TicksAll(string ticks)
    {
        return ticks != null && ticks.Contains("all.SetIsOnWithoutNotify(TableTickRules.AllOn(_marks, _markRows));") && !ticks.Contains(".isOn = ")
               && ticks.Contains("MarkShown();") && ticks.Contains("ClearMarks();");
    }

    private static bool TicksTaken(string make)
    {
        if (make == null)
        {
            return false;
        }
        int all = make.IndexOf("shell.TickAll = TableTickBox.TakeAllBox(source, root, headers);", StringComparison.Ordinal);
        int trim = make.IndexOf("UiClone.KeepOnly(right,", StringComparison.Ordinal);
        int read = make.IndexOf("shell.ReadHeaders();", StringComparison.Ordinal);
        int row = make.IndexOf("TableTickBox.TakeRowBox(rowSource, shell.RowPrefab);", StringComparison.Ordinal);
        int strip = make.IndexOf("UiClone.StripGameScripts(shell.RowPrefab", StringComparison.Ordinal);
        int size = make.IndexOf("TableTickBox.KeepRowSize(shell.RowPrefab);", StringComparison.Ordinal);
        return all >= 0 && all < trim && all < read && row >= 0 && strip > row && size > strip;
    }

    private static bool TicksBox(string box)
    {
        return box != null && After(box, "Vector2 size = rect.rect.size;", "box.SetParent(parent, false);") && box.Contains("ignoreLayout = true") && box.Contains("SetAsLastSibling()") && box.Contains("\"{\\\"scaleOnHover\\\":false}\"")
               && box.Contains("UiClone.Fallback(");
    }
}
