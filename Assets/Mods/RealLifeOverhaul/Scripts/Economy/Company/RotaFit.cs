using System;

namespace RealLifeOverhaul.Economy
{
    /// <summary>Why somebody cannot be given the least hours a week they ask for.</summary>
    public static class RotaClash
    {
        public const int None = 0;
        public const int Hours = 1;     // too few hours they may work here: open, on days and at hours they allow, a day within the game's
        public const int Shared = 2;    // those who can stand at the same stations ask for more hours between them than the stations hold
        public const int Service = 3;   // the cleaning service cleans the business: there is no cleaning for them to do
        public const int Closed = 4;    // enough hours before the plan closed those nobody can sell in, too few after (the no-gap rule); only
                                        // for somebody who cannot stand at a selling station, so could not have kept those hours open
    }

    /// <summary>
    /// Keeps the hours demand on a rota the solver made, in place: whoever asks for hours is brought up to their least,
    /// the better at the job first (the most is a limit of the solver already); then one-hour shifts are mended and
    /// shifts slide towards the customers. Breaks nothing the solver keeps. Game-free; a step is one person or one pass.
    /// A cleaner whom the opening hours cannot bring up to their least is given hours beyond them on a day the business
    /// opens, as the game cleans then (BuildingCleanliness.SimulateCleaning): the hour nearest the opening hours first.
    /// </summary>
    public sealed partial class RotaFit
    {
        private const int Cells = RotaCatalogue.Cells, Hours = RotaCatalogue.Hours, Days = RotaCatalogue.Days;

        private RotaShop _shop;
        private RotaProblem _p;
        private bool[] _open;
        private readonly bool[] _dayOn = new bool[Days];   // days with an open hour, whose every hour a cleaner may work
        private readonly int[] _rank = new int[Cells];      // how far an hour is from the opening hours of its day (RotaLadder.Rank)
        private short[] _at;
        private int _s, _w, _next, _rescueAt, _given;
        private bool _slid, _moved, _mended;
        private int _slideDay, _rounds;
        private int[] _hours = new int[0], _day = new int[0], _least = new int[0], _most = new int[0], _daysMost = new int[0], _frag = new int[0];
        private int[] _order = new int[0];         // everybody, the better at the job first (the earlier of two as good)
        private ulong[] _free = new ulong[0], _not = new ulong[0], _kinds = new ulong[0];
        private short[] _before = new short[0];    // the rota before a last try, to put back if it comes to nothing
        private short[] _where = new short[0];     // [worker * Cells + cell] the station they are at, plus one; 0: nowhere; Elsewhere: at a kept station
        private const short Elsewhere = -1;

        /// <summary>For the checks: cleaners only in the opening hours, as before.</summary>
        internal bool CleanInHours { get; set; }

        /// <summary>People the last <see cref="Rescue"/> or run of <see cref="RescueStep"/> gave a week.</summary>
        public int Given => _given;

        public void RescueBegin()
        {
            _rescueAt = _given = 0;
        }

        /// <summary>The least and the most hours a week somebody asks for; 0 and int.MaxValue where they ask for none.</summary>
        public static void Range(RotaWorker worker, out int least, out int most)
        {
            least = 0;
            most = int.MaxValue;
            for (int i = 0; i < worker.Demands.Length; i++)
            {
                RotaDemand d = worker.Demands[i];
                if (d.Kind == RotaDemandKind.Hours)
                {
                    least = Math.Max(least, d.A);
                    most = d.B > 0 ? Math.Min(most, d.B) : most;
                }
            }
        }

        /// <summary>True if hours a week are inside what somebody asks for, or they do not work at all.</summary>
        public static bool Inside(RotaWorker worker, int hours)
        {
            int least, most;
            Range(worker, out least, out most);
            return hours == 0 || (hours >= least && hours <= most);
        }

        public int HoursOf(int worker)
        {
            return _hours[worker];
        }

        /// <summary>The game's skill, a percentage, at the station somebody is best at; 0 for somebody who can stand nowhere.</summary>
        public static int Skill(RotaProblem problem, int worker)
        {
            int skill = 0;
            for (int s = 0; s < problem.Stations; s++)
            {
                skill = Math.Max(skill, problem.Can[worker * problem.Stations + s]);
            }
            return skill;
        }

        /// <summary>Takes a rota and what it was made for: <paramref name="problem"/> holds the worth of the hours and everybody's demands.</summary>
        public void Begin(RotaShop shop, RotaProblem problem, bool[] open, RotaPlan plan)
        {
            _shop = shop;
            _p = problem;
            _open = open;
            _at = plan.At;
            _s = problem.Stations;
            _w = problem.Workers;
            _next = 0;
            _slid = _moved = _mended = false;
            _slideDay = _rounds = 0;
            DaysOn(open, _dayOn);
            for (int cell = 0; cell < Cells && !CleanInHours; cell++)
            {
                _rank[cell] = open[cell] ? 0 : RotaLadder.Rank(open, cell / Hours, cell % Hours);
            }
            if (_hours.Length < _w)
            {
                _hours = new int[_w];
                _day = new int[_w * Days];
                _least = new int[_w];
                _most = new int[_w];
                _daysMost = new int[_w];
                _frag = new int[_w];
                _order = new int[_w];
                _free = new ulong[_w];
                _not = new ulong[_w];
                _kinds = new ulong[_w];
                _where = new short[_w * Cells];
            }
            for (int w = 0; w < _w; w++)
            {
                Range(problem.Worker[w], out _least[w], out _most[w]);
                _daysMost[w] = Days;
                _free[w] = _not[w] = _kinds[w] = 0;
                _frag[w] = -1;
                RotaDemand[] demands = problem.Worker[w].Demands;
                for (int i = 0; i < demands.Length; i++)
                {
                    RotaDemand d = demands[i];
                    _daysMost[w] = d.Kind == RotaDemandKind.Days ? Math.Min(_daysMost[w], d.A) : _daysMost[w];
                    _free[w] |= d.Kind == RotaDemandKind.FreeDays ? d.Mask : 0UL;
                    _not[w] |= d.Kind == RotaDemandKind.NoHours ? d.Mask : 0UL;
                    _kinds[w] |= d.Kind == RotaDemandKind.NoShiftKind ? d.Mask : 0UL;
                }
                // _hours holds the skill for the sort until Count fills it with the hours.
                int skill = _hours[w] = Skill(problem, w), j = w;
                while (j > 0 && _hours[_order[j - 1]] < skill)
                {
                    _order[j] = _order[j - 1];
                    j--;
                }
                _order[j] = w;
            }
            Count();
        }

        private void Count()
        {
            Array.Clear(_hours, 0, _hours.Length);
            Array.Clear(_day, 0, _day.Length);
            Array.Clear(_where, 0, _where.Length);
            for (int w = 0; w < _w; w++)
            {
                for (int d = 0; d < Days; d++)
                {
                    // The hours they keep at a station the plan does not fill: busy, counted, and never taken away (Drop takes stations only).
                    uint held = _p.Held[w * Days + d];
                    for (int h = 0; held != 0 && h < Hours; h++)
                    {
                        if (((held >> h) & 1u) == 0)
                        {
                            continue;
                        }
                        _hours[w]++;
                        _day[w * Days + d]++;
                        _where[w * Cells + d * Hours + h] = Elsewhere;
                    }
                }
            }
            for (int cell = 0; cell < Cells; cell++)
            {
                for (int s = 0; s < _s; s++)
                {
                    int w = _at[cell * _s + s];
                    if (w >= 0 && w < _w)
                    {
                        _hours[w]++;
                        _day[w * Days + cell / Hours]++;
                        _where[w * Cells + cell] = (short)(s + 1);
                    }
                }
            }
        }

        /// <summary>One step more: one person brought up to their least, then the mending, then the passes towards the customers. True when done.</summary>
        public bool Step()
        {
            if (_next < _w)
            {
                Reach(_order[_next++]);
                return false;
            }
            if (!_mended)
            {
                _mended = true;
                Mend();
                return false;
            }
            if (_slid || !_shop.HasCustomers || _s == 0)
            {
                return true;    // with no stations there is no shift to slide, and no station to ask a group of
            }
            // One station of one day a step; the week is gone over until a whole round moves nothing.
            _moved |= SlideAt(_slideDay / _s, _slideDay % _s);
            if (++_slideDay >= Days * _s)
            {
                _slid = !_moved || ++_rounds >= Hours * 8;
                _slideDay = 0;
                _moved = false;
            }
            return _slid;
        }

        // True if somebody may be given an hour at a station by every rule; who stands there now is the caller's matter. Beyond:
        // a cleaning station's hour outside the opening hours of a day the business opens too.
        private bool May(int w, int cell, int s, bool beyond = false)
        {
            int d = cell / Hours, h = cell % Hours;
            bool cleaning = _shop.GroupKind[_shop.Group[s]] == RotaGroupKind.Cleaning;
            if (_shop.Cleaned && cleaning)
            {
                return false;   // the cleaning service cleans here
            }
            // By their main skill only: a second skill covers only what the solver found nobody else for, never hours to bring somebody up to their least.
            if (!(_open[cell] || (beyond && cleaning && _dayOn[d])) || !_p.Main(w, s) || _p.Whole[s] || _shop.Taken[cell * _s + s] || _where[w * Cells + cell] != 0 || _hours[w] >= _most[w])
            {
                return false;
            }
            if (((_free[w] >> d) & 1UL) != 0 || ((_not[w] >> h) & 1UL) != 0 || ((_kinds[w] >> _p.Kind[s]) & 1UL) != 0 || _day[w * Days + d] >= RotaCatalogue.DayCap - (_open[cell] ? 0 : 1))
            {
                return false;
            }
            if (_day[w * Days + d] == 0)
            {
                int days = 0;
                for (int k = 0; k < Days; k++)
                {
                    days += _day[w * Days + k] > 0 ? 1 : 0;
                }
                if (days >= _daysMost[w])
                {
                    return false;
                }
            }
            int run = 1;
            for (int k = h - 1; k >= 0 && _at[(d * Hours + k) * _s + s] == w; k--)
            {
                run++;
            }
            for (int k = h + 1; k < Hours && _at[(d * Hours + k) * _s + s] == w; k++)
            {
                run++;
            }
            return run <= RotaCatalogue.ShiftCap;
        }

        private bool Mine(int w, int cell, int s)
        {
            return cell >= 0 && cell < Cells && _at[cell * _s + s] == w;
        }

        private bool Beside(int w, int cell, int s)
        {
            int h = cell % Hours;
            return (h > 0 && Mine(w, cell - 1, s)) || (h < Hours - 1 && Mine(w, cell + 1, s));
        }

        private void Put(int w, int cell, int s)
        {
            _at[cell * _s + s] = (short)w;
            _where[w * Cells + cell] = (short)(s + 1);
            _hours[w]++;
            _day[w * Days + cell / Hours]++;
        }

        private void Take(int w, int cell, int s)
        {
            _at[cell * _s + s] = -1;
            _where[w * Cells + cell] = 0;
            _hours[w]--;
            _day[w * Days + cell / Hours]--;
        }

        // Brings one person up to their least as far as the rules allow. Out first: a cleaning hour beyond the opening hours comes before a colleague's.
        private void ReachOnce(int w, bool outFirst)
        {
            bool far = outFirst;   // the opening hours hold no more for them: a cleaning hour beyond them is tried too
            while (_hours[w] < _least[w])
            {
                int need = _least[w] - _hours[w], best = -1, bestStation = -1;
                long most = long.MinValue;
                bool takes = false;
                for (int k = 0; k < (far ? 3 : 2) && best < 0; k++)
                {
                    int pass = outFirst && k > 0 ? 3 - k : k;
                    // An empty place first (a wanted hour, then the busiest); with none, an hour a colleague can spare; then an
                    // empty cleaning hour beyond the opening hours (a wanted one, then the nearest them).
                    bool beyond = pass == 2;
                    for (int cell = 0; cell < Cells; cell++)
                    {
                        for (int s = 0; s < _s && !(beyond && _open[cell]); s++)
                        {
                            int v = _at[cell * _s + s];
                            if ((pass == 1) == (v < 0) || !May(w, cell, s, beyond) || (pass == 1 && !Spares(v, cell, s)))
                            {
                                continue;
                            }
                            // Lone: only a cleaner with no hours yet, whose single hour Mend would drop; with hours, Mend keeps it.
                            bool beside = Beside(w, cell, s), lone = need == 1 && _hours[w] == 0 && !CleanInHours && _shop.GroupKind[_shop.Group[s]] == RotaGroupKind.Cleaning;
                            if (_frag[w] >= 0 ? !(beside && (cell == _frag[w] - 1 || cell == _frag[w] + 1))
                                : !beside && (_day[w * Days + cell / Hours] > 0 || ((need >= 2 || lone) && !Grows(w, cell, s, beyond || lone))))
                            {
                                continue;   // an hour alone is no shift (nor a cleaner's one hour Mend would drop): the hour that began one is lengthened first, and no second shift on a day
                            }
                            long score = beyond ? (_p.Value[cell * _s + s] > 0 ? 1L << 40 : 0L) - ((long)_rank[cell] << 16) + (beside ? 1L << 8 : 0L) - cell
                                : (_p.Value[cell * _s + s] > 0 ? 1L << 40 : 0L) + ((long)_shop.Customers[cell] << 16) + (beside ? 1L << 8 : 0L) - cell;
                            if (score > most)
                            {
                                most = score;
                                best = cell;
                                bestStation = s;
                                takes = pass == 1;
                            }
                        }
                    }
                }
                if (best < 0 && _frag[w] >= 0)
                {
                    _frag[w] = -1;      // the hour that began a shift cannot be lengthened after all: it stays, and the search goes on elsewhere
                    continue;
                }
                if (best < 0 && !far && !CleanInHours)
                {
                    far = true;
                    continue;
                }
                if (best < 0)
                {
                    return;
                }
                bool starts = !Beside(w, best, bestStation);
                if (takes)
                {
                    Take(_at[best * _s + bestStation], best, bestStation);
                }
                Put(w, best, bestStation);
                _frag[w] = starts && need >= 2 ? best : -1;
            }
        }

        public void Drop(int w)
        {
            for (int cell = 0; cell < Cells && _hours[w] > 0; cell++)
            {
                int s = _where[w * Cells + cell] - 1;
                if (s >= 0)
                {
                    Take(w, cell, s);
                }
            }
            _frag[w] = -1;
        }

        /// <summary>
        /// Tries once more each of the first <paramref name="people"/> who has no hours and asks for some, the better first;
        /// a try that falls short of their least is undone. Returns how many were given a week.
        /// </summary>
        public int Rescue(int people)
        {
            RescueBegin();
            while (!RescueStep(people))
            {
            }
            return _given;
        }

        /// <summary>The same a person at a time, after <see cref="RescueBegin"/>. True when everybody has been looked at.</summary>
        public bool RescueStep(int people)
        {
            int given = 0;
            for (; _rescueAt < _w && given == 0; _rescueAt++)
            {
                int w = _order[_rescueAt];
                if (w >= people || _hours[w] > 0 || _least[w] <= 0)
                {
                    continue;
                }
                if (_before.Length < Cells * _s)
                {
                    _before = new short[Cells * _s];
                }
                Array.Copy(_at, _before, Cells * _s);
                _frag[w] = -1;
                Reach(w);
                if (_hours[w] < _least[w])
                {
                    // The hours colleagues gave up for nothing go back to them.
                    Array.Copy(_before, _at, Cells * _s);
                    Count();
                    _frag[w] = -1;
                    _rescueAt++;
                    break;      // a try that came to nothing is a step of its own
                }
                given++;
            }
            _given += given;
            if (_rescueAt >= _w && _given > 0)
            {
                _mended = _slid = _moved = false;
                _slideDay = _rounds = 0;
            }
            return _rescueAt >= _w;
        }

        // True if a new shift begun at an hour could be lengthened by the hour before or after it.
        private bool Grows(int w, int cell, int s, bool beyond)
        {
            int h = cell % Hours;
            bool grows = false;
            short there = _at[cell * _s + s];     // a colleague, where the hour would be taken over: put back below
            Put(w, cell, s);
            grows |= h > 0 && Free(cell - 1, s, there) && May(w, cell - 1, s, beyond);
            grows |= h < Hours - 1 && Free(cell + 1, s, there) && May(w, cell + 1, s, beyond);
            Take(w, cell, s);
            _at[cell * _s + s] = there;
            return grows;
        }

        // True if an hour at a station is empty, or the colleague an hour is being taken from holds it and can spare it too.
        private bool Free(int cell, int s, int from)
        {
            int v = _at[cell * _s + s];
            return v < 0 || (v == from && from < _w && _hours[from] - 2 >= _least[from]);
        }

        // True if a colleague can give up an hour: they keep their least, it ends their shift, and no single hour is left.
        private bool Spares(int v, int cell, int s)
        {
            if (v < 0 || v >= _w || _hours[v] - 1 < _least[v] || _p.Whole[s])
            {
                return false;
            }
            int h = cell % Hours, before = 0, after = 0;
            for (int k = h - 1; k >= 0 && Mine(v, cell - (h - k), s); k--)
            {
                before++;
            }
            for (int k = h + 1; k < Hours && Mine(v, cell + (k - h), s); k++)
            {
                after++;
            }
            return (before == 0 || after == 0) && before + after != 1;
        }

        // One-hour shifts: each is lengthened by the busier hour beside it where allowed, else given up if its holder keeps
        // their least without it or has no other hour.
        private void Mend()
        {
            for (int cell = 0; cell < Cells; cell++)
            {
                int h = cell % Hours;
                for (int s = 0; s < _s; s++)
                {
                    int w = _at[cell * _s + s];
                    if (w < 0 || w >= _w || _p.Whole[s] || Beside(w, cell, s))
                    {
                        continue;
                    }
                    int before = h > 0 && _at[(cell - 1) * _s + s] < 0 && May(w, cell - 1, s) ? cell - 1 : -1;
                    int after = h < Hours - 1 && _at[(cell + 1) * _s + s] < 0 && May(w, cell + 1, s) ? cell + 1 : -1;
                    if (before < 0 && after < 0 && !CleanInHours && _hours[w] == 1 && _least[w] > 0)
                    {
                        // A cleaner's only hour, which their least needs: it grows beyond the opening hours rather than going (the nearer side first).
                        before = h > 0 && _at[(cell - 1) * _s + s] < 0 && May(w, cell - 1, s, true) ? cell - 1 : -1;
                        after = h < Hours - 1 && _at[(cell + 1) * _s + s] < 0 && May(w, cell + 1, s, true) ? cell + 1 : -1;
                        if (before >= 0 && after >= 0)
                        {
                            before = _rank[after] < _rank[before] ? -1 : before;
                            after = before >= 0 ? -1 : after;
                        }
                    }
                    int to = before >= 0 && (after < 0 || _shop.Customers[before] > _shop.Customers[after]) ? before : after;
                    if (to >= 0)
                    {
                        Put(w, to, s);
                    }
                    else if (_hours[w] - 1 >= _least[w] || _hours[w] == 1)
                    {
                        Take(w, cell, s);
                    }
                }
            }
        }
    }
}
