using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>Who a candidate week leaves without hours and why, and the hours kept lengthened until they hold everybody.</summary>
    public sealed partial class RotaLadder
    {
        private readonly bool[] _ext = new bool[Cells], _added = new bool[Cells], _runOpen = new bool[Cells];
        private readonly bool[] _heldDays = new bool[Days];
        private int _extFor;
        private int[] _groupAsked = new int[0];

        // Who a week gives no hours although they ask for some, and why (RotaClash). Before: the hours the week began with, which
        // a cut week has closed some of. Somebody who could not stand where the closed hours lacked a crew is left out because
        // of the closing (Closed); anybody else is told against the hours the week began with, the closing being their doing.
        private void Leftover(RotaRung rung, bool[] open, bool[] before = null)
        {
            RotaShop shop = _shop;
            rung.Left.Clear();
            if (_groupAsked.Length < shop.Groups)
            {
                _groupAsked = new int[shop.Groups];
            }
            bool counted = false;
            for (int w = 0; w < _base.Workers; w++)
            {
                int least, most, home = Home(_base, w);
                RotaFit.Range(_base.Worker[w], out least, out most);
                if (least <= 0 || rung.HoursOf[w] > 0 || home < 0)
                {
                    continue;
                }
                if (!counted)
                {
                    counted = true;
                    Array.Clear(_groupAsked, 0, _groupAsked.Length);
                    for (int v = 0; v < _base.Workers; v++)
                    {
                        int group = Home(_base, v);
                        _groupAsked[group < 0 ? 0 : group] += group < 0 ? 0 : Least(_base.Worker[v]);
                    }
                }
                var left = new RotaLeft { Worker = w, Least = least, Room = RotaFit.Room(shop, _base, open, w, !CleanInHours), Why = RotaClash.Hours };
                bool[] against = open;
                if (before != null && left.Room < least && !(shop.Cleaned && shop.GroupKind[home] == RotaGroupKind.Cleaning))
                {
                    int room = RotaFit.Room(shop, _base, before, w, !CleanInHours);
                    if (room >= least && shop.GroupKind[home] != RotaGroupKind.Service)
                    {
                        left.Why = RotaClash.Closed;
                        rung.Left.Add(left);
                        continue;
                    }
                    left.Room = room;
                    against = before;
                }
                if (shop.Cleaned && shop.GroupKind[home] == RotaGroupKind.Cleaning && left.Room < least)
                {
                    left.Why = RotaClash.Service;
                }
                else if (left.Room >= least)
                {
                    left.Why = RotaClash.Shared;
                    left.Asked = _groupAsked[home];
                    left.Held = Held(against, home);
                }
                rung.Left.Add(left);
            }
        }

        // The station hours of a group the hours hold, those left alone aside: a cleaning group's, every hour of a day with an open one.
        private int Held(bool[] open, int group)
        {
            RotaShop shop = _shop;
            int stations = shop.Stations, held = 0;
            bool day = !CleanInHours && shop.GroupKind[group] == RotaGroupKind.Cleaning;
            RotaFit.DaysOn(open, _heldDays);
            for (int i = 0; i < Cells * stations; i++)
            {
                int cell = i / stations;
                held += (open[cell] || (day && _heldDays[cell / Hours])) && shop.Group[i % stations] == group && !shop.Taken[i] ? 1 : 0;
            }
            return held;
        }

        // The hours kept and more: the best paying hour beside an open one (or the best of a shut day), one at a time, until
        // the opening hours hold the least hours of everybody the week left out. False if no hour was added.
        private bool Extend(RotaRung from)
        {
            RotaShop shop = _shop;
            int added = 0;
            Array.Copy(shop.Open, _ext, Cells);
            Array.Clear(_added, 0, Cells);
            _extFor = from.Left.Count > 0 ? from.Left[0].Worker : -1;
            for (int round = 0; round < Cells; round++)
            {
                bool holds = true;
                for (int i = 0; i < from.Left.Count && holds; i++)
                {
                    RotaLeft left = from.Left[i];
                    int home = Home(_base, left.Worker), asked = 0;
                    holds &= RotaFit.Room(shop, _base, _ext, left.Worker, !CleanInHours) >= left.Least;
                    for (int v = 0; v < _base.Workers; v++)
                    {
                        asked += Home(_base, v) == home ? Least(_base.Worker[v]) : 0;
                    }
                    holds &= home < 0 || Held(_ext, home) >= asked;
                }
                if (holds)
                {
                    break;
                }
                int best = -1;
                for (int cell = 0; cell < Cells; cell++)
                {
                    if (_ext[cell] || (_barred != null && _barred[cell]))
                    {
                        continue;
                    }
                    int d = cell / Hours, h = cell % Hours;
                    bool beside = (h > 0 && _ext[cell - 1]) || (h < Hours - 1 && _ext[cell + 1]), any = false;
                    for (int k = 0; k < Hours && !beside; k++)
                    {
                        any |= _ext[d * Hours + k];
                    }
                    if ((beside || !any) && (best < 0 || _outlook.Net[cell] > _outlook.Net[best]))
                    {
                        best = cell;
                    }
                }
                if (best < 0)
                {
                    break;
                }
                _ext[best] = _added[best] = true;
                added++;
            }
            return added > 0;
        }
    }
}
