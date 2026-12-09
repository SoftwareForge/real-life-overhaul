using System;
using System.Collections.Generic;
using RealLifeOverhaul.GameUi;

// Ticked rows in the apps' tables (Core/GameUi/TableMarksRules, DataTable.Marks, DataCellView's square, TableKeys' Ctrl+A) and
// the Company app's bulk actions on Staff and Cover (CompanyApp.Marks, CompanyDirector.Marks): the rules on made-up rows, and
// the sources. Each source rule is also run on a broken copy, which it must reject.
internal static partial class Program
{
    private static void TableMarksChecks(string scripts)
    {
        Section("ticked rows in the apps' tables: the rules (Core/GameUi/TableMarksRules)");
        var marks = new HashSet<string>();
        Check(TableMarksRules.Toggle(marks, "a") && marks.Contains("a") && !TableMarksRules.Toggle(marks, "a") && marks.Count == 0 && !TableMarksRules.Toggle(marks, null),
            "a row is ticked and unticked by turns; no id ticks nothing");

        var rows = new List<string> { "a", null, "c", "d", null, "f" };
        marks.Clear();
        Check(TableMarksRules.Range(marks, rows, 0, 3) == 3 && marks.SetEquals(new[] { "a", "c", "d" }), "a range ticks the rows that may be ticked between both ends");
        marks.Clear();
        Check(TableMarksRules.Range(marks, rows, 5, 2) == 3 && marks.SetEquals(new[] { "c", "d", "f" }), "a range upwards ticks the same as one downwards");
        marks.Clear();
        Check(TableMarksRules.Range(marks, rows, -1, 3) == 1 && marks.SetEquals(new[] { "d" }) && TableMarksRules.Range(marks, rows, 2, 9) == 0,
            "a range from a row no longer shown ticks only the row clicked; one to a row not shown ticks nothing");
        marks.Clear();
        marks.Add("c");
        Check(TableMarksRules.Range(marks, rows, 0, 2) == 1 && marks.Count == 2, "a range counts only the rows it newly ticked");

        marks.Clear();
        Check(TableMarksRules.All(marks, rows) == 4 && marks.Count == 4 && TableMarksRules.All(marks, rows) == 0 && TableMarksRules.All(marks, new List<string>()) == 0,
            "all ticks every row that may be ticked, once");
        marks.Clear();
        marks.Add("c");
        Check(TableMarksRules.Flip(marks, rows) && marks.Count == 4, "Ctrl+A with some ticked ticks the rest");
        Check(!TableMarksRules.Flip(marks, rows) && marks.Count == 0, "Ctrl+A with all ticked unticks them");
        Check(!TableMarksRules.Flip(marks, new List<string> { null, null }) && marks.Count == 0, "Ctrl+A on rows that may not be ticked does nothing");

        marks.Clear();
        marks.UnionWith(new[] { "a", "c", "gone", "x" });
        var scratch = new HashSet<string>();
        Check(TableMarksRules.Prune(marks, rows, scratch) == 2 && marks.SetEquals(new[] { "a", "c" }) && scratch.Count == 0,
            "the ticks of rows gone or no longer allowed are dropped, the rest kept");
        Check(TableMarksRules.Prune(marks, rows, scratch) == 0 && marks.Count == 2 && TableMarksRules.Prune(marks, null, scratch) == 2 && marks.Count == 0,
            "pruning again drops nothing; no rows drop every tick");

        Section("ticked rows in the apps' tables: the sources, in " + scripts);
        string table = Read(scripts, "Core/GameUi/DataTable.cs");
        string tableMarks = Read(scripts, "Core/GameUi/DataTable.Marks.cs");
        string cell = Read(scripts, "Core/GameUi/DataCellView.cs");
        string keys = Read(scripts, "Core/GameUi/TableKeys.cs");
        string app = Read(scripts, "Economy/Company/CompanyApp.Marks.cs");
        string staff = Read(scripts, "Economy/Company/CompanyApp.Staff.cs");
        string cover = Read(scripts, "Economy/Company/CompanyApp.Cover.cs");
        string director = Read(scripts, "Economy/Company/CompanyDirector.Marks.cs");
        if (table == null || tableMarks == null || cell == null || keys == null || app == null || staff == null || cover == null || director == null)
        {
            Check(false, "the ticks' sources are not where they were (Core/GameUi/DataTable*.cs, DataCellView.cs, TableKeys.cs, Economy/Company/*.Marks.cs)");
            return;
        }

        Check(MarksShown(Body(table, "private void Shown(string selectedId, bool same)")), "the ticks of rows gone are dropped each time the app writes its rows");
        Check(!MarksShown(Body(table, "private void Shown(string selectedId, bool same)")?.Replace("PruneMarks();", "")), "the showing rule rejects ticks kept for rows that are gone");

        string view = Body(tableMarks, "EnhancedScrollerCellView IEnhancedScrollerDelegate.GetCellView(EnhancedScroller scroller, int dataIndex, int cellIndex)");
        Check(MarksRewires(view), "the scroller's row is the game's first, its click read with Ctrl and Shift after, inside the table's guard");
        Check(!MarksRewires(view?.Replace("Rewire(view as DataCellView, dataIndex);", "")), "the row rule rejects a table whose clicks never tick");
        Check(!MarksRewires(view?.Replace("Guard.Failed(FrameGuard, fault, 0);", "")), "the row rule rejects a rewiring outside the guard");

        string click = Body(tableMarks, "private void RowClicked(DataCellView cell, string id)");
        Check(MarksClicks(click), "Shift-click ticks a range, Ctrl-click a row, a plain click opens the row as the game's click");
        Check(!MarksClicks(click?.Replace("SelectRow(cell, id);", "")), "the click rule rejects a plain click that no longer opens the row");

        string can = Body(tableMarks, "public bool CanMark(TableRow row)");
        Check(MarksAllowed(can), "only rows that mean something, and that the app allows, are ticked; never the total or the empty line");
        Check(!MarksAllowed(can?.Replace("row.Pick && ", "")), "the tick rule rejects a line of words ticked");

        string mark = Body(cell, "private TMP_Text MakeMark()");
        Check(MarksSquare(mark), "the square stands outside the layout in the row's left padding, with a button of its own that ticks");
        Check(!MarksSquare(mark?.Replace("copy.AddComponent<LayoutElement>().ignoreLayout = true;", "")), "the square rule rejects a square that moves the columns");
        Check(!MarksSquare(mark?.Replace("_table.MarkClicked(_row.Id);", "")), "the square rule rejects a square that does not tick");

        string update = Body(keys, "private void OnUpdate()");
        int quiet = update != null ? update.IndexOf("_held = 0;", StringComparison.Ordinal) : -1;
        int flip = update != null ? update.IndexOf("Table.FlipMarks();", StringComparison.Ordinal) : -1;
        Check(quiet >= 0 && flip > quiet && update.Contains("Input.GetKeyDown(KeyCode.A) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))"),
            "Ctrl+A is read under the arrows' quiet rules (not while typing, not off screen)");

        Check(app.Contains("_tab == CompanyDirector.TabStaff ? id.StartsWith(\"emp:\", StringComparison.Ordinal)") && app.Contains("_tab == CompanyDirector.TabCover && id.StartsWith(\"pol:\", StringComparison.Ordinal)"),
            "on Company only members of staff (Staff) and policies (Cover) may be ticked");
        Check(staff.Contains("else if (MarkedRows() > 0)\r\n            {\r\n                WriteStaffMarks(box, state, day);") || staff.Contains("else if (MarkedRows() > 0)\n            {\n                WriteStaffMarks(box, state, day);"),
            "Staff shows the ticked page when no row is open");
        Check(cover.Contains("WriteCoverMarks(box);"), "Cover shows the ticked page when no row is open");

        string raises = Body(director, "public int GiveRaises(IList<string> ids, out int skipped)");
        Check(MarksRaises(raises), "the bulk raise gives only what the single page would (CanGive), to the going rate, with one notification");
        Check(!MarksRaises(raises?.Replace("!StaffRules.CanGive(f, Save.Day)", "false")), "the raise rule rejects a raise for anyone paid the going rate or more");
        Check(!MarksRaises(raises?.Replace("f.AskTo = f.Going;", "f.AskTo = f.Paid;")), "the raise rule rejects a raise to anything but the going rate");

        string buys = Body(director, "public int BuyCovers(IList<string> places, IList<int> kinds, int insurer, out int skipped)");
        Check(MarksBuys(buys), "the bulk cover skips what is insured and what the insurer will not write, with one notification");
        Check(!MarksBuys(buys?.Replace("p.Active || ", "")), "the cover rule rejects a second policy over one in force");
        Check(!MarksBuys(buys?.Replace("!CoverRules.WillWrite(p, insurer)", "false")), "the cover rule rejects a policy the insurer will not write");
    }

    private static bool MarksShown(string shown)
    {
        int fill = shown != null ? shown.IndexOf("Fill();", StringComparison.Ordinal) : -1;
        int prune = shown != null ? shown.IndexOf("PruneMarks();", StringComparison.Ordinal) : -1;
        return fill >= 0 && prune > fill;
    }

    private static bool MarksRewires(string view)
    {
        if (view == null)
        {
            return false;
        }
        int game = view.IndexOf("GetCellView(scroller, dataIndex, cellIndex);", StringComparison.Ordinal);
        int rewire = view.IndexOf("Rewire(view as DataCellView, dataIndex);", StringComparison.Ordinal);
        return game >= 0 && rewire > game && view.Contains("Guard.Failed(FrameGuard, fault, 0);") && view.Contains("if (Markable == null || FrameGuard.Off)");
    }

    private static bool MarksClicks(string click)
    {
        if (click == null)
        {
            return false;
        }
        int shift = click.IndexOf("if (Shift)", StringComparison.Ordinal);
        int ctrl = click.IndexOf("else if (Ctrl)", StringComparison.Ordinal);
        int plain = click.IndexOf("SelectRow(cell, id);", StringComparison.Ordinal);
        return shift >= 0 && ctrl > shift && plain > ctrl && click.Contains("MarkTo(id);") && click.Contains("ToggleMark(id);");
    }

    private static bool MarksAllowed(string can)
    {
        return can != null && can.Contains("ReferenceEquals(row, _total) || ReferenceEquals(row, _empty)") && can.Contains("row.Pick && !row.Info && id != null && Markable(id)");
    }

    private static bool MarksSquare(string mark)
    {
        return mark != null && mark.Contains("copy.AddComponent<LayoutElement>().ignoreLayout = true;") && mark.Contains("rect.sizeDelta = new Vector2(TableWidths.PadLeft, 0f);")
               && mark.Contains("copy.AddComponent<Button>();") && mark.Contains("_table.MarkClicked(_row.Id);") && mark.Contains("DestroyImmediate(scripts[i]);");
    }

    private static bool MarksRaises(string raises)
    {
        return raises != null && raises.Contains("if (f == null || !StaffRules.CanGive(f, Save.Day))") && raises.Contains("f.AskTo = f.Going;")
               && raises.Contains("StaffRules.Answer(f, RaiseAnswer.Agree, Save.Day);") && MarksCount(raises, "Notify(") == 1 && raises.Contains("Changed();");
    }

    private static bool MarksBuys(string buys)
    {
        return buys != null && buys.Contains("if (p == null || p.Active || !CoverRules.WillWrite(p, insurer))") && buys.Contains("CoverRules.Buy(p, insurer, premium, Save.Day, term);")
               && MarksCount(buys, "Notify(") == 1 && buys.Contains("Changed();");
    }

    private static int MarksCount(string text, string part)
    {
        int count = 0;
        for (int at = text.IndexOf(part, StringComparison.Ordinal); at >= 0; at = text.IndexOf(part, at + part.Length, StringComparison.Ordinal))
        {
            count++;
        }
        return count;
    }
}
