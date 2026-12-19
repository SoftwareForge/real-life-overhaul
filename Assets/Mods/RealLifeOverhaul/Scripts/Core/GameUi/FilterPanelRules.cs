using System.Collections.Generic;

namespace RealLifeOverhaul.GameUi
{
    /// <summary>
    /// A table's filter panel (TableFilterPanel): groups of switches the app names, each a flag a row carries (TableRow.Flags).
    /// Within a group a row passes one switch on (or), across groups every group with a switch on (and), as the game's own
    /// panel does. Kept on the table's spec, so the switches last until the game is closed. Game-free.
    /// </summary>
    public sealed class FilterPanelSpec
    {
        private readonly List<string> _headings = new List<string>(4);
        private readonly List<string[]> _keys = new List<string[]>(4);
        private readonly List<ulong[]> _flags = new List<ulong[]>(4);
        private readonly List<bool[]> _on = new List<bool[]>(4);

        public FilterPanelSpec Group(string headingKey, params (string key, ulong flag)[] switches)
        {
            int n = switches != null ? switches.Length : 0;
            var keys = new string[n];
            var flags = new ulong[n];
            for (int i = 0; i < n; i++)
            {
                keys[i] = switches[i].key;
                flags[i] = switches[i].flag;
            }
            _headings.Add(headingKey);
            _keys.Add(keys);
            _flags.Add(flags);
            _on.Add(new bool[n]);
            return this;
        }

        public int Groups => _headings.Count;

        public int SwitchesIn(int group) => group >= 0 && group < Groups ? _keys[group].Length : 0;

        public string HeadingKey(int group) => group >= 0 && group < Groups ? _headings[group] : null;

        public string SwitchKey(int group, int i) => Has(group, i) ? _keys[group][i] : null;

        public ulong SwitchFlag(int group, int i) => Has(group, i) ? _flags[group][i] : 0UL;

        public bool IsOn(int group, int i) => Has(group, i) && _on[group][i];

        public void Set(int group, int i, bool on)
        {
            if (Has(group, i))
            {
                _on[group][i] = on;
            }
        }

        public int OnCount
        {
            get
            {
                int n = 0;
                for (int g = 0; g < _on.Count; g++)
                {
                    bool[] on = _on[g];
                    for (int i = 0; i < on.Length; i++)
                    {
                        n += on[i] ? 1 : 0;
                    }
                }
                return n;
            }
        }

        public bool Passes(ulong flags) => PassesBut(flags, -1);

        /// <summary>True if a row passes every group but <paramref name="skip"/>: what a switch of that group counts against.</summary>
        public bool PassesBut(ulong flags, int skip)
        {
            for (int g = 0; g < _on.Count; g++)
            {
                if (g == skip)
                {
                    continue;
                }
                bool[] on = _on[g];
                ulong[] of = _flags[g];
                bool any = false, passes = false;
                for (int i = 0; i < on.Length; i++)
                {
                    if (on[i])
                    {
                        any = true;
                        passes |= (flags & of[i]) != 0UL;
                    }
                }
                if (any && !passes)
                {
                    return false;
                }
            }
            return true;
        }

        public void Clear()
        {
            for (int g = 0; g < _on.Count; g++)
            {
                System.Array.Clear(_on[g], 0, _on[g].Length);
            }
        }

        private bool Has(int group, int i) => group >= 0 && group < Groups && i >= 0 && i < _keys[group].Length;
    }

    /// <summary>The numbers a filter panel writes by its switches.</summary>
    public static class FilterPanelRules
    {
        /// <summary>How many of the rows carry a switch's flag and pass the other groups: the rows it would leave, the number written by the switch.</summary>
        public static int Count(FilterPanelSpec spec, IList<ulong> rows, int group, int i)
        {
            ulong flag = spec != null ? spec.SwitchFlag(group, i) : 0UL;
            if (rows == null || flag == 0UL)
            {
                return 0;
            }
            int n = 0;
            for (int r = 0; r < rows.Count; r++)
            {
                n += (rows[r] & flag) != 0UL && spec.PassesBut(rows[r], group) ? 1 : 0;
            }
            return n;
        }
    }
}
