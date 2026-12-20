using System.Collections.Generic;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>The table's part of the filter panel (TableFilterPanel): shown for a table whose spec has one, its switches filtering in place.</summary>
    public sealed partial class DataTable
    {
        private readonly List<ulong> _flagsOf = new List<ulong>(64);

        // The panel for a table the app wrote with one (a source's rows carry no switches); hidden for any other.
        private void ShowPanel(TableSpec spec)
        {
            TableFilterPanel panel = _shell != null ? _shell.FilterPanel : null;
            if (panel == null)
            {
                return;
            }
            if (spec != null && spec.Panel != null && _from == null && _source != null)
            {
                _flagsOf.Clear();
                for (int r = 0; r < _source.Count; r++)
                {
                    if (!_source[r].Info && KindsPass(spec, _source[r]))   // the drop-downs first: a switch counts the rows it would leave
                    {
                        _flagsOf.Add(_source[r].Flags);
                    }
                }
                panel.Show(spec.Panel, _flagsOf, Refilter, spec.FilterCount);
            }
            else
            {
                panel.Hide();
            }
        }

        // A row the drop-down filters let through (the first two filters read a row's Kind and Kind2).
        private static bool KindsPass(TableSpec spec, TableRow row)
        {
            for (int g = 0; g < spec.FilterCount && g < 2; g++)
            {
                int chosen = spec.Filters[g].Chosen;
                if (chosen == TableFilter.AllOpen ? row.Closed : chosen >= 0 && (g == 0 ? row.Kind : row.Kind2) != chosen)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>A switch of the panel changed: the rows filtered again in place, as a kind picked in a drop-down is.</summary>
        public void Refilter()
        {
            if (_source == null || _view == null)
            {
                return;
            }
            _view.Apply();
            Reshow(true);
        }
    }
}
