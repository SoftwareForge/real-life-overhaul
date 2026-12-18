using System.Collections.Generic;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The game's tick box in a table (TableTickBox, DataTable.Ticks): the left room it needs, whether a table shows ticks, and
    /// when the header's "all" box is on. Rows are given as in TableMarksRules: ids in the order shown, null for a row that cannot
    /// be ticked. Game-free; checked offline (ContractCheck TableTickChecks).
    /// </summary>
    public static class TableTickRules
    {
        public const float BoxPadLeft = 96f;   // the left padding of rows and header where rows tick; the box is centred in it
        public const float BoxSize = 56f;      // the box's square

        /// <summary>The left padding of rows and header: room for the box where the table ticks, the plain one elsewhere.</summary>
        public static float PadLeft(bool ticks)
        {
            return ticks ? BoxPadLeft : TableWidths.PadLeft;
        }

        /// <summary>A row shown can be ticked.</summary>
        public static bool HasTicks(IList<string> rows)
        {
            for (int i = 0; rows != null && i < rows.Count; i++)
            {
                if (rows[i] != null)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>The "all" box is on: there are rows shown that can be ticked, and every one is.</summary>
        public static bool AllOn(HashSet<string> marks, IList<string> rows)
        {
            bool any = false;
            for (int i = 0; rows != null && i < rows.Count; i++)
            {
                if (rows[i] == null)
                {
                    continue;
                }
                if (marks == null || !marks.Contains(rows[i]))
                {
                    return false;
                }
                any = true;
            }
            return any;
        }
    }
}
