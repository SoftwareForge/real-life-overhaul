using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>Who a candidate week leaves without hours and why, and the hours kept lengthened until they hold everybody.</summary>
    public sealed partial class RotaLadder
    {
        private readonly bool[] _ext = new bool[Cells], _added = new bool[Cells], _runOpen = new bool[Cells];
        private readonly bool[] _heldDays = new bool[Days];
        private bool[] _heldIn = new bool[0];   // the cleaners Held counts the hours of
        private int _extFor;
        private int[] _groupAsked = new int[0];
        private int[] _heldOf = new int[0];     // Held of each group against the hours, then against the hours before; -1 not yet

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
                _heldOf = new int[2 * shop.Groups];
            }
            bool counted = false;
            for (int w = 0; w < _base.Workers; w++)
            {
                int least, most, home = Home(_base, w);
                RotaFit.Range(_base.Worker[w], out least, out most);
                if (least <= 0 || rung.HoursOf[w] > 0 || home < 0 || Away(w))
                {
                    continue;
                }
                if (!counted)
                {
                    counted = true;
                    Array.Clear(_groupAsked, 0, _groupAsked.Length);
                    for (int g = 0; g < _heldOf.Length; g++)
                    {
                        _heldOf[g] = -1;
                    }
                    for (int v = 0; v < _base.Workers; v++)
                    {
                        int group = Home(_base, v);
                        _groupAsked[group < 0 ? 0 : group] += group < 0 || Away(v) ? 0 : Least(_base.Worker[v]);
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
                    // A cleaner is told against the hours they could really be given; where those hold what the group asks, the
                    // stations are not why (the fit fell short), so they are not to be let go: their own room is said instead.
                    bool own = !CleanInHours && shop.GroupKind[home] == RotaGroupKind.Cleaning;
                    int at = home + (against == open ? 0 : shop.Groups);
                    left.Asked = _groupAsked[home];
                    left.Held = own ? Held(against, home, w) : _heldOf[at] >= 0 ? _heldOf[at] : (_heldOf[at] = Held(against, home));
                    left.Why = own && left.Held >= left.Asked ? RotaClash.Hours : RotaClash.Shared;
                }
                rung.Left.Add(left);
            }
        }

        // The station hours of a group the hours hold, those left alone aside. A cleaning group's on a day with an open hour: also
        // the hours outside them some cleaner of the group may work, as far as its cleaners' one shift of twelve a day reaches;
        // for one cleaner (who), only the hours they may work themselves: what they could really be given.
        private int Held(bool[] open, int group, int who = -1)
        {
            RotaShop shop = _shop;
            int stations = shop.Stations, held = 0;
            bool clean = !CleanInHours && shop.GroupKind[group] == RotaGroupKind.Cleaning;
            RotaFit.DaysOn(open, _heldDays);
            if (_heldIn.Length < _base.Workers)
            {
                _heldIn = new bool[_base.Workers];
            }
            for (int w = 0; clean && w < _base.Workers; w++)
            {
                _heldIn[w] = who < 0 ? Home(_base, w) == group && !Away(w) : w == who;
            }
            for (int d = 0; d < Days; d++)
            {
                uint may = 0, beyond = 0;
                int people = 0, inside = 0, outside = 0;
                for (int w = 0; clean && _heldDays[d] && w < _base.Workers; w++)
                {
                    uint hours = _heldIn[w] ? Willing(_base.Worker[w], d) : 0;
                    bool main = hours != 0 && MainIn(w, group);   // outside the opening hours by their main skill only, as May places them
                    may |= hours;
                    beyond |= main ? hours : 0;
                    people += main ? 1 : 0;
                }
                for (int i = d * Hours * stations; i < (d + 1) * Hours * stations; i++)
                {
                    int cell = i / stations;
                    bool mine = shop.Group[i % stations] == group && !shop.Taken[i], willing = ((may >> (cell % Hours)) & 1u) != 0;
                    inside += mine && open[cell] && (who < 0 || !clean || willing) ? 1 : 0;
                    outside += mine && !open[cell] && ((beyond >> (cell % Hours)) & 1u) != 0 ? 1 : 0;
                }
                held += who >= 0 && clean ? inside + outside : Math.Max(inside, Math.Min(inside + outside, people * RotaCatalogue.ShiftCap));
            }
            return held;
        }

        // The hours of a day somebody will work (bit 0 midnight to one): none on a free day, none of the hours they will not work.
        private static uint Willing(RotaWorker worker, int d)
        {
            ulong off = 0;
            RotaDemand[] demands = worker.Demands;
            for (int k = 0; demands != null && k < demands.Length; k++)
            {
                if (demands[k].Kind == RotaDemandKind.FreeDays && ((demands[k].Mask >> d) & 1UL) != 0)
                {
                    return 0;
                }
                off |= demands[k].Kind == RotaDemandKind.NoHours ? demands[k].Mask : 0UL;
            }
            return ~(uint)off & ((1u << Hours) - 1);
        }

        // The hours kept and more: the best paying hour beside an open one (or the best of a shut day), one at a time, until
        // the opening hours hold the least hours of everybody the week left out. False if no hour was added. kept: other hours than the business's.
        private bool Extend(RotaRung from, bool[] kept = null)
        {
            RotaShop shop = _shop;
            int added = 0;
            Array.Copy(kept ?? shop.Open, _ext, Cells);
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
