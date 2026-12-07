using System;
using System.Collections.Generic;
using System.Globalization;
using Localizor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// A DataTable's column widths (<see cref="TableWidths"/>), read by its header and rows: measured from each column's
    /// longest words and title, or the declared widths for a source's table. Measures again only when those words change.
    /// </summary>
    internal sealed class TableMeasure
    {
        private const int Slots = TableSpec.MaxColumns * TableWidths.Longest;

        public readonly float[] Mins = new float[TableSpec.MaxColumns];
        public readonly float[] Needs = new float[TableSpec.MaxColumns];

        private readonly string[] _top = new string[Slots];
        private readonly int[] _lengths = new int[Slots];
        private readonly string[] _was = new string[Slots];              // the words the needs were measured from
        private readonly string[] _titles = new string[TableSpec.MaxColumns];
        private TableSpec _spec;
        private bool _measured, _waiting;   // waiting: shown asleep, measured at the next showing
        private TMP_Text _ruler;
        private bool _off, _blind;   // off: the ruler failed, declared widths from now on; blind: a measure came back as nothing

        /// <summary>A column's least width for that table: its declared one until the table is measured.</summary>
        public float Least(TableSpec spec, int column)
        {
            TableColumn c = spec.Columns[column];
            return ReferenceEquals(spec, _spec) ? Mins[column] : TableWidths.Least(c.Width, c.Flexible);
        }

        /// <summary>A column's need for that table, also its weight in the room left over.</summary>
        public float Need(TableSpec spec, int column)
        {
            return ReferenceEquals(spec, _spec) ? Needs[column] : spec.Columns[column].Width;
        }

        /// <summary>The declared widths as weights (a table written as it scrolls); true if the widths changed.</summary>
        public bool ByWidth(TableSpec spec)
        {
            bool changed = !ReferenceEquals(spec, _spec);
            _spec = spec;
            _measured = _waiting = false;
            for (int c = 0; c < spec.Count; c++)
            {
                TableColumn column = spec.Columns[c];
                changed |= Set(c, TableWidths.Least(column.Width, column.Flexible), column.Width);
            }
            return changed;
        }

        /// <summary>The needs from the rows' longest words and the totals line, in <paramref name="cell"/>'s font; true if changed.</summary>
        public bool Measure(TableSpec spec, List<TableRow> rows, TableRow total, Transform under, Transform cell)
        {
            if (_off)
            {
                return ByWidth(spec);
            }
            try
            {
                return Measured(spec, rows, total, under, cell);
            }
            catch (Exception e)
            {
                _off = true;
                AppShell.Logger?.Error(e);
                UiClone.Fallback("the table's words could not be measured, so its columns keep their declared widths");
                return ByWidth(spec);
            }
        }

        private bool Measured(TableSpec spec, List<TableRow> rows, TableRow total, Transform under, Transform cell)
        {
            int count = spec.Count;
            for (int i = 0; i < Slots; i++)
            {
                _top[i] = null;
                _lengths[i] = -1;
            }
            for (int r = 0; r <= rows.Count; r++)
            {
                TableRow row = r < rows.Count ? rows[r] : total;
                if (row == null || row.Info)
                {
                    continue;
                }
                for (int c = 0; c < count; c++)
                {
                    TableWidths.Offer(row.TextAt(c), _top, _lengths, c * TableWidths.Longest, TableWidths.Longest);
                }
            }
            bool same = _measured && ReferenceEquals(spec, _spec);
            for (int c = 0; c < count; c++)
            {
                string key = spec.Columns[c].TitleKey;
                string title = key != null ? key.GetLocalization() : null;
                same &= string.Equals(title, _titles[c], StringComparison.Ordinal);
                _titles[c] = title;
            }
            for (int i = 0; same && i < count * TableWidths.Longest; i++)
            {
                same = string.Equals(_top[i], _was[i], StringComparison.Ordinal);
            }
            if (same)
            {
                return false;
            }
            TMP_Text ruler = Ruler(under, cell);
            if (ruler == null)
            {
                bool declared = ByWidth(spec);
                _waiting = true;
                return declared;
            }
            bool changed = !ReferenceEquals(spec, _spec);
            _blind = false;
            for (int c = 0; c < count; c++)
            {
                TableColumn column = spec.Columns[c];
                float widest = Wide(ruler, _titles[c]) + (column.Sort != TableSort.None ? TableWidths.ArrowRoom : 0f);
                for (int k = c * TableWidths.Longest; k < (c + 1) * TableWidths.Longest && _top[k] != null; k++)
                {
                    widest = Math.Max(widest, Wide(ruler, _top[k]));
                }
                changed |= Set(c, TableWidths.Least(column.Width, column.Flexible), TableWidths.Need(column.Width, widest));
            }
            if (_blind)
            {
                _off = true;
                UiClone.Fallback("the table's words measured as nothing, so its columns keep their declared widths");
                return ByWidth(spec) | changed;
            }
            Array.Copy(_top, _was, Slots);
            _spec = spec;
            _measured = true;
            return changed;
        }

        private float Wide(TMP_Text ruler, string words)
        {
            float wide = string.IsNullOrEmpty(words) ? 0f : ruler.GetPreferredValues(words).x;
            _blind |= TableWidths.Blind(words, wide);
            return wide;
        }

        private bool Set(int column, float least, float need)
        {
            bool changed = Mins[column] != least || Needs[column] != need;
            Mins[column] = least;
            Needs[column] = need;
            return changed;
        }

        // A copy of the row's cell, out of the layout and never drawn: woken when the table first shows, then kept.
        private TMP_Text Ruler(Transform under, Transform cell)
        {
            if (_ruler == null && under != null && cell != null)
            {
                GameObject copy = UnityEngine.Object.Instantiate(cell.gameObject, under, false);
                copy.name = "WidthRuler";
                LayoutElement element = copy.GetComponent<LayoutElement>() ?? copy.AddComponent<LayoutElement>();
                element.ignoreLayout = true;
                _ruler = copy.GetComponent<TMP_Text>();
                if (_ruler == null)
                {
                    UnityEngine.Object.Destroy(copy);
                    throw new InvalidOperationException("the table's cell has no text");
                }
                _ruler.text = string.Empty;
                _ruler.raycastTarget = false;
                _ruler.enabled = false;
                copy.SetActive(true);
            }
            return _ruler != null && _ruler.gameObject.activeInHierarchy ? _ruler : null;
        }

        /// <summary>The diagnostics line is still owed for that table (Developer diagnostics on, once per session).</summary>
        public bool Wants(TableSpec spec)
        {
            return Meta.Dev.Verbose && !spec.WidthsReported && ReferenceEquals(spec, _spec) && !_waiting;
        }

        /// <summary>The line: what each column asked for, what Fit gives in the header's width, and a laid-out row's cells.</summary>
        public void Report(TableSpec spec, float rowWidth, float[] cells)
        {
            spec.WidthsReported = true;
            int count = spec.Count;
            var widths = new float[count];
            TableWidths.Fit(Needs, Mins, TableWidths.Room(rowWidth, count), widths, count);
            string asked = string.Empty, given = string.Empty, row = string.Empty;
            for (int c = 0; c < count; c++)
            {
                string gap = c > 0 ? "/" : string.Empty;
                asked += gap + Needs[c].ToString("0", CultureInfo.InvariantCulture);
                given += gap + widths[c].ToString("0", CultureInfo.InvariantCulture);
                row += gap + cells[c].ToString("0", CultureInfo.InvariantCulture);
            }
            string how = _measured ? "measured" : _off ? "declared (not measurable)" : "declared";
            AppShell.Logger?.Info("Table widths (" + spec.Id + "): " + how + ", header " + rowWidth.ToString("0", CultureInfo.InvariantCulture) + ", asked " + asked
                + ", given " + given + ", a row's cells " + row + ".");
        }
    }
}
