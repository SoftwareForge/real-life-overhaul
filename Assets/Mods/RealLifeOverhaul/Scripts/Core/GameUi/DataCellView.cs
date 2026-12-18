using System;
using BaTable;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// A row: the game's MyEmployees row made plain text cells (AppShell.PrepareRow), written from a TableRow; one row
    /// serves every tab, coloured in the game's own colours. Costs nothing a frame of its own.
    /// </summary>
    public sealed partial class DataCellView : BaTableCellView<TableRow>
    {
        private static readonly FeatureGuard FrameGuard = Guard.For(null, "DataCellView", typeof(DataCellView));   // the game's calls of it

        private readonly TMP_Text[] _cells = new TMP_Text[TableSpec.MaxColumns];
        private readonly LayoutElement[] _widths = new LayoutElement[TableSpec.MaxColumns];
        private readonly CellTip[] _tips = new CellTip[TableSpec.MaxColumns];
        private int _count;
        private DataTable _table;
        private TableRow _row;
        private bool _bound;
        private int _laidOut = -1;
        private TMP_Text _mark;   // the tick square in the left margin, made when the row's table first lets it be ticked
        private bool _selected;

        protected override void Awake()
        {
            Bind();
            base.Awake();
        }

        // By name each time a row is made: a copy needs carry no references.
        private void Bind()
        {
            if (_bound)
            {
                return;
            }
            _bound = true;
            Transform background = transform.Find("Background");
            backgroundImage = background != null ? background.GetComponent<Image>() : null;
            for (_count = 0; _count < TableSpec.MaxColumns; _count++)
            {
                Transform cell = transform.Find("Cell" + _count);
                if (cell == null)
                {
                    break;
                }
                _cells[_count] = cell.GetComponent<TMP_Text>();
                _widths[_count] = cell.GetComponent<LayoutElement>();
                _tips[_count] = cell.GetComponent<CellTip>();
            }
        }

        public override void SetData(TableRow row)
        {
            if (FrameGuard.Off)
            {
                return;
            }
            try
            {
                if (!gameObject.activeSelf)
                {
                    gameObject.SetActive(true);   // a new row is a copy of a template that sleeps
                }
                Bind();
                if (_table == null)
                {
                    _table = GetComponentInParent<DataTable>();
                    if (_table != null)
                    {
                        selectedBackgroundColor = _table.RowSelected;
                    }
                }
                row.Ready();   // a source's row is written when it first comes into view
                _row = row;
                TableSpec spec = _table != null ? _table.Spec : null;
                int shown = row.Info || spec == null ? 1 : Mathf.Min(spec.Count, _count);
                int stamp = (_table != null ? _table.Layout : 0) * 2 + (row.Info ? 1 : 0);
                if (stamp != _laidOut)
                {
                    _laidOut = stamp;
                    LayOut(spec, shown, row.Info);
                }
                for (int i = 0; i < shown; i++)
                {
                    if (_cells[i] != null)
                    {
                        string text = RealNamesBook.Text(row.TextAt(i) ?? string.Empty);   // the player's names file's names (nothing when off)
                        _cells[i].text = text;
                        if (_tips[i] != null)
                        {
                            _tips[i].Set(row.Info || spec == null ? null : spec.Columns[i].TitleKey, text);   // its tooltip where it is cut (CellTip)
                        }
                    }
                }
                Look(false);
            }
            catch (Exception fault)
            {
                Guard.Fail(FrameGuard, fault);
            }
        }

        // The cells this table uses, each as wide as its header (the table's widths); a line of words has the whole row.
        private void LayOut(TableSpec spec, int shown, bool info)
        {
            for (int i = 0; i < _count; i++)
            {
                bool used = i < shown;
                GameObject cell = _cells[i] != null ? _cells[i].gameObject : null;
                if (cell == null)
                {
                    continue;
                }
                if (cell.activeSelf != used)
                {
                    cell.SetActive(used);
                }
                if (!used || _widths[i] == null)
                {
                    continue;
                }
                TableColumn column = info || spec == null ? null : spec.Columns[i];
                if (column == null)
                {
                    Size(_widths[i], 120f, 400f, 1f);
                }
                else if (_table != null && _table.WidthsOff)
                {
                    Size(_widths[i], column.Flexible ? TableWidths.FlexibleLeast : column.Width, column.Width, column.Flexible ? 1f : 0f);
                }
                else if (_table != null)
                {
                    float need = _table.NeedOf(spec, i);
                    Size(_widths[i], _table.LeastOf(spec, i), need, need);
                }
                else
                {
                    Size(_widths[i], TableWidths.Least(column.Width, column.Flexible), column.Width, column.Width);
                }
                _cells[i].alignment = column != null && column.Right ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
            }
        }

        /// <summary>Its cells' widths now, if it is a data row laid out for that layout of its table.</summary>
        public bool CellWidths(int layout, float[] into, int count)
        {
            if (_row == null || _row.Info || _laidOut != layout * 2 || count > _count)
            {
                return false;
            }
            for (int i = 0; i < count; i++)
            {
                into[i] = _cells[i] != null ? _cells[i].rectTransform.rect.width : 0f;
            }
            return true;
        }

        /// <summary>The tick square (DataTable.Marks): shown on a row its table lets be ticked, green when it is ticked.</summary>
        public void ShowMark()
        {
            bool on = _table != null && _row != null && _table.CanMark(_row);
            if (ShowBox(on))
            {
                return;   // the game's box (DataCellView.Box.cs)
            }
            if (!on && _mark == null)
            {
                return;
            }
            if (_mark == null && (_mark = MakeMark()) == null)
            {
                return;
            }
            if (_mark.gameObject.activeSelf != on)
            {
                _mark.gameObject.SetActive(on);
            }
            var references = InstanceBehavior<GlobalReferences>.Instance;
            if (!on || references == null)
            {
                return;
            }
            Color plain = _selected ? (Color)references.colors.midnight : (Color)references.colors.white;
            _mark.color = _table.IsMarked(_row.Id) ? (Color)references.colors.green : new Color(plain.r, plain.g, plain.b, 0.3f);
        }

        // A copy of the first cell, outside the layout, over the row's left padding (no column moves), with a button of its
        // own: a click on it ticks the row and does not open it.
        private TMP_Text MakeMark()
        {
            if (_cells[0] == null)
            {
                return null;
            }
            GameObject copy = Instantiate(_cells[0].gameObject, transform, false);
            copy.name = "RloMark";
            MonoBehaviour[] scripts = copy.GetComponents<MonoBehaviour>();
            for (int i = 0; i < scripts.Length; i++)
            {
                if (!(scripts[i] is TMP_Text))
                {
                    DestroyImmediate(scripts[i]);   // its width, its tooltip and its text room are the cell's
                }
            }
            copy.AddComponent<LayoutElement>().ignoreLayout = true;
            var rect = (RectTransform)copy.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(TableWidths.PadLeft, 0f);
            TMP_Text text = copy.GetComponent<TMP_Text>();
            text.text = ((char)0x25A0).ToString();   // the square the Dealer table shows already
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = true;
            text.margin = Vector4.zero;   // the cell's text room may have left margins on it
            Button button = copy.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.targetGraphic = text;
            button.onClick.AddListener(() => UiClone.Safe(() =>
            {
                if (_table != null && _row != null)
                {
                    _table.MarkClicked(_row.Id);
                }
            }));
            copy.transform.SetAsLastSibling();
            copy.SetActive(true);
            return text;
        }

        private static void Size(LayoutElement element, float least, float wanted, float weight)
        {
            element.minWidth = least;
            element.preferredWidth = wanted;
            element.flexibleWidth = weight;
        }

        public override void ResetVisuals()
        {
            if (FrameGuard.Off)
            {
                return;
            }
            try
            {
                Look(false);
            }
            catch (Exception fault)
            {
                Guard.Fail(FrameGuard, fault);
            }
        }

        public override void VisualizeSelected(bool selected)
        {
            if (FrameGuard.Off)
            {
                return;
            }
            try
            {
                if (_row == null || !_row.Pick || backgroundImage == null)
                {
                    Look(false);   // only a row that means something is selected
                    return;
                }
                base.VisualizeSelected(selected);
                Look(selected);
            }
            catch (Exception fault)
            {
                Guard.Fail(FrameGuard, fault);
            }
        }

        private void Look(bool selected)
        {
            if (_row == null)
            {
                return;
            }
            _selected = selected;
            ShowMark();
            if (backgroundImage != null && _row.Info)
            {
                Color clear = defaultBackgroundColor;
                clear.a = 0f;
                backgroundImage.color = clear;
            }
            else if (backgroundImage != null && !selected)
            {
                backgroundImage.color = defaultBackgroundColor;
            }
            var references = InstanceBehavior<GlobalReferences>.Instance;
            if (references == null)
            {
                return;
            }
            Color plain = selected ? (Color)references.colors.midnight : (Color)references.colors.white;
            for (int i = 0; i < _count; i++)
            {
                if (_cells[i] == null)
                {
                    continue;
                }
                switch ((CellTone)_row.ToneAt(i))
                {
                    case TableRow.Red: _cells[i].color = references.colors.red; break;
                    case TableRow.Yellow: _cells[i].color = selected ? references.colors.orange : references.colors.yellow; break;
                    case TableRow.Green: _cells[i].color = references.colors.green; break;
                    case CellTone.Orange: _cells[i].color = references.colors.orange; break;
                    case CellTone.Grey: _cells[i].color = selected ? references.colors.darkGrey : references.colors.lightGrey; break;
                    default: _cells[i].color = plain; break;
                }
            }
        }
    }
}
