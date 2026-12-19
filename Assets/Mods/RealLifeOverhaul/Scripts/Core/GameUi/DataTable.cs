using System;
using System.Collections.Generic;
using BaTable;
using EnhancedUI.EnhancedScroller;
using Extensions;
using Localizor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// An app's table: the game's BaTable over its scroller, which makes only the rows in view, in the model's order
    /// (TableView, TableModel), with a totals line and a sentence where a filter leaves nothing. A source's rows are written
    /// only as they come into view. Its columns share the row by their words (TableMeasure), the header and the rows alike.
    /// Costs nothing a frame of its own.
    /// </summary>
    public sealed partial class DataTable : BaTable<DataCellView, TableRow>
    {
        private static readonly FeatureGuard FrameGuard = Guard.For(null, "DataTable", typeof(DataTable));   // the game's calls of it

        /// <summary>How the totals line writes money.</summary>
        public Func<double, string> Money = amount => ((float)amount).ToShortCurrencyFormat();
        /// <summary>A filter took the selected row out and left none to select: the app closes what it showed of it.</summary>
        public Action SelectionLost;

        /// <summary>A kind was picked and the selection needed nothing done: an app whose box speaks of the rows shown writes itself again.</summary>
        public Action Filtered;

        private readonly List<TableRow> _shown = new List<TableRow>(48);
        private readonly TableRow _total = new TableRow(), _empty = new TableRow();
        private readonly List<TableRow> _standing = new List<TableRow>(64);   // the rows a source's rows stand in, kept and reused
        private readonly List<TableRow> _rowsOf = new List<TableRow>(64);     // those of the source shown now, in its order
        private List<TableRow> _source;
        private ITableSource _from;   // the source the rows are written from, or null for rows the app wrote
        private readonly TableMeasure _widths = new TableMeasure();
        private AppShell _shell;
        private readonly float[] _rowCells = new float[TableSpec.MaxColumns];   // a laid-out row's cell widths, for diagnostics
        private bool _widthsOff;   // setting the widths failed: header and rows keep the declared widths, as before
        private TableView _view;
        private bool _started, _jump;
        private int _layout;

        public TableSpec Spec => _view != null ? _view.Model.Spec : null;
        /// <summary>Changes when another table is shown: a row lays its cells out again when it differs.</summary>
        public int Layout => _layout;

        /// <summary>A column's least width, for the table shown (TableMeasure).</summary>
        public float LeastOf(TableSpec spec, int column) => _widths.Least(spec, column);

        /// <summary>A column's wanted width and its weight in the room left over.</summary>
        public float NeedOf(TableSpec spec, int column) => _widths.Need(spec, column);

        /// <summary>The widths failed once: the cells take the declared widths as AppShell.Width gives them.</summary>
        public bool WidthsOff => _widthsOff;

        /// <summary>The game's colour of the selected row, read from its row by the frame.</summary>
        public Color RowSelected { get; private set; }

        /// <summary>The app's table on its frame, made while the frame sleeps (Build); null, with one log line, if the game's row is not as expected.</summary>
        public static DataTable On(AppShell shell, string app)
        {
            if (shell == null || !AppShell.PrepareRow(shell.RowPrefab, TableSpec.MaxColumns, app))
            {
                return null;
            }
            var table = shell.List.gameObject.AddComponent<DataTable>();
            table.scroller = shell.Scroller;
            table.prefab = shell.RowPrefab.AddComponent<DataCellView>();
            table.allowRowSelection = true;
            table.RowSelected = shell.RowSelected;
            table._shell = shell;
            table._view = new TableView(shell) { RowCells = TableSpec.MaxColumns };
            table._view.Changed = filter => UiClone.Safe(() => table.Reshow(filter));
            table.data = table._shown;
            table.gameObject.AddComponent<TableKeys>().Table = table;   // the arrow keys step through its rows
            return table;
        }

        public override void Start()
        {
            base.Start();
            _started = true;
            scroller.ReloadData();
        }

        public override float GetCellViewSize(EnhancedScroller scroller, int dataIndex)
        {
            return 100f;   // every table of the game's phone uses it
        }

        protected override string GetDataId(TableRow model)
        {
            if (FrameGuard.Off)
            {
                return string.Empty;
            }
            try
            {
                return IdOf(model);
            }
            catch (Exception fault)
            {
                return Guard.Failed(FrameGuard, fault, string.Empty);
            }
        }

        /// <summary>Shows the rows with the row of that id selected; the same table written again keeps the player's scroll.</summary>
        public void Show(TableSpec spec, List<TableRow> rows, string selectedId)
        {
            bool same = ReferenceEquals(spec, Spec) && ReferenceEquals(rows, _source) && _from == null;
            if (!same)
            {
                _layout++;
            }
            _source = rows;
            _from = null;
            _view.Begin(spec, rows);   // a line of words and a pinned row first, unless the table neither sorts nor filters
            Shown(selectedId, same);
        }

        /// <summary>Shows a table whose rows are written as they come into view (<see cref="ITableSource"/>); the same source again keeps the scroll.</summary>
        public void Show(TableSpec spec, ITableSource source, string selectedId)
        {
            bool same = ReferenceEquals(spec, Spec) && ReferenceEquals(source, _from);
            if (!same)
            {
                _layout++;
            }
            int count = source.Count;
            while (_standing.Count < count)
            {
                _standing.Add(new TableRow());   // once for the longest list shown: some 70 bytes a row
            }
            _rowsOf.Clear();
            for (int r = 0; r < count; r++)
            {
                _rowsOf.Add(_standing[r].Stand(source, r));
            }
            _source = _rowsOf;
            _from = source;
            _view.Begin(spec, source);
            Shown(selectedId, same);
        }

        private void Shown(string selectedId, bool same)
        {
            _view.Apply();
            Fill();
            PruneMarks();   // ticks of rows gone or no longer allowed (DataTable.Marks)
            ShowTickBoxes();   // DataTable.Ticks.cs
            UiClone.Safe(() => ShowPanel(_view.Model.Spec));   // the filter panel for a table that has one (DataTable.Panel.cs); a fault there leaves the table
            Widths();
            SelectRow(null, selectedId);   // remembers who is selected; the row colours itself when the scroller makes it
            int jump = _jump ? Place(selectedId) : -1;
            _jump = false;
            Reload(jump, same);
        }

        // The columns' widths for the rows shown, on the header cells; the rows lay out again when they changed. A fault
        // leaves header and rows at the declared widths, and the table is still shown.
        private void Widths()
        {
            TableSpec spec = _view.Model.Spec;
            if (_widthsOff)
            {
                return;
            }
            try
            {
                bool total = _shown.Count > 0 && ReferenceEquals(_shown[_shown.Count - 1], _total);
                Transform cell = prefab != null ? prefab.transform.Find("Cell0") : null;
                bool changed = _from != null ? _widths.ByWidth(spec) : _widths.Measure(spec, _source, total ? _total : null, transform, cell);
                if (changed)
                {
                    _layout++;
                }
                _shell.SetWidths(spec, _widths.Mins, _widths.Needs);
                if (!changed && _widths.Wants(spec) && RowCells(spec.Count))
                {
                    _widths.Report(spec, _shell.HeaderWidth, _rowCells);
                }
            }
            catch (Exception fault)
            {
                _widthsOff = true;
                _layout++;
                AppShell.Logger?.Error(fault);
                UiClone.Fallback("a table's column widths could not be set, so its columns keep their declared widths");
                try
                {
                    _shell.ResetColumns(spec);
                }
                catch (Exception)
                {
                    // The header stays as it is: nothing more to say.
                }
            }
        }

        // The cells of a data row laid out with the widths now (diagnostics only: the second showing on).
        private bool RowCells(int count)
        {
            DataCellView[] rows = scroller != null ? scroller.GetComponentsInChildren<DataCellView>(false) : null;
            for (int i = 0; rows != null && i < rows.Length; i++)
            {
                if (rows[i].CellWidths(_layout, _rowCells, count))
                {
                    return true;
                }
            }
            return false;
        }

        // A row from a source is written first (only a search for a selected row asks this of rows not shown).
        private static string IdOf(TableRow row)
        {
            row.Ready();
            return row.Id;
        }

        public void ClearSelection()
        {
            SelectRow(null, null);
        }

        /// <summary>
        /// The arrow keys (GameUi/TableKeys): the next row that means something above (-1) or below (+1) the selected one,
        /// scrolled into view and picked as a click picks it. False when there is none that way.
        /// </summary>
        public bool Step(int by)
        {
            if (FrameGuard.Off || !_started || scroller == null || _from != null || Spec == null || Spec.Opens)
            {
                return false;   // a source's rows are lines to read, never picked; a table whose click opens a page is left to the mouse
            }
            int step = by > 0 ? 1 : -1;
            for (int i = TableKeysRules.Start(Place(GetSelectedRowDataId()), step, _shown.Count); i >= 0 && i < _shown.Count; i += step)
            {
                TableRow row = _shown[i];
                if (row == null || ReferenceEquals(row, _total) || ReferenceEquals(row, _empty))
                {
                    continue;
                }
                row.Ready();
                if (!row.Pick)
                {
                    continue;   // a line of words: a click on it means nothing
                }
                float top = scroller.GetScrollPositionForDataIndex(i, EnhancedScroller.CellViewPositionEnum.Before);
                float to = TableKeysRules.Scroll(top, GetCellViewSize(scroller, i), scroller.ScrollPosition, scroller.ScrollRectSize);
                if (to != scroller.ScrollPosition)
                {
                    scroller.SetScrollPositionImmediately(to);
                }
                var cell = scroller.GetCellViewAtDataIndex(i) as DataCellView;
                TableSpec spec = Spec;
                _anchor = IdOf(row);   // a Shift-click's range starts from the row stepped to (DataTable.Marks)
                if (cell != null)
                {
                    SelectRow(cell, IdOf(row));   // as the row's click selects it
                }
                else
                {
                    SelectRow(null, IdOf(row));
                    onRowSelected.Invoke(row);
                }
                if (!ReferenceEquals(spec, Spec))
                {
                    // The pick put another table in this one's place (a list whose rows open a page): its arrows stop here.
                    spec.Opens = true;
                    AppShell.Logger?.Info("Table (" + spec.Id + "): a row picked opens a page of its own, so the arrow keys leave this list to the mouse.");
                }
                return true;
            }
            return false;
        }

        // The rows in the model's order, then the sentence for a filter that left nothing, or the totals.
        private void Fill()
        {
            TableModel model = _view.Model;
            TableSpec spec = model.Spec;
            _shown.Clear();
            for (int i = 0; i < model.Count; i++)
            {
                _shown.Add(_source[model.RowAt(i)]);
            }
            int rows = model.Count - model.Pinned;
            if (rows == 0)
            {
                if (spec.EmptyKey != null && (model.Pinned == 0 || model.Rows > model.Pinned))
                {
                    _empty.Reset("table:empty");
                    _empty.Info = true;
                    _empty.Text[0] = spec.EmptyKey.GetLocalization();
                    _shown.Add(_empty);
                }
                return;
            }
            if (!spec.HasTotals)
            {
                return;
            }
            _total.Reset("table:total");
            int label = 0;
            while (label < spec.Count - 1 && spec.Columns[label].Sums)
            {
                label++;
            }
            _total.Text[label] = "<b>" + "reallife_table_total".GetLocalization() + "</b>";
            for (int c = 0; c < spec.Count; c++)
            {
                if (spec.Columns[c].Sums)
                {
                    _total.Text[c] = "<b>" + Money(model.Total(c)) + "</b>";
                }
            }
            _shown.Add(_total);
        }

        // Where the row of an id is shown, or -1.
        private int Place(string id)
        {
            for (int i = 0; id != null && i < _shown.Count; i++)
            {
                if (IdOf(_shown[i]) == id)
                {
                    return i;
                }
            }
            return -1;
        }

        private void Reload(int jumpTo, bool keepPlace)
        {
            if (!_started || scroller == null)
            {
                return;
            }
            float at = keepPlace ? scroller.ScrollPosition : 0f;
            scroller.ReloadData();
            if (jumpTo >= 0)
            {
                scroller.JumpToDataIndex(jumpTo, 0.5f, 0.5f);   // the selected row, in the middle of what shows
            }
            else if (keepPlace)
            {
                scroller.SetScrollPositionImmediately(at);       // as the game does after its own filters (RefreshFilters)
            }
        }

        // A header clicked or a kind picked. The selected row stays selected if it still shows and is scrolled to; if the
        // filter took it out the first row is selected as a click would; with nothing left the app hears the selection is gone.
        private void Reshow(bool filter)
        {
            if (_source == null)
            {
                return;
            }
            string was = GetSelectedRowDataId();
            int selected = -1;
            for (int r = 0; was != null && r < _source.Count; r++)
            {
                if (IdOf(_source[r]) == was)
                {
                    selected = r;
                    break;
                }
            }
            Fill();
            ShowTickBoxes();
            if (filter)
            {
                UiClone.Safe(() => ShowPanel(_view.Model.Spec));   // the switches' counts follow the filters
            }
            Widths();   // the totals line may have changed with the filter
            int keep = _view.Model.Keep(selected);
            if (keep == selected)
            {
                Reload(Place(was), false);
                if (filter && Filtered != null)
                {
                    Filtered();
                }
                return;
            }
            SelectRow(null, null);
            Reload(-1, false);
            if (keep >= 0)
            {
                _source[keep].Ready();
            }
            if (keep >= 0 && _source[keep].Pick)
            {
                _jump = true;
                onRowSelected.Invoke(_source[keep]);
                _jump = false;
            }
            else if (SelectionLost != null)
            {
                SelectionLost();
            }
        }
    }
}
