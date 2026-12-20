namespace RealLifeOverhaul.GameUi
{
    /// <summary>Closed rows (TableRow.Closed): left out while a filter with an open key is on "all but closed" (TableFilter.AllOpen).</summary>
    public sealed partial class TableModel
    {
        private bool[] _closed = new bool[0];
        private int _closedCount;

        /// <summary>How many rows are closed, counted as kinds are: a pinned row only where pins follow the filters.</summary>
        public int Closed => _closedCount;

        /// <summary>A row that is done with.</summary>
        public void Close(int row)
        {
            if (row >= 0 && row < _rows)
            {
                _closed[row] = true;
            }
        }

        private void ClearClosed()
        {
            _closed = Room(_closed, _rows);
            for (int r = 0; r < _rows; r++)
            {
                _closed[r] = false;
            }
            _closedCount = 0;
        }

        private void CountClosed(TableSpec spec)
        {
            int n = 0;
            for (int r = 0; r < _rows; r++)
            {
                n += _closed[r] && (!_pinned[r] || spec.PinsFollowFilters) ? 1 : 0;
            }
            _closedCount = n;
        }

        // A filter's choice leaves the row out: a closed row on all but closed, another kind on a kind.
        private bool LeftOut(TableFilter filter, int g, int r)
        {
            int chosen = filter.Chosen;
            return chosen == TableFilter.AllOpen ? _closed[r] : chosen >= 0 && _kinds[g][r] != chosen;
        }
    }
}
