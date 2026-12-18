using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>The row's part of the game's tick box (TableTickBox): its left room as the table says, the box showing the tick.</summary>
    public sealed partial class DataCellView
    {
        private Toggle _box;
        private HorizontalLayoutGroup _rowLayout;
        private bool _boxLooked, _showingBox;

        // False where the row has no game box (the square is used); else the room set, the box shown as on, set from the ticks.
        private bool ShowBox(bool on)
        {
            if (!_boxLooked)
            {
                _boxLooked = true;
                Transform box = transform.Find(TableTickBox.RowName);
                _box = box != null ? box.GetComponent<Toggle>() : null;
                _rowLayout = GetComponent<HorizontalLayoutGroup>();
                if (_box != null)
                {
                    _box.onValueChanged.AddListener(_ => UiClone.Safe(BoxClicked));
                }
            }
            if (_box == null || _table == null)
            {
                return false;
            }
            int pad = (int)_table.TickPad;
            if (_rowLayout != null && _rowLayout.padding.left != pad)
            {
                RectOffset was = _rowLayout.padding;
                _rowLayout.padding = new RectOffset(pad, was.right, was.top, was.bottom);   // the setter lays the row out again
            }
            if (_box.gameObject.activeSelf != on)
            {
                _box.gameObject.SetActive(on);
            }
            if (on)
            {
                _showingBox = true;
                _box.isOn = _table.IsMarked(_row.Id);
                _showingBox = false;
            }
            return true;
        }

        private void BoxClicked()
        {
            if (_showingBox)
            {
                return;
            }
            if (_table != null && _row != null)
            {
                _table.MarkClicked(_row.Id);
            }
        }
    }
}
