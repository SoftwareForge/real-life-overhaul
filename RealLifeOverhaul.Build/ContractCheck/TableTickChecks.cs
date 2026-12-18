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
    }
}
