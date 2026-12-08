using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>The fit's passes towards the customers: shifts at the stations that serve them moved an hour at a time to busier, thinner staffed hours.</summary>
    public sealed partial class RotaFit
    {
        // The people at a group of stations in an hour.
        private int Level(int cell, int group)
        {
            int n = 0;
            for (int s = 0; s < _s; s++)
            {
                n += _shop.Group[s] == group && (_at[cell * _s + s] >= 0 || _shop.Taken[cell * _s + s]) ? 1 : 0;
            }
            return n;
        }

        /// <summary>Moves shifts an hour at a time towards the busier end, until no move is left.</summary>
        public void Slide()
        {
            bool moved = _shop.HasCustomers;
            for (int round = 0; moved && round < Hours * 8; round++)
            {
                moved = false;
                for (int i = 0; i < Days * _s; i++)
                {
                    moved |= SlideAt(i / _s, i % _s);
                }
            }
        }

        // One day at a station that serves customers: each shift an hour later, earlier, or an end hour lent to a busier hour.
        private bool SlideAt(int d, int s)
        {
            bool moved = false;
            if (_shop.GroupKind[_shop.Group[s]] == RotaGroupKind.Service && !_p.Whole[s])
            {
                for (int h = 1; h < Hours - 1; h++)
                {
                    moved |= Bridge(d * Hours + h, s);
                }
                for (int h = 0; h < Hours; h++)
                {
                    int cell = d * Hours + h, w = _at[cell * _s + s];
                    if (w < 0 || w >= _w || (h > 0 && _at[(cell - 1) * _s + s] == w))
                    {
                        continue;   // not the first hour of a shift
                    }
                    int end = h;
                    while (end < Hours && _at[(d * Hours + end) * _s + s] == w)
                    {
                        end++;
                    }
                    bool here = end < Hours && Shift(w, s, cell, d * Hours + end);
                    here = here || (h > 0 && Shift(w, s, d * Hours + end - 1, cell - 1));
                    here = here || (end - h >= 3 && (Lend(w, s, cell) || Lend(w, s, d * Hours + end - 1)));
                    moved |= here;
                    h = here ? Hours : end - 1;   // the next shift may begin in the very next hour; after a move the next round looks again
                }
            }
            return moved;
        }

        // An end hour of a shift of three or more moves to a busier, thinner staffed hour beside another of theirs, any day.
        private bool Lend(int w, int s, int from)
        {
            int group = _shop.Group[s], level = Level(from, group), best = -1, bestStation = -1;
            Take(w, from, s);
            for (int to = 0; to < Cells; to++)
            {
                if (to == from || !_open[to] || _shop.Customers[to] <= _shop.Customers[from] || (best >= 0 && _shop.Customers[to] <= _shop.Customers[best]) || Level(to, group) >= level)
                {
                    continue;
                }
                for (int t = 0; t < _s; t++)
                {
                    if (_shop.Group[t] == group && _at[to * _s + t] < 0 && Beside(w, to, t) && May(w, to, t))
                    {
                        best = to;
                        bestStation = t;
                        break;
                    }
                }
            }
            if (best < 0)
            {
                Put(w, from, s);
                return false;
            }
            Put(w, best, bestStation);
            return true;
        }

        // An hour left empty between two shifts of one person (one shift may not be so long): the break moves to the
        // quietest hour that leaves both shifts two to twelve hours long.
        private bool Bridge(int to, int s)
        {
            int w = _at[(to - 1) * _s + s];
            if (!_open[to] || _at[to * _s + s] >= 0 || w < 0 || w >= _w || _at[(to + 1) * _s + s] != w || _shop.Taken[to * _s + s])
            {
                return false;
            }
            int d = to / Hours, from = to - 1, end = to + 1, best = -1;
            while (from > d * Hours && _at[(from - 1) * _s + s] == w)
            {
                from--;
            }
            while (end < (d + 1) * Hours && _at[end * _s + s] == w)
            {
                end++;
            }
            for (int g = from; g < end; g++)
            {
                int left = g - from, right = end - g - 1;
                bool whole = (left == 0 || (left >= 2 && left <= RotaCatalogue.ShiftCap)) && (right == 0 || (right >= 2 && right <= RotaCatalogue.ShiftCap));
                if (g != to && whole && _shop.Customers[g] < _shop.Customers[to] && (best < 0 || _shop.Customers[g] < _shop.Customers[best]))
                {
                    best = g;
                }
            }
            if (best < 0)
            {
                return false;
            }
            Take(w, best, s);
            if (!May(w, to, s))
            {
                Put(w, best, s);
                return false;
            }
            Put(w, to, s);
            return true;
        }

        // Gives up one end hour of a shift for the hour beyond its other end, if that is busier and thinner staffed and allowed.
        private bool Shift(int w, int s, int from, int to)
        {
            int group = _shop.Group[s];
            if (!_open[to] || _at[to * _s + s] >= 0 || _shop.Customers[to] <= _shop.Customers[from] || Level(to, group) >= Level(from, group))
            {
                return false;
            }
            Take(w, from, s);
            if (!May(w, to, s))
            {
                Put(w, from, s);
                return false;
            }
            Put(w, to, s);
            return true;
        }
    }
}
