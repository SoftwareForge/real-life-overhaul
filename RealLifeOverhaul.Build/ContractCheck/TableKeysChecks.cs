using System;
using System.Text.RegularExpressions;
using RealLifeOverhaul.GameUi;

// The arrow keys in the apps' tables (Core/GameUi/TableKeys, TableKeysRules, DataTable.Step): the rules on made-up tables and
// views, and the sources: every DataTable gets the keys, a step skips lines of words, scrolls the row into view and picks it
// as a click picks it, and the keys are quiet while typing. Each source rule is also run on a broken copy, which it must reject.
internal static partial class Program
{
    private static void TableKeysChecks(string scripts)
    {
        Section("the arrow keys in the apps' tables: the rules (Core/GameUi/TableKeysRules)");
        Check(TableKeysRules.Start(3, 1, 10) == 4 && TableKeysRules.Start(3, -1, 10) == 2, "from the selected row the next one down or up");
        Check(TableKeysRules.Start(-1, 1, 10) == 0 && TableKeysRules.Start(-1, -1, 10) == 9, "with nothing selected, Down starts at the first row and Up at the last");
        Check(TableKeysRules.Start(9, 1, 10) == -1 && TableKeysRules.Start(0, -1, 10) == -1, "at either end there is nothing further");
        Check(TableKeysRules.Start(0, 1, 0) == -1 && TableKeysRules.Start(2, 0, 10) == -1 && TableKeysRules.Start(20, 1, 10) == 0,
            "an empty table, no direction, or a selection past the end (a filtered table) start nowhere or afresh");

        Check(TableKeysRules.Scroll(300f, 100f, 200f, 500f) == 200f, "a row that shows whole keeps the scroll");
        Check(TableKeysRules.Scroll(100f, 100f, 200f, 500f) == 100f, "a row above the view brings its top to the view's top");
        Check(TableKeysRules.Scroll(700f, 100f, 200f, 500f) == 300f, "a row below the view brings its bottom to the view's bottom");
        Check(TableKeysRules.Scroll(650f, 100f, 200f, 500f) == 250f, "a row cut at the bottom is scrolled just enough to show whole");
        Check(TableKeysRules.Scroll(-5f, 100f, 50f, 500f) == 0f && TableKeysRules.Scroll(100f, 100f, 200f, 0f) == 200f && TableKeysRules.Scroll(100f, float.NaN, 200f, 500f) == 200f,
            "the scroll never goes below 0, and a view or row of no size leaves it");
        bool shows = true;
        for (float view = 150f; view <= 900f; view += 75f)
        {
            for (float at = 0f; at <= 2000f; at += 130f)
            {
                for (float top = 0f; top <= 3000f; top += 110f)
                {
                    float to = TableKeysRules.Scroll(top, 100f, at, view);
                    shows &= top >= to && top + 100f <= to + view;
                }
            }
        }
        Check(shows, "for any view from 150 to 900 high, any scroll and any row, the row shows whole after the scroll");

        Check(!TableKeysRules.Repeats(0.2f, 0.2f) && TableKeysRules.Repeats(0.4f, 0.08f) && !TableKeysRules.Repeats(0.5f, 0.03f),
            "a held key steps again only after a moment, then at a steady pace");

        Section("the arrow keys in the apps' tables: the sources, in " + scripts);
        string table = Read(scripts, "Core/GameUi/DataTable.cs");
        string keys = Read(scripts, "Core/GameUi/TableKeys.cs");
        if (table == null || keys == null)
        {
            Check(false, "the arrow keys' sources are not where they were (Core/GameUi/DataTable.cs, TableKeys.cs)");
            return;
        }
        Check(table.Contains("table.gameObject.AddComponent<TableKeys>().Table = table;"), "every app's table gets the arrow keys where it is made (DataTable.On)");

        string step = Body(table, "public bool Step(int by)");
        Check(Steps(step), "a step skips the total, the empty line and lines of words, scrolls the row into view and picks it as a click does");
        Check(!Steps(step?.Replace("if (!row.Pick)", "if (false)")), "the step rule rejects a step onto a line of words");
        Check(!Steps(step?.Replace("SelectRow(cell, IdOf(row));", "SelectRow(null, IdOf(row));")), "the step rule rejects a pick the app never hears");
        Check(!Steps(step?.Replace("scroller.SetScrollPositionImmediately(to);", "")), "the step rule rejects a row picked out of view");
        Check(!Steps(step?.Replace(" || _from != null", "")), "the step rule rejects a step through a source's rows (Cash flow: every row written, none picked)");
        Check(!Steps(step?.Replace("spec.Opens = true;", "")), "the step rule rejects a list whose rows open a page being stepped again");

        string update = Body(keys, "private void OnUpdate()");
        Check(Quiet(update), "the keys are quiet while typing, while the mod's keys are suspended, under the game's help or options, and off screen");
        Check(!Quiet(update?.Replace(" || TypingNow.Now", "")), "the quiet rule rejects arrows read while a text field has the keys");
        Check(!Quiet(update?.Replace("!Table.isActiveAndEnabled || ", "")), "the quiet rule rejects a table that steps while not on screen");
        Check(keys.Contains("Guard.For(null, \"TableKeys\", typeof(TableKeys))") && keys.Contains("Guard.Fail(FrameGuard, e, this);"), "the keys have their own guard");
    }

    private static bool Steps(string step)
    {
        if (step == null)
        {
            return false;
        }
        int skip = step.IndexOf("if (!row.Pick)", StringComparison.Ordinal);
        int scroll = step.IndexOf("scroller.SetScrollPositionImmediately(to);", StringComparison.Ordinal);
        int pick = step.IndexOf("SelectRow(cell, IdOf(row));", StringComparison.Ordinal);
        return step.Contains("ReferenceEquals(row, _total) || ReferenceEquals(row, _empty)") && step.Contains("row.Ready();")
               && skip >= 0 && scroll > skip && pick > scroll && step.Contains("onRowSelected.Invoke(row);")
               && step.Contains("TableKeysRules.Start(") && step.Contains("TableKeysRules.Scroll(")
               && step.Contains(" || _from != null || Spec == null || Spec.Opens)") && step.Contains("spec.Opens = true;");
    }

    private static bool Quiet(string update)
    {
        return update != null && Regex.IsMatch(update,
            @"if \(Table == null \|\| !Table\.isActiveAndEnabled \|\| Keys\.Suspended \|\| TypingNow\.Now \|\| HelpSystem\.IsVisible \|\| Scenes\.MainMenu\.Options\.IsVisible\)\s*\{\s*_held = 0;\s*return;");
    }
}
