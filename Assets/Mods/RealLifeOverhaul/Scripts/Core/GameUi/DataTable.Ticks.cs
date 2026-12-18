using UnityEngine;
using UnityEngine.UI;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// The game's tick boxes on a table (TableTickBox, TableTickRules): whether the rows shown tick, the left room of header and
    /// rows, and the header's "all" box. The room is only made where the rows have the game's box, so header and rows agree.
    /// </summary>
    public sealed partial class DataTable
    {
        private bool _showingAll;   // the all box is being set from the ticks, not clicked
        private bool _allWired;
        private int _hasBoxes = -1;   // the rows carry the game's box (TableTickBox.RowName); -1 not looked yet

        /// <summary>A row shown can be ticked.</summary>
        public bool Ticks { get; private set; }

        /// <summary>The left padding of this table's rows now (DataCellView.ShowBox).</summary>
        public float TickPad { get; private set; } = TableWidths.PadLeft;

        // After the rows shown changed or a tick moved: the room, the all box shown where the rows tick, on when all are.
        private void ShowTickBoxes()
        {
            MarkRows();
            Ticks = TableTickRules.HasTicks(_markRows);
            if (_hasBoxes < 0)
            {
                _hasBoxes = prefab != null && prefab.transform.Find(TableTickBox.RowName) != null ? 1 : 0;
            }
            TickPad = TableTickRules.PadLeft(Ticks && _hasBoxes == 1);
            if (_shell == null)
            {
                return;
            }
            _shell.SetTickRoom(TickPad);
            Toggle all = _shell.TickAll;
            if (all == null)
            {
                return;
            }
            if (!_allWired)
            {
                _allWired = true;
                all.onValueChanged.AddListener(on => UiClone.Safe(() => AllClicked(on)));
            }
            bool show = Ticks && _hasBoxes == 1;
            if (all.gameObject.activeSelf != show)
            {
                all.gameObject.SetActive(show);
            }
            if (!show)
            {
                return;
            }
            _showingAll = true;
            all.isOn = TableTickRules.AllOn(_marks, _markRows);
            _showingAll = false;
        }

        private void AllClicked(bool on)
        {
            if (_showingAll)
            {
                return;
            }
            if (on)
            {
                MarkShown();
            }
            else
            {
                ClearMarks();
            }
        }
    }
}
