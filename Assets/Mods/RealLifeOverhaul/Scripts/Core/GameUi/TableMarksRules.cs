using System;
using System.Collections.Generic;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The ticks in an app's table (DataTable): which ids are ticked after a click, a range, all or none, and which stay when
    /// the rows change. A list of rows is given as their ids in the order shown, null for a row that cannot be ticked.
    /// Game-free; checked offline (ContractCheck TableMarksChecks).
    /// </summary>
    public static class TableMarksRules
    {
        /// <summary>One row ticked or unticked; true when it is ticked now.</summary>
        public static bool Toggle(HashSet<string> marks, string id)
        {
            if (id == null)
            {
                return false;
            }
            if (marks.Remove(id))
            {
                return false;
            }
            marks.Add(id);
            return true;
        }

        /// <summary>
        /// Every row that can be ticked from <paramref name="from"/> to <paramref name="to"/> (either way round) ticked; a
        /// <paramref name="from"/> not among the rows ticks only <paramref name="to"/>. How many were newly ticked.
        /// </summary>
        public static int Range(HashSet<string> marks, IList<string> rows, int from, int to)
        {
            if (rows == null || to < 0 || to >= rows.Count)
            {
                return 0;
            }
            if (from < 0 || from >= rows.Count)
            {
                from = to;
            }
            int added = 0;
            for (int i = Math.Min(from, to); i <= Math.Max(from, to); i++)
            {
                if (rows[i] != null && marks.Add(rows[i]))
                {
                    added++;
                }
            }
            return added;
        }

        /// <summary>Every row that can be ticked ticked; how many were newly ticked.</summary>
        public static int All(HashSet<string> marks, IList<string> rows)
        {
            return rows == null || rows.Count == 0 ? 0 : Range(marks, rows, 0, rows.Count - 1);
        }

        /// <summary>
        /// Ctrl+A: every row that can be ticked ticked, or, when all of them were ticked already, those unticked. True when
        /// they are ticked now.
        /// </summary>
        public static bool Flip(HashSet<string> marks, IList<string> rows)
        {
            bool any = false, every = true;
            for (int i = 0; rows != null && i < rows.Count; i++)
            {
                if (rows[i] != null)
                {
                    any = true;
                    every &= marks.Contains(rows[i]);
                }
            }
            if (!any)
            {
                return false;
            }
            if (!every)
            {
                All(marks, rows);
                return true;
            }
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] != null)
                {
                    marks.Remove(rows[i]);
                }
            }
            return false;
        }

        /// <summary>
        /// The ticks of rows that are gone, or can no longer be ticked, dropped; <paramref name="scratch"/> is emptied and
        /// used. How many were dropped.
        /// </summary>
        public static int Prune(HashSet<string> marks, IList<string> rows, HashSet<string> scratch)
        {
            if (marks.Count == 0)
            {
                return 0;
            }
            scratch.Clear();
            for (int i = 0; rows != null && i < rows.Count; i++)
            {
                if (rows[i] != null && marks.Contains(rows[i]))
                {
                    scratch.Add(rows[i]);
                }
            }
            int dropped = marks.Count - scratch.Count;
            if (dropped > 0)
            {
                marks.IntersectWith(scratch);
            }
            scratch.Clear();
            return dropped;
        }
    }
}
