using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>The table's part of the app frame: the header cells' columns and widths, and the row they share with the rows.</summary>
    public sealed partial class AppShell
    {
        /// <summary>The table's columns from a specification on the game's header cells, the button off where one does not sort; again for another table.</summary>
        public bool SetColumns(TableSpec spec)
        {
            var layout = Headers.GetComponent<HorizontalLayoutGroup>();
            if (layout == null)
            {
                UiClone.Fallback("the table's header row has no layout");
                return false;
            }
            if (ReferenceEquals(spec, _columnsOf))
            {
                return true;   // the same columns: the header cells are as they should be
            }
            _columnsOf = spec;
            RowLayout(layout);
            for (int i = 0; i < _headCount; i++)
            {
                Transform cell = _headCells[i];
                bool used = i < spec.Count;
                if (cell.gameObject.activeSelf != used)
                {
                    cell.gameObject.SetActive(used);
                }
                if (!used)
                {
                    continue;
                }
                TableColumn column = spec.Columns[i];
                if (_headTitles[i] != null)
                {
                    UiClone.Key(_headTitles[i], column.TitleKey);
                }
                Width(cell, column.Width, column.Flexible);
                var group = cell.GetComponent<HorizontalLayoutGroup>();
                if (group != null)
                {
                    group.childAlignment = column.Right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                }
                if (_headButtons[i] != null)
                {
                    _headButtons[i].interactable = CanSort && column.Sort != TableSort.None;
                }
            }
            if (_headCount < spec.Count)
            {
                UiClone.Fallback("the game's table has " + _headCount + " header cells, " + spec.Count + " were needed");
                _columnsOf = null;
                return false;
            }
            return true;
        }

        /// <summary>Columns that do not sort, from plain lists.</summary>
        public bool SetColumns(string[] names, string[] titleKeys, float[] widths, int flexible)
        {
            var spec = new TableSpec("Plain", names.Length > 0 ? names[0] : string.Empty);
            for (int i = 0; i < names.Length; i++)
            {
                spec.Column(titleKeys[i], widths[i], TableSort.None, i == flexible);
            }
            bool made = SetColumns(spec);
            ShowSort(-1, true);
            return made;
        }

        /// <summary>Shows the order as the game's table does: the column's arrow, up for ascending; -1 for none.</summary>
        public void ShowSort(int column, bool ascending)
        {
            for (int i = 0; i < _headCount; i++)
            {
                Arrow(_arrowsUp[i], CanSort && i == column && ascending);
                Arrow(_arrowsDown[i], CanSort && i == column && !ascending);
            }
        }

        private static void Arrow(GameObject arrow, bool shown)
        {
            if (arrow != null && arrow.activeSelf != shown)
            {
                arrow.SetActive(shown);
            }
        }

        /// <summary>The header row has what a specification asks for: its cells, and arrows where a column sorts.</summary>
        public bool HeadersFit(TableSpec spec)
        {
            return _headCount >= spec.Count && (CanSort || spec.Sortable == 0);
        }

        /// <summary>The game's employee row made plain text cells, "Cell0", "Cell1"..., copies of its name; false, with one log line, if it is not as expected.</summary>
        public static bool PrepareRow(GameObject row, int cells, string app)
        {
            Transform t = row != null ? row.transform : null;
            var layout = row != null ? row.GetComponent<HorizontalLayoutGroup>() : null;
            Transform first = t != null ? t.Find("EmployeeName") : null;
            if (layout == null || first == null || first.GetComponent<TMP_Text>() == null)
            {
                UiClone.Fallback("the game's employee row is not built as expected, so the " + app + " app is not added");
                return false;
            }
            UiClone.KeepOnly(t, "Background", "RaycastTarget", "EmployeeName", TableTickBox.RowName);
            first.name = "Cell0";
            for (int i = 1; i < cells; i++)
            {
                GameObject copy = UnityEngine.Object.Instantiate(first.gameObject, t, false);
                copy.name = "Cell" + i;
            }
            RowLayout(layout);
            for (int i = 0; i < cells; i++)
            {
                Transform cell = t.Find("Cell" + i);
                Width(cell, 200f, i == 0);
                OneLine(cell.GetComponent<TMP_Text>());
                CellTip.On(cell.GetComponent<TMP_Text>());   // the full text as a tooltip where it is cut
            }
            return true;
        }

        /// <summary>The layout a row and the header row share, so that a cell stands under its header.</summary>
        public static void RowLayout(HorizontalLayoutGroup layout)
        {
            layout.padding = new RectOffset((int)TableWidths.PadLeft, (int)TableWidths.PadRight, layout.padding.top, layout.padding.bottom);
            layout.spacing = TableWidths.Gap;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = false;
        }

        /// <summary>A cell's width in a row laid out by RowLayout.</summary>
        public static void Width(Transform cell, float width, bool flexible)
        {
            Width(cell, flexible ? TableWidths.FlexibleLeast : width, width, flexible ? 1f : 0f);
        }

        /// <summary>A cell's least and wanted width and its weight in the room left over (TableWidths).</summary>
        public static void Width(Transform cell, float least, float wanted, float weight)
        {
            LayoutElement element = cell.GetComponent<LayoutElement>() ?? cell.gameObject.AddComponent<LayoutElement>();
            element.ignoreLayout = false;
            element.minWidth = least;
            element.preferredWidth = wanted;
            element.flexibleWidth = weight;
        }

        /// <summary>The header cells' widths from a table's measure (DataTable), which its rows read too; unchanged values touch nothing.</summary>
        public void SetWidths(TableSpec spec, float[] mins, float[] needs)
        {
            for (int i = 0; i < spec.Count && i < _headCount; i++)
            {
                Width(_headCells[i], mins[i], needs[i], needs[i]);
            }
        }

        /// <summary>The header cells back to the declared widths (SetColumns), after the table's widths failed.</summary>
        public void ResetColumns(TableSpec spec)
        {
            _columnsOf = null;
            SetColumns(spec);
        }

        /// <summary>The header row's width now, the row every cell shares; 0 before it is laid out.</summary>
        public float HeaderWidth => Headers is RectTransform rect ? rect.rect.width : 0f;

        /// <summary>One line, cut with dots where it does not fit.</summary>
        public static void OneLine(TMP_Text text)
        {
            if (text != null)
            {
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Ellipsis;
                TextRoom.On(text);
            }
        }
    }
}
