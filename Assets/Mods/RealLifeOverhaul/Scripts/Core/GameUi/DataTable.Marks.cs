using System;
using System.Collections.Generic;
using EnhancedUI.EnhancedScroller;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// Ticks in an app's table (TableMarksRules). An app that says which rows may be ticked (Markable) gets a square in each
    /// such row's left margin (DataCellView), Ctrl-click to tick a row, Shift-click for a range from the last row clicked, and
    /// Ctrl+A for all shown (TableKeys). A plain click opens a row as before. The app hears every change (MarksChanged) and
    /// reads the ticks by id; ticks of rows that are gone, or can no longer be ticked, are dropped when the table is shown.
    /// A filter does not untick what it hides.
    /// </summary>
    public sealed partial class DataTable : IEnhancedScrollerDelegate
    {
        /// <summary>Which rows, by id, may be ticked; null for a table without ticks.</summary>
        public Func<string, bool> Markable;
        /// <summary>A row was ticked or unticked by the player.</summary>
        public Action MarksChanged;

        private readonly HashSet<string> _marks = new HashSet<string>();
        private readonly HashSet<string> _markScratch = new HashSet<string>();
        private readonly List<string> _markRows = new List<string>(48);
        private string _anchor;   // the row a Shift-click's range starts from: the last one clicked or ticked

        /// <summary>How many rows are ticked.</summary>
        public int Marked => _marks.Count;

        public bool IsMarked(string id) => id != null && _marks.Contains(id);

        /// <summary>True if the row of that id is shown now, under the filters (a ticked row may be hidden).</summary>
        public bool Shows(string id)
        {
            for (int i = 0; id != null && i < _shown.Count; i++)
            {
                if (_shown[i].Id == id)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>A row of this table that may be ticked: one that means something, which the app allows.</summary>
        public bool CanMark(TableRow row)
        {
            if (Markable == null || row == null || ReferenceEquals(row, _total) || ReferenceEquals(row, _empty))
            {
                return false;
            }
            string id = IdOf(row);
            return row.Pick && !row.Info && id != null && Markable(id);
        }

        // The scroller asks this table for a row: the game's row, then, where the row may be ticked, its click read with the
        // modifiers (BaTable wires a plain select).
        EnhancedScrollerCellView IEnhancedScrollerDelegate.GetCellView(EnhancedScroller scroller, int dataIndex, int cellIndex)
        {
            EnhancedScrollerCellView view = GetCellView(scroller, dataIndex, cellIndex);
            if (Markable == null || FrameGuard.Off)
            {
                return view;
            }
            try
            {
                Rewire(view as DataCellView, dataIndex);
            }
            catch (Exception fault)
            {
                Guard.Failed(FrameGuard, fault, 0);
            }
            return view;
        }

        private void Rewire(DataCellView cell, int dataIndex)
        {
            if (cell == null || dataIndex < 0 || dataIndex >= _shown.Count || !CanMark(_shown[dataIndex]))
            {
                return;   // a row that cannot be ticked keeps the game's click
            }
            Button button = cell.GetComponent<Button>();
            if (button == null)
            {
                return;
            }
            string id = IdOf(_shown[dataIndex]);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => UiClone.Safe(() => RowClicked(cell, id)));
        }

        private void RowClicked(DataCellView cell, string id)
        {
            if (Shift)
            {
                MarkTo(id);
            }
            else if (Ctrl)
            {
                ToggleMark(id);
            }
            else
            {
                _anchor = id;
                SelectRow(cell, id);   // a plain click opens the row, as the game's click does
            }
        }

        /// <summary>The square in a row's margin clicked: the row ticked or unticked; with Shift, the range up to it ticked.</summary>
        public void MarkClicked(string id)
        {
            if (Shift)
            {
                MarkTo(id);
            }
            else
            {
                ToggleMark(id);
            }
        }

        public void ToggleMark(string id)
        {
            if (id == null)
            {
                return;
            }
            TableMarksRules.Toggle(_marks, id);
            _anchor = id;
            MarksMoved();
        }

        private void MarkTo(string id)
        {
            MarkRows();
            int to = _markRows.IndexOf(id);
            if (to < 0)
            {
                return;
            }
            TableMarksRules.Range(_marks, _markRows, _anchor != null ? _markRows.IndexOf(_anchor) : -1, to);
            _anchor = id;
            MarksMoved();
        }

        /// <summary>Every row shown that may be ticked, ticked.</summary>
        public void MarkShown()
        {
            MarkRows();
            if (TableMarksRules.All(_marks, _markRows) > 0)
            {
                MarksMoved();
            }
        }

        /// <summary>Ctrl+A: every row shown that may be ticked, ticked; unticked when they all were.</summary>
        public void FlipMarks()
        {
            MarkRows();
            if (_markRows.Exists(id => id != null))
            {
                TableMarksRules.Flip(_marks, _markRows);
                MarksMoved();
            }
        }

        public void ClearMarks()
        {
            if (_marks.Count == 0)
            {
                return;
            }
            _marks.Clear();
            _anchor = null;
            MarksMoved();
        }

        // The rows shown, by id, null where one may not be ticked.
        private void MarkRows()
        {
            _markRows.Clear();
            for (int i = 0; i < _shown.Count; i++)
            {
                _markRows.Add(CanMark(_shown[i]) ? IdOf(_shown[i]) : null);
            }
        }

        // Once the app has written its rows: the ticks of rows gone, or no longer allowed (another tab), are dropped. Every row
        // the app wrote counts, those a filter hides too.
        private void PruneMarks()
        {
            if (_marks.Count == 0)
            {
                return;
            }
            if (Markable == null || _source == null)
            {
                _marks.Clear();
                _anchor = null;
                return;
            }
            _markRows.Clear();
            for (int r = 0; r < _source.Count; r++)
            {
                _markRows.Add(CanMark(_source[r]) ? IdOf(_source[r]) : null);
            }
            TableMarksRules.Prune(_marks, _markRows, _markScratch);
        }

        private void MarksMoved()
        {
            DataCellView[] rows = scroller != null ? scroller.GetComponentsInChildren<DataCellView>(false) : null;
            for (int i = 0; rows != null && i < rows.Length; i++)
            {
                rows[i].ShowMark();
            }
            ShowTickBoxes();
            MarksChanged?.Invoke();
        }

        private static bool Ctrl => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

        private static bool Shift => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
    }
}
